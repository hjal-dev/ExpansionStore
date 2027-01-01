using ExpansionStore.Api;
using SPTarkov.Server.Core.Models.Common;

namespace ExpansionStore.Server.Shop;

public partial class TarcoinStoreService
{
    private const int CheapestSalePrice = 20;
    private const string SaleTag = "SALE";

    private ShopMenuItem? GetDailyDealsTab()
    {
        DateTime now = DateTime.UtcNow;
        if (randomSales.NeedsNewCards(now))
        {
            randomSales.Pick(FindSaleCards(), now);
        }

        if (BuildDailyDeals().Blocks.Count == 0)
        {
            return null;
        }

        ShopMenuItem tab = new ShopMenuItem();
        tab.Id = new MongoId(StoreLayout.DailyDeals);
        tab.PageId = tab.Id;
        tab.NameKey = RuntimeTextKey("Daily Deals");
        tab.IconUrl = "/files/shop/6a26d1ea630272895b04ff2b.png";
        tab.SelectedIconUrl = "/files/shop/6a392b2fcf378c8e4c049d92.png";
        tab.Labels.Add(SaleTag);
        return tab;
    }

    private List<string> FindSaleCards()
    {
        HashSet<string> addonOffers = new HashSet<string>();
        foreach (ExtensionContent extension in catalog.GetExtensions())
        {
            if (extension.Addon != null || extension.Folder.Length > 0)
            {
                addonOffers.UnionWith(extension.Grants.Keys);
            }
        }

        List<string> cards = new List<string>();
        foreach (ShopBlock block in FindShownBlocks().Values)
        {
            string offerId = block.OfferId.ToString();
            OfferGrant? grant = catalog.GetGrant(offerId);
            if (grant != null && (grant.RandomSale || !addonOffers.Contains(offerId)) && CanGoOnSale(offerId, grant))
            {
                cards.Add(offerId);
            }
        }

        return cards;
    }

    private bool CanGoOnSale(string offerId, OfferGrant grant)
    {
        OfferAvailability? availability = catalog.GetAvailability(offerId);
        if (grant.Exchange || availability == null || !availability.Purchasable || availability.Price < CheapestSalePrice)
        {
            return false;
        }

        LivePrice? live = catalog.GetLivePrice(offerId);
        if (live != null)
        {
            return live.OldPrice <= live.Price;
        }

        foreach (ShopPrice price in Content.Prices)
        {
            if (price.Id.ToString() == offerId)
            {
                return price.Amount <= price.AmountWithDiscount;
            }
        }

        return false;
    }

    private Dictionary<string, ShopBlock> FindShownBlocks()
    {
        Dictionary<string, ShopBlock> found = new Dictionary<string, ShopBlock>();
        foreach (ShopMenuItem tab in GetMenu())
        {
            if (!tab.PageId.HasValue || tab.Id.ToString() == StoreLayout.Tokens)
            {
                continue;
            }

            ShopPage? page = GetPage(tab.PageId.Value.ToString());
            if (page == null)
            {
                continue;
            }

            foreach (ShopBlock block in page.Blocks)
            {
                found.TryAdd(block.OfferId.ToString(), block);
            }
        }

        return found;
    }

    private ShopPage BuildDailyDeals()
    {
        ShopPage page = new ShopPage();
        page.Id = new MongoId(StoreLayout.DailyDeals);
        Dictionary<string, int> sales = randomSales.GetPercents(DateTime.UtcNow);
        if (sales.Count == 0)
        {
            return page;
        }

        Dictionary<string, ShopBlock> shown = FindShownBlocks();
        List<ShopBlock> blocks = new List<ShopBlock>();
        foreach (string offerId in sales.Keys)
        {
            if (shown.TryGetValue(offerId, out ShopBlock? block))
            {
                blocks.Add(block);
            }
        }

        page.Blocks = PageLayout.Flow(blocks);
        return page;
    }

    private ShopBlock ShowSale(ShopBlock block, DateTime now)
    {
        List<string> tags = new List<string>(block.Tags);
        if (!tags.Contains(SaleTag))
        {
            tags.Insert(0, SaleTag);
        }

        ShopBlock shown = block with { Tags = tags };
        if (Localise(block.AdditionalSubtitleKey).Length == 0)
        {
            TimeSpan left = randomSales.GetTimeLeft(now);
            string text = left.TotalHours >= 1 ? (int)left.TotalHours + " h" : ExchangeLimiter.FormatWait(left);
            shown.AdditionalSubtitleKey = RuntimeTextKey(text + " left");
        }

        return shown;
    }
}
