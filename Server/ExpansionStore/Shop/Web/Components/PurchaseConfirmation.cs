using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace ExpansionStore.Server.Shop.Web.Components;

public class PurchaseConfirmation : ComponentBase, IDisposable
{
    private DotNetObjectReference<PurchaseConfirmation>? _self;

    [CascadingParameter(Name = "ShopLanguage")]
    public string Language { get; set; } = "en";

    [Parameter]
    [EditorRequired]
    public required ShopBlock Block { get; set; }

    [Parameter]
    public ShopPrice? Price { get; set; }

    [Parameter]
    public int Count { get; set; } = 1;

    [Parameter]
    public bool CanBuy { get; set; }

    [Parameter]
    public PurchasePhase Phase { get; set; }

    [Parameter]
    public EventCallback<string> OnConfirm { get; set; }

    [Parameter]
    public EventCallback OnCancel { get; set; }

    [Parameter]
    public EventCallback OnAccepted { get; set; }

    [Parameter]
    public EventCallback OnCountdownComplete { get; set; }

    [Parameter]
    public EventCallback OnWipeEnd { get; set; }

    private bool Revealing
    {
        get
        {
            PurchasePhase phase = Phase;
            return phase == PurchasePhase.Reveal || phase == PurchasePhase.Accepted;
        }
    }

    [Inject]
    private IJSRuntime JS { get; set; }

    [Inject]
    private TarcoinStoreService TarcoinStoreService { get; set; }

    [Inject]
    private ItemGrid ItemGrid { get; set; } = null!;

    private void AddPicture(RenderTreeBuilder builder, int sequence, string cssClass)
    {
        string grid = ItemGrid.PopupHtml(Block.OfferId.ToString());
        if (grid.Length > 0)
        {
            builder.OpenElement(sequence, "div");
            builder.AddAttribute(sequence + 1, "class", cssClass + " xs-grid-back");
            builder.AddMarkupContent(sequence + 2, grid);
            builder.CloseElement();
            return;
        }

        builder.OpenElement(sequence + 3, "img");
        builder.AddAttribute(sequence + 4, "class", cssClass);
        builder.AddAttribute(sequence + 5, "src", Block.PurchasePopupImage ?? Block.Images.FirstOrDefault());
        builder.AddAttribute(sequence + 6, "alt");
        builder.CloseElement();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _self = DotNetObjectReference.Create(this);
            await JS.InvokeVoidAsync("shopPurchaseDialog", _self);
        }
    }

    [JSInvokable]
    public Task CountdownComplete()
    {
        return OnCountdownComplete.InvokeAsync();
    }

    [JSInvokable]
    public Task WipeEnded()
    {
        if (Phase != PurchasePhase.Reveal)
        {
            return Task.CompletedTask;
        }
        return OnWipeEnd.InvokeAsync();
    }

    public void Dispose()
    {
        _self?.Dispose();
    }

    private string Title()
    {
        string text = TarcoinStoreService.Localise(Block.NameKey, Language);
        if (!Block.Countable)
        {
            return text;
        }
        return $"\"{text}\" × {Count}";
    }

    private Task Dismiss()
    {
        if (Phase != PurchasePhase.Confirm)
        {
            return Task.CompletedTask;
        }
        return OnCancel.InvokeAsync();
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "s-dialog");
        builder.OpenElement(2, "div");
        builder.AddAttribute(3, "class", "s-dialog__mask");
        builder.AddAttribute(4, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Dismiss));
        builder.CloseElement();
        builder.AddMarkupContent(5, "\n\n    ");

        builder.OpenElement(6, "div");
        builder.AddAttribute(7, "class", "s-dialog__panel purchase-single-button__dialog-panel");
        builder.OpenElement(8, "div");
        builder.AddAttribute(9, "class", "s-dialog__header");
        builder.OpenElement(10, "div");
        builder.AddAttribute(11, "class", "text-2xl");
        builder.AddContent(
            12,
            TarcoinStoreService.Localise(
                (Phase == PurchasePhase.Confirm) ? "features.purchase.dialog.confirmTitle" : "features.purchase.dialog.transferTitle",
                Language
            )
        );
        builder.CloseElement();
        builder.CloseElement();
        builder.AddMarkupContent(13, "\n\n        ");

        builder.OpenElement(14, "div");
        builder.AddAttribute(15, "class", "s-dialog__content");
        builder.OpenElement(16, "div");
        builder.AddAttribute(17, "class", "purchase-confirm");
        builder.OpenElement(18, "div");
        builder.AddAttribute(19, "class", "purchase-banner");
        builder.OpenElement(20, "div");
        builder.AddAttribute(21, "class", "purchase-banner__inner");
        builder.OpenElement(22, "div");
        builder.AddAttribute(23, "class", "purchase-banner__media");
        AddPicture(builder, 500, "purchase-banner__img purchase-banner__img--color");
        if (Revealing)
        {
            builder.OpenElement(28, "video");
            builder.AddAttribute(29, "class", "purchase-banner__video");
            builder.AddAttribute(30, "src", "/ExpansionStore.Server/shop/Animation_STORE_2pt.webm");
            builder.AddAttribute(31, "preload", "auto");
            builder.AddAttribute(32, "muted");
            builder.AddAttribute(33, "playsinline");
            builder.AddAttribute(34, "onended", EventCallback.Factory.Create<EventArgs>(this, () => OnAccepted.InvokeAsync()));
            builder.AddAttribute(
                35,
                "onerror",
                EventCallback.Factory.Create<Microsoft.AspNetCore.Components.Web.ErrorEventArgs>(this, () => OnAccepted.InvokeAsync())
            );
            builder.CloseElement();
        }
        AddPicture(
            builder,
            510,
            "purchase-banner__img purchase-banner__img--mono " + (Revealing ? "purchase-banner__img--mono--revealing" : null)
        );
        if (Phase == PurchasePhase.Reveal)
        {
            builder.AddMarkupContent(40, "<div class=\"purchase-banner__scanline\"></div>");
        }
        if (Phase != PurchasePhase.Accepted)
        {
            builder.OpenElement(41, "video");
            builder.AddAttribute(
                42,
                "class",
                "purchase-banner__video purchase-banner__img--mono opacity-50 "
                    + (Revealing ? "purchase-banner__img--mono--revealing" : null)
            );
            builder.AddAttribute(43, "src", "/ExpansionStore.Server/shop/Animation_NOISE_BG_EKRAN_animation_2menshecontrst.webm");
            builder.AddAttribute(44, "autoplay");
            builder.AddAttribute(45, "loop");
            builder.AddAttribute(46, "muted");
            builder.AddAttribute(47, "playsinline");
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.AddMarkupContent(
            48,
            "\n\n"
                + "                        <div class=\"texture purchase-banner__vignette\" style=\"background-image: url(/ExpansionStore.Server/shop/ExpansionsHub_Anim_Effects.png); mix-blend-mode: multiply; background-size: cover; background-position: center center; background-repeat: no-repeat;\">"
                + "</div>\n"
                + "                        <div class=\"purchase-banner__scanlines\">"
                + "</div>\n\n                        "
        );

        builder.OpenElement(49, "div");
        builder.AddAttribute(50, "class", "purchase-banner__meta");
        builder.OpenElement(51, "div");
        builder.AddAttribute(52, "class", "purchase-banner__title");
        builder.AddContent(53, Title());
        builder.CloseElement();
        builder.AddMarkupContent(54, "\n                            ");
        builder.OpenElement(55, "div");
        builder.AddAttribute(56, "class", "purchase-banner__subtitle");
        builder.AddContent(57, TarcoinStoreService.Localise(Block.SubtitleKey, Language));
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
        builder.AddMarkupContent(58, "\n\n        ");

        builder.OpenElement(59, "div");
        builder.AddAttribute(60, "class", "s-dialog__footer");
        if (Phase != PurchasePhase.Confirm)
        {
            builder.AddMarkupContent(
                61,
                "<div class=\"purchase-confirm__transfer\">"
                    + "<div class=\"countdown countdown--numeric\">"
                    + "<span class=\"countdown__value\" data-countdown-ms=\"2000\">00:02.000</span>\n"
                    + "                        <div class=\"countdown__glow\">"
                    + "</div>"
                    + "</div>"
                    + "</div>"
            );
        }
        else
        {
            builder.OpenElement(62, "div");
            builder.AddAttribute(63, "class", "purchase-confirm__footer");
            builder.OpenElement(64, "div");
            builder.AddAttribute(65, "class", "purchase-confirm__price-box");
            builder.AddMarkupContent(
                66,
                "<div class=\"texture purchase-confirm__price-box-texture\" style=\"background-image: url(/ExpansionStore.Server/shop/ExpansionsHub_PriceTag_Popup_Background_Default.png);\">"
                    + "</div>\n\n                        "
            );
            builder.OpenElement(67, "div");
            builder.AddAttribute(68, "class", "purchase-confirm__price-box-currency");
            builder.OpenElement(69, "div");
            builder.AddAttribute(70, "class", "purchase-confirm__currency-wrapper");
            builder.OpenElement(71, "div");
            builder.AddAttribute(72, "class", "textures-icon textures-icon--tinted purchase-confirm__currency");
            builder.AddAttribute(
                73,
                "style",
                "mask-image: url(/ExpansionStore.Server/shop/ExpansionsHub_Currency_TC_Icon_1.png); -webkit-mask-image: url(/ExpansionStore.Server/shop/ExpansionsHub_Currency_TC_Icon_1.png); background-color: "
                    + (CanBuy ? "var(--color-text-primary-warm)" : "var(--color-accent-red)")
                    + ";"
            );
            builder.CloseElement();
            builder.CloseElement();
            builder.AddMarkupContent(74, "\n\n                            ");
            builder.OpenElement(75, "div");
            builder.AddAttribute(76, "class", "purchase-confirm__price-value " + (CanBuy ? null : "purchase-confirm__price-value--short"));
            builder.AddContent(77, ((object)Price == null) ? "-" : ShopFormat.Price(Price.AmountWithDiscount * Count));
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
            builder.AddMarkupContent(78, "\n\n                    ");

            builder.OpenElement(79, "div");
            builder.AddAttribute(80, "class", "purchase-confirm__actions");
            builder.OpenElement(81, "button");
            builder.AddAttribute(82, "class", "btn btn--primary btn--size--lg min-w-[220px] " + (CanBuy ? null : "btn--disabled"));
            builder.AddAttribute(83, "disabled", !CanBuy);
            builder.AddAttribute(84, "title", CanBuy ? null : "Not enough TarCoins");
            builder.AddAttribute(
                85,
                "onclick",
                EventCallback.Factory.Create<MouseEventArgs>(this, () => OnConfirm.InvokeAsync(Block.OfferId.ToString()))
            );
            builder.OpenElement(86, "span");
            builder.AddAttribute(87, "class", "btn-text");
            builder.AddContent(88, TarcoinStoreService.Localise("features.purchase.buttons.buy", Language));
            builder.CloseElement();
            builder.AddMarkupContent(
                89,
                "\n"
                    + "                            <div class=\"texture btn-texture\" style=\"background-image: url(/ExpansionStore.Server/shop/ExpansionsHub_MainButton_220_Background_2.png);\">"
                    + "</div>"
            );
            builder.CloseElement();
            builder.AddMarkupContent(90, "\n\n                        ");
            builder.OpenElement(91, "button");
            builder.AddAttribute(92, "class", "btn btn--secondary btn--size--lg min-w-[220px]");
            builder.AddAttribute(93, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnCancel.InvokeAsync()));
            builder.OpenElement(94, "span");
            builder.AddAttribute(95, "class", "btn-text");
            builder.AddContent(96, TarcoinStoreService.Localise("features.purchase.buttons.back", Language));
            builder.CloseElement();
            builder.AddMarkupContent(
                97,
                "\n"
                    + "                            <div class=\"texture btn-texture\" style=\"background-image: url(/ExpansionStore.Server/shop/ExpansionsHub_MainButton_220_Background_1.png);\">"
                    + "</div>"
            );
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
    }
}
