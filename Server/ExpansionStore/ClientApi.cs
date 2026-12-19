using System.Text.Json.Serialization;
using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Utils;

namespace ExpansionStore.Server;

public class ClientStateResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; } = true;

    [JsonPropertyName("apiVersion")]
    public int ApiVersion { get; set; } = StoreApi.Version;

    [JsonPropertyName("cards")]
    public Dictionary<string, List<string>> Cards { get; set; } = new Dictionary<string, List<string>>();

    [JsonPropertyName("tokens")]
    public Dictionary<string, int> Tokens { get; set; } = new Dictionary<string, int>();
}

public class ClientTokenRequest : IRequestData
{
    [JsonPropertyName("token")]
    public string? Token { get; set; }

    [JsonPropertyName("count")]
    public int Count { get; set; }

    [JsonPropertyName("requestId")]
    public string? RequestId { get; set; }
}

public class ClientTokenResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("error")]
    public string Error { get; set; } = "";

    [JsonPropertyName("message")]
    public string Message { get; set; } = "";

    [JsonPropertyName("tokens")]
    public Dictionary<string, int> Tokens { get; set; } = new Dictionary<string, int>();
}

[Injectable(TypePriority = OnLoadOrder.Routers)]
public class ClientApiRouter(JsonUtil jsonUtil, ClientApiCallbacks callbacks)
    : StaticRouter(
        jsonUtil,
        [
            new RouteAction<EmptyRequestData>("/expansionstore/client/state", (url, info, sessionId, output, cancellationToken) =>
                new ValueTask<string>(callbacks.GetState(sessionId))
            ),
            new RouteAction<ClientTokenRequest>("/expansionstore/client/token", (url, info, sessionId, output, cancellationToken) =>
                new ValueTask<string>(callbacks.UseToken(sessionId, info))
            ),
        ]
    ) { }

[Injectable]
public class ClientApiCallbacks(StoreApi api, StoreAddons addons, HttpResponseUtil httpResponseUtil, ISptLogger<ClientApiCallbacks> logger)
{
    public string GetState(MongoId sessionId)
    {
        ClientStateResponse response = new ClientStateResponse();
        try
        {
            foreach (AddonInfo addon in addons.GetAll())
            {
                if (addon.Disabled || addon.Problem != null)
                {
                    continue;
                }

                List<string> owned = api.GetOwnedCards(sessionId, addon.Id);
                if (owned.Count > 0)
                {
                    response.Cards[addon.Id] = owned;
                }
            }

            response.Tokens = api.GetTokens(sessionId);
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] couldn't list cards and tokens for the game: " + error);
            response = new ClientStateResponse();
            response.Ok = false;
        }

        return httpResponseUtil.NoBody(response);
    }

    public string UseToken(MongoId sessionId, ClientTokenRequest? request)
    {
        ClientTokenResponse response = new ClientTokenResponse();
        try
        {
            if (sessionId.IsEmpty || request == null || string.IsNullOrEmpty(request.Token) || string.IsNullOrWhiteSpace(request.RequestId))
            {
                response.Error = "bad_request";
                response.Message = "a token, a count and a request id are needed";
                return httpResponseUtil.NoBody(response);
            }

            CardResult result = api.UseToken(sessionId, request.Token, request.Count, "client-" + request.RequestId);
            response.Ok = result.Ok;
            response.Error = result.Error;
            response.Message = result.Message;
            response.Tokens = api.GetTokens(sessionId);
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] couldn't use a token for the game: " + error);
            response.Ok = false;
            response.Error = "server_error";
            response.Message = "the server couldn't use the token";
        }

        return httpResponseUtil.NoBody(response);
    }
}
