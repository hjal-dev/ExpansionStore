using System.Text.Json;
using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Commerce;

namespace ExpansionStore.Server;

public class ExchangeCurrency
{
    [JsonPropertyName("tpl")]
    public string Tpl { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("symbol")]
    public string Symbol { get; set; } = "";

    [JsonPropertyName("image")]
    public string Image { get; set; } = "";

    [JsonPropertyName("amountPerStep")]
    public long AmountPerStep { get; set; } = 1;

    [JsonPropertyName("tarCoinStep")]
    public int TarCoinStep { get; set; } = 1;
}

public class ExchangeFile
{
    [JsonPropertyName("currencies")]
    public List<ExchangeCurrency> Currencies { get; set; } = new List<ExchangeCurrency>();
}

public class ExchangeInfo
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; } = true;

    [JsonPropertyName("error")]
    public string? Error { get; set; }

    [JsonPropertyName("currencies")]
    public List<ExchangeCurrency> Currencies { get; set; } = new List<ExchangeCurrency>();

    [JsonPropertyName("balance")]
    public long Balance { get; set; }

    [JsonPropertyName("limit")]
    public int Limit { get; set; }

    [JsonPropertyName("remaining")]
    public long Remaining { get; set; }

    [JsonPropertyName("windowHours")]
    public double WindowHours { get; set; }

    [JsonPropertyName("nextFreeSeconds")]
    public long? NextFreeSeconds { get; set; }
}

public class ExchangeResult
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("error")]
    public string? Error { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("amount")]
    public long Amount { get; set; }

    [JsonPropertyName("info")]
    public ExchangeInfo? Info { get; set; }
}

[Injectable(InjectionType.Singleton)]
public class ExchangeService(
    StoreCatalog catalog,
    StoreService store,
    ExchangeLimiter limiter,
    TarCoinEarningsReader earnings,
    TarCoinLedger ledger,
    SaveServer saveServer,
    MailSendService mailSendService,
    ISptLogger<ExchangeService> logger
)
{
    private const long MailStorageSeconds = 365L * 24 * 60 * 60;
    private const int RememberedRequests = 200;

    private ExchangeFile? _file;

    public List<ExchangeCurrency> GetCurrencies()
    {
        if (_file == null)
        {
            string path = System.IO.Path.Combine(catalog.StoreFolder, "extensions", "exchange", "exchange.json");
            try
            {
                _file = File.Exists(path) ? JsonSerializer.Deserialize<ExchangeFile>(File.ReadAllText(path)) : null;
            }
            catch (Exception error)
            {
                logger.Error("[ExpansionStore] exchange.json unreadable: " + error.Message);
            }

            _file ??= new ExchangeFile();
        }

        return _file.Currencies;
    }

    public ExchangeInfo GetInfo(MongoId sessionId)
    {
        PmcData? pmc = saveServer.GetProfile(sessionId)?.CharacterData?.PmcData;
        if (pmc == null)
        {
            return new ExchangeInfo { Ok = false, Error = "no_profile" };
        }

        return BuildInfo(pmc, ledger.Load(sessionId.ToString()));
    }

    public async Task<ExchangeResult> ExchangeAsync(
        MongoId sessionId,
        string? tpl,
        int tarCoins,
        string? requestId,
        CancellationToken cancellationToken
    )
    {
        string profileId = sessionId.ToString();
        if (string.IsNullOrEmpty(tpl) || string.IsNullOrEmpty(requestId) || requestId.Length > 64)
        {
            return Refuse(sessionId, "bad_request", "currency and requestId are required");
        }

        ExchangeCurrency? currency = null;
        foreach (ExchangeCurrency candidate in GetCurrencies())
        {
            if (candidate.Tpl == tpl)
            {
                currency = candidate;
            }
        }

        if (currency == null)
        {
            return Refuse(sessionId, "unknown_currency", "No exchange for " + tpl);
        }

        int step = Math.Max(1, currency.TarCoinStep);
        if (tarCoins <= 0 || tarCoins % step != 0)
        {
            return Refuse(sessionId, "bad_amount", currency.Name + " is exchanged in steps of " + step + " TC");
        }

        SemaphoreSlim profileLock = ledger.GetLock(profileId);
        await profileLock.WaitAsync(cancellationToken);
        try
        {
            PmcData? pmc = saveServer.GetProfile(sessionId)?.CharacterData?.PmcData;
            if (pmc == null)
            {
                return Refuse(sessionId, "no_profile", "No PMC profile for this session");
            }

            LedgerData data = ledger.Load(profileId);

            if (data.ProcessedRequests.Contains(requestId))
            {
                return new ExchangeResult
                {
                    Ok = true,
                    Message = "Already done",
                    Info = BuildInfo(pmc, data),
                };
            }

            DateTime now = DateTime.UtcNow;
            long remaining = limiter.GetRemaining(data, now);
            if (tarCoins > remaining)
            {
                return Refuse(sessionId, "exchange_limit", tarCoins + " TC is more than the " + remaining + " TC exchange budget left");
            }

            long balance = WalletService.ComputeBalance(earnings.Earned(pmc), data);
            if (tarCoins > balance)
            {
                return Refuse(sessionId, "insufficient_funds", tarCoins + " TC, balance is " + balance);
            }

            long amount = tarCoins / step * currency.AmountPerStep;

            OfferGrant grant = new OfferGrant();
            grant.Items.Add(new ItemGrant { Tpl = currency.Tpl, Count = (int)amount });
            List<Item> items = store.BuildMailItems(grant);
            string label = amount.ToString("N0").Replace(",", " ") + " " + currency.Symbol;
            mailSendService.SendSystemMessageToPlayer(sessionId, "Expansion Store: exchange " + label, items, MailStorageSeconds);

            data.Spent += tarCoins;
            data.ProcessedRequests.Add(requestId);
            while (data.ProcessedRequests.Count > RememberedRequests)
            {
                data.ProcessedRequests.RemoveAt(0);
            }

            LedgerEntry entry = new LedgerEntry();
            entry.Time = now.ToString("o");
            entry.Kind = "exchange";
            entry.Name = label;
            entry.Amount = tarCoins;
            entry.RequestId = requestId;
            data.History.Add(entry);
            ledger.Save(profileId, data);

            await saveServer.SaveProfileAsync(sessionId, cancellationToken);

            logger.Info("[ExpansionStore] " + PlayerName.Of(sessionId) + " exchanged " + tarCoins + " TarCoins for " + label);
            return new ExchangeResult
            {
                Ok = true,
                Amount = amount,
                Message = label,
                Info = BuildInfo(pmc, data),
            };
        }
        finally
        {
            profileLock.Release();
        }
    }

    private ExchangeInfo BuildInfo(PmcData pmc, LedgerData data)
    {
        DateTime now = DateTime.UtcNow;
        ExchangeInfo info = new ExchangeInfo();
        info.Currencies = GetCurrencies();
        info.Balance = WalletService.ComputeBalance(earnings.Earned(pmc), data);
        info.Limit = limiter.Limit;
        info.Remaining = limiter.GetRemaining(data, now);
        info.WindowHours = limiter.Window.TotalHours;
        DateTime? next = limiter.NextFree(data, now);
        if (next.HasValue)
        {
            info.NextFreeSeconds = (long)Math.Ceiling((next.Value - now).TotalSeconds);
        }

        return info;
    }

    private ExchangeResult Refuse(MongoId sessionId, string error, string message)
    {
        logger.Info("[ExpansionStore] " + PlayerName.Of(sessionId) + " was refused an exchange: " + message + " (" + error + ")");
        return new ExchangeResult
        {
            Ok = false,
            Error = error,
            Message = message,
        };
    }
}
