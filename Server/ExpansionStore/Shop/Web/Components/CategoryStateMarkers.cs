using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace ExpansionStore.Server.Shop.Web.Components;

public class CategoryStateMarkers : ComponentBase
{
    [Parameter]
    public List<string> Markers { get; set; } = new List<string>();

    [Parameter]
    public bool BgGlow { get; set; } = true;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (Markers.Count <= 0)
        {
            return;
        }
        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", "category-state-markers");
        builder.AddAttribute(2, "aria-hidden", "true");
        builder.OpenElement(3, "span");
        builder.AddAttribute(4, "class", "category-state-markers__grid");
        for (int i = 0; i < Math.Min(2, Markers.Count); i++)
        {
            string text = Markers[i].ToLowerInvariant();
            string text2 = ((i == 0) ? "top" : "bottom");
            string text3 = ShopFormat.MarkerTexture(Markers[i]);
            if (BgGlow)
            {
                builder.OpenElement(5, "span");
                builder.AddAttribute(
                    6,
                    "class",
                    "category-state-markers__glow category-state-markers__glow--" + text + " category-state-markers__glow--" + text2
                );
                builder.CloseElement();
            }
            if (text3 != null)
            {
                builder.OpenElement(7, "img");
                builder.AddAttribute(
                    8,
                    "class",
                    "textures-icon category-state-markers__icon category-state-markers__icon--"
                        + text
                        + " category-state-markers__icon--"
                        + text2
                );
                builder.AddAttribute(9, "src", text3);
                builder.AddAttribute(10, "alt");
                builder.AddAttribute(11, "draggable", "false");
                builder.CloseElement();
            }
        }
        builder.CloseElement();
        builder.CloseElement();
    }
}
