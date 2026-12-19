using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace ExpansionStore.Server.Shop.Web.Components;

public partial class CatalogItemPurchasePanel : ComponentBase
{
    private bool _linkedTab;

    private string? _shownOfferId;

    private int Count { get; set; } = 1;

    [CascadingParameter(Name = "ShopLanguage")]
    public string Language { get; set; } = "en";

    [Parameter]
    [EditorRequired]
    public required ShopBlock Block { get; set; }

    [Parameter]
    public ShopOffer? Offer { get; set; }

    [Parameter]
    public ShopPrice? Price { get; set; }

    [Parameter]
    public string? Token { get; set; }

    [Parameter]
    public string? Category { get; set; }

    [Parameter]
    public bool CanBuy { get; set; }

    [Parameter]
    public bool Purchased { get; set; }

    [Parameter]
    public HashSet<string>? PurchasedOffers { get; set; }

    [Parameter]
    public EventCallback<int> OnBuy { get; set; }

    [Inject]
    private TarcoinStoreService TarcoinStoreService { get; set; }

    [Inject]
    private IJSRuntime JS { get; set; }

    [Inject]
    private ItemGrid ItemGrid { get; set; } = null!;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await JS.InvokeVoidAsync("shopLayoutCarousels");
    }

    protected override void OnParametersSet()
    {
        string text = Offer?.Id.ToString();
        if (text != _shownOfferId)
        {
            _shownOfferId = text;
            _linkedTab = false;
            Count = 1;
        }
    }

    private string TraderUnlockList()
    {
        if (Offer == null || TraderUnlocks.Instance == null)
        {
            return "";
        }

        List<KeyValuePair<string, string>> lines = TraderUnlocks.Instance.ListForCard(Offer.Id.ToString(), Language);
        if (lines.Count == 0)
        {
            return "";
        }

        string html = "<div class=\"xs-unlocks\"><div class=\"xs-unlocks__title\">Trader unlocks, sold for RUB</div>";
        foreach (KeyValuePair<string, string> line in lines)
        {
            html +=
                "<div class=\"xs-unlocks__line\"><span class=\"xs-unlocks__trader\">"
                + System.Net.WebUtility.HtmlEncode(line.Key)
                + "</span><span>"
                + System.Net.WebUtility.HtmlEncode(line.Value)
                + "</span></div>";
        }
        return html + "</div>";
    }

    private List<ShopRelatedOffer> Contents()
    {
        if ((object)Offer == null || !Offer.ShowBundleComposition)
        {
            return new List<ShopRelatedOffer>();
        }
        return (
            from item in Offer.Items
            where item.OfferId.HasValue
            select new ShopRelatedOffer
            {
                Id = item.OfferId.Value,
                NameKey = item.NameKey,
                DescriptionKey = item.DescriptionKey,
                Images = item.Images,
            }
        ).ToList();
    }

    private List<ShopDemonstrationItem> GalleryImages()
    {
        if ((object)Offer != null && Offer.DemonstrationItems.Count > 0)
        {
            return Offer.DemonstrationItems;
        }
        string text = Block.PurchasePopupImage ?? Block.Images.FirstOrDefault();
        if (text != null)
        {
            int num = 1;
            List<ShopDemonstrationItem> list = new List<ShopDemonstrationItem>(num);
            CollectionsMarshal.SetCount(list, num);
            CollectionsMarshal.AsSpan(list)[0] = new ShopDemonstrationItem { Url = text, ThumbUrl = text };
            return list;
        }
        return new List<ShopDemonstrationItem>();
    }

    private static string TabState(int count, bool active)
    {
        if (count != 0)
        {
            if (!active)
            {
                return "";
            }
            return "s-tab-view__tab--active";
        }
        return "s-tab-view__tab--hidden";
    }

    private static string TintedIcon(string file, string colour = "rgb(176, 186, 193)")
    {
        string value = "url(/ExpansionStore.Server/shop/" + file + ")";
        return $"-webkit-mask-image: {value}; mask-image: {value}; background-color: {colour};";
    }
}
