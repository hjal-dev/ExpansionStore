using ExpansionStore.Api;

namespace ExpansionStore.Server;

public static class StorePlacements
{
    private static readonly Dictionary<string, string> PlacementAliases = new Dictionary<string, string>
    {
        { StoreTabs.BattlePass, StoreTabs.KordBreach },
    };

    private static readonly HashSet<string> OpenTabs = new HashSet<string>
    {
        "6a4a25c93f6f25450e4ace3f",
        "6a1ddf3dbcf46cf423111064",
        "6a1d8a6fe87f5b76b1ea30c6",
        "6a1c7725d64b574bd0de8fb8",
        "6a1c9b27902a0657c3b36043",
        "69cba5670ca6525907a17792",
        StoreTabs.BattlePass,
        StoreTabs.KordBreach,
        StoreTabs.Hideout,
        StoreTabs.HideoutItems,
        StoreTabs.Tokens,
        "69fdbdbc25c209037f6039c8",
        "69cba3daa29c01d6552090ad",
        "66b0e1a7c3d94f2b8e5a1c02",
        "66b0e1a7c3d94f2b8e5a1c03",
        "66b0e1a7c3d94f2b8e5a1c04",
        "66b0e1a7c3d94f2b8e5a1c05",
        "85ba2e6ddf50936c75a3c312",
        "f35eb34608f7dd51f15c3bdf",
        "7b63f45038abbab81cb9e5a3",
        "fe3cf122fd262884d7672597",
        StoreTabs.UpgradeKits,
        StoreTabs.CraftingKits,
    };

    private static readonly HashSet<string> ParentTabs = new HashSet<string>
    {
        StoreParentTabs.Apparel,
        StoreParentTabs.HideoutStyles,
        StoreParentTabs.Kits,
        StoreTabs.Hot,
        StoreTabs.Stash,
        StoreTabs.Hideout,
        StoreTabs.Voice,
        StoreTabs.SpecialOffers,
        StoreTabs.Weapons,
    };

    public static bool CanHoldSubTabs(string tabId)
    {
        return ParentTabs.Contains(tabId);
    }

    public static Dictionary<string, string> Aliases()
    {
        return new Dictionary<string, string>(PlacementAliases);
    }

    public static string ResolvePlacement(string tabId)
    {
        return PlacementAliases.TryGetValue(tabId, out string? target) ? target : tabId;
    }

    public static bool IsOpen(string tabId)
    {
        return OpenTabs.Contains(tabId);
    }
}
