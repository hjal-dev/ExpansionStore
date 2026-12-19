using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace ExpansionStore.Server.Shop.Web.Components;

public class ProductCard : ComponentBase
{
    [CascadingParameter(Name = "ShopLanguage")]
    public string Language { get; set; } = "en";

    [Parameter]
    [EditorRequired]
    public required ShopBlock Block { get; set; }

    [Parameter]
    public ShopPrice? Price { get; set; }

    [Parameter]
    public string? Token { get; set; }

    [Parameter]
    public bool CanBuy { get; set; }

    [Parameter]
    public bool Purchased { get; set; }

    [Parameter]
    public EventCallback<string> OnBuy { get; set; }

    [Inject]
    private TarcoinStoreService TarcoinStoreService { get; set; }

    [Inject]
    private ItemGrid ItemGrid { get; set; } = null!;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "article");
        builder.AddAttribute(1, "class", "product-card" + (Purchased ? " product-card--purchased" : ""));
        builder.OpenElement(2, "a");
        builder.AddAttribute(3, "class", "cursor-pointer");
        builder.AddAttribute(4, "href", $"/shop/{Token}/catalog-item/{Block.OfferId}?code={Language}");
        string grid = ItemGrid.CardHtml(Block.OfferId.ToString());
        if (grid.Length > 0)
        {
            builder.AddMarkupContent(500, "<div class=\"product-card-carousel xs-grid-back\">" + grid + "</div>");
        }
        else if (Block.Images.Count > 0)
        {
            builder.OpenElement(5, "div");
            builder.AddAttribute(6, "class", "product-card-carousel");
            builder.OpenElement(7, "div");
            builder.AddAttribute(8, "class", "product-card-carousel__track product-card-carousel__track--vertical");
            builder.OpenElement(9, "img");
            builder.AddAttribute(10, "class", "product-card-carousel__slide");
            builder.AddAttribute(11, "src", Block.Images[0]);
            builder.AddAttribute(12, "alt");
            builder.AddAttribute(13, "loading", "lazy");
            if (!string.IsNullOrEmpty(Block.MovingImage))
            {
                builder.AddAttribute(501, "data-moving", Block.MovingImage);
                builder.AddAttribute(502, "data-still", Block.Images[0]);
                builder.AddAttribute(503, "data-moving-mode", Block.MovingMode == "loop" ? "loop" : "hover");
            }
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.AddMarkupContent(
            14,
            "\n\n        <div class=\"product-card__overlay\"></div>\n        <div class=\"product-card__vignette\"></div>\n\n        "
        );
        builder.OpenElement(15, "header");
        builder.AddAttribute(16, "class", "product-card__top");
        builder.OpenElement(17, "div");
        builder.AddAttribute(18, "class", "product-tags product-card__tags");
        foreach (string item in Block.Tags.Where((string tag) => ShopFormat.TagTexture(tag) != null))
        {
            builder.OpenElement(19, "img");
            builder.AddAttribute(20, "class", "product-tags__item");
            builder.AddAttribute(21, "src", ShopFormat.TagTexture(item));
            builder.AddAttribute(22, "alt", item);
            builder.AddAttribute(23, "draggable", "false");
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.AddMarkupContent(24, "\n            ");
        builder.AddMarkupContent(
            25,
            "<div class=\"product-card__platforms !hidden\">"
                + "<span class=\"product-card__platform-badge product-card__platform-badge--active\">EFT</span>"
                + "</div>"
        );
        builder.CloseElement();
        builder.AddMarkupContent(26, "\n\n        ");
        builder.OpenElement(27, "footer");
        builder.AddAttribute(28, "class", "product-card__bottom");
        string text = TarcoinStoreService.Localise(Block.AdditionalSubtitleLabelKey, Language);
        string text2 = TarcoinStoreService.Localise(Block.AdditionalSubtitleKey, Language);
        builder.OpenElement(29, "div");
        builder.AddAttribute(30, "class", "product-card__info" + (Purchased ? "" : " product-card__info-hover"));
        builder.OpenElement(31, "h3");
        builder.AddAttribute(32, "class", "product-card__title");
        builder.AddContent(33, TarcoinStoreService.Localise(Block.NameKey, Language));
        builder.CloseElement();
        builder.AddMarkupContent(34, "\n\n                ");
        builder.OpenElement(35, "div");
        builder.AddAttribute(36, "class", "product-card__subtitle-row");
        builder.OpenElement(37, "h3");
        builder.AddAttribute(38, "class", "product-card__subtitle");
        builder.AddContent(39, TarcoinStoreService.Localise(Block.SubtitleKey, Language));
        builder.CloseElement();
        if (!string.IsNullOrWhiteSpace(text2))
        {
            builder.OpenElement(40, "span");
            builder.AddAttribute(41, "class", "product-card__additional-subtitle product-card__additional-subtitle-desc");
            builder.AddContent(42, text2);
            builder.CloseElement();
        }
        builder.CloseElement();
        if (!string.IsNullOrWhiteSpace(text))
        {
            builder.OpenElement(43, "div");
            builder.AddAttribute(44, "class", "ticket-wrapper min-w-0 max-w-full tracking-[1px]");
            builder.OpenElement(45, "div");
            builder.AddAttribute(46, "class", "ticket ticket-bonus");
            builder.OpenElement(47, "div");
            builder.AddAttribute(48, "class", "ticket-body");
            builder.AddContent(49, text);
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
        }
        builder.OpenElement(50, "div");
        builder.AddAttribute(51, "class", "product-card__price-row");
        if (Purchased)
        {
            builder.AddMarkupContent(52, "<span class=\"product-card__received\">Received</span>");
        }
        else if (!ShopFormat.IsTarcoinPriced(Block))
        {
            builder.OpenElement(53, "span");
            builder.AddAttribute(54, "class", "product-card__price-check");
            builder.AddContent(55, TarcoinStoreService.Localise($"custom.{Block.OfferId}.priceCaption", Language));
            builder.CloseElement();
        }
        else if ((object)Price == null)
        {
            builder.AddMarkupContent(56, "<span class=\"product-card__received\">Unavailable</span>");
        }
        else
        {
            builder.AddMarkupContent(
                57,
                "<span class=\"product-card__currency\">"
                    + "<img class=\"textures-icon\" src=\"/ExpansionStore.Server/shop/ExpansionsHub_Currency_TC_Icon_1.png\" alt>"
                    + "</span>\n                        "
            );
            builder.OpenElement(58, "span");
            builder.AddAttribute(59, "class", "product-card__price-current");
            builder.AddContent(60, ShopFormat.Price(Price.AmountWithDiscount));
            builder.CloseElement();
            int? num = ShopFormat.DiscountPercent(Price);
            if (num.HasValue)
            {
                int valueOrDefault = num.GetValueOrDefault();
                if (Price.AmountWithDiscount > 0)
                {
                    builder.OpenElement(61, "span");
                    builder.AddAttribute(62, "class", "product-card__price-old");
                    builder.AddContent(63, ShopFormat.Price(Price.Amount));
                    builder.CloseElement();
                    builder.AddMarkupContent(64, "\n                            ");
                    builder.OpenElement(65, "div");
                    builder.AddAttribute(66, "class", "ticket-wrapper tracking-[2px]");
                    builder.OpenElement(67, "div");
                    builder.AddAttribute(68, "class", "ticket " + (ShopFormat.IsFree(Block.Tags) ? "ticket-free" : "ticket-sale"));
                    builder.OpenElement(69, "div");
                    builder.AddAttribute(70, "class", "ticket-body");
                    builder.AddContent(71, "-");
                    builder.AddContent(72, valueOrDefault);
                    builder.AddContent(73, "%");
                    builder.CloseElement();
                    builder.CloseElement();
                    builder.CloseElement();
                }
            }
        }
        builder.CloseElement();
        builder.CloseElement();
        if (Block.ItemsCount > 1)
        {
            builder.OpenElement(74, "div");
            builder.AddAttribute(75, "class", "product-card__quantity");
            builder.OpenElement(76, "span");
            builder.AddAttribute(77, "class", "product-card__quantity-value");
            builder.AddContent(78, ShopFormat.Quantity(Block.ItemsCount));
            builder.CloseElement();
            builder.AddMarkupContent(79, "\n                    ");
            builder.AddMarkupContent(
                80,
                "<span class=\"product-card__quantity-icon\" aria-hidden=\"true\">"
                    + "<img class=\"textures-icon\" src=\"/ExpansionStore.Server/shop/ExpansionsHub_Box_Icon.png\" alt>"
                    + "</span>"
            );
            builder.CloseElement();
        }
        builder.CloseElement();
        if (Purchased)
        {
            builder.AddMarkupContent(
                81,
                "<div class=\"product-card-purchased__vignette\">"
                    + "</div>\n"
                    + "            <div class=\"product-card-purchased__striped-lines\">"
                    + "</div>\n            "
            );
            builder.AddMarkupContent(
                82,
                "<div class=\"product-card-purchased__logo\">"
                    + "<img class=\"textures-icon h-[110px] w-[90px]\" src=\"/ExpansionStore.Server/shop/ExpansionsHub_Anim_Banner_2.png\" alt>"
                    + "</div>"
            );
        }
        if (!Purchased)
        {
            builder.OpenElement(83, "div");
            builder.AddAttribute(84, "class", "product-card__actions");
            if (ShopFormat.IsTarcoinPriced(Block))
            {
                builder.OpenElement(85, "div");
                builder.AddAttribute(86, "class", "purchase-single-button purchase-showcase-button !w-[120px]");
                builder.OpenElement(87, "button");
                builder.AddAttribute(88, "class", "button btn-grid-overlay button--gold button--md !w-full !h-full");
                builder.AddAttribute(89, "disabled", (object)Price == null);
                builder.AddAttribute(
                    90,
                    "onclick",
                    EventCallback.Factory.Create<MouseEventArgs>(this, () => OnBuy.InvokeAsync(Block.OfferId.ToString()))
                );
                builder.AddMarkupContent(
                    91,
                    "<span class=\"button__content\">"
                        + "<span class=\"button__label\">"
                        + "<img class=\"textures-icon purchase-showcase-button__icon\" src=\"/ExpansionStore.Server/shop/ExpansionsHub_MainButtons_Icon_1.png\" alt>"
                        + "</span>"
                        + "</span>"
                );
                builder.CloseElement();
                builder.CloseElement();
            }
            else
            {
                builder.AddMarkupContent(
                    92,
                    "<button class=\"button btn-grid-overlay button--gold button--md !w-[120px]\" disabled>"
                        + "<span class=\"button__content\">"
                        + "<span class=\"button__label\">"
                        + "<img class=\"textures-icon showcase-product-card__actions-icon\" src=\"/ExpansionStore.Server/shop/ExpansionsHub_MainButtons_Icon_1.png\" alt>"
                        + "</span>"
                        + "</span>"
                        + "</button>"
                );
            }
            builder.CloseElement();
        }
        builder.CloseElement();
    }
}
