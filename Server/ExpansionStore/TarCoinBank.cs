using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Servers;

namespace ExpansionStore.Server;

[Injectable(TypePriority = OnLoadOrder.Routers)]
public class TarCoinBankConnector(StoreApi store, TarCoinBank bank) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        store.ConnectBank(bank);
        return Task.CompletedTask;
    }
}

[Injectable(InjectionType.Singleton)]
public class TarCoinBank(
    TarCoinLedger ledger,
    TarCoinEarningsReader earnings,
    SaveServer saveServer,
    TarCoinNotices notices,
    ISptLogger<TarCoinBank> logger
) : ITarCoinBank
{
    private const long LargestAmount = 1000000;

    public long GetBalance(MongoId sessionId)
    {
        PmcData? pmc = GetPmc(sessionId);
        if (pmc == null)
        {
            return 0;
        }

        return WalletService.ComputeBalance(earnings.Earned(pmc), ledger.Load(sessionId.ToString()));
    }

    public HashSet<string> GetSkippedTasks(PmcData pmc)
    {
        return pmc.Id == null ? new HashSet<string>() : TaskSkips.StillSkipped(pmc, ledger.Load(pmc.Id.ToString()!));
    }

    public TarCoinResult Change(MongoId sessionId, TarCoinChange change)
    {
        long size = Math.Abs(change.Amount);
        if (size < 1 || size > LargestAmount)
        {
            return Refuse(change, "bad_request", "the amount must be between 1 and " + LargestAmount);
        }

        if (string.IsNullOrWhiteSpace(change.ModId) || change.ModId.Length > 64)
        {
            return Refuse(change, "bad_request", "the mod id is needed, up to 64 characters");
        }

        if (string.IsNullOrWhiteSpace(change.RequestId) || change.RequestId.Length > 64)
        {
            return Refuse(change, "bad_request", "a request id is needed, up to 64 characters");
        }

        if (ledger.IsInsidePurchase)
        {
            return Refuse(change, "inside_purchase", "a reward gives TarCoins with offer.GiveTarCoins, not with the store");
        }

        PmcData? pmc = GetPmc(sessionId);
        if (pmc == null)
        {
            return Refuse(change, "no_profile", "no PMC profile for this session");
        }

        string profileId = sessionId.ToString();
        string requestKey = change.ModId + "|" + change.RequestId;
        TarCoinResult result = new TarCoinResult();

        SemaphoreSlim profileLock = ledger.GetLock(profileId);
        profileLock.Wait();
        try
        {
            LedgerData data = ledger.Load(profileId);
            long balance = WalletService.ComputeBalance(earnings.Earned(pmc), data);
            if (data.ModRequests.Contains(requestKey))
            {
                result.Ok = true;
                result.Repeated = true;
                result.Balance = balance;
                result.Message = "Request " + change.RequestId + " already went through";
                return result;
            }

            if (change.Amount < 0 && balance < size)
            {
                result = Refuse(change, "insufficient_funds", "the player has " + balance + " TarCoins");
                result.Balance = balance;
                return result;
            }

            if (change.Amount > 0)
            {
                data.BonusCredits += size;
            }
            else
            {
                data.Spent += size;
            }

            data.ModRequests.Add(requestKey);
            data.History.Add(CreateEntry(change));
            notices.Add(data, change.Amount, change.ModName, change.Reason);
            ledger.Save(profileId, data);

            result.Ok = true;
            result.Balance = WalletService.ComputeBalance(earnings.Earned(pmc), data);
        }
        finally
        {
            profileLock.Release();
        }

        logger.Info(
            "[ExpansionStore] '"
                + change.ModName
                + "' "
                + (change.Amount > 0 ? "gave " : "took ")
                + size
                + " TarCoins ("
                + TarCoinNotices.Clean(change.Reason)
                + "), "
                + PlayerName.Of(sessionId)
                + " has "
                + result.Balance
                + " now"
        );
        notices.Ping(sessionId);
        return result;
    }

    public static LedgerEntry CreateEntry(TarCoinChange change)
    {
        LedgerEntry entry = new LedgerEntry();
        entry.Time = DateTime.UtcNow.ToString("o");
        entry.Kind = change.Amount > 0 ? "mod_give" : "mod_take";
        entry.Name = TarCoinNotices.Clean(change.Reason);
        entry.Amount = Math.Abs(change.Amount);
        entry.RequestId = change.RequestId;
        entry.Mod = change.ModId;
        return entry;
    }

    private TarCoinResult Refuse(TarCoinChange change, string error, string message)
    {
        logger.Warning("[ExpansionStore] '" + change.ModId + "' couldn't change TarCoins by " + change.Amount + ": " + message);
        TarCoinResult result = new TarCoinResult();
        result.Error = error;
        result.Message = message;
        return result;
    }

    private PmcData? GetPmc(MongoId sessionId)
    {
        if (sessionId.IsEmpty)
        {
            return null;
        }

        return saveServer.GetProfile(sessionId)?.CharacterData?.PmcData;
    }
}
