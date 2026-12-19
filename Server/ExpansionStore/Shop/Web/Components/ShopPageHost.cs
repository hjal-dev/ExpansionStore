using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace ExpansionStore.Server.Shop.Web.Components;

public class ShopPageHost : ComponentBase
{
    [Parameter]
    public RenderFragment? HeaderContent { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "main-layout__main catalog-shell__page-host");
        builder.AddContent(2, HeaderContent);
        builder.AddMarkupContent(3, "\n\n    ");
        builder.OpenElement(4, "main");
        builder.AddAttribute(5, "class", "loader-container main-page__content");
        builder.OpenElement(6, "div");
        builder.AddAttribute(7, "class", "main-page");
        builder.OpenElement(8, "div");
        builder.AddAttribute(9, "class", "panel-with-overlay");
        builder.AddMarkupContent(10, "<div class=\"panel-bg-with-grid\"></div>\n                ");
        builder.OpenElement(11, "div");
        builder.AddAttribute(12, "class", "panel-with-overlay__scroll");
        builder.AddContent(13, ChildContent);
        builder.CloseElement();
        builder.AddMarkupContent(14, "\n\n                <div class=\"common__vignette\"></div>");
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
    }
}
