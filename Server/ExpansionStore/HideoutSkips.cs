using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Utils;

namespace ExpansionStore.Server;

public record HideoutSkipRequest : IRequestData
{
    [JsonPropertyName("kind")]
    public string? Kind { get; set; }

    [JsonPropertyName("area")]
    public int Area { get; set; } = -1;

    [JsonPropertyName("recipeId")]
    public string? RecipeId { get; set; }

    [JsonPropertyName("requestId")]
    public string? RequestId { get; set; }

    [JsonPropertyName("quote")]
    public bool Quote { get; set; }
}

public class HideoutSkipResponse : TokenUseResponse
{
    [JsonPropertyName("cost")]
    public int Cost { get; set; }

    [JsonPropertyName("secondsLeft")]
    public long SecondsLeft { get; set; }
}

[Injectable(InjectionType.Singleton)]
public class HideoutSkips(TokenService tokens, SaveServer saveServer, ISptLogger<HideoutSkips> logger)
{
    public const int SecondsPerToken = 6 * 60 * 60;

    public static readonly HashSet<int> NoCraftSkip = new HashSet<int> { 6, 14, 20, 27 };

    public static int CostFor(double secondsLeft)
    {
        if (secondsLeft <= 0)
        {
            return 1;
        }

        return Math.Max(1, (int)Math.Ceiling(secondsLeft / SecondsPerToken));
    }

    public HideoutSkipResponse Skip(MongoId sessionId, HideoutSkipRequest? request)
    {
        HideoutSkipResponse response = new HideoutSkipResponse();
        string profileId = sessionId.ToString();
        PmcData? pmc = saveServer.GetProfile(sessionId)?.CharacterData?.PmcData;
        if (request == null || pmc?.Hideout == null)
        {
            response.Error = "bad_request";
            response.Message = "No hideout found";
            return response;
        }

        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if (request.Kind == "upgradeSkip")
        {
            BotHideoutArea? target = null;
            foreach (BotHideoutArea area in pmc.Hideout.Areas ?? new List<BotHideoutArea>())
            {
                if ((int)area.Type == request.Area)
                {
                    target = area;
                }
            }

            if (target == null || target.Constructing != true)
            {
                response.Error = "not_constructing";
                response.Message = HideoutKits.AreaName(request.Area) + " isn't being built right now";
                return response;
            }

            long left = (target.CompleteTime ?? 0) - now;
            response.SecondsLeft = Math.Max(0, left);
            response.Cost = CostFor(left);
            if (request.Quote)
            {
                response.Ok = true;
                response.Remaining = tokens.Count(profileId, "upgradeSkip");
                return response;
            }

            TokenUseResponse used = tokens.Consume(profileId, "upgradeSkip", RequestIdFor(request), response.Cost);
            Copy(used, response);
            if (used.Ok && used.Message == null)
            {
                target.CompleteTime = (int)now;
                logger.Info(
                    "[ExpansionStore] "
                        + PlayerName.Of(sessionId)
                        + " skipped the "
                        + HideoutKits.AreaName(request.Area)
                        + " upgrade ("
                        + response.Cost
                        + " token(s))"
                );
            }

            return response;
        }

        if (request.Kind == "craftSkip")
        {
            if (string.IsNullOrEmpty(request.RecipeId) || pmc.Hideout.Production == null)
            {
                response.Error = "bad_request";
                response.Message = "No craft given";
                return response;
            }

            Production? craft = null;
            foreach (KeyValuePair<MongoId, Production?> entry in pmc.Hideout.Production)
            {
                if (entry.Key.ToString() == request.RecipeId)
                {
                    craft = entry.Value;
                }
            }

            if (craft == null || craft.SptIsComplete == true)
            {
                response.Error = "not_crafting";
                response.Message = "That craft isn't running";
                return response;
            }

            if (
                craft.SptIsContinuous == true
                || craft.SptIsScavCase == true
                || craft.SptIsCultistCircle == true
                || NoCraftSkip.Contains(request.Area)
            )
            {
                response.Error = "not_allowed";
                response.Message = "This craft can't be skipped";
                return response;
            }

            double total = craft.ProductionTime ?? 0;
            double done = craft.Progress ?? 0;
            response.SecondsLeft = (long)Math.Max(0, total - done);
            response.Cost = CostFor(total - done);
            if (request.Quote)
            {
                response.Ok = true;
                response.Remaining = tokens.Count(profileId, "craftSkip");
                return response;
            }

            TokenUseResponse used = tokens.Consume(profileId, "craftSkip", RequestIdFor(request), response.Cost);
            Copy(used, response);
            if (used.Ok && used.Message == null)
            {
                craft.Progress = total;
                logger.Info(
                    "[ExpansionStore] "
                        + PlayerName.Of(sessionId)
                        + " skipped craft "
                        + request.RecipeId
                        + " ("
                        + response.Cost
                        + " token(s))"
                );
            }

            return response;
        }

        response.Error = "bad_request";
        response.Message = "Unknown skip kind '" + request.Kind + "'";
        return response;
    }

    private static string RequestIdFor(HideoutSkipRequest request)
    {
        return string.IsNullOrEmpty(request.RequestId) ? Guid.NewGuid().ToString("N") : request.RequestId;
    }

    private static void Copy(TokenUseResponse from, HideoutSkipResponse to)
    {
        to.Ok = from.Ok;
        to.Error = from.Error;
        to.Message = from.Message;
        to.Remaining = from.Remaining;
        to.Tokens = from.Tokens;
    }
}

[Injectable(TypePriority = OnLoadOrder.Routers)]
public class HideoutSkipRouter(JsonUtil jsonUtil, HideoutSkipCallbacks callbacks)
    : StaticRouter(
        jsonUtil,
        [
            new RouteAction<HideoutSkipRequest>("/expansionstore/hideout/skip", async (url, info, sessionId, output, cancellationToken) =>
                callbacks.Skip(sessionId, info)
            ),
        ]
    ) { }

[Injectable]
public class HideoutSkipCallbacks(HideoutSkips skips, HttpResponseUtil httpResponseUtil, ISptLogger<HideoutSkipCallbacks> logger)
{
    public string Skip(MongoId sessionId, HideoutSkipRequest? request)
    {
        HideoutSkipResponse response;
        try
        {
            response = skips.Skip(sessionId, request);
            if (!response.Ok)
            {
                logger.Info(
                    "[ExpansionStore] "
                        + PlayerName.Of(sessionId)
                        + " was refused a skip: "
                        + response.Message
                        + " ("
                        + response.Error
                        + ")"
                );
            }
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] hideout skip failed for " + PlayerName.Of(sessionId) + ": " + error);
            response = new HideoutSkipResponse();
            response.Error = "server_error";
            response.Message = error.Message;
        }

        return httpResponseUtil.NoBody(response);
    }
}
