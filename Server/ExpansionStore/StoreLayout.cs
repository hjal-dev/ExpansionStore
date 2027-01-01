using ExpansionStore.Api;
using ExpansionStore.Server.Shop;
using SPTarkov.Server.Core.Models.Common;

namespace ExpansionStore.Server;

public static class StoreLayout
{
    public const string HideoutItems = StoreTabs.HideoutItems;
    public const string HideoutUpgradeKits = "5e1d7c3a9b2f4e6d8c3b2a01";
    public const string HideoutCraftingKits = "5e1d7c3a9b2f4e6d8c3b2a02";
    public const string Tokens = StoreTabs.Tokens;
    public const string DiscountCodes = "d15c0c0de5a94f2b8e5a1c77";
    public const string DailyDeals = "d15c0c0de5a94f2b8e5a1c78";
    public const string ExchangeLabel = "expansionstore:exchange";

    private static readonly HashSet<string> RemovedTabs = new HashSet<string> { StoreParentTabs.HideoutStyles, "5e1d7c3a9b2f4e6d8c3b2a00" };

    private static readonly Dictionary<string, string> MovedTabs = new Dictionary<string, string>
    {
        { StoreTabs.HideoutWalls, StoreTabs.Hideout },
        { StoreTabs.HideoutFloors, StoreTabs.Hideout },
        { StoreTabs.HideoutCeilings, StoreTabs.Hideout },
        { StoreTabs.RangeMarks, StoreTabs.Hideout },
        { HideoutUpgradeKits, StoreTabs.Hideout },
        { HideoutCraftingKits, StoreTabs.Hideout },
        { StoreTabs.Weapons, StoreParentTabs.Kits },
    };

    private static readonly Dictionary<string, int> MovedOrder = new Dictionary<string, int>
    {
        { HideoutItems, 1 },
        { StoreTabs.HideoutWalls, 2 },
        { StoreTabs.HideoutFloors, 3 },
        { StoreTabs.HideoutCeilings, 4 },
        { StoreTabs.RangeMarks, 5 },
        { HideoutUpgradeKits, 6 },
        { HideoutCraftingKits, 7 },
        { StoreTabs.Weapons, 4 },
    };

    private static readonly Dictionary<string, string> OldParents = new Dictionary<string, string>
    {
        { StoreParentTabs.HideoutStyles, StoreTabs.Hideout },
        { StoreTabs.Weapons, StoreParentTabs.Kits },
    };

    public static Dictionary<string, string> OldParentIds()
    {
        return new Dictionary<string, string>(OldParents);
    }

    public static bool IsRemoved(string tabId)
    {
        return RemovedTabs.Contains(tabId);
    }

    public static string? ParentFor(string tabId, string? parentId)
    {
        if (MovedTabs.TryGetValue(tabId, out string? moved))
        {
            return moved;
        }

        if (parentId != null && OldParents.TryGetValue(parentId, out string? newParent))
        {
            return newParent;
        }

        return parentId;
    }

    public static int OrderFor(string tabId, int order)
    {
        if (MovedOrder.TryGetValue(tabId, out int moved))
        {
            return moved;
        }

        return order;
    }

    public static void Apply(ShopContent content)
    {
        List<ShopMenuItem> menu = new List<ShopMenuItem>();
        foreach (ShopMenuItem item in content.Menu)
        {
            string id = item.Id.ToString();
            if (IsRemoved(id))
            {
                continue;
            }

            item.ParentId = ParentFor(id, item.ParentId);
            item.Order = OrderFor(id, item.Order);
            menu.Add(item);

            if (id == StoreTabs.Hideout && item.PageId.HasValue)
            {
                ShopMenuItem items = new ShopMenuItem();
                items.Id = new MongoId(HideoutItems);
                items.PageId = item.PageId;
                items.ParentId = StoreTabs.Hideout;
                items.NameKey = "menu." + HideoutItems + ".name";
                items.Order = OrderFor(HideoutItems, 1);
                items.IconUrl = item.IconUrl;
                items.SelectedIconUrl = item.SelectedIconUrl;
                items.SoundTheme = item.SoundTheme;
                menu.Add(items);
                item.PageId = null;
                AddText(content, items.NameKey, "Items");
            }
        }

        content.Menu.Clear();
        content.Menu.AddRange(menu);
    }

    private static void AddText(ShopContent content, string key, string text)
    {
        if (!content.Locale.TryGetValue("en", out Dictionary<string, string>? english))
        {
            english = new Dictionary<string, string>();
            content.Locale["en"] = english;
        }

        english.TryAdd(key, text);
    }
}
