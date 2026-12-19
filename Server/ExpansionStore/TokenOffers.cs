using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ExpansionStore.Api;
using SPTarkov.DI.Annotations;

namespace ExpansionStore.Server;

public class TokenPack
{
    public string Kind { get; set; } = "";
    public int Count { get; set; }
    public int Price { get; set; }
}

[Injectable(InjectionType.Singleton)]
public class TokenOffers(ModSettings settings)
{
    private const string TabId = "7d1c5e0b9a2f4e6d8c3b1a90";
    private const string PageId = "7d1c5e0b9a2f4e6d8c3b1a91";

    private const string TabIcon = "/files/shop/6a26d1cef2c0bf1fe5056af8.png";
    private const string TabIconSelected = "/files/shop/6a392b1b4987f9e04202bc6d.png";

    public static readonly List<TokenPack> Packs = new List<TokenPack>
    {
        new TokenPack
        {
            Kind = "taskSkip",
            Count = 1,
            Price = 500,
        },
        new TokenPack
        {
            Kind = "taskSkip",
            Count = 3,
            Price = 1350,
        },
        new TokenPack
        {
            Kind = "taskSkip",
            Count = 5,
            Price = 2000,
        },
        new TokenPack
        {
            Kind = "upgradeSkip",
            Count = 1,
            Price = 100,
        },
        new TokenPack
        {
            Kind = "upgradeSkip",
            Count = 3,
            Price = 270,
        },
        new TokenPack
        {
            Kind = "upgradeSkip",
            Count = 5,
            Price = 400,
        },
        new TokenPack
        {
            Kind = "craftSkip",
            Count = 1,
            Price = 50,
        },
        new TokenPack
        {
            Kind = "craftSkip",
            Count = 3,
            Price = 135,
        },
        new TokenPack
        {
            Kind = "craftSkip",
            Count = 5,
            Price = 200,
        },
    };

    public static readonly string[] Kinds = new string[] { "taskSkip", "upgradeSkip", "craftSkip" };

    private static readonly Dictionary<string, string> Subtitles = new Dictionary<string, string>
    {
        { "taskSkip", "Finishes one task, pays no TarCoins" },
        { "upgradeSkip", "1 token per 6 hours left" },
        { "craftSkip", "1 token per 6 hours left" },
    };

    private static readonly Dictionary<string, string> Descriptions = new Dictionary<string, string>
    {
        { "taskSkip", "Not for daily and weekly tasks.\nRequires Skipper." },
        { "upgradeSkip", "Finishes a hideout upgrade.\nA 12 hour upgrade takes 2." },
        { "craftSkip", "Finishes a craft.\nNot for the Bitcoin farm, Water collector, Scav case or Cultist circle." },
    };

    private static readonly string[] Sizes = new string[] { "card", "wide", "icon" };

    public static Dictionary<string, SnapshotTokenPack> SnapshotPacks()
    {
        Dictionary<string, SnapshotTokenPack> result = new Dictionary<string, SnapshotTokenPack>();
        foreach (TokenPack pack in Packs)
        {
            string id = OfferIdFor(pack);
            result[id] = new SnapshotTokenPack(pack.Kind, ShortName(pack.Kind), pack.Count, "/files/shop/" + id + "icon.webp");
        }
        return result;
    }

    public static string ShortName(string kind)
    {
        return TokenService.Names[kind].Replace(" token", "");
    }

    public static List<TokenPack> PacksOf(string kind)
    {
        List<TokenPack> found = new List<TokenPack>();
        foreach (TokenPack pack in Packs)
        {
            if (pack.Kind == kind)
            {
                found.Add(pack);
            }
        }

        return found;
    }

    public static string OwnedText(int owned)
    {
        return "You have " + owned;
    }

    public string TokensFolder
    {
        get { return Path.Combine(settings.ModFolder, "store", "tokens"); }
    }

    public static string OfferIdFor(TokenPack pack)
    {
        byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes("expansionstore-token-" + pack.Kind + "-" + pack.Count));
        return Convert.ToHexString(hash).ToLowerInvariant().Substring(0, 24);
    }

    public static string PictureFor(string tokenId)
    {
        return StoreIds.Picture("tokens", tokenId);
    }

    public List<KeyValuePair<string, string>> FindImages()
    {
        List<KeyValuePair<string, string>> images = new List<KeyValuePair<string, string>>();
        foreach (TokenPack pack in Packs)
        {
            foreach (string size in Sizes)
            {
                string file = Path.Combine(TokensFolder, pack.Kind.ToLowerInvariant() + "_" + size + ".png");
                if (File.Exists(file))
                {
                    images.Add(new KeyValuePair<string, string>(OfferIdFor(pack) + size, file));
                }
            }
        }

        return images;
    }

    public ExtensionContent BuildExtension()
    {
        ExtensionContent content = new ExtensionContent();
        content.Name = "tokens";
        content.Folder = TokensFolder;
        Dictionary<string, string> text = new Dictionary<string, string>();
        content.Locale["en"] = text;

        List<object> blocks = new List<object>();
        int position = 0;

        foreach (TokenPack pack in Packs)
        {
            string id = OfferIdFor(pack);
            string card = "/files/shop/" + id + "card.webp";
            string wide = "/files/shop/" + id + "wide.webp";
            string kindName = TokenService.Names[pack.Kind];
            string name = pack.Count == 1 ? kindName : pack.Count + " " + kindName + "s";

            blocks.Add(
                new Dictionary<string, object>
                {
                    { "offerId", id },
                    { "nameKey", "offer." + id + ".name" },
                    { "subtitleKey", "offer." + id + ".subtitle" },
                    { "additionalSubtitleKey", "offer." + id + ".additionalSubtitle" },
                    { "additionalSubtitleLabelKey", "offer." + id + ".additionalSubtitleLabel" },
                    { "purchasePopupImage", wide },
                    {
                        "images",
                        new List<string> { card }
                    },
                    {
                        "position",
                        new Dictionary<string, int> { { "x", position % 4 }, { "y", position / 4 } }
                    },
                    { "aspectRatio", "1:1" },
                    { "purchaseMethod", "INTERNAL_CURRENCY" },
                    { "itemsCount", 1 },
                    { "countable", true },
                    { "tags", new List<string>() },
                    {
                        "scope",
                        new List<string> { "EFT" }
                    },
                    { "type", "OFFER" },
                }
            );
            position++;

            content.Offers.Add(
                JsonSerializer.SerializeToElement(
                    new Dictionary<string, object>
                    {
                        { "id", id },
                        { "nameKey", "offer." + id + ".name" },
                        { "descriptionKey", "offer." + id + ".description" },
                        { "subtitleKey", "offer." + id + ".subtitle" },
                        { "purchaseMethod", "INTERNAL_CURRENCY" },
                        { "countable", true },
                        {
                            "detailImages",
                            new List<object>
                            {
                                new Dictionary<string, string> { { "url", wide }, { "thumbUrl", card } },
                            }
                        },
                        { "items", new List<object>() },
                        { "tags", new List<string>() },
                        { "relatedOffers", new List<string>() },
                        { "showBundleComposition", false },
                    }
                )
            );

            content.Prices.Add(
                JsonSerializer.SerializeToElement(
                    new Dictionary<string, object>
                    {
                        { "id", id },
                        { "amount", pack.Price },
                        { "amountWithDiscount", pack.Price },
                        { "multiplier", 1 },
                        { "status", "AVAILABLE" },
                    }
                )
            );

            text["offer." + id + ".name"] = name;
            text["offer." + id + ".subtitle"] = Subtitles[pack.Kind];
            text["offer." + id + ".description"] = Descriptions[pack.Kind];
            text["offer." + id + ".additionalSubtitle"] = "";
            text["offer." + id + ".additionalSubtitleLabel"] = "";

            OfferGrant grant = new OfferGrant();
            grant.Name = name;
            grant.Kind = "token";
            grant.Countable = true;
            grant.Tokens[pack.Kind] = pack.Count;
            if (pack.Kind == "taskSkip")
            {
                grant.RequiresClientMod = "Skipper";
            }
            content.Grants[id] = grant;
        }

        content.Menu.Add(
            JsonSerializer.SerializeToElement(
                new Dictionary<string, object?>
                {
                    { "id", TabId },
                    { "pageId", PageId },
                    { "parentId", null },
                    { "nameKey", "menu." + TabId + ".name" },
                    { "order", 14 },
                    { "iconUrl", TabIcon },
                    { "selectedIconUrl", TabIconSelected },
                    { "soundTheme", null },
                    { "labels", new List<string>() },
                }
            )
        );
        text["menu." + TabId + ".name"] = "Tokens";

        content.Pages.Add(JsonSerializer.SerializeToElement(new Dictionary<string, object> { { "id", PageId }, { "blocks", blocks } }));

        return content;
    }
}
