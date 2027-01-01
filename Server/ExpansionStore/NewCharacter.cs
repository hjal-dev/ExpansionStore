using System.Reflection;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Profile;

namespace ExpansionStore.Server;

[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.PostLoad)]
public class NewCharacter(
    TarCoinLedger ledger,
    TarCoinEarningsReader earnings,
    StoreCatalog catalog,
    SaveServer saveServer,
    ProfileHelper profileHelper,
    ISptLogger<NewCharacter> logger
) : IOnLoad
{
    public static NewCharacter? Instance { get; private set; }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        Instance = this;
        new NewCharacterPatch().Enable();
        new CharacterReplacedPatch().Enable();
        return Task.CompletedTask;
    }

    public static long CharacterOf(PmcData pmc)
    {
        return pmc.Info?.RegistrationDate ?? 0;
    }

    public void Check(MongoId sessionId)
    {
        if (!saveServer.ProfileExists(sessionId))
        {
            return;
        }

        SptProfile profile = saveServer.GetProfile(sessionId);
        PmcData? pmc = profile.CharacterData?.PmcData;
        if (pmc == null || pmc.Bonuses == null || CharacterOf(pmc) == 0)
        {
            return;
        }

        string profileId = sessionId.ToString();
        SemaphoreSlim profileLock = ledger.GetLock(profileId);
        profileLock.Wait();
        try
        {
            LedgerData data = ledger.Load(profileId);
            bool codesFreed = FreeGiftCodes(profile, data);
            bool linesGiven = GiveStashLinesBack(sessionId, pmc, data);
            bool tarCoinsKept = CarryTarCoinsOver(pmc, data);
            if (codesFreed || linesGiven || tarCoinsKept)
            {
                ledger.Save(profileId, data);
            }

            if (linesGiven)
            {
                saveServer.SaveProfileAsync(sessionId).GetAwaiter().GetResult();
            }
        }
        finally
        {
            profileLock.Release();
        }
    }

    private bool FreeGiftCodes(SptProfile profile, LedgerData data)
    {
        HashSet<string> received = WalletService.GetReceivedGiftIds(profile);
        List<string> free = new List<string>();
        foreach (string offerId in data.OwnedOffers)
        {
            OfferGrant? grant = catalog.GetGrant(offerId);
            if (grant != null && grant.Gift != null && !received.Contains(grant.Gift))
            {
                free.Add(offerId);
            }
        }

        foreach (string offerId in free)
        {
            data.OwnedOffers.Remove(offerId);
        }

        return free.Count > 0;
    }

    private bool GiveStashLinesBack(MongoId sessionId, PmcData pmc, LedgerData data)
    {
        if (data.StashRowsBought <= 0 || data.StashRowsCharacter == CharacterOf(pmc))
        {
            return false;
        }

        int missing = data.StashRowsBought;
        if (data.StashRowsCharacter == 0)
        {
            missing -= CountLines(pmc);
        }

        if (missing > 0)
        {
            profileHelper.AddStashRowsBonusToProfile(sessionId, missing);
        }

        data.StashRowsCharacter = CharacterOf(pmc);
        return true;
    }

    public void RememberCharacter(MongoId sessionId)
    {
        if (!saveServer.ProfileExists(sessionId))
        {
            return;
        }

        SptProfile profile = saveServer.GetProfile(sessionId);
        PmcData? pmc = profile.CharacterData?.PmcData;
        if (pmc == null || CharacterOf(pmc) == 0)
        {
            return;
        }

        string profileId = sessionId.ToString();
        bool prestige = profile.SptData?.PendingPrestige != null;
        SemaphoreSlim profileLock = ledger.GetLock(profileId);
        profileLock.Wait();
        try
        {
            LedgerData data = ledger.Load(profileId);
            if (!prestige && data.BonusCredits >= 0)
            {
                return;
            }

            data.PreviousCharacter = CharacterOf(pmc);
            data.PrestigeEarned = prestige ? earnings.Earned(pmc) : 0;
            ledger.Save(profileId, data);
        }
        finally
        {
            profileLock.Release();
        }
    }

    private bool CarryTarCoinsOver(PmcData pmc, LedgerData data)
    {
        if (data.PreviousCharacter == 0 || data.PreviousCharacter == CharacterOf(pmc))
        {
            return false;
        }

        long lost = data.PrestigeEarned - EarnedBefore(pmc);
        if (data.PrestigeEarned > 0 && lost > 0)
        {
            data.BonusCredits += lost;

            LedgerEntry entry = new LedgerEntry();
            entry.Time = DateTime.UtcNow.ToString("o");
            entry.Kind = "prestige";
            entry.Name = "Kept after a prestige";
            entry.Amount = lost;
            data.History.Add(entry);
        }

        long debt = data.Spent - data.BonusCredits - earnings.Earned(pmc);
        if (debt > 0 && data.BonusCredits < 0)
        {
            data.BonusCredits += Math.Min(debt, -data.BonusCredits);
        }

        data.PreviousCharacter = 0;
        data.PrestigeEarned = 0;
        return true;
    }

    private long EarnedBefore(PmcData pmc)
    {
        Dictionary<MongoId, long> older = new Dictionary<MongoId, long>();
        if (pmc.Achievements != null)
        {
            foreach (KeyValuePair<MongoId, long> achievement in pmc.Achievements)
            {
                if (achievement.Value < CharacterOf(pmc))
                {
                    older[achievement.Key] = achievement.Value;
                }
            }
        }

        return earnings.Earned(pmc with { Achievements = older });
    }

    public void Warn(MongoId sessionId, Exception error)
    {
        logger.Warning(
            "[ExpansionStore] couldn't check the TarCoins, stash lines and gift codes of "
                + PlayerName.Of(sessionId)
                + " for a new character: "
                + error
        );
    }

    private static int CountLines(PmcData pmc)
    {
        double lines = 0;
        foreach (Bonus bonus in pmc.Bonuses!)
        {
            if (bonus.Type == BonusType.StashRows)
            {
                lines += bonus.Value ?? 0;
            }
        }

        return (int)lines;
    }
}

[IgnoreAutoPatch]
public class NewCharacterPatch : AbstractPatch
{
    protected override MethodBase? GetTargetMethod()
    {
        return typeof(ProfileController).GetMethod("GetCompleteProfile", BindingFlags.Public | BindingFlags.Instance);
    }

    [PatchPrefix]
    public static void Prefix(MongoId __0)
    {
        try
        {
            NewCharacter.Instance?.Check(__0);
        }
        catch (Exception error)
        {
            NewCharacter.Instance?.Warn(__0, error);
        }
    }
}

[IgnoreAutoPatch]
public class CharacterReplacedPatch : AbstractPatch
{
    protected override MethodBase? GetTargetMethod()
    {
        return typeof(CreateProfileService).GetMethod("CreateProfile", BindingFlags.Public | BindingFlags.Instance);
    }

    [PatchPrefix]
    public static void Prefix(MongoId __0)
    {
        try
        {
            NewCharacter.Instance?.RememberCharacter(__0);
        }
        catch (Exception error)
        {
            NewCharacter.Instance?.Warn(__0, error);
        }
    }
}
