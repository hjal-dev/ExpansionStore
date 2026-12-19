using System.Text.Json.Serialization;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Locales;

namespace ExpansionStore.Server;

public class KitLine
{
    [JsonPropertyName("tpl")]
    public string Tpl { get; set; } = "";

    [JsonPropertyName("count")]
    public int Count { get; set; }
}

public class HideoutKit
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("area")]
    public int Area { get; set; }

    [JsonPropertyName("areaName")]
    public string AreaName { get; set; } = "";

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("price")]
    public int Price { get; set; }

    [JsonPropertyName("items")]
    public List<KitLine> Items { get; set; } = new List<KitLine>();
}

[Injectable(InjectionType.Singleton)]
public class HideoutKits(HideoutTable hideoutTable, HandbookHelper handbookHelper, LocaleService localeService)
{
    private const int RoublesPerTarCoin = 1000;
    private const int MinimumPrice = 50;

    private static readonly HashSet<string> Money = new HashSet<string>
    {
        "5449016a4bdc2d6f028b456f",
        "5696686a4bdc2da3298b456a",
        "569668774bdc2da2298b4568",
        "5d235b4d86f7742e017bc88a",
    };

    private static readonly Dictionary<int, string> AreaNames = new Dictionary<int, string>
    {
        { 0, "Vents" },
        { 1, "Security" },
        { 2, "Lavatory" },
        { 3, "Stash" },
        { 4, "Generator" },
        { 5, "Heating" },
        { 6, "Water Collector" },
        { 7, "Medstation" },
        { 8, "Nutrition Unit" },
        { 9, "Rest Space" },
        { 10, "Workbench" },
        { 11, "Intelligence Center" },
        { 12, "Shooting Range" },
        { 13, "Library" },
        { 14, "Scav Case" },
        { 15, "Illumination" },
        { 16, "Hall of Fame" },
        { 17, "Air Filtering Unit" },
        { 18, "Solar Power" },
        { 19, "Booze Generator" },
        { 20, "Bitcoin Farm" },
        { 21, "Christmas Tree" },
        { 22, "Defective Wall" },
        { 23, "Gym" },
        { 24, "Weapon Rack" },
        { 25, "Weapon Rack 2" },
        { 26, "Gear Rack" },
        { 27, "Cultist Circle" },
    };

    public static string AreaName(int area)
    {
        if (AreaNames.TryGetValue(area, out string? name))
        {
            return name;
        }

        return "Area " + area;
    }

    public List<HideoutKit> UpgradeKits()
    {
        List<HideoutKit> kits = new List<HideoutKit>();
        foreach (HideoutArea area in hideoutTable.Areas)
        {
            if (area.IsEnabled == false || area.Stages == null || area.Type == null)
            {
                continue;
            }

            foreach (KeyValuePair<string, Stage> stage in area.Stages)
            {
                if (int.TryParse(stage.Key, out int level) && level > 0)
                {
                    HideoutKit kit = MakeUpgradeKit((int)area.Type.Value, level, stage.Value);
                    if (kit.Items.Count > 0)
                    {
                        kits.Add(kit);
                    }
                }
            }
        }

        return kits;
    }

    public List<HideoutKit> CraftKits()
    {
        Dictionary<string, string> locale = localeService.GetLocaleDb("en");
        List<HideoutKit> kits = new List<HideoutKit>();
        foreach (HideoutProduction recipe in hideoutTable.Production.Recipes ?? new List<HideoutProduction>())
        {
            if (recipe.Locked == true || recipe.AreaType == null || recipe.Requirements == null)
            {
                continue;
            }

            HideoutKit kit = MakeCraftKit(recipe, locale);
            if (kit.Items.Count > 0)
            {
                kits.Add(kit);
            }
        }

        return kits;
    }

    public HideoutKit? FindUpgradeKit(int area, int level)
    {
        foreach (HideoutKit kit in UpgradeKits())
        {
            if (kit.Area == area && kit.Level == level)
            {
                return kit;
            }
        }

        return null;
    }

    public HideoutKit? FindCraftKit(string recipeId)
    {
        foreach (HideoutKit kit in CraftKits())
        {
            if (kit.Id == recipeId)
            {
                return kit;
            }
        }

        return null;
    }

    private HideoutKit MakeUpgradeKit(int area, int level, Stage stage)
    {
        HideoutKit kit = new HideoutKit();
        kit.Id = area + "-" + level;
        kit.Area = area;
        kit.AreaName = AreaName(area);
        kit.Level = level;
        kit.Name = kit.AreaName + " Level " + level + " Kit";
        kit.Description = "Every item for " + kit.AreaName + " level " + level + ".";
        foreach (StageRequirement requirement in stage.Requirements ?? new List<StageRequirement>())
        {
            if (requirement.Type != "Item" || requirement.TemplateId.IsEmpty)
            {
                continue;
            }

            string tpl = requirement.TemplateId.ToString();
            if (Money.Contains(tpl))
            {
                kit.Description = "Every item for " + kit.AreaName + " level " + level + ", except the money.";
            }
            else
            {
                AddLine(kit.Items, tpl, requirement.Count ?? 1);
            }
        }

        kit.Price = PriceOf(kit.Items);
        return kit;
    }

    private HideoutKit MakeCraftKit(HideoutProduction recipe, Dictionary<string, string> locale)
    {
        int area = (int)recipe.AreaType!.Value;
        int count = (int)(recipe.Count ?? 1);
        string product = ItemName(locale, recipe.EndProduct.ToString());
        if (count > 1)
        {
            product += " x" + count;
        }

        HideoutKit kit = new HideoutKit();
        kit.Id = recipe.Id.ToString();
        kit.Area = area;
        kit.AreaName = AreaName(area);
        kit.Name = product + " Kit";
        kit.Description = "Everything to craft " + product + " at the " + kit.AreaName + ".";
        List<string> tools = new List<string>();
        foreach (Requirement requirement in recipe.Requirements!)
        {
            if (requirement.TemplateId == null || requirement.TemplateId.Value.IsEmpty)
            {
                continue;
            }

            string tpl = requirement.TemplateId.Value.ToString();
            if (requirement.Type == "Tool")
            {
                tools.Add(ItemName(locale, tpl));
            }
            else if (requirement.Type == "Resource")
            {
                AddLine(kit.Items, tpl, 1);
            }
            else if (requirement.Type == "Item" && !Money.Contains(tpl))
            {
                AddLine(kit.Items, tpl, requirement.Count ?? 1);
            }
        }

        if (tools.Count > 0)
        {
            kit.Description += " You need your own " + string.Join(", ", tools) + ".";
        }

        kit.Price = PriceOf(kit.Items);
        return kit;
    }

    private int PriceOf(List<KitLine> lines)
    {
        double roubles = 0;
        foreach (KitLine line in lines)
        {
            roubles += handbookHelper.GetTemplatePrice(new MongoId(line.Tpl)) * line.Count;
        }

        double tarCoins = roubles / RoublesPerTarCoin;
        int step = tarCoins < 1000 ? 50 : 100;
        int rounded = (int)(Math.Round(tarCoins / step) * step);
        return Math.Max(MinimumPrice, rounded);
    }

    private string ItemName(Dictionary<string, string> locale, string tpl)
    {
        if (locale.TryGetValue(tpl + " Name", out string? name) && !string.IsNullOrEmpty(name))
        {
            return name;
        }

        return tpl;
    }

    private static void AddLine(List<KitLine> lines, string tpl, int count)
    {
        foreach (KitLine line in lines)
        {
            if (line.Tpl == tpl)
            {
                line.Count += count;
                return;
            }
        }

        KitLine added = new KitLine();
        added.Tpl = tpl;
        added.Count = count;
        lines.Add(added);
    }
}
