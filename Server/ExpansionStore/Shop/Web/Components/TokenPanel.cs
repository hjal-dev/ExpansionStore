using ExpansionStore.Api;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace ExpansionStore.Server.Shop.Web.Components;

public class TokenPanel : ComponentBase
{
    [Inject]
    private TarcoinStoreService Store { get; set; } = null!;

    [Inject]
    private StoreApi Api { get; set; } = null!;

    [Inject]
    private StoreCatalog Catalog { get; set; } = null!;

    [Parameter]
    public List<ShopBlock> Blocks { get; set; } = new List<ShopBlock>();

    [Parameter]
    public Dictionary<string, ShopPrice> Prices { get; set; } = new Dictionary<string, ShopPrice>();

    [Parameter]
    public Dictionary<string, int> Owned { get; set; } = new Dictionary<string, int>();

    [Parameter]
    public string Language { get; set; } = "en";

    [Parameter]
    public EventCallback<string> OnBuy { get; set; }

    private readonly Dictionary<string, string> _picked = new Dictionary<string, string>();

    private ShopBlock? FindBlock(TokenPack pack)
    {
        string offerId = TokenOffers.OfferIdFor(pack);
        foreach (ShopBlock block in Blocks)
        {
            if (block.OfferId.ToString() == offerId)
            {
                return block;
            }
        }

        return null;
    }

    private List<TokenPack> ShownPacks(string kind)
    {
        List<TokenPack> shown = new List<TokenPack>();
        foreach (TokenPack pack in TokenOffers.PacksOf(kind))
        {
            if (FindBlock(pack) != null)
            {
                shown.Add(pack);
            }
        }

        return shown;
    }

    private TokenPack PickedPack(string kind, List<TokenPack> packs)
    {
        if (_picked.TryGetValue(kind, out string? offerId))
        {
            foreach (TokenPack pack in packs)
            {
                if (TokenOffers.OfferIdFor(pack) == offerId)
                {
                    return pack;
                }
            }
        }

        return packs[0];
    }

    private void Pick(TokenPack pack)
    {
        _picked[pack.Kind] = TokenOffers.OfferIdFor(pack);
    }

    private static void Line(RenderTreeBuilder builder, string look, string text)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", look);
        builder.AddContent(2, text);
        builder.CloseElement();
    }

    private void Head(RenderTreeBuilder builder, string kind, string picture, string name, string text, string more)
    {
        if (picture.Length > 0)
        {
            builder.OpenElement(0, "img");
            builder.AddAttribute(1, "class", "xs-token__icon");
            builder.AddAttribute(2, "src", "/files/shop/" + picture + ".webp");
            builder.AddAttribute(3, "alt", "");
            builder.AddAttribute(4, "draggable", "false");
            builder.CloseElement();
        }

        Owned.TryGetValue(kind, out int owned);
        builder.OpenRegion(6);
        Line(builder, "xs-token__name", name);
        builder.CloseRegion();
        builder.OpenRegion(7);
        Line(builder, "xs-token__text", text);
        builder.CloseRegion();
        builder.OpenRegion(8);
        Line(builder, "xs-token__owned", TokenOffers.OwnedText(owned));
        builder.CloseRegion();
        builder.OpenRegion(9);
        Line(builder, "xs-token__more", more);
        builder.CloseRegion();
    }

    private void PackButtons(RenderTreeBuilder builder, List<TokenPack> packs, TokenPack picked)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "s-tab-view xs-token__packs");
        builder.AddAttribute(2, "style", "--tab-columns: " + packs.Count + ";");
        if (packs.Count > 1)
        {
            builder.OpenElement(3, "div");
            builder.AddAttribute(4, "class", "s-tab-view__nav");
            foreach (TokenPack pack in packs)
            {
                builder.OpenElement(5, "button");
                builder.SetKey(pack.Count);
                builder.AddAttribute(6, "class", "s-tab-view__tab" + (pack == picked ? " s-tab-view__tab--active" : ""));
                builder.AddAttribute(7, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Pick(pack)));
                builder.AddMarkupContent(
                    8,
                    "<span class=\"s-tab-view__tab-content\"><span class=\"s-tab-view__tab-header\">x" + pack.Count + "</span></span>"
                );
                builder.CloseElement();
            }
            builder.CloseElement();
        }
        builder.CloseElement();
    }

    private void PriceRow(RenderTreeBuilder builder, ShopBlock block, ShopPrice? price)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "xs-token__price");
        if (price == null)
        {
            string note = Store.Localise(block.AdditionalSubtitleKey, Language);
            builder.OpenElement(2, "span");
            builder.AddAttribute(3, "class", "xs-token__locked");
            builder.AddContent(4, string.IsNullOrWhiteSpace(note) ? "Unavailable" : note);
            builder.CloseElement();
        }
        else
        {
            builder.AddMarkupContent(
                5,
                "<img class=\"xs-token__coin\" src=\"/ExpansionStore.Server/shop/ExpansionsHub_Currency_TC_Icon_1.png\" alt=\"\" draggable=\"false\">"
            );
            builder.OpenElement(6, "span");
            builder.AddContent(7, ShopFormat.Price(price.AmountWithDiscount));
            builder.CloseElement();
            if (price.Amount > price.AmountWithDiscount)
            {
                builder.OpenElement(8, "span");
                builder.AddAttribute(9, "class", "product-card__price-old");
                builder.AddContent(10, ShopFormat.Price(price.Amount));
                builder.CloseElement();
            }
        }
        builder.CloseElement();
    }

    private void BuyButton(RenderTreeBuilder builder, string offerId, bool locked)
    {
        builder.OpenElement(0, "button");
        builder.AddAttribute(1, "class", "button btn-grid-overlay button--gold button--md xs-token__buy");
        builder.AddAttribute(2, "disabled", locked);
        builder.AddAttribute(3, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnBuy.InvokeAsync(offerId)));
        builder.OpenElement(4, "span");
        builder.AddAttribute(5, "class", "button__content");
        builder.OpenElement(6, "span");
        builder.AddAttribute(7, "class", "button__label");
        builder.OpenElement(8, "div");
        builder.AddAttribute(9, "class", "flex gap-1 items-center");
        builder.AddMarkupContent(
            10,
            "<img class=\"textures-icon mb-[7px]\" src=\"/ExpansionStore.Server/shop/ExpansionsHub_MainButtons_Icon_1.png\" alt=\"\">"
        );
        builder.OpenElement(11, "span");
        builder.AddAttribute(12, "class", "catalog-item-purchase__button-label");
        builder.AddContent(13, Store.Localise("features.purchase.buttons.buy", Language));
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "xs-tokens");
        foreach (string kind in TokenOffers.Kinds)
        {
            List<TokenPack> packs = ShownPacks(kind);
            if (packs.Count == 0)
            {
                continue;
            }

            TokenPack picked = PickedPack(kind, packs);
            ShopBlock block = FindBlock(picked)!;
            string offerId = TokenOffers.OfferIdFor(picked);
            Prices.TryGetValue(offerId, out ShopPrice? price);
            builder.OpenElement(2, "div");
            builder.SetKey(kind);
            builder.AddAttribute(3, "class", "xs-token");
            builder.OpenRegion(4);
            Head(
                builder,
                kind,
                offerId + "icon",
                TokenOffers.ShortName(kind),
                Store.Localise(block.SubtitleKey, Language),
                Store.Localise("offer." + offerId + ".description", Language)
            );
            builder.CloseRegion();
            builder.OpenRegion(5);
            PackButtons(builder, packs, picked);
            builder.CloseRegion();
            builder.OpenRegion(6);
            PriceRow(builder, block, price);
            builder.CloseRegion();
            builder.OpenRegion(7);
            BuyButton(builder, offerId, price == null);
            builder.CloseRegion();
            builder.CloseElement();
        }

        HashSet<string> shownTokens = new HashSet<string>();
        foreach (ShopBlock block in Blocks)
        {
            string offerId = block.OfferId.ToString();
            OfferGrant? grant = Catalog.GetGrant(offerId);
            if (grant == null || grant.Tokens.Count != 1)
            {
                continue;
            }

            foreach ((string tokenId, int count) in grant.Tokens)
            {
                TokenKind? kind = Api.FindToken(tokenId);
                if (kind == null || count <= 0)
                {
                    continue;
                }

                shownTokens.Add(kind.Id);
                Prices.TryGetValue(offerId, out ShopPrice? price);
                builder.OpenElement(11, "div");
                builder.SetKey(offerId);
                builder.AddAttribute(12, "class", "xs-token");
                builder.OpenRegion(13);
                Head(
                    builder,
                    kind.Id,
                    File.Exists(kind.Icon) ? TokenOffers.PictureFor(kind.Id) : "",
                    Store.Localise(block.NameKey, Language),
                    kind.Description,
                    count + " × " + kind.Name
                );
                builder.CloseRegion();
                builder.OpenRegion(14);
                PriceRow(builder, block, price);
                builder.CloseRegion();
                builder.OpenRegion(15);
                BuyButton(builder, offerId, price == null);
                builder.CloseRegion();
                builder.CloseElement();
            }
        }

        foreach (TokenKind own in Api.GetTokenKinds())
        {
            if (shownTokens.Contains(own.Id))
            {
                continue;
            }

            builder.OpenElement(8, "div");
            builder.SetKey(own.Id);
            builder.AddAttribute(9, "class", "xs-token xs-token--own");
            builder.OpenRegion(10);
            Head(builder, own.Id, File.Exists(own.Icon) ? TokenOffers.PictureFor(own.Id) : "", own.Name, own.Description, "");
            builder.CloseRegion();
            builder.CloseElement();
        }
        builder.CloseElement();
    }
}
