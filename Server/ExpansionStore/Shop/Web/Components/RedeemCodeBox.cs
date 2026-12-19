using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using SPTarkov.Server.Core.Models.Common;

namespace ExpansionStore.Server.Shop.Web.Components;

public class RedeemCodeBox : ComponentBase
{
    [Inject]
    private TarcoinStoreService Store { get; set; } = null!;

    [Parameter]
    public MongoId SessionId { get; set; }

    private string _code = "";
    private string _message = "";
    private bool _busy;

    private async Task Redeem()
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        _message = await Store.RedeemCodeAsync(SessionId, _code);
        _busy = false;
        if (_message.StartsWith("Code redeemed"))
        {
            _code = "";
        }
    }

    private async Task OnKey(KeyboardEventArgs args)
    {
        if (args.Key == "Enter")
        {
            await Redeem();
        }
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        string active = Store.GetDiscountText(SessionId);

        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "xs-redeem");
        builder.OpenElement(2, "div");
        builder.AddAttribute(3, "class", "xs-redeem__title");
        builder.AddContent(4, "Discount codes");
        builder.CloseElement();

        builder.OpenElement(5, "div");
        builder.AddAttribute(6, "class", "xs-redeem__row");
        builder.OpenElement(7, "input");
        builder.AddAttribute(8, "class", "xs-redeem__input");
        builder.AddAttribute(9, "type", "text");
        builder.AddAttribute(10, "maxlength", "32");
        builder.AddAttribute(11, "placeholder", "Enter a code");
        builder.AddAttribute(12, "value", _code);
        builder.AddAttribute(
            13,
            "oninput",
            EventCallback.Factory.Create<ChangeEventArgs>(this, (ChangeEventArgs args) => _code = args.Value?.ToString() ?? "")
        );
        builder.AddAttribute(14, "onkeydown", EventCallback.Factory.Create<KeyboardEventArgs>(this, OnKey));
        builder.CloseElement();
        builder.OpenComponent<StoreButton>(15);
        builder.AddComponentParameter(16, "Text", "Redeem");
        builder.AddComponentParameter(19, "Filled", true);
        builder.AddComponentParameter(17, "Disabled", _busy || _code.Trim().Length == 0);
        builder.AddComponentParameter(18, "OnClick", EventCallback.Factory.Create(this, Redeem));
        builder.CloseComponent();
        builder.CloseElement();

        string shown = _message.Length > 0 ? _message : active;
        if (shown.Length > 0)
        {
            builder.OpenElement(20, "div");
            builder.AddAttribute(21, "class", "xs-redeem__message");
            builder.AddContent(22, shown);
            builder.CloseElement();
        }

        builder.CloseElement();
    }
}
