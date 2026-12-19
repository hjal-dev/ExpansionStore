using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace ExpansionStore.Server.Shop.Web.Components;

public class StoreButton : ComponentBase
{
    [Parameter]
    [EditorRequired]
    public required string Text { get; set; }

    [Parameter]
    public bool Gold { get; set; } = true;

    [Parameter]
    public bool Filled { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public EventCallback OnClick { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (Filled)
        {
            builder.OpenElement(10, "button");
            builder.AddAttribute(11, "class", "button btn-grid-overlay button--gold button--md xs-filled");
            builder.AddAttribute(12, "disabled", Disabled);
            builder.AddAttribute(13, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnClick.InvokeAsync()));
            builder.OpenElement(14, "span");
            builder.AddAttribute(15, "class", "button__content");
            builder.OpenElement(16, "span");
            builder.AddAttribute(17, "class", "button__label");
            builder.AddContent(18, Text);
            builder.CloseElement();
            builder.CloseElement();
            builder.CloseElement();
            return;
        }

        string look = Gold ? "btn--primary" : "btn--secondary";
        string picture = Gold ? "ExpansionsHub_MainButton_220_Background_2.png" : "ExpansionsHub_MainButton_220_Background_1.png";
        builder.OpenElement(0, "button");
        builder.AddAttribute(1, "class", "btn " + look + " btn--size--lg min-w-[220px]" + (Disabled ? " btn--disabled" : ""));
        builder.AddAttribute(2, "disabled", Disabled);
        builder.AddAttribute(3, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnClick.InvokeAsync()));
        builder.OpenElement(4, "span");
        builder.AddAttribute(5, "class", "btn-text");
        builder.AddContent(6, Text);
        builder.CloseElement();
        builder.AddMarkupContent(
            7,
            "<div class=\"texture btn-texture\" style=\"background-image: url(/ExpansionStore.Server/shop/" + picture + ");\"></div>"
        );
        builder.CloseElement();
    }
}
