using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Servers;

namespace ExpansionStore.Server;

public class StateResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; } = true;

    [JsonPropertyName("error")]
    public string? Error { get; set; }

    [JsonPropertyName("balance")]
    public long Balance { get; set; }

    [JsonPropertyName("earnedTarCoins")]
    public long EarnedTarCoins { get; set; }

    [JsonPropertyName("spent")]
    public long Spent { get; set; }

    [JsonPropertyName("bonusCredits")]
    public long BonusCredits { get; set; }

    [JsonPropertyName("ownedOffers")]
    public List<string> OwnedOffers { get; set; } = new List<string>();

    [JsonPropertyName("tokens")]
    public Dictionary<string, int> Tokens { get; set; } = new Dictionary<string, int>();

    [JsonPropertyName("skippedTasks")]
    public List<string> SkippedTasks { get; set; } = new List<string>();

    [JsonPropertyName("debug")]
    public bool Debug { get; set; }

    [JsonPropertyName("stashLinesRemaining")]
    public int StashLinesRemaining { get; set; }
}

[Injectable(InjectionType.Singleton)]
public class WalletService(
    TarCoinEarningsReader earnings,
    TarCoinLedger ledger,
    SaveServer saveServer,
    StoreCatalog catalog,
    ModSettings settings,
    ISptLogger<WalletService> logger
)
{
    public StateResponse GetState(MongoId sessionId)
    {
        string profileId = sessionId.ToString();
        PmcData? pmc = GetPmc(sessionId);
        long earned = earnings.Earned(pmc);
        LedgerData data = ledger.Load(profileId);

        StateResponse response = new StateResponse();
        response.Balance = ComputeBalance(earned, data);
        response.EarnedTarCoins = earned;
        response.Spent = data.Spent;
        response.BonusCredits = data.BonusCredits;
        response.OwnedOffers = new List<string>(data.OwnedOffers);
        response.Tokens = new Dictionary<string, int>(data.Tokens);
        response.SkippedTasks = new List<string>(TaskSkips.StillSkipped(pmc, data));
        response.Debug = settings.Config.DebugGrantEnabled;
        response.StashLinesRemaining = Math.Max(0, settings.Config.StashRowsCap - data.StashRowsBought);
        AddOwnedByUnlocks(sessionId, response.OwnedOffers);

        return response;
    }

    private void AddOwnedByUnlocks(MongoId sessionId, List<string> owned)
    {
        try
        {
            SptProfile? profile = saveServer.GetProfile(sessionId);
            if (profile == null)
            {
                return;
            }

            HashSet<string> unlockedIds = new HashSet<string>();
            if (profile.CustomisationUnlocks != null)
            {
                foreach (CustomisationStorage unlock in profile.CustomisationUnlocks)
                {
                    unlockedIds.Add(unlock.Id.ToString());
                }
            }

            foreach (string offerId in catalog.GetOffersOwnedByUnlocks(unlockedIds))
            {
                if (!owned.Contains(offerId))
                {
                    owned.Add(offerId);
                }
            }

            HashSet<string> receivedGifts = GetReceivedGiftIds(profile);
            foreach (string offerId in catalog.GetOffersOwnedByGifts(receivedGifts))
            {
                if (!owned.Contains(offerId))
                {
                    owned.Add(offerId);
                }
            }
        }
        catch (Exception error)
        {
            logger.Warning("[ExpansionStore] couldn't check owned clothing for the store: " + error);
        }
    }

    public static HashSet<string> GetReceivedGiftIds(SptProfile profile)
    {
        HashSet<string> received = new HashSet<string>();
        if (profile.SptData == null || profile.SptData.ReceivedGifts == null)
        {
            return received;
        }

        foreach (ReceivedGift gift in profile.SptData.ReceivedGifts)
        {
            if (gift.GiftId != null && (gift.Current ?? 0) > 0)
            {
                received.Add(gift.GiftId);
            }
        }

        return received;
    }

    public static long ComputeBalance(long earned, LedgerData data)
    {
        long balance = earned + data.BonusCredits - data.Spent;

        if (balance < 0)
        {
            return 0;
        }

        return balance;
    }

    private PmcData? GetPmc(MongoId sessionId)
    {
        SptProfile? profile = saveServer.GetProfile(sessionId);
        if (profile == null || profile.CharacterData == null)
        {
            return null;
        }

        return profile.CharacterData.PmcData;
    }
}
