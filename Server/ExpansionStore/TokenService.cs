using System.Collections.Concurrent;
using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Utils;

namespace ExpansionStore.Server;

public record ClientModsRequest : IRequestData
{
    [JsonPropertyName("mods")]
    public List<string>? Mods { get; set; }
}

public class TokenUseResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("error")]
    public string? Error { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("remaining")]
    public int Remaining { get; set; }

    [JsonPropertyName("tokens")]
    public Dictionary<string, int> Tokens { get; set; } = new Dictionary<string, int>();
}

[Injectable(InjectionType.Singleton)]
public class ClientMods
{
    public const string TaskSkipOff = "TaskSkipOff";

    private readonly ConcurrentDictionary<string, HashSet<string>> _bySession = new ConcurrentDictionary<string, HashSet<string>>();

    public void Report(MongoId sessionId, List<string>? mods)
    {
        HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (mods != null)
        {
            foreach (string mod in mods)
            {
                set.Add(mod);
            }
        }

        _bySession[sessionId.ToString()] = set;
    }

    public bool Has(MongoId sessionId, string mod)
    {
        if (_bySession.TryGetValue(sessionId.ToString(), out HashSet<string>? set))
        {
            return set.Contains(mod);
        }

        return false;
    }
}

[Injectable(InjectionType.Singleton)]
public class TokenService(TarCoinLedger ledger, ISptLogger<TokenService> logger)
{
    public static readonly Dictionary<string, string> Names = new Dictionary<string, string>
    {
        { "taskSkip", "Task Skip token" },
        { "prestige", "Prestige token" },
        { "upgradeSkip", "Upgrade Skip token" },
        { "craftSkip", "Craft Skip token" },
    };

    public bool AlreadyUsed(string profileId, string requestId)
    {
        return ledger.Load(profileId).ProcessedRequests.Contains(requestId);
    }

    public TokenUseResponse Consume(string profileId, string kind, string requestId)
    {
        return Consume(profileId, kind, requestId, 1);
    }

    public TokenUseResponse Consume(string profileId, string kind, string requestId, int amount, Action<LedgerData>? alsoSave = null)
    {
        SemaphoreSlim profileLock = ledger.GetLock(profileId);
        profileLock.Wait();
        try
        {
            return ConsumeLocked(profileId, kind, requestId, amount, alsoSave);
        }
        finally
        {
            profileLock.Release();
        }
    }

    public int Count(string profileId, string kind)
    {
        LedgerData data = ledger.Load(profileId);
        data.Tokens.TryGetValue(kind, out int owned);
        return owned;
    }

    private TokenUseResponse ConsumeLocked(string profileId, string? kind, string requestId, int amount, Action<LedgerData>? alsoSave)
    {
        TokenUseResponse response = new TokenUseResponse();
        if (string.IsNullOrEmpty(kind) || !Names.ContainsKey(kind))
        {
            response.Error = "bad_request";
            response.Message = "Unknown token kind '" + kind + "'";
            return response;
        }

        LedgerData data = ledger.Load(profileId);
        data.Tokens.TryGetValue(kind, out int owned);

        if (data.ProcessedRequests.Contains(requestId))
        {
            response.Ok = true;
            response.Message = "Request " + requestId + " already went through";
            response.Remaining = owned;
            response.Tokens = new Dictionary<string, int>(data.Tokens);
            return response;
        }

        if (owned < amount)
        {
            response.Error = "no_tokens";
            response.Message =
                amount == 1
                    ? "You have no " + Names[kind] + "s. Buy them in the Expansion Store"
                    : "This needs " + amount + " " + Names[kind] + "s, you have " + owned;
            response.Tokens = new Dictionary<string, int>(data.Tokens);
            return response;
        }

        data.Tokens[kind] = owned - amount;
        data.ProcessedRequests.Add(requestId);
        while (data.ProcessedRequests.Count > 200)
        {
            data.ProcessedRequests.RemoveAt(0);
        }

        LedgerEntry entry = new LedgerEntry();
        entry.Time = DateTime.UtcNow.ToString("o");
        entry.Kind = "token";
        entry.Name = amount == 1 ? "Used a " + Names[kind] : "Used " + amount + " " + Names[kind] + "s";
        entry.Amount = amount;
        entry.RequestId = requestId;
        data.History.Add(entry);
        if (alsoSave != null)
        {
            alsoSave(data);
        }

        ledger.Save(profileId, data);

        response.Ok = true;
        response.Remaining = owned - amount;
        response.Tokens = new Dictionary<string, int>(data.Tokens);
        logger.Info(
            "[ExpansionStore] "
                + PlayerName.Of(new MongoId(profileId))
                + " used "
                + amount
                + " x "
                + Names[kind]
                + ", "
                + response.Remaining
                + " left"
        );
        return response;
    }
}

[Injectable(TypePriority = OnLoadOrder.Routers)]
public class TokenRouter(JsonUtil jsonUtil, TokenCallbacks callbacks)
    : StaticRouter(
        jsonUtil,
        [
            new RouteAction<ClientModsRequest>("/expansionstore/client/mods", async (url, info, sessionId, output, cancellationToken) =>
                callbacks.ReportMods(sessionId, info)
            ),
        ]
    ) { }

[Injectable]
public class TokenCallbacks(ClientMods clientMods, HttpResponseUtil httpResponseUtil)
{
    public string ReportMods(MongoId sessionId, ClientModsRequest? request)
    {
        clientMods.Report(sessionId, request?.Mods);
        TokenUseResponse response = new TokenUseResponse();
        response.Ok = true;
        return httpResponseUtil.NoBody(response);
    }
}
