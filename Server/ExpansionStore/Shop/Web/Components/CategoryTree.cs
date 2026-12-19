using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace ExpansionStore.Server.Shop.Web.Components;

public class CategoryTree : ComponentBase
{
    [Parameter]
    [EditorRequired]
    public required List<ShopMenuItem> Menu { get; set; }

    [Parameter]
    public ShopMenuItem? Selected { get; set; }

    [Parameter]
    public List<ShopMenuItem> Children { get; set; } = new List<ShopMenuItem>();

    [Parameter]
    public EventCallback<ShopMenuItem> OnSelectRoot { get; set; }

    [Parameter]
    public EventCallback<ShopMenuItem> OnSelect { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "aside");
        builder.AddAttribute(1, "class", "catalog-shell__sidebar");
        builder.AddMarkupContent(2, "<div class=\"catalog-shell__sidebar-header\">Categories</div>\n\n    ");
        builder.OpenElement(3, "div");
        builder.AddAttribute(4, "class", "category-tree relative main-drop-shadow");
        builder.OpenElement(5, "div");
        builder.AddAttribute(6, "class", "category-tree__roots");

        foreach (ShopMenuItem tab in Menu.Where((ShopMenuItem item) => item.ParentId == null))
        {
            List<ShopMenuItem> subTabs = Menu.Where((ShopMenuItem item) => item.ParentId == tab.Id.ToString()).ToList();
            bool active = tab.Id == Selected?.Id || subTabs.Any((ShopMenuItem child) => child.Id == Selected?.Id);
            builder.OpenComponent<CategoryTreeRootButton>(7);
            builder.AddComponentParameter(8, "Tab", RuntimeHelpers.TypeCheck(tab));
            builder.AddComponentParameter(9, "Active", RuntimeHelpers.TypeCheck(active));
            builder.AddComponentParameter(10, "OnSelect", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnSelectRoot)));
            builder.CloseComponent();
        }
        builder.CloseElement();
        builder.AddMarkupContent(11, "\n\n        ");
        builder.OpenElement(12, "div");
        builder.AddAttribute(13, "class", "panel-with-overlay flex-1");
        builder.AddMarkupContent(14, "<div class=\"panel-bg-with-grid\"></div>\n\n            ");
        builder.OpenElement(15, "div");
        builder.AddAttribute(16, "class", "panel-with-overlay__scroll");
        builder.OpenElement(17, "div");
        builder.AddAttribute(18, "class", "category-tree__content");

        if (Children.Count == 0)
        {
            builder.AddMarkupContent(
                19,
                "<div class=\"category-tree__state-message-arrow\">"
                    + "<span class=\"arrow\">"
                    + "<span class=\"arrow-line\">"
                    + "</span>\n"
                    + "                                <svg xmlns=\"http://www.w3.org/2000/svg\" width=\"9\" height=\"11\" viewBox=\"0 0 9 11\" fill=\"none\" class=\"arrow-head\">"
                    + "<path fill-rule=\"evenodd\" clip-rule=\"evenodd\" d=\"M0.490005 10.99L0 10.106L6.987 5.995V4.995L0 0.884L0.490005 0L8.987 4.995V5.995L0.490005 10.99Z\" fill=\"white\">"
                    + "</path>"
                    + "</svg>"
                    + "</span>"
                    + "</div>"
            );
        }
        else
        {
            builder.OpenElement(20, "ul");
            builder.AddAttribute(21, "class", "category-tree__list");
            foreach (ShopMenuItem child in Children)
            {
                builder.OpenComponent<CategoryTreeNode>(22);
                builder.AddComponentParameter(23, "Node", RuntimeHelpers.TypeCheck(child));
                builder.AddComponentParameter(24, "Active", RuntimeHelpers.TypeCheck(child.Id == Selected?.Id));
                builder.AddComponentParameter(25, "OnSelect", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnSelect)));
                builder.CloseComponent();
            }
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
    }
}
