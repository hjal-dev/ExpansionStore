using System.Text.Json;
using ExpansionStore.Api;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace ExpansionStore.Server;

public partial class CodeAddons
{
    private HideoutKit? FindKit(StoreCard card)
    {
        if (card.UpgradeKitArea >= 0)
        {
            return hideoutKits.FindUpgradeKit(card.UpgradeKitArea, card.UpgradeKitLevel);
        }

        return card.CraftKitRecipe.Length > 0 ? hideoutKits.FindCraftKit(card.CraftKitRecipe) : null;
    }

    private static void AddKit(StoreCard card, HideoutKit? kit, OfferGrant grant)
    {
        if (card.UpgradeKitArea < 0 && card.CraftKitRecipe.Length == 0)
        {
            return;
        }

        if (kit == null)
        {
            grant.Problem =
                card.UpgradeKitArea >= 0
                    ? "There's no upgrade kit for hideout area " + card.UpgradeKitArea + " level " + card.UpgradeKitLevel
                    : "The craft '" + card.CraftKitRecipe + "' doesn't exist on this server";
            return;
        }

        grant.FoundInRaid = true;
        foreach (KitLine line in kit.Items)
        {
            grant.Items.Add(new ItemGrant { Tpl = line.Tpl, Count = line.Count });
        }
    }

    private OfferGrant BuildGrant(StoreCard card, HideoutKit? kit)
    {
        OfferGrant grant = new OfferGrant();
        grant.Name = card.Name ?? "";
        grant.Kind = "code";
        grant.Countable = !card.BuyOnce;
        grant.StashRows = card.StashLines;
        grant.Feature = card.IsFeature;
        grant.RandomSale = card.CanGoOnRandomSale;
        grant.Gift = card.GiftCode.Length > 0 ? card.GiftCode : null;
        grant.CoveredOffers.AddRange(card.CoveredOffers);

        foreach (CardItem item in card.Items)
        {
            grant.Items.Add(new ItemGrant { Tpl = item.ItemId ?? "", Count = item.Count });
        }

        foreach (string id in card.Customizations)
        {
            string? type = FindCustomizationType(id);
            if (type == null)
            {
                grant.Problem = "The clothing or style '" + id + "' doesn't exist on this server";
            }
            grant.Customizations.Add(
                new CustomizationGrant
                {
                    Id = id ?? "",
                    Type = type ?? "",
                    From = "code",
                }
            );
        }

        foreach (KeyValuePair<string, int> token in card.Tokens)
        {
            grant.Tokens[token.Key] = token.Value;
            if (token.Key == StoreToken.TaskSkip)
            {
                grant.RequiresClientMod = "Skipper";
            }
        }

        AddKit(card, kit, grant);
        AddBuild(card, grant);
        AddCustom(card.CustomRewards, grant.Custom);
        foreach (TraderUnlock unlock in card.TraderUnlocks)
        {
            grant.TraderUnlocks.Add(
                new TraderUnlockGrant
                {
                    Trader = unlock.TraderId ?? "",
                    Offer = unlock.OfferId ?? "",
                    Item = unlock.ItemId ?? "",
                    HideOnFlea = unlock.HideOnFlea,
                }
            );
        }
        grant.Requirements = BuildLocks(card);
        return grant;
    }

    private void AddBuild(StoreCard card, OfferGrant grant)
    {
        List<Item>? items = card.Build.Count > 0 ? card.Build : null;
        if (card.PresetId.Length > 0)
        {
            if (
                MongoId.IsValidMongoId(card.PresetId) && globalTable.ItemPresets.TryGetValue(new MongoId(card.PresetId), out Preset? preset)
            )
            {
                items = preset.Items;
            }
            if (items == null || items.Count == 0)
            {
                grant.Problem = "The weapon preset '" + card.PresetId + "' doesn't exist on this server";
                return;
            }
        }

        if (items == null)
        {
            return;
        }

        string? json = jsonUtil.Serialize(items);
        if (json == null)
        {
            grant.Problem = "The weapon or build couldn't be read";
            return;
        }

        using (JsonDocument document = JsonDocument.Parse(json))
        {
            grant.ItemTree = document.RootElement.Clone();
        }
    }

    private static OfferRequirements? BuildLocks(StoreCard card)
    {
        OfferRequirements locks = new OfferRequirements();
        locks.Level = card.MinLevel;
        locks.MaxLevel = card.BelowLevel;
        locks.Prestige = card.Prestige;
        locks.OwnedOffers.AddRange(card.NeededOffers);
        foreach (KeyValuePair<string, int> trader in card.Traders)
        {
            locks.Traders.Add(new TraderRequirement { Id = trader.Key, LoyaltyLevel = trader.Value });
        }
        AddCustom(card.CustomLocks, locks.Custom);
        if (card.UpgradeKitArea >= 0)
        {
            locks.HideoutArea = card.UpgradeKitArea;
            locks.HideoutLevel = card.UpgradeKitLevel;
        }

        bool any =
            locks.Level > 0
            || locks.MaxLevel > 0
            || locks.Prestige > 0
            || locks.OwnedOffers.Count > 0
            || locks.Traders.Count > 0
            || locks.Custom.Count > 0
            || locks.HideoutLevel > 0;
        return any ? locks : null;
    }

    private static void AddCustom(List<CustomUse> from, List<CustomKindUse> into)
    {
        foreach (CustomUse use in from)
        {
            CustomKindUse entry = new CustomKindUse();
            entry.Kind = use.Id ?? "";
            entry.Data = JsonSerializer.SerializeToElement(use.Values);
            into.Add(entry);
        }
    }

    private string? FindCustomizationType(string? id)
    {
        if (
            id == null
            || !MongoId.IsValidMongoId(id)
            || !templateTable.Customization.TryGetValue(new MongoId(id), out CustomizationItem? item)
        )
        {
            return null;
        }

        return ApiSnapshot.CustomizationGroups.TryGetValue(item.Parent ?? "", out KeyValuePair<string, string> group) ? group.Key : null;
    }
}
