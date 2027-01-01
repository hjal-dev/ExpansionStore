using Microsoft.AspNetCore.Components;

namespace ExpansionStore.Server.Shop.Web.Components;

public partial class CatalogItemPurchasePanel
{
    private int _count = 1;
    private string? _shownOfferId;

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
    public bool Purchased { get; set; }

    [Parameter]
    public HashSet<string> PurchasedOffers { get; set; } = new HashSet<string>();

    [Parameter]
    public EventCallback<int> OnBuy { get; set; }

    protected override void OnParametersSet()
    {
        string? offerId = Offer?.Id.ToString();
        if (offerId != _shownOfferId)
        {
            _shownOfferId = offerId;
            _count = 1;
        }
    }

    private string Description()
    {
        string? key = string.IsNullOrEmpty(Offer?.DescriptionKey) ? Block.SubtitleKey : Offer.DescriptionKey;
        return Store.Localise(key, Language) ?? "";
    }

    private List<KeyValuePair<string, string>> TraderUnlockLines()
    {
        if (Offer == null || TraderUnlocks.Instance == null)
        {
            return new List<KeyValuePair<string, string>>();
        }

        return TraderUnlocks.Instance.ListForCard(Offer.Id.ToString(), Language);
    }

    private List<ShopDemonstrationItem> GalleryImages()
    {
        if (Offer != null && Offer.DemonstrationItems.Count > 0)
        {
            return Offer.DemonstrationItems;
        }

        List<ShopDemonstrationItem> images = new List<ShopDemonstrationItem>();
        string? picture = Block.PurchasePopupImage ?? Block.Images.FirstOrDefault();
        if (picture != null)
        {
            images.Add(new ShopDemonstrationItem { Url = picture, ThumbUrl = picture });
        }

        return images;
    }
}
