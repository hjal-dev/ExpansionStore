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

namespace ExpansionStore.Server;

[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.PostLoad)]
public class NewCharacter(
    TarCoinLedger ledger,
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
            bool changed = FreeGiftCodes(profileId, profile, data);
            if (GiveStashLinesBack(sessionId, pmc, data))
            {
                changed = true;
            }

            if (changed)
            {
                ledger.Save(profileId, data);
            }
        }
        finally
        {
            profileLock.Release();
        }
    }

    private bool FreeGiftCodes(string profileId, SptProfile profile, LedgerData data)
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

        if (free.Count > 0)
        {
            logger.Info("[ExpansionStore] " + PlayerName.Of(new MongoId(profileId)) + " can buy " + free.Count + " gift code(s) again");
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
            saveServer.SaveProfileAsync(sessionId).GetAwaiter().GetResult();
            logger.Info("[ExpansionStore] gave " + PlayerName.Of(sessionId) + " " + missing + " bought stash line(s) back");
        }

        data.StashRowsCharacter = CharacterOf(pmc);
        return true;
    }

    public void Warn(MongoId sessionId, Exception error)
    {
        logger.Warning("[ExpansionStore] couldn't check the stash lines and gift codes of " + PlayerName.Of(sessionId) + ": " + error);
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
