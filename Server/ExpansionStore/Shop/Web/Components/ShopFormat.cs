using System.Globalization;

namespace ExpansionStore.Server.Shop.Web.Components;

public static class ShopFormat
{
    public static string Price(int amount)
    {
        return amount.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", "\u00a0");
    }

    public static bool IsTarcoinPriced(ShopBlock block)
    {
        return block.PurchaseMethod == "INTERNAL_CURRENCY";
    }

    public static string? TagTexture(string tag)
    {
        return tag switch
        {
            "NEW" => "/ExpansionStore.Server/shop/ExpansionsHub_Tag_Full_1.png",
            "SALE" => "/ExpansionStore.Server/shop/ExpansionsHub_Tag_Full_2.png",
            "FREE" => "/ExpansionStore.Server/shop/ExpansionsHub_Tag_Full_3.png",
            "HOT" => "/ExpansionStore.Server/shop/ExpansionsHub_Tag_Full_4.png",
            "LIMITED" => "/ExpansionStore.Server/shop/ExpansionsHub_Tag_Full_5.png",
            _ => null,
        };
    }

    public static string? MarkerTexture(string label)
    {
        return label switch
        {
            "NEW" => "/ExpansionStore.Server/shop/ExpansionsHub_Navigation_States_Icon_1.png",
            "FREE" => "/ExpansionStore.Server/shop/ExpansionsHub_Navigation_States_Icon_2.png",
            "SALE" => "/ExpansionStore.Server/shop/ExpansionsHub_Navigation_States_Icon_3.png",
            _ => null,
        };
    }

    public static string TintedIcon(string file, string color = "rgb(176, 186, 193)")
    {
        string url = "url(/ExpansionStore.Server/shop/" + file + ")";
        return $"-webkit-mask-image: {url}; mask-image: {url}; background-color: {color};";
    }

    public static bool IsFree(IEnumerable<string> tags)
    {
        return tags.Contains("FREE");
    }

    public static int? DiscountPercent(ShopPrice? price)
    {
        if (price == null || price.Amount <= 0 || price.Amount <= price.AmountWithDiscount)
        {
            return null;
        }
        return (int)
            Math.Round((double)(price.Amount - price.AmountWithDiscount) * 100.0 / (double)price.Amount, MidpointRounding.AwayFromZero);
    }

    public static string Quantity(int count)
    {
        return count.ToString(CultureInfo.InvariantCulture).PadLeft(2, '0');
    }
}
