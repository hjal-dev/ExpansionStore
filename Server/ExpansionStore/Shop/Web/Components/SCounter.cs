using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace ExpansionStore.Server.Shop.Web.Components;

public class SCounter : ComponentBase
{
    [Parameter]
    public int Value { get; set; } = 1;

    [Parameter]
    public int Min { get; set; } = 1;

    [Parameter]
    public int Max { get; set; } = int.MaxValue;

    [Parameter]
    public EventCallback<int> ValueChanged { get; set; }

    [Inject]
    private IJSRuntime JS { get; set; }

    private Task Step(int delta)
    {
        int num = Math.Clamp(Value + delta, Min, Math.Max(Min, Max));
        if (num != Value)
        {
            return ValueChanged.InvokeAsync(num);
        }
        return Task.CompletedTask;
    }

    private async Task Wheel(WheelEventArgs args)
    {
        int num = ((args.DeltaY < 0.0) ? 1 : ((args.DeltaY > 0.0) ? (-1) : 0));
        if (num != 0 && !((num > 0) ? (Value >= Max) : (Value <= Min)))
        {
            JS.InvokeVoidAsync("shopSound", "PlusButtonClick").AsTask();
            await Step(num);
        }
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "s-counter");
        builder.AddAttribute(2, "onwheel", EventCallback.Factory.Create((object)this, (Func<WheelEventArgs, Task>)Wheel));
        builder.AddEventPreventDefaultAttribute(3, "onwheel", value: true);
        builder.AddEventStopPropagationAttribute(4, "onwheel", value: true);
        builder.AddMarkupContent(
            5,
            "<div class=\"texture absolute inset-0\" style=\"background-image: url(/ExpansionStore.Server/shop/ExpansionsHub_PaymentCounter_Background.png); background-size: cover; background-position: center center; background-repeat: no-repeat;\">"
                + "</div>\n    "
        );
        builder.OpenElement(6, "button");
        builder.AddAttribute(
            7,
            "class",
            "button btn-grid-overlay button--dark button--sm button--square s-counter__button s-counter__button--increase"
        );
        builder.AddAttribute(8, "disabled", Value >= Max);
        builder.AddAttribute(9, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Step(1)));
        builder.AddMarkupContent(
            10,
            "<span class=\"button__content\">"
                + "<span class=\"button__label\">"
                + "<img class=\"textures-icon\" src=\"/ExpansionStore.Server/shop/ExpansionsHub_PaymentCounter_Icon_1.png\" alt>"
                + "</span>"
                + "</span>"
        );
        builder.CloseElement();
        builder.AddMarkupContent(11, "\n    ");
        builder.OpenElement(12, "div");
        builder.AddAttribute(13, "class", "s-counter__value");
        builder.AddAttribute(14, "aria-live", "polite");
        builder.AddAttribute(15, "aria-atomic", "true");
        builder.AddContent(16, Value);
        builder.CloseElement();
        builder.AddMarkupContent(17, "\n    ");
        builder.OpenElement(18, "button");
        builder.AddAttribute(
            19,
            "class",
            "button btn-grid-overlay button--dark button--sm button--square s-counter__button s-counter__button--decrease"
        );
        builder.AddAttribute(20, "disabled", Value <= Min);
        builder.AddAttribute(21, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Step(-1)));
        builder.AddMarkupContent(
            22,
            "<span class=\"button__content\">"
                + "<span class=\"button__label\">"
                + "<img class=\"textures-icon\" src=\"/ExpansionStore.Server/shop/ExpansionsHub_PaymentCounter_Icon_3.png\" alt>"
                + "</span>"
                + "</span>"
        );
        builder.CloseElement();
        builder.CloseElement();
    }
}
