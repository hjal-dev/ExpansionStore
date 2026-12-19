using System.Text.Json;
using ExpansionStore.Api;

namespace ExpansionStore.Server;

public class OptionalTab
{
    public string Id { get; set; } = "";
    public string PageId { get; set; } = "";
    public string ParentId { get; set; } = "";
    public string Name { get; set; } = "";
    public int Order { get; set; }
    public string Icon { get; set; } = "";
    public string SelectedIcon { get; set; } = "";
}

public static class StoreOptionalTabs
{
    private const string ThemedIcon = "/files/shop/6a315cba81b57412df010299.png";
    private const string ThemedIconSelected = "/files/shop/6a392b7a4987f9e04202bc6e.png";
    private const string OutfitIcon = "/files/shop/6a26d2ef23f0137bfa0d2fd8.png";
    private const string OutfitIconSelected = "/files/shop/6a392b57d8297da6c20e18b2.png";
    private const string UpperIcon = "/files/shop/6a26d34637ee1790330b2d17.png";
    private const string UpperIconSelected = "/files/shop/6a392b8937b3864cde0029e0.png";
    private const string LowerIcon = "/files/shop/6a26d3118596361ca70d8ba2.png";
    private const string LowerIconSelected = "/files/shop/6a392b68ca9e0de0020d0545.png";
    private const string StashIcon = "/files/shop/6a26d16bf8d489eff20fb0ef.png";
    private const string StashIconSelected = "/files/shop/6a392ad04842684daf006518.png";
    private const string OfferIcon = "/files/shop/6a26d1cef2c0bf1fe5056af8.png";
    private const string OfferIconSelected = "/files/shop/6a392b1b4987f9e04202bc6d.png";

    private static readonly List<OptionalTab> Tabs = new List<OptionalTab>
    {
        Tab(StoreParentTabs.Kits, "", "", "Kits", 12, OfferIcon, OfferIconSelected),
        Tab(StoreTabs.StarterKits, "73947b2a6d9c5fbf165f6b30", StoreParentTabs.Kits, "Starter", 1, ThemedIcon, ThemedIconSelected),
        Tab(StoreTabs.EndgameKits, "1bf1cbd9fdc10a2137d74e8e", StoreParentTabs.Kits, "Endgame", 2, ThemedIcon, ThemedIconSelected),
        Tab(StoreTabs.OtherKits, "7cb90c6eb409272efd773cc4", StoreParentTabs.Kits, "Other", 3, ThemedIcon, ThemedIconSelected),
        Tab(StoreTabs.Weapons, "30e95b2f714983f874b70017", StoreParentTabs.Kits, "Weapons", 4, OfferIcon, OfferIconSelected),
        Tab(StoreTabs.HideoutWalls, "66b0e1a7c3d94f2b8e5a1c12", StoreTabs.Hideout, "Walls", 2, ThemedIcon, ThemedIconSelected),
        Tab(StoreTabs.HideoutFloors, "66b0e1a7c3d94f2b8e5a1c13", StoreTabs.Hideout, "Floors", 3, OutfitIcon, OutfitIconSelected),
        Tab(StoreTabs.HideoutCeilings, "66b0e1a7c3d94f2b8e5a1c14", StoreTabs.Hideout, "Ceilings", 4, UpperIcon, UpperIconSelected),
        Tab(StoreTabs.RangeMarks, "66b0e1a7c3d94f2b8e5a1c15", StoreTabs.Hideout, "Range marks", 5, LowerIcon, LowerIconSelected),
        Tab(StoreTabs.UpgradeKits, "5e1d7c3a9b2f4e6d8c3b2b01", StoreTabs.Hideout, "Upgrade kits", 6, StashIcon, StashIconSelected),
        Tab(StoreTabs.CraftingKits, "5e1d7c3a9b2f4e6d8c3b2b02", StoreTabs.Hideout, "Crafting kits", 7, StashIcon, StashIconSelected),
    };

    private static OptionalTab Tab(string id, string pageId, string parentId, string name, int order, string icon, string selectedIcon)
    {
        OptionalTab tab = new OptionalTab();
        tab.Id = id;
        tab.PageId = pageId;
        tab.ParentId = parentId;
        tab.Name = name;
        tab.Order = order;
        tab.Icon = icon;
        tab.SelectedIcon = selectedIcon;
        return tab;
    }

    public static bool IsOptional(string tabId)
    {
        foreach (OptionalTab tab in Tabs)
        {
            if (tab.Id == tabId)
            {
                return true;
            }
        }

        return false;
    }

    public static string ParentOf(string tabId)
    {
        foreach (OptionalTab tab in Tabs)
        {
            if (tab.Id == tabId)
            {
                return tab.ParentId;
            }
        }

        return "";
    }

    public static List<JsonElement> WithoutEmpty(List<JsonElement> menu, List<JsonElement> pages)
    {
        HashSet<string> filledPages = new HashSet<string>();
        foreach (JsonElement page in pages)
        {
            if (
                page.TryGetProperty("blocks", out JsonElement blocks)
                && blocks.ValueKind == JsonValueKind.Array
                && blocks.GetArrayLength() > 0
            )
            {
                filledPages.Add(StoreCatalog.GetString(page, "id"));
            }
        }

        List<JsonElement> filled = new List<JsonElement>();
        HashSet<string> parents = new HashSet<string>();
        foreach (JsonElement tab in menu)
        {
            string pageId = StoreCatalog.GetString(tab, "pageId");
            if (pageId.Length > 0 && IsOptional(StoreCatalog.GetString(tab, "id")) && !filledPages.Contains(pageId))
            {
                continue;
            }

            filled.Add(tab);
            parents.Add(StoreCatalog.GetString(tab, "parentId"));
        }

        List<JsonElement> shown = new List<JsonElement>();
        foreach (JsonElement tab in filled)
        {
            string id = StoreCatalog.GetString(tab, "id");
            if (StoreCatalog.GetString(tab, "pageId").Length > 0 || !IsOptional(id) || parents.Contains(id))
            {
                shown.Add(tab);
            }
        }

        return shown;
    }

    public static ExtensionContent? BuildMissing(List<ExtensionContent> loaded)
    {
        HashSet<string> present = new HashSet<string>();
        foreach (ExtensionContent extension in loaded)
        {
            foreach (JsonElement tab in extension.Menu)
            {
                present.Add(StoreCatalog.GetString(tab, "id"));
            }
        }

        ExtensionContent content = new ExtensionContent();
        content.Name = "empty tabs";
        Dictionary<string, string> text = new Dictionary<string, string>();
        content.Locale["en"] = text;

        foreach (OptionalTab tab in Tabs)
        {
            if (present.Contains(tab.Id))
            {
                continue;
            }

            string nameKey = "menu." + tab.Id + ".name";
            text[nameKey] = tab.Name;
            content.Menu.Add(
                JsonSerializer.SerializeToElement(
                    new Dictionary<string, object?>
                    {
                        { "id", tab.Id },
                        { "pageId", tab.PageId.Length > 0 ? tab.PageId : null },
                        { "parentId", tab.ParentId.Length > 0 ? tab.ParentId : null },
                        { "nameKey", nameKey },
                        { "order", tab.Order },
                        { "iconUrl", tab.Icon },
                        { "selectedIconUrl", tab.SelectedIcon },
                        { "soundTheme", null },
                        { "labels", new List<string>() },
                    }
                )
            );

            if (tab.PageId.Length > 0)
            {
                content.Pages.Add(
                    JsonSerializer.SerializeToElement(
                        new Dictionary<string, object> { { "id", tab.PageId }, { "blocks", new List<object>() } }
                    )
                );
            }
        }

        return content.Menu.Count > 0 ? content : null;
    }
}
