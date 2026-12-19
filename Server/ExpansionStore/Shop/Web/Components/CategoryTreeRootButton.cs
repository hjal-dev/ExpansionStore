using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace ExpansionStore.Server.Shop.Web.Components;

public class CategoryTreeRootButton : ComponentBase
{
    [CascadingParameter(Name = "ShopLanguage")]
    public string Language { get; set; } = "en";

    [Parameter]
    [EditorRequired]
    public required ShopMenuItem Tab { get; set; }

    [Parameter]
    public bool Active { get; set; }

    [Parameter]
    public EventCallback<ShopMenuItem> OnSelect { get; set; }

    [Inject]
    private TarcoinStoreService TarcoinStoreService { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "button");
        builder.AddAttribute(1, "type", "button");
        builder.AddAttribute(
            2,
            "class",
            "category-tree__root-button btn-grid-overlay "
                + (Active ? "category-tree__root-button--active" : "category-tree__root-button--default")
        );
        builder.AddAttribute(3, "data-sound-theme", Tab.SoundTheme);
        builder.AddAttribute(4, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnSelect.InvokeAsync(Tab)));
        if (!string.IsNullOrEmpty(Tab.IconUrl))
        {
            builder.OpenElement(5, "img");
            builder.AddAttribute(6, "class", "category-tree__root-icon");
            builder.AddAttribute(7, "src", (Active && !string.IsNullOrEmpty(Tab.SelectedIconUrl)) ? Tab.SelectedIconUrl : Tab.IconUrl);
            builder.AddAttribute(8, "alt", TarcoinStoreService.Localise(Tab.NameKey, Language));
            builder.AddAttribute(9, "draggable", "false");
            builder.CloseElement();
        }
        builder.OpenElement(10, "span");
        builder.AddAttribute(11, "class", "category-tree__root-footer z-10");
        builder.OpenElement(12, "span");
        builder.AddAttribute(13, "class", "category-tree__root-label");
        builder.AddContent(14, TarcoinStoreService.Localise(Tab.NameKey, Language));
        builder.CloseElement();
        builder.CloseElement();
        builder.AddMarkupContent(15, "\n\n    ");
        builder.OpenComponent<CategoryStateMarkers>(16);
        builder.AddComponentParameter(17, "Markers", RuntimeHelpers.TypeCheck(Tab.Labels));
        builder.CloseComponent();
        builder.CloseElement();
    }
}
