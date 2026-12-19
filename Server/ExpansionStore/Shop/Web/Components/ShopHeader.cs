using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace ExpansionStore.Server.Shop.Web.Components;

public class ShopHeader : ComponentBase
{
    [Parameter]
    public int Balance { get; set; }

    [Parameter]
    public EventCallback OnBalanceClick { get; set; }

    [Inject]
    private IJSRuntime JS { get; set; }

    private async Task Exit()
    {
        await JS.InvokeVoidAsync("shopExit");
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "main-header the-header__global-header main-layout__global-header");
        builder.AddMarkupContent(
            2,
            "<div class=\"main-header__left\">"
                + "<button class=\"tab btn-grid-overlay tab--active\">"
                + "<span class=\"tab__content\">"
                + "<span class=\"tab__icon-container\">"
                + "<img class=\"textures-icon tab__icon\" src=\"/ExpansionStore.Server/shop/ExpansionsHub_MainTab_Store_Icon_2.png\" alt>"
                + "</span>\n"
                + "                <span class=\"tab__label\">Store</span>"
                + "</span>"
                + "</button>"
                + "</div>\n\n    "
        );
        builder.AddMarkupContent(3, "<div class=\"main-header__title\">Expansion Hub</div>\n\n    ");
        builder.OpenElement(4, "div");
        builder.AddAttribute(5, "class", "main-header__actions");
        builder.OpenElement(6, "div");
        builder.AddAttribute(7, "class", "the-header__balance");
        builder.OpenElement(8, "div");
        builder.AddAttribute(9, "class", "user-balance");
        builder.AddAttribute(25, "title", "Exchange TarCoins");
        builder.AddAttribute(26, "onclick", OnBalanceClick);
        builder.AddMarkupContent(
            10,
            "<div class=\"texture user-balance__bg\" style=\"background-image: url(/ExpansionStore.Server/shop/ExpansionsHub_Currency_Log_Background.png); background-size: cover; background-position: center center; background-repeat: no-repeat;\">"
                + "</div>\n                "
        );
        builder.OpenElement(11, "div");
        builder.AddAttribute(12, "class", "user-balance__panel");
        builder.AddMarkupContent(
            13,
            "<div class=\"user-balance__art\">"
                + "<img class=\"textures-icon\" src=\"/ExpansionStore.Server/shop/ExpansionsHub_Currency_TC_Icon_2.png\" alt=\"TarCoins\" width=\"32\" height=\"32\">"
                + "</div>\n                    "
        );
        builder.OpenElement(14, "div");
        builder.AddAttribute(15, "class", "user-balance__value");
        builder.AddContent(16, ShopFormat.Price(Balance));
        builder.CloseElement();
        builder.AddMarkupContent(17, "\n                    <div class=\"user-balance__log\"></div>");
        builder.CloseElement();
        builder.AddMarkupContent(27, "<div class=\"user-balance__glow\"></div>");
        builder.CloseElement();
        builder.CloseElement();
        builder.AddMarkupContent(18, "\n\n        ");
        builder.OpenElement(19, "div");
        builder.AddAttribute(20, "class", "main-header__logout");
        builder.OpenElement(21, "button");
        builder.AddAttribute(22, "class", "btn btn--secondary btn--size--med main-header__exit");
        builder.AddAttribute(23, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Exit));
        builder.AddMarkupContent(
            24,
            "<span class=\"btn-text\">Exit</span>\n"
                + "                <div class=\"texture btn-texture\" style=\"background-image: url(/ExpansionStore.Server/shop/ExpansionsHub_MainButton_172_Background_1.png);\">"
                + "</div>"
        );
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
    }
}
