using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Utils;

namespace ExpansionStore.Server.Shop;

[Injectable(InjectionType.Singleton)]
public partial class TarcoinStoreService(
    StoreCatalog catalog,
    StoreApi api,
    StoreService store,
    WalletService wallet,
    RequirementChecker requirements,
    CardRules rules,
    TarCoinLedger ledger,
    SaveServer saveServer,
    JsonUtil jsonUtil,
    ISptLogger<TarcoinStoreService> logger
)
{
    private static readonly HashSet<string> HiddenTabs = new HashSet<string>
    {
        "69cba58925b5e944b4d5116e",
        "6a22dbe90b05431dfebe972c",
        "69fdbdce62f4875f5b27091f",
        "6abcf98777f3ce13a15b8e9a",
    };

    private static readonly HashSet<string> HiddenOffers = new HashSet<string> { "69c50372e275437e6a8f4c26", "6a26eb537c34573f6c2dd27f" };

    private readonly object _loadLock = new object();
    private ShopContent? _content;
    private readonly Dictionary<string, List<ShopPlacement>> _placements = new Dictionary<string, List<ShopPlacement>>();

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> _runtimeText =
        new System.Collections.Concurrent.ConcurrentDictionary<string, string>
        {
            ["common.notification.priceChanged.summary"] = "The price has changed",
            ["common.notification.priceChanged.detail"] = "Nothing was bought. Check the new price and try again.",
            ["common.notification.error.summary"] = "This can't be bought",
            ["common.notification.error.detail"] = "It isn't for sale right now.",
        };

    public int GetBalance(MongoId sessionId)
    {
        try
        {
            return (int)wallet.GetState(sessionId).Balance;
        }
        catch (Exception error)
        {
            logger.Warning("[ExpansionStore] store page couldn't read the balance: " + error);
            return 0;
        }
    }

    public Dictionary<string, int> GetTokens(MongoId sessionId)
    {
        try
        {
            return new Dictionary<string, int>(wallet.GetState(sessionId).Tokens);
        }
        catch (Exception error)
        {
            logger.Warning("[ExpansionStore] store page couldn't read tokens: " + error);
            return new Dictionary<string, int>();
        }
    }

    public HashSet<string> GetPurchasedOffers(MongoId sessionId)
    {
        try
        {
            return new HashSet<string>(wallet.GetState(sessionId).OwnedOffers);
        }
        catch (Exception error)
        {
            logger.Warning("[ExpansionStore] store page couldn't read owned offers: " + error);
            return new HashSet<string>();
        }
    }

    public List<ShopMenuItem> GetMenu()
    {
        List<ShopMenuItem> menu = new List<ShopMenuItem>();

        foreach (ShopMenuItem item in Content.Menu)
        {
            if (HiddenTabs.Contains(item.Id.ToString()) || HiddenTabs.Contains(item.ParentId ?? ""))
            {
                continue;
            }
            menu.Add(item);
        }

        List<ShopMenuItem> fileOrder = new List<ShopMenuItem>(menu);
        menu.Sort(
            delegate(ShopMenuItem a, ShopMenuItem b)
            {
                int order = a.Order.CompareTo(b.Order);
                return order != 0 ? order : fileOrder.IndexOf(a).CompareTo(fileOrder.IndexOf(b));
            }
        );
        return menu;
    }

    public List<ShopMenuItem> GetShownMenu()
    {
        List<ShopMenuItem> filled = new List<ShopMenuItem>();
        HashSet<string> parents = new HashSet<string>();
        foreach (ShopMenuItem tab in GetMenu())
        {
            if (tab.PageId.HasValue && StoreOptionalTabs.IsOptional(tab.Id.ToString()))
            {
                ShopPage? page = GetPage(tab.PageId.Value.ToString());
                if (page == null || page.Blocks.Count == 0)
                {
                    continue;
                }
            }

            filled.Add(tab);
            parents.Add(tab.ParentId ?? "");
        }

        List<ShopMenuItem> shown = new List<ShopMenuItem>();
        foreach (ShopMenuItem tab in filled)
        {
            string id = tab.Id.ToString();
            if (tab.PageId.HasValue || !StoreOptionalTabs.IsOptional(id) || parents.Contains(id))
            {
                shown.Add(tab);
            }
        }

        if (api.HasCodes())
        {
            ShopMenuItem codes = new ShopMenuItem();
            codes.Id = new MongoId(StoreLayout.DiscountCodes);
            codes.NameKey = RuntimeTextKey("Discount Codes");
            codes.Order = 15;
            codes.IconUrl = "/files/shop/6a26d1cef2c0bf1fe5056af8.png";
            codes.SelectedIconUrl = "/files/shop/6a392b1b4987f9e04202bc6d.png";
            shown.Add(codes);
        }

        return shown;
    }

    public ShopPage? GetPage(string pageId)
    {
        ShopPage? page = GetStorePage(pageId);
        if (page == null || !_placements.TryGetValue(pageId, out List<ShopPlacement>? placements))
        {
            return page;
        }

        List<ShopPlacement> shown = new List<ShopPlacement>();
        foreach (ShopPlacement placement in placements)
        {
            List<ShopBlock> blocks = WithoutHiddenCards(placement.Blocks);
            if (blocks.Count > 0)
            {
                shown.Add(placement with { Blocks = blocks });
            }
        }

        return page with
        {
            Blocks = PageLayout.Combine(page.Blocks, shown),
        };
    }

    private List<ShopBlock> WithoutHiddenCards(List<ShopBlock> blocks)
    {
        List<ShopBlock> shown = new List<ShopBlock>();
        DateTime now = DateTime.UtcNow;
        foreach (ShopBlock block in blocks)
        {
            string offerId = block.OfferId.ToString();
            if (!api.IsHidden(offerId) && !rules.IsGone(offerId, now))
            {
                shown.Add(block);
            }
        }

        return shown.Count == blocks.Count ? blocks : PageLayout.Flow(shown);
    }

    private ShopPage? GetStorePage(string pageId)
    {
        foreach (ShopPage page in Content.Pages)
        {
            if (page.Id.ToString() != pageId)
            {
                continue;
            }

            List<ShopBlock> blocks = new List<ShopBlock>();
            foreach (ShopBlock block in page.Blocks)
            {
                if (!HiddenOffers.Contains(block.OfferId.ToString()))
                {
                    blocks.Add(block);
                }
            }

            ShopPage result = blocks.Count == page.Blocks.Count ? page : page with { Blocks = PageLayout.CloseGaps(blocks) };
            List<ShopBlock> shown = WithoutHiddenCards(result.Blocks);
            return shown.Count == result.Blocks.Count ? result : result with { Blocks = shown };
        }

        return null;
    }

    public ShopOffer? GetOffer(string offerId)
    {
        foreach (ShopOffer offer in Content.Offers)
        {
            if (offer.Id.ToString() != offerId)
            {
                continue;
            }

            if (offer.DemonstrationItems.Count == 0 && offer.DetailImages.Count > 0)
            {
                List<ShopDemonstrationItem> gallery = new List<ShopDemonstrationItem>();
                foreach (ShopDetailImage image in offer.DetailImages)
                {
                    ShopDemonstrationItem entry = new ShopDemonstrationItem();
                    entry.Type = ShopDemonstrationItemType.Image;
                    entry.Url = image.Url;
                    entry.ThumbUrl = image.ThumbUrl ?? image.Url;
                    gallery.Add(entry);
                }
                return offer with { DemonstrationItems = gallery };
            }

            return offer;
        }

        return null;
    }

    public ShopPage? GetPage(MongoId sessionId, string pageId)
    {
        ShopPage? page = GetPage(pageId);
        if (page == null)
        {
            return null;
        }

        List<string> offerIds = new List<string>();
        foreach (ShopBlock block in page.Blocks)
        {
            offerIds.Add(block.OfferId.ToString());
        }

        Dictionary<string, CardNote> notes = requirements.FindCardNotes(sessionId, offerIds);

        foreach (string offerId in offerIds)
        {
            if (notes.ContainsKey(offerId))
            {
                continue;
            }

            OfferGrant? grant = catalog.GetGrant(offerId);
            OfferAvailability? availability = catalog.GetAvailability(offerId);
            if (grant != null && !string.IsNullOrEmpty(grant.RequiresMod) && availability != null && !availability.Purchasable)
            {
                notes[offerId] = new CardNote("Requires " + grant.RequiresMod, true);
            }
        }

        if (notes.Count == 0)
        {
            return page;
        }

        List<ShopBlock> blocks = new List<ShopBlock>();
        foreach (ShopBlock block in page.Blocks)
        {
            if (notes.TryGetValue(block.OfferId.ToString(), out CardNote? note))
            {
                blocks.Add(block with { AdditionalSubtitleKey = RuntimeTextKey(note.Text) });
            }
            else
            {
                blocks.Add(block);
            }
        }

        return page with
        {
            Blocks = blocks,
        };
    }

    public List<ShopPrice> GetPrices(MongoId sessionId, IEnumerable<string> offerIds)
    {
        HashSet<string> wanted = new HashSet<string>(offerIds);
        Dictionary<string, string> locked = requirements.FindLocked(sessionId, wanted);
        SptProfile? profile = null;
        LedgerData? data = null;
        if (!sessionId.IsEmpty)
        {
            profile = saveServer.GetProfile(sessionId);
            data = ledger.Load(sessionId.ToString());
        }
        List<ShopPrice> prices = new List<ShopPrice>();

        foreach (ShopPrice price in Content.Prices)
        {
            string id = price.Id.ToString();
            if (!wanted.Contains(id))
            {
                continue;
            }

            OfferAvailability? availability = catalog.GetAvailability(id);
            if (availability == null || !availability.Purchasable)
            {
                continue;
            }

            if (locked.ContainsKey(id))
            {
                continue;
            }

            LivePrice? live = catalog.GetLivePrice(id);
            ShopPrice shared =
                live == null
                    ? price
                    : price with
                    {
                        Amount = Math.Max(live.Price, live.OldPrice),
                        AmountWithDiscount = live.Price,
                        Multiplier = 1,
                    };

            OfferGrant? grant = catalog.GetGrant(id);
            int own = rules.GetPrice(sessionId, profile, data, id, availability.Price, grant != null && grant.Exchange);
            if (own != availability.Price)
            {
                shared = shared with { Amount = Math.Max(shared.Amount, availability.Price), AmountWithDiscount = own, Multiplier = 1 };
            }
            prices.Add(shared);
        }

        return prices;
    }

    public string Localise(string? key, string language = "en")
    {
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }

        Dictionary<string, string>? strings;
        string? text;

        if (_runtimeText.TryGetValue(key, out text))
        {
            return text;
        }

        if (Content.Locale.TryGetValue(language, out strings) && strings.TryGetValue(key, out text) && !string.IsNullOrEmpty(text))
        {
            return text;
        }

        if (Content.Locale.TryGetValue("en", out strings) && strings.TryGetValue(key, out text))
        {
            return text;
        }

        return key;
    }
}
