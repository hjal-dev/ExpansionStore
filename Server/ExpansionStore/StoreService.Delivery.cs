using System.Text.Json;
using ExpansionStore.Api;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Eft.Ws;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Dialog;

namespace ExpansionStore.Server;

public partial class StoreService
{
    private async Task<string?> DeliverAsync(
        MongoId sessionId,
        SptProfile profile,
        PmcData pmc,
        string offerId,
        string requestId,
        OfferGrant grant,
        Gift? gift,
        List<Item> mailItems,
        LedgerData data,
        PurchaseResponse response
    )
    {
        string? customProblem = DeliverCustomRewards(sessionId, profile, offerId, requestId, grant, data);
        if (customProblem != null)
        {
            return customProblem;
        }

        if (grant.StashRows > 0)
        {
            profileHelper.AddStashRowsBonusToProfile(sessionId, grant.StashRows);
            await SendStashRowsNotification(sessionId, pmc, grant.StashRows);
            response.DeliveredStashRows = grant.StashRows;
        }

        if (mailItems.Count > 0)
        {
            mailSendService.SendSystemMessageToPlayer(sessionId, "Expansion Store: " + grant.Name, mailItems, MailStorageSeconds);
            response.DeliveredItems = mailItems.Count;
        }

        if (gift != null)
        {
            response.DeliveredItems += DeliverGift(sessionId, grant, gift);
        }

        DeliverCustomizations(profile, grant, response);
        if (response.DeliveredCustomizations > 0)
        {
            await SendCustomizationNotification(sessionId);
        }

        return null;
    }

    private void UndoPurchase(MongoId sessionId, LedgerData beforePurchase, bool paid, string offerId, bool free)
    {
        if (!free)
        {
            rules.ReturnStock(offerId);
        }

        if (paid)
        {
            GiveTarCoinsBack(sessionId, beforePurchase);
        }
    }

    public void GiveTarCoinsBack(MongoId sessionId, LedgerData beforePurchase)
    {
        try
        {
            ledger.Save(sessionId.ToString(), beforePurchase);
        }
        catch (Exception error)
        {
            logger.Error(
                "[ExpansionStore] "
                    + PlayerName.Of(sessionId)
                    + " paid for something that couldn't be delivered, and the TarCoins couldn't be given back ("
                    + error.GetType().Name
                    + "). Check for free disk space and programs that block user/mods/ExpansionStore/data"
            );
        }
    }

    private void SaveRewardTarCoins(MongoId sessionId, LedgerData data)
    {
        try
        {
            ledger.Save(sessionId.ToString(), data);
        }
        catch (Exception error)
        {
            logger.Error(
                "[ExpansionStore] "
                    + PlayerName.Of(sessionId)
                    + " got a purchase, but the TarCoins its reward gives couldn't be saved ("
                    + error.GetType().Name
                    + "). Check for free disk space and programs that block user/mods/ExpansionStore/data"
            );
        }
    }

    private string? CheckCustomRewards(MongoId sessionId, SptProfile profile, string offerId, OfferGrant grant)
    {
        foreach (CustomKindUse use in grant.Custom)
        {
            RewardKind? kind = api.FindReward(use.Kind ?? "");
            if (kind == null)
            {
                return "no installed mod adds the reward '" + use.Kind + "'";
            }

            if (kind.Check == null)
            {
                continue;
            }

            try
            {
                string? problem = kind.Check(new OfferContext(sessionId, profile, offerId, grant.Name, use.Data));
                if (problem != null)
                {
                    return problem;
                }
            }
            catch (Exception error)
            {
                logger.Error("[ExpansionStore] custom reward '" + use.Kind + "' check failed for '" + grant.Name + "': " + error);
                return "the reward '" + kind.Name + "' couldn't be checked";
            }
        }

        return null;
    }

    private string? DeliverCustomRewards(
        MongoId sessionId,
        SptProfile profile,
        string offerId,
        string requestId,
        OfferGrant grant,
        LedgerData data
    )
    {
        int delivered = 0;
        foreach (CustomKindUse use in grant.Custom)
        {
            RewardKind kind = api.FindReward(use.Kind ?? "")!;
            try
            {
                OfferContext context = new OfferContext(sessionId, profile, offerId, grant.Name, use.Data);
                kind.Deliver(context);
                delivered++;
                AddRewardTarCoins(data, kind, grant, requestId, context.TarCoinsGiven);
            }
            catch (Exception error)
            {
                logger.Error("[ExpansionStore] custom reward '" + use.Kind + "' failed for '" + grant.Name + "': " + error);
                if (delivered == 0)
                {
                    return "the reward '" + kind.Name + "' failed, nothing was charged";
                }
            }
        }

        return null;
    }

    private void AddRewardTarCoins(LedgerData data, RewardKind kind, OfferGrant grant, string requestId, long amount)
    {
        if (amount <= 0)
        {
            return;
        }

        TarCoinChange change = new TarCoinChange();
        change.ModId = kind.Id;
        change.ModName = kind.Name;
        change.Amount = amount;
        change.Reason = grant.Name;
        change.RequestId = requestId;

        data.BonusCredits += amount;
        data.History.Add(TarCoinBank.CreateEntry(change));
        notices.Add(data, amount, kind.Name, grant.Name);
    }

    private int CountAlreadyUnlocked(SptProfile profile, OfferGrant grant)
    {
        int count = 0;

        foreach (CustomizationGrant customization in grant.Customizations)
        {
            if (HasUnlock(profile, customization.Id))
            {
                count++;
            }
        }

        return count;
    }

    private static bool HasUnlock(SptProfile profile, string customizationId)
    {
        if (profile.CustomisationUnlocks == null)
        {
            return false;
        }

        foreach (CustomisationStorage unlock in profile.CustomisationUnlocks)
        {
            if (unlock.Id.ToString() == customizationId)
            {
                return true;
            }
        }

        return false;
    }

    private static void DeliverCustomizations(SptProfile profile, OfferGrant grant, PurchaseResponse response)
    {
        if (profile.CustomisationUnlocks == null)
        {
            profile.CustomisationUnlocks = new List<CustomisationStorage>();
        }

        foreach (CustomizationGrant customization in grant.Customizations)
        {
            if (HasUnlock(profile, customization.Id))
            {
                response.SkippedCustomizations++;
                continue;
            }

            CustomisationStorage unlock = new CustomisationStorage();
            unlock.Id = new MongoId(customization.Id);
            unlock.Source = "unlockedInGame";
            unlock.Type = customization.Type;
            profile.CustomisationUnlocks.Add(unlock);

            response.DeliveredCustomizations++;
        }
    }

    private async Task SendStashRowsNotification(MongoId sessionId, PmcData pmc, int rows)
    {
        WsProfileChangeEvent notification = new WsProfileChangeEvent();
        notification.EventIdentifier = new MongoId();
        notification.EventType = NotificationEventType.StashRows;
        notification.Changes = new Dictionary<string, double?>();
        notification.Changes.Add(pmc.Id?.ToString() ?? sessionId.ToString(), rows);

        try
        {
            await notificationSendHelper.SendMessageAsync(sessionId, notification);
        }
        catch (Exception error)
        {
            logger.Warning("[ExpansionStore] stash rows added but the notification failed: " + error.Message);
        }
    }

    private async Task SendCustomizationNotification(MongoId sessionId)
    {
        WsNotificationEvent notification = new WsNotificationEvent();
        notification.EventIdentifier = new MongoId();
        notification.EventType = NotificationEventType.CustomizationUpdateRequired;

        try
        {
            await notificationSendHelper.SendMessageAsync(sessionId, notification);
        }
        catch (Exception error)
        {
            logger.Warning("[ExpansionStore] clothing added but the refresh notification failed: " + error.Message);
        }
    }

    private int DeliverGift(MongoId sessionId, OfferGrant grant, Gift gift)
    {
        List<Item> items = cloner.Clone(gift.Items) ?? new List<Item>();
        List<ProfileChangeEvent>? changes = gift.ProfileChangeEvents == null ? null : cloner.Clone(gift.ProfileChangeEvents);

        if (items.Count > 0 || (changes != null && changes.Count > 0))
        {
            mailSendService.SendSystemMessageToPlayer(sessionId, "Expansion Store: " + grant.Name, items, MailStorageSeconds, changes);
        }

        profileHelper.FlagGiftReceivedInProfile(sessionId, grant.Gift!, gift.MaxToSendPlayer ?? 1);

        int stacks = 0;
        foreach (Item item in items)
        {
            if (item.SlotId == null || item.SlotId == "main" || item.SlotId == "hideout")
            {
                stacks++;
            }
        }

        return stacks;
    }

    public List<Item> BuildMailItems(OfferGrant grant)
    {
        List<Item> items = new List<Item>();

        foreach (ItemGrant itemGrant in grant.Items)
        {
            Item item = new Item
            {
                Id = new MongoId(),
                Template = new MongoId(itemGrant.Tpl),
                Upd = new Upd(),
            };
            item.Upd.StackObjectsCount = itemGrant.Count;
            if (grant.FoundInRaid)
            {
                item.Upd.SpawnedInSession = true;
            }

            foreach (Item stack in itemHelper.SplitStack(item))
            {
                items.Add(stack);
            }
        }

        return items;
    }

    public List<Item> BuildKitItems(OfferGrant grant)
    {
        List<Item> kit = new List<Item>();
        if (!grant.ItemTree.HasValue || grant.ItemTree.Value.ValueKind != JsonValueKind.Array)
        {
            return kit;
        }

        List<Item>? tree = jsonUtil.Deserialize<List<Item>>(grant.ItemTree.Value.GetRawText());
        if (tree == null || tree.Count == 0)
        {
            return kit;
        }

        HashSet<string> ids = new HashSet<string>();
        foreach (Item item in tree)
        {
            ids.Add(item.Id.ToString());
        }

        string? rootId = null;
        foreach (Item item in tree)
        {
            if (item.ParentId == null || !ids.Contains(item.ParentId))
            {
                rootId = item.Id.ToString();
                break;
            }
        }

        bool rootIsEquipment = false;
        foreach (Item item in tree)
        {
            if (item.Id.ToString() == rootId && item.Template.ToString() == EquipmentTemplate)
            {
                rootIsEquipment = true;
            }
        }

        foreach (Item item in tree)
        {
            string id = item.Id.ToString();
            if (id == rootId && rootIsEquipment)
            {
                continue;
            }

            bool onRoot = item.ParentId == rootId;
            if (onRoot && (item.SlotId == "Pockets" || item.SlotId == "SecuredContainer"))
            {
                continue;
            }

            kit.Add(item);
        }

        return kit;
    }
}
