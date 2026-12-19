using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace ExpansionStore.Server.Shop.Web.Components;

public class ProductGallery : ComponentBase
{
    private int _shown;

    private int _selected = -1;

    private int _previewing = -1;

    private bool _visible;

    private bool _video;

    private bool _switching;

    private TaskCompletionSource? _settled;

    [Parameter]
    [EditorRequired]
    public required List<ShopDemonstrationItem> Images { get; set; }

    private ShopDemonstrationItem Current
    {
        get
        {
            if (_shown >= Images.Count)
            {
                return new ShopDemonstrationItem();
            }
            return Images[_shown];
        }
    }

    [Inject]
    private IJSRuntime JS { get; set; }

    protected override void OnInitialized()
    {
        _selected = ((Images.Count <= 0 || !IsImage(Images[0])) ? (-1) : 0);
    }

    private static bool IsImage(ShopDemonstrationItem item)
    {
        return item.Type == "Image";
    }

    private async Task OnThumbClick(int index)
    {
        ShopDemonstrationItem shopDemonstrationItem = Images[index];
        if (IsImage(shopDemonstrationItem))
        {
            await SwitchTo(index);
        }
        else if (!(shopDemonstrationItem.Type != "Sound") && !string.IsNullOrEmpty(shopDemonstrationItem.Sound))
        {
            _previewing = index;
            JS.InvokeVoidAsync("shopPlaySoundPreview", shopDemonstrationItem.Sound).AsTask();
            StateHasChanged();
            await Task.Delay(2000);
            if (_previewing == index)
            {
                _previewing = -1;
                StateHasChanged();
            }
        }
    }

    private void OnImageSettled()
    {
        if (_settled != null)
        {
            _settled.TrySetResult();
        }
        else if (!_switching)
        {
            _visible = true;
        }
    }

    private async Task SwitchTo(int index)
    {
        if (index != _selected && !_switching)
        {
            _switching = true;
            _video = true;
            _visible = false;
            JS.InvokeVoidAsync("shopSound", "OfferViewSwitchClick").AsTask();
            JS.InvokeVoidAsync("shopSound", "OfferViewSwitchAnimationStart").AsTask();
            StateHasChanged();
            await Task.Delay(300);
            _settled = new TaskCompletionSource();
            _shown = index;
            _selected = index;
            StateHasChanged();
            await Task.WhenAny(_settled.Task, Task.Delay(5000));
            _settled = null;
            _video = false;
            StateHasChanged();
            await Task.Delay(32);
            _visible = true;
            StateHasChanged();
            await Task.Delay(300);
            _switching = false;
        }
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "product-gallery");
        builder.OpenElement(2, "div");
        builder.AddAttribute(3, "class", "product-gallery__viewer");
        builder.OpenElement(4, "img");
        builder.AddAttribute(5, "class", "product-gallery__main-img " + (_visible ? "product-gallery__main-img--visible" : null));
        builder.AddAttribute(6, "src", Current.Url ?? Current.ImageUrl);
        builder.AddAttribute(7, "alt", "");
        builder.AddAttribute(8, "draggable", "false");
        builder.AddAttribute(9, "onload", EventCallback.Factory.Create<ProgressEventArgs>((object)this, (Action)OnImageSettled));
        builder.AddAttribute(
            10,
            "onerror",
            EventCallback.Factory.Create<Microsoft.AspNetCore.Components.Web.ErrorEventArgs>((object)this, (Action)OnImageSettled)
        );
        builder.SetKey(_shown);
        builder.CloseElement();
        if (_video)
        {
            builder.AddMarkupContent(
                11,
                "<video class=\"product-gallery__video\" src=\"/ExpansionStore.Server/shop/Animation_NOISE_BG_EKRAN.webm\" autoplay muted playsinline loop draggable=\"false\">"
                    + "</video>"
            );
        }
        if (Images.Count > 1 || (Images.Count == 1 && !IsImage(Images[0])))
        {
            builder.OpenElement(12, "div");
            builder.AddAttribute(13, "class", "product-gallery__thumbs");
            for (int i = 0; i < Images.Count; i++)
            {
                int target = i;
                bool flag = _selected == target || _previewing == target;
                builder.OpenElement(14, "div");
                builder.AddAttribute(15, "class", "product-gallery__thumb " + (flag ? "product-gallery__thumb--active" : null));
                builder.AddAttribute(16, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnThumbClick(target)));
                builder.OpenElement(17, "img");
                builder.AddAttribute(18, "src", Images[target].ThumbUrl);
                builder.AddAttribute(19, "loading", "lazy");
                builder.AddAttribute(20, "class", "w-full h-full object-cover");
                builder.AddAttribute(21, "alt");
                builder.AddAttribute(22, "draggable", "false");
                builder.CloseElement();
                if (Images[target].Type == "Sound")
                {
                    builder.AddMarkupContent(
                        23,
                        "<img class=\"textures-icon product-gallery__thumb__icon\" src=\"/ExpansionStore.Server/shop/ExpansionsHub_Gallery_Icon_Sound.png\" alt draggable=\"false\">"
                    );
                }
                builder.AddMarkupContent(24, "<div class=\"product-gallery__thumb__vignette\"></div>");
                builder.CloseElement();
            }
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.CloseElement();
    }
}
