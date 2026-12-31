using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Utils;

namespace ExpansionStore.Server;

[Injectable(TypePriority = OnLoadOrder.Routers)]
public class StateRouter(JsonUtil jsonUtil, StateCallbacks callbacks)
    : StaticRouter(
        jsonUtil,
        [
            new RouteAction<EmptyRequestData>("/expansionstore/state", async (url, info, sessionId, output, cancellationToken) =>
                await callbacks.GetState(sessionId)
            ),
        ]
    ) { }

[Injectable]
public class StateCallbacks(WalletService wallet, HttpResponseUtil httpResponseUtil, ISptLogger<StateCallbacks> logger)
{
    public ValueTask<string> GetState(MongoId sessionId)
    {
        StateResponse response;

        try
        {
            response = wallet.GetState(sessionId);
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] could not build state for " + PlayerName.Of(sessionId) + ": " + error);
            response = new StateResponse();
            response.Ok = false;
            response.Error = error.Message;
        }

        return new ValueTask<string>(httpResponseUtil.NoBody(response));
    }
}
