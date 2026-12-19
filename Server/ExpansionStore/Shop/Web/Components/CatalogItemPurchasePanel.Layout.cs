using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace ExpansionStore.Server.Shop.Web.Components;

public partial class CatalogItemPurchasePanel
{
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "catalog-item-page");
        builder.OpenElement(2, "div");
        builder.AddAttribute(3, "class", "catalog-item-page__body");
        builder.OpenElement(4, "div");
        builder.AddAttribute(5, "class", "catalog-item-page__content");
        builder.OpenElement(6, "div");
        builder.AddAttribute(7, "class", "product-tags catalog-item-page__tags pl-[13px]");
        foreach (string item in Block.Tags.Where((string tag) => ShopFormat.TagTexture(tag) != null))
        {
            builder.OpenElement(8, "img");
            builder.AddAttribute(9, "class", "product-tags__item");
            builder.AddAttribute(10, "src", ShopFormat.TagTexture(item));
            builder.AddAttribute(11, "alt", item);
            builder.AddAttribute(12, "draggable", "false");
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.AddMarkupContent(13, "\n\n            ");
        builder.OpenElement(14, "div");
        builder.AddAttribute(15, "class", "catalog-item-page__gallery");
        string grid = ItemGrid.PageHtml(Block.OfferId.ToString());
        if (grid.Length > 0)
        {
            builder.AddMarkupContent(500, "<div class=\"xs-grid-page xs-grid-back\">" + grid + "</div>");
        }
        else
        {
            builder.OpenComponent<ProductGallery>(16);
            builder.AddComponentParameter(17, "Images", RuntimeHelpers.TypeCheck(GalleryImages()));
            builder.SetKey(Block.OfferId);
            builder.CloseComponent();
        }
        if (grid.Length == 0 && Offer?.ProductTint != "off")
        {
            builder.AddMarkupContent(
                18,
                Offer?.ProductTint == "light"
                    ? "<div class=\"catalog-item-page__gallery__bg-mask catalog-item-page__gallery__bg-mask--light\"></div>"
                    : "<div class=\"catalog-item-page__gallery__bg-mask\"></div>"
            );
        }
        builder.CloseElement();
        builder.AddMarkupContent(19, "\n\n            <div class=\"common__vignette\"></div>\n\n            ");
        builder.OpenElement(20, "div");
        builder.AddAttribute(21, "class", "catalog-item-page__details");
        builder.OpenElement(22, "div");
        builder.AddAttribute(23, "class", "catalog-item-summary");
        builder.OpenElement(24, "div");
        builder.AddAttribute(25, "class", "catalog-item-summary__meta");
        if (!string.IsNullOrEmpty(Category))
        {
            builder.OpenElement(26, "span");
            builder.AddContent(27, "Category: ");
            builder.AddContent(28, Category);
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.AddMarkupContent(29, "\n                    ");
        builder.OpenElement(30, "h2");
        builder.AddAttribute(31, "class", "catalog-item-summary__title");
        builder.AddContent(32, TarcoinStoreService.Localise(Block.NameKey, Language));
        builder.CloseElement();
        builder.CloseElement();
        string text = (
            ((object)Offer != null && !string.IsNullOrEmpty(Offer.DescriptionKey))
                ? TarcoinStoreService.Localise(Offer.DescriptionKey, Language)
                : TarcoinStoreService.Localise(Block.SubtitleKey, Language)
        );
        List<string> list = (from line in (text ?? string.Empty).Split('\n') select line.Trim()).ToList();
        builder.OpenElement(33, "div");
        builder.AddAttribute(34, "class", "catalog-item-description");
        builder.OpenElement(35, "p");
        builder.AddAttribute(36, "class", "catalog-item-description__text");
        foreach (string item2 in list)
        {
            builder.AddContent(37, item2);
            builder.AddMarkupContent(38, "<br>");
        }
        builder.CloseElement();
        builder.CloseElement();
        builder.AddMarkupContent(380, TraderUnlockList());
        List<ShopRelatedOffer> list2 = Contents();
        ShopOffer? offer = Offer;
        List<ShopRelatedOffer> list3 = (
            ((object)offer != null && offer.ShowRelatedOffers) ? Offer.RelatedOffers : new List<ShopRelatedOffer>()
        );
        bool flag = list3.Count > 0 && (_linkedTab || list2.Count == 0);
        List<ShopRelatedOffer> list4 = (flag ? list3 : list2);
        if (list4.Count > 0)
        {
            builder.OpenElement(39, "div");
            builder.AddAttribute(40, "class", "catalog-item-composition");
            builder.OpenElement(41, "div");
            builder.AddAttribute(42, "class", "s-tab-view");
            builder.AddAttribute(43, "style", "--tab-columns: 2;");
            builder.OpenElement(44, "div");
            builder.AddAttribute(45, "class", "s-tab-view__nav");
            builder.OpenElement(46, "button");
            builder.AddAttribute(47, "class", "s-tab-view__tab " + TabState(list2.Count, !flag));
            builder.AddAttribute(
                48,
                "onclick",
                EventCallback.Factory.Create<MouseEventArgs>(
                    (object)this,
                    (Action)
                        delegate
                        {
                            _linkedTab = false;
                        }
                )
            );
            builder.OpenElement(49, "span");
            builder.AddAttribute(50, "class", "s-tab-view__tab-content");
            builder.OpenElement(51, "div");
            builder.AddAttribute(52, "class", "textures-icon textures-icon--tinted s-tab-view__tab-icon");
            builder.AddAttribute(53, "style", TintedIcon("ExpansionsHub_Offers_Icon.png"));
            builder.CloseElement();
            builder.AddMarkupContent(54, "\n                                        ");
            builder.AddMarkupContent(
                55,
                "<span class=\"s-tab-view__tab-header\">Edition contents</span>\n                                        "
            );
            builder.OpenElement(56, "span");
            builder.AddAttribute(57, "class", "s-tab-view__tab-badge");
            builder.AddContent(58, "(");
            builder.AddContent(59, list2.Count);
            builder.AddContent(60, ")");
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
            builder.AddMarkupContent(61, "\n                                ");
            builder.OpenElement(62, "button");
            builder.AddAttribute(63, "class", "s-tab-view__tab " + TabState(list3.Count, flag));
            builder.AddAttribute(
                64,
                "onclick",
                EventCallback.Factory.Create<MouseEventArgs>(
                    (object)this,
                    (Action)
                        delegate
                        {
                            _linkedTab = true;
                        }
                )
            );
            builder.OpenElement(65, "span");
            builder.AddAttribute(66, "class", "s-tab-view__tab-content");
            builder.OpenElement(67, "div");
            builder.AddAttribute(68, "class", "textures-icon textures-icon--tinted s-tab-view__tab-icon");
            builder.AddAttribute(69, "style", TintedIcon("ExpansionsHub_Offers_Icon.png"));
            builder.CloseElement();
            builder.AddMarkupContent(70, "\n                                        ");
            builder.AddMarkupContent(
                71,
                "<span class=\"s-tab-view__tab-header\">Linked bundles</span>\n                                        "
            );
            builder.OpenElement(72, "span");
            builder.AddAttribute(73, "class", "s-tab-view__tab-badge");
            builder.AddContent(74, "(");
            builder.AddContent(75, list3.Count);
            builder.AddContent(76, ")");
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
            builder.AddMarkupContent(77, "\n\n                            ");
            builder.OpenElement(78, "div");
            builder.AddAttribute(79, "class", "s-tab-view__panels");
            builder.OpenElement(80, "div");
            builder.AddAttribute(81, "class", "s-tab-panel catalog-item-composition__bundle-carousel");
            builder.OpenElement(82, "div");
            builder.AddAttribute(83, "class", "product-horizontal-carousel");
            builder.OpenElement(84, "button");
            builder.AddAttribute(85, "class", "product-horizontal-carousel__arrow");
            builder.AddAttribute(86, "disabled");
            builder.AddAttribute(87, "aria-label", "Scroll left");
            builder.OpenElement(88, "div");
            builder.AddAttribute(89, "class", "textures-icon textures-icon--tinted w-[16px] h-[28px] rotate-180");
            builder.AddAttribute(90, "style", TintedIcon("ExpansionsHub_Arrow.png", "rgb(88, 93, 96)"));
            builder.CloseElement();
            builder.CloseElement();
            builder.AddMarkupContent(91, "\n                                    ");
            builder.OpenElement(92, "div");
            builder.AddAttribute(93, "class", "product-horizontal-carousel__viewport");
            builder.AddMarkupContent(
                94,
                "<div class=\"product-horizontal-carousel__fade-left\">"
                    + "</div>\n"
                    + "                                        <div class=\"product-horizontal-carousel__fade-right\">"
                    + "</div>\n                                        "
            );
            builder.OpenElement(95, "div");
            builder.AddAttribute(96, "class", "product-horizontal-carousel__track");
            foreach (var (shopRelatedOffer, num) in list4.Select((ShopRelatedOffer part, int index) => (part: part, index: index)))
            {
                builder.OpenElement(97, "div");
                builder.AddAttribute(98, "class", "product-horizontal-carousel__slide product-horizontal-carousel__slide--square");
                bool flag2 = PurchasedOffers?.Contains(shopRelatedOffer.Id.ToString()) ?? false;
                builder.OpenElement(99, "a");
                builder.AddAttribute(
                    100,
                    "class",
                    "product-horizontal-carousel__media" + (flag2 ? " product-horizontal-carousel__media--purchased" : "")
                );
                builder.AddAttribute(101, "href", $"/shop/{Token}/catalog-item/{shopRelatedOffer.Id}?code={Language}");
                builder.OpenElement(102, "div");
                builder.AddAttribute(103, "class", "product-horizontal-carousel__counter");
                builder.AddContent(104, num + 1);
                builder.CloseElement();
                builder.AddMarkupContent(105, "\n                                                        ");
                builder.OpenElement(106, "img");
                builder.AddAttribute(107, "class", "product-horizontal-carousel__image");
                builder.AddAttribute(108, "src", shopRelatedOffer.Images.FirstOrDefault()?.Url);
                builder.AddAttribute(109, "alt");
                builder.CloseElement();
                if (flag2)
                {
                    builder.AddMarkupContent(
                        110,
                        "<div class=\"product-horizontal-carousel__media-purchased__vignette\">"
                            + "</div>\n"
                            + "                                                            <div class=\"product-horizontal-carousel__media-purchased__striped-lines\">"
                            + "</div>\n                                                            "
                    );
                    builder.AddMarkupContent(
                        111,
                        "<div class=\"product-horizontal-carousel__media-purchased__logo\">"
                            + "<img class=\"textures-icon h-[110px] w-[90px]\" src=\"/ExpansionStore.Server/shop/ExpansionsHub_Anim_Banner_2.png\" alt>"
                            + "</div>"
                    );
                }
                builder.OpenElement(112, "div");
                builder.AddAttribute(113, "class", "product-horizontal-carousel__meta");
                builder.OpenElement(114, "div");
                builder.AddAttribute(115, "class", "product-horizontal-carousel__name");
                builder.AddContent(116, TarcoinStoreService.Localise(shopRelatedOffer.NameKey, Language));
                builder.CloseElement();
                builder.AddMarkupContent(117, "\n                                                            ");
                builder.OpenElement(118, "div");
                builder.AddAttribute(119, "class", "product-horizontal-carousel__description");
                builder.AddContent(120, TarcoinStoreService.Localise(shopRelatedOffer.DescriptionKey, Language));
                builder.CloseElement();
                builder.CloseElement();
                builder.AddMarkupContent(121, "\n\n                                                        ");
                builder.OpenElement(122, "div");
                builder.AddAttribute(123, "class", "product-horizontal-carousel__overlay");
                builder.OpenElement(124, "div");
                builder.AddAttribute(125, "class", "product-horizontal-carousel__cta");
                builder.OpenElement(126, "div");
                builder.AddAttribute(127, "class", "textures-icon textures-icon--tinted product-horizontal-carousel__cta-icon");
                builder.AddAttribute(128, "style", TintedIcon("ExpansionsHub_Links_MoveTo_Icon.png"));
                builder.CloseElement();
                builder.AddMarkupContent(129, "\n                                                                ");
                builder.AddMarkupContent(130, "<span>Visit</span>");
                builder.CloseElement();
                builder.CloseElement();
                builder.CloseElement();
                builder.CloseElement();
            }
            builder.CloseElement();
            builder.CloseElement();
            builder.AddMarkupContent(131, "\n                                    ");
            builder.OpenElement(132, "button");
            builder.AddAttribute(133, "class", "product-horizontal-carousel__arrow");
            builder.AddAttribute(134, "aria-label", "Scroll right");
            builder.OpenElement(135, "div");
            builder.AddAttribute(136, "class", "textures-icon textures-icon--tinted w-[16px] h-[28px]");
            builder.AddAttribute(137, "style", TintedIcon("ExpansionsHub_Arrow.png", "rgb(88, 93, 96)"));
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
        }
        builder.OpenElement(138, "div");
        builder.AddAttribute(139, "class", "catalog-item-purchase");
        if (Purchased)
        {
            builder.OpenElement(140, "div");
            builder.AddAttribute(141, "class", "catalog-item-purchase__purchased-block");
            builder.AddMarkupContent(
                142,
                "<div class=\"texture absolute inset-0\" style=\"background-image: url(/ExpansionStore.Server/shop/ExpansionsHub_PriceTag_Background_Received.png); background-size: cover; background-repeat: no-repeat;\">"
                    + "</div>\n                        "
            );
            builder.OpenElement(143, "span");
            builder.AddAttribute(144, "class", "catalog-item-purchase__received");
            builder.AddContent(145, TarcoinStoreService.Localise("common.status.received", Language));
            builder.CloseElement();
            builder.CloseElement();
        }
        else
        {
            bool flag3 = ShopFormat.IsFree(Block.Tags);
            int? num2 = ShopFormat.DiscountPercent(Price);
            bool flag4 = num2.HasValue && Price.AmountWithDiscount > 0;
            string text2 = (flag3 ? "Free" : (flag4 ? "Sale" : "Default"));
            builder.OpenElement(146, "div");
            builder.AddAttribute(147, "class", "catalog-item-purchase__content");
            builder.OpenElement(148, "div");
            builder.AddAttribute(149, "class", "texture !absolute inset-0");
            builder.AddAttribute(
                150,
                "style",
                "background-image: url(/ExpansionStore.Server/shop/ExpansionsHub_PriceTag_Background_"
                    + text2
                    + ".png); background-size: cover; background-repeat: no-repeat;"
            );
            builder.CloseElement();
            builder.AddMarkupContent(151, "\n\n                        ");
            builder.OpenElement(152, "div");
            builder.AddAttribute(153, "class", "catalog-item-purchase__quantity-grid " + (Block.Countable ? null : "invisible"));
            builder.AddMarkupContent(154, "<span></span>\n                            ");
            builder.OpenElement(155, "span");
            builder.AddContent(156, TarcoinStoreService.Localise("common.labels.quantity", Language));
            builder.AddContent(157, ":");
            builder.CloseElement();
            builder.AddMarkupContent(158, "\n                            ");
            builder.OpenElement(159, "span");
            builder.AddAttribute(160, "class", "font-bold");
            builder.AddContent(161, Count);
            builder.CloseElement();
            builder.CloseElement();
            builder.AddMarkupContent(162, "\n\n                        ");
            builder.OpenElement(163, "div");
            builder.AddAttribute(164, "class", "catalog-item-purchase__price-row");
            if (!ShopFormat.IsTarcoinPriced(Block))
            {
                builder.OpenElement(165, "span");
                builder.AddAttribute(166, "class", "catalog-item-purchase__price-check");
                builder.AddContent(167, TarcoinStoreService.Localise($"custom.{Block.OfferId}.priceCaption", Language));
                builder.CloseElement();
            }
            else if ((object)Price != null)
            {
                builder.AddMarkupContent(
                    168,
                    "<div class=\"catalog-item-purchase__currency-block\">"
                        + "<span class=\"catalog-item-purchase__currency\">"
                        + "<img class=\"textures-icon h-full\" src=\"/ExpansionStore.Server/shop/ExpansionsHub_Currency_TC_Icon_1.png\" alt>"
                        + "</span>"
                        + "</div>\n                                "
                );
                builder.OpenElement(169, "span");
                builder.AddAttribute(170, "class", "catalog-item-purchase__price");
                builder.AddContent(171, ShopFormat.Price(Price.AmountWithDiscount * Count));
                builder.CloseElement();
                if (flag4)
                {
                    builder.OpenElement(172, "span");
                    builder.AddAttribute(173, "class", "catalog-item-purchase__old-price");
                    builder.AddContent(174, ShopFormat.Price(Price.Amount * Count));
                    builder.CloseElement();
                }
            }
            builder.CloseElement();
            builder.AddMarkupContent(175, "\n\n                        ");
            builder.OpenElement(176, "div");
            builder.AddAttribute(177, "class", "catalog-item-purchase__discount-row");
            if ((flag3 || flag4) && num2.HasValue)
            {
                builder.OpenElement(178, "div");
                builder.AddAttribute(179, "class", "ticket-wrapper");
                builder.OpenElement(180, "div");
                builder.AddAttribute(181, "class", "ticket " + (flag3 ? "ticket-free" : "ticket-sale"));
                builder.OpenElement(182, "div");
                builder.AddAttribute(183, "class", "ticket-body");
                builder.AddContent(184, "-");
                builder.AddContent(185, num2);
                builder.AddContent(186, "%");
                builder.CloseElement();
                builder.CloseElement();
                builder.CloseElement();
            }
            builder.CloseElement();
            builder.CloseElement();
            builder.OpenElement(187, "div");
            builder.AddAttribute(188, "class", "catalog-item-purchase__buy-row " + (Block.Countable ? "pr-[40px]" : "px-[40px]"));
            if (Block.Countable && ShopFormat.IsTarcoinPriced(Block))
            {
                builder.OpenComponent<SCounter>(189);
                builder.AddComponentParameter(190, "Value", RuntimeHelpers.TypeCheck(Count));
                builder.AddComponentParameter(191, "Max", RuntimeHelpers.TypeCheck(999));
                builder.AddComponentParameter(
                    192,
                    "ValueChanged",
                    RuntimeHelpers.TypeCheck(
                        EventCallback.Factory.Create(
                            this,
                            delegate(int value)
                            {
                                Count = value;
                            }
                        )
                    )
                );
                builder.CloseComponent();
            }
            builder.OpenElement(193, "div");
            builder.AddAttribute(194, "class", "purchase-single-button catalog-item-purchase__button");
            builder.OpenElement(195, "button");
            builder.AddAttribute(
                196,
                "class",
                "button btn-grid-overlay " + (flag3 ? "button--purple" : "button--gold") + " button--md !w-full !h-full"
            );
            builder.AddAttribute(197, "disabled", (object)Price == null || !ShopFormat.IsTarcoinPriced(Block));
            builder.AddAttribute(198, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnBuy.InvokeAsync(Count)));
            builder.OpenElement(199, "span");
            builder.AddAttribute(200, "class", "button__content");
            builder.OpenElement(201, "span");
            builder.AddAttribute(202, "class", "button__label");
            builder.OpenElement(203, "div");
            builder.AddAttribute(204, "class", "flex gap-1 items-center");
            builder.OpenElement(205, "img");
            builder.AddAttribute(206, "class", "textures-icon " + (flag3 ? null : "mb-[7px]"));
            builder.AddAttribute(
                207,
                "src",
                "/ExpansionStore.Server/shop/"
                    + (flag3 ? "ExpansionsHub_MainButtons_Icon_Big_4.png" : "ExpansionsHub_MainButtons_Icon_1.png")
            );
            builder.AddAttribute(208, "alt");
            builder.CloseElement();
            builder.AddMarkupContent(209, "\n                                        ");
            builder.OpenElement(210, "span");
            builder.AddAttribute(211, "class", "catalog-item-purchase__button-label");
            builder.AddContent(
                212,
                TarcoinStoreService.Localise(flag3 ? "features.purchase.buttons.get" : "features.purchase.buttons.buy", Language)
            );
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
    }
}
