using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Ws;
using SPTarkov.Server.Core.Servers.Ws;
using SPTarkov.Server.Core.Utils;

namespace ExpansionStore.Server;

[Injectable(InjectionType.Singleton)]
public class TarCoinNotices(TarCoinLedger ledger, SptWebSocketConnectionHandler sockets, ISptLogger<TarCoinNotices> logger)
{
    private const int MostNotices = 20;
    private const int LongestText = 160;
    private const double SecondsBetweenPings = 2;

    private readonly Dictionary<string, DateTime> _nextPing = new Dictionary<string, DateTime>();
    private readonly object _lock = new object();

    public void Add(LedgerData data, long amount, string from, string reason)
    {
        string text = "+" + amount + " TarCoins from " + from;
        if (amount < 0)
        {
            text = "-" + Math.Abs(amount) + " TarCoins, taken by " + from;
        }

        if (reason.Length > 0)
        {
            text += ": " + reason;
        }

        text = Clean(text);
        data.Notices.Add(text);
        while (data.Notices.Count > MostNotices)
        {
            data.Notices.RemoveAt(0);
        }
    }

    public static string Clean(string text)
    {
        string clean = text.Replace('\r', ' ').Replace('\n', ' ').Replace("<", "").Replace(">", "").Trim();
        return clean.Length > LongestText ? clean.Substring(0, LongestText) : clean;
    }

    public void Ping(MongoId sessionId)
    {
        Task.Run(() => PingAsync(sessionId));
    }

    private async Task PingAsync(MongoId sessionId)
    {
        try
        {
            if (!sockets.IsWebSocketConnected(sessionId))
            {
                return;
            }

            TimeSpan? wait = PlanPing(sessionId.ToString());
            if (wait == null)
            {
                return;
            }

            if (wait.Value > TimeSpan.Zero)
            {
                await Task.Delay(wait.Value);
            }

            WsNotificationEvent ping = new WsNotificationEvent();
            ping.EventType = NotificationEventType.ping;
            ping.EventIdentifier = new MongoId();
            ping.ExtensionData["expansionStore"] = "tarcoins";
            await sockets.SendMessageAsync(sessionId, ping);
        }
        catch (Exception error)
        {
            logger.Warning("[ExpansionStore] couldn't tell the game about a TarCoin change: " + error.Message);
        }
    }

    public async Task<NoticesResponse> TakeAsync(MongoId sessionId, CancellationToken cancellationToken)
    {
        NoticesResponse response = new NoticesResponse();
        string profileId = sessionId.ToString();
        SemaphoreSlim profileLock = ledger.GetLock(profileId);
        await profileLock.WaitAsync(cancellationToken);
        try
        {
            LedgerData data = ledger.Load(profileId);
            if (data.Notices.Count > 0)
            {
                response.Notices = data.Notices;
                data.Notices = new List<string>();
                ledger.Save(profileId, data);
            }
        }
        finally
        {
            profileLock.Release();
        }

        return response;
    }

    private TimeSpan? PlanPing(string profileId)
    {
        lock (_lock)
        {
            DateTime now = DateTime.UtcNow;
            if (!_nextPing.TryGetValue(profileId, out DateTime last) || (now - last).TotalSeconds >= SecondsBetweenPings)
            {
                _nextPing[profileId] = now;
                return TimeSpan.Zero;
            }

            if (last > now)
            {
                return null;
            }

            _nextPing[profileId] = last.AddSeconds(SecondsBetweenPings);
            return _nextPing[profileId] - now;
        }
    }
}

public class NoticesResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; } = true;

    [JsonPropertyName("notices")]
    public List<string> Notices { get; set; } = new List<string>();

    [JsonPropertyName("balance")]
    public long Balance { get; set; }
}

[Injectable(TypePriority = OnLoadOrder.Routers)]
public class NoticesRouter(JsonUtil jsonUtil, NoticesCallbacks callbacks)
    : StaticRouter(
        jsonUtil,
        [
            new RouteAction<EmptyRequestData>("/expansionstore/notices", async (url, info, sessionId, output, cancellationToken) =>
                await callbacks.TakeNotices(sessionId, cancellationToken)
            ),
        ]
    ) { }

[Injectable]
public class NoticesCallbacks(
    TarCoinNotices notices,
    TarCoinBank bank,
    HttpResponseUtil httpResponseUtil,
    ISptLogger<NoticesCallbacks> logger
)
{
    public async ValueTask<string> TakeNotices(MongoId sessionId, CancellationToken cancellationToken)
    {
        NoticesResponse response;
        try
        {
            response = await notices.TakeAsync(sessionId, cancellationToken);
            response.Balance = bank.GetBalance(sessionId);
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] could not read the TarCoin messages for " + PlayerName.Of(sessionId) + ": " + error);
            response = new NoticesResponse();
            response.Ok = false;
        }

        return httpResponseUtil.NoBody(response);
    }
}
