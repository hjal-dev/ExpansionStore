using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace ExpansionStore.Server.Shop.Web.Components;

public class CategoryTreeNode : ComponentBase
{
    [CascadingParameter(Name = "ShopLanguage")]
    public string Language { get; set; } = "en";

    [Parameter]
    [EditorRequired]
    public required ShopMenuItem Node { get; set; }

    [Parameter]
    public bool Active { get; set; }

    [Parameter]
    public EventCallback<ShopMenuItem> OnSelect { get; set; }

    [Inject]
    private TarcoinStoreService TarcoinStoreService { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        string text = TarcoinStoreService.Localise(Node.NameKey, Language);
        builder.OpenElement(0, "li");
        builder.AddAttribute(1, "class", "category-tree-node");
        builder.OpenElement(2, "button");
        builder.AddAttribute(3, "type", "button");
        builder.AddAttribute(
            4,
            "class",
            "category-tree-node__button btn-grid-overlay " + (Active ? "category-tree-node__button--active" : null)
        );
        builder.AddAttribute(5, "tabindex", "-1");
        builder.AddAttribute(6, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnSelect.InvokeAsync(Node)));
        builder.OpenElement(7, "span");
        builder.AddAttribute(8, "class", "category-tree__node-icon");
        if (!string.IsNullOrEmpty(Node.IconUrl))
        {
            builder.OpenElement(9, "img");
            builder.AddAttribute(10, "class", "object-contain");
            builder.AddAttribute(11, "src", (Active && !string.IsNullOrEmpty(Node.SelectedIconUrl)) ? Node.SelectedIconUrl : Node.IconUrl);
            builder.AddAttribute(12, "alt", text);
            builder.AddAttribute(13, "draggable", "false");
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.AddMarkupContent(14, "\n        ");
        builder.OpenElement(15, "span");
        builder.AddAttribute(16, "class", "category-tree-node__label");
        builder.AddContent(17, text);
        builder.CloseElement();
        builder.AddMarkupContent(18, "\n        ");
        builder.OpenComponent<CategoryStateMarkers>(19);
        builder.AddComponentParameter(20, "Markers", RuntimeHelpers.TypeCheck(Node.Labels));
        builder.AddComponentParameter(21, "BgGlow", RuntimeHelpers.TypeCheck(value: false));
        builder.CloseComponent();
        builder.CloseElement();
        builder.CloseElement();
    }
}
