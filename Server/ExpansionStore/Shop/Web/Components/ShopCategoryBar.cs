using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace ExpansionStore.Server.Shop.Web.Components;

public class ShopCategoryBar : ComponentBase
{
    [Parameter]
    public string? Parent { get; set; }

    [Parameter]
    public string? Title { get; set; }

    [Parameter]
    public string? BackUrl { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "main-layout__item-nav");
        builder.OpenElement(2, "div");
        builder.AddAttribute(3, "class", "main-layout__item-nav__block main-layout__item-nav__block-1");
        builder.OpenElement(4, "div");
        builder.AddAttribute(5, "class", "s-category-header");
        builder.OpenElement(6, "span");
        builder.AddAttribute(7, "class", "s-category-header__secondary");
        if (string.IsNullOrEmpty(Parent))
        {
            builder.OpenElement(8, "span");
            builder.AddAttribute(9, "class", "invisible");
            builder.AddContent(10, Title);
            builder.CloseElement();
        }
        else
        {
            builder.AddContent(11, Parent);
        }
        builder.CloseElement();
        builder.AddMarkupContent(12, "\n            ");
        builder.OpenElement(13, "span");
        builder.AddAttribute(14, "class", "s-category-header__primary");
        builder.AddContent(15, Title);
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
        builder.AddMarkupContent(16, "\n\n    <div class=\"main-layout__item-nav__block main-layout__item-nav__block-2\"></div>\n\n    ");
        builder.OpenElement(17, "div");
        builder.AddAttribute(18, "class", "main-layout__item-nav__block main-layout__item-nav__block-3");
        builder.AddMarkupContent(19, "<div class=\"mr-3\"></div>");
        if (!string.IsNullOrEmpty(BackUrl))
        {
            builder.OpenElement(20, "a");
            builder.AddAttribute(21, "class", "btn btn--secondary btn--size--med catalog-item-nav__back-btn");
            builder.AddAttribute(22, "href", BackUrl);
            builder.AddMarkupContent(
                23,
                "<span class=\"btn-text\">Back</span>\n"
                    + "                <div class=\"texture btn-texture\" style=\"background-image: url(/ExpansionStore.Server/shop/ExpansionsHub_MainButton_172_Background_1.png);\">"
                    + "</div>"
            );
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.CloseElement();
    }
}
