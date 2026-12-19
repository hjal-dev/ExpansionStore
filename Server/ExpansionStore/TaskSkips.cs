using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Utils;

namespace ExpansionStore.Server;

public record TaskSkipRequest : IRequestData
{
    [JsonPropertyName("taskId")]
    public string? TaskId { get; set; }

    [JsonPropertyName("requestId")]
    public string? RequestId { get; set; }
}

[Injectable(InjectionType.Singleton)]
public class TaskSkips(
    TokenService tokens,
    ClientMods clientMods,
    SaveServer saveServer,
    TemplateTable templateTable,
    ISptLogger<TaskSkips> logger
)
{
    private const string TokenKind = "taskSkip";

    private readonly object _skipLock = new object();

    public async Task<TokenUseResponse> Skip(MongoId sessionId, TaskSkipRequest? request, CancellationToken cancellationToken)
    {
        if (request == null || string.IsNullOrEmpty(request.TaskId) || string.IsNullOrEmpty(request.RequestId))
        {
            return Refuse("bad_request", "taskId and requestId are required");
        }

        if (clientMods.Has(sessionId, ClientMods.TaskSkipOff))
        {
            return Refuse("turned_off", "Task Skip tokens are turned off in F12");
        }

        if (!clientMods.Has(sessionId, "Skipper"))
        {
            return Refuse("needs_skipper", "Task Skip tokens need the Skipper mod");
        }

        Quest? task = FindTask(request.TaskId);
        if (task == null)
        {
            return Refuse("not_a_task", "Only normal tasks can be skipped, not daily or weekly ones");
        }

        TokenUseResponse used = SkipLocked(sessionId, task, request.TaskId, request.RequestId);
        if (!used.Ok)
        {
            return used;
        }

        try
        {
            await saveServer.SaveProfileAsync(sessionId, cancellationToken);
        }
        catch (Exception error)
        {
            logger.Warning("[ExpansionStore] the skipped task is saved with the next profile save: " + error.Message);
        }

        return used;
    }

    private TokenUseResponse SkipLocked(MongoId sessionId, Quest task, string taskId, string requestId)
    {
        lock (_skipLock)
        {
            return UseToken(sessionId, task, taskId, requestId);
        }
    }

    private TokenUseResponse UseToken(MongoId sessionId, Quest task, string taskId, string requestId)
    {
        PmcData? pmc = saveServer.GetProfile(sessionId)?.CharacterData?.PmcData;
        QuestStatus? progress = FindProgress(pmc, taskId);
        bool active = progress != null && progress.Status == QuestStatusEnum.Started;
        if (progress == null || (!active && !tokens.AlreadyUsed(sessionId.ToString(), requestId)))
        {
            return Refuse("not_started", "This task isn't active right now");
        }

        TokenUseResponse used = tokens.Consume(
            sessionId.ToString(),
            TokenKind,
            requestId,
            1,
            delegate(LedgerData data)
            {
                data.SkippedTasks[taskId] = (long)progress.StartTime;
            }
        );
        if (used.Ok && used.Message == null && active)
        {
            FinishObjectives(task, progress);
            logger.Info("[ExpansionStore] " + PlayerName.Of(sessionId) + " skipped task " + task.QuestName + " (" + taskId + ")");
        }

        return used;
    }

    public static HashSet<string> StillSkipped(PmcData? pmc, LedgerData data)
    {
        HashSet<string> skipped = new HashSet<string>();
        if (data.SkippedTasks.Count == 0)
        {
            return skipped;
        }

        foreach (QuestStatus progress in pmc?.Quests ?? new List<QuestStatus>())
        {
            string id = progress.QId.ToString();
            if (data.SkippedTasks.TryGetValue(id, out long startTime) && (long)progress.StartTime == startTime)
            {
                skipped.Add(id);
            }
        }

        return skipped;
    }

    private Quest? FindTask(string taskId)
    {
        foreach (KeyValuePair<MongoId, Quest> entry in templateTable.Quests)
        {
            if (entry.Key.ToString() == taskId)
            {
                return entry.Value;
            }
        }

        return null;
    }

    private static QuestStatus? FindProgress(PmcData? pmc, string taskId)
    {
        foreach (QuestStatus progress in pmc?.Quests ?? new List<QuestStatus>())
        {
            if (progress.QId.ToString() == taskId)
            {
                return progress;
            }
        }

        return null;
    }

    private static void FinishObjectives(Quest task, QuestStatus progress)
    {
        List<string> done = progress.CompletedConditions ?? new List<string>();
        foreach (QuestCondition objective in task.Conditions.AvailableForFinish ?? new List<QuestCondition>())
        {
            string id = objective.Id.ToString();
            if (!done.Contains(id))
            {
                done.Add(id);
            }
        }

        progress.CompletedConditions = done;
        progress.Status = QuestStatusEnum.AvailableForFinish;
        progress.StatusTimers[QuestStatusEnum.AvailableForFinish] = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    private static TokenUseResponse Refuse(string error, string message)
    {
        TokenUseResponse refused = new TokenUseResponse();
        refused.Error = error;
        refused.Message = message;
        return refused;
    }
}

[Injectable(TypePriority = OnLoadOrder.Routers)]
public class TaskSkipRouter(JsonUtil jsonUtil, TaskSkipCallbacks callbacks)
    : StaticRouter(
        jsonUtil,
        [
            new RouteAction<TaskSkipRequest>("/expansionstore/tasks/skip", async (url, info, sessionId, output, cancellationToken) =>
                await callbacks.Skip(sessionId, info, cancellationToken)
            ),
        ]
    ) { }

[Injectable]
public class TaskSkipCallbacks(TaskSkips skips, HttpResponseUtil httpResponseUtil, ISptLogger<TaskSkipCallbacks> logger)
{
    public async ValueTask<string> Skip(MongoId sessionId, TaskSkipRequest? request, CancellationToken cancellationToken)
    {
        TokenUseResponse response;
        try
        {
            response = await skips.Skip(sessionId, request, cancellationToken);
            if (!response.Ok)
            {
                logger.Info(
                    "[ExpansionStore] "
                        + PlayerName.Of(sessionId)
                        + " was refused a task skip: "
                        + response.Message
                        + " ("
                        + response.Error
                        + ")"
                );
            }
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] task skip failed for " + PlayerName.Of(sessionId) + ": " + error);
            response = new TokenUseResponse();
            response.Error = "server_error";
            response.Message = error.Message;
        }

        return httpResponseUtil.NoBody(response);
    }
}
