using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace ExpansionStore.Server.Shop.Web.Components;

public partial class PurchaseConfirmation
{
    private DotNetObjectReference<PurchaseConfirmation>? _self;

    [CascadingParameter(Name = "ShopLanguage")]
    public string Language { get; set; } = "en";

    [Parameter]
    [EditorRequired]
    public required ShopBlock Block { get; set; }

    [Parameter]
    public ShopPrice? Price { get; set; }

    [Parameter]
    public int Count { get; set; } = 1;

    [Parameter]
    public bool CanBuy { get; set; }

    [Parameter]
    public PurchasePhase Phase { get; set; }

    [Parameter]
    public EventCallback<string> OnConfirm { get; set; }

    [Parameter]
    public EventCallback OnCancel { get; set; }

    [Parameter]
    public EventCallback OnAccepted { get; set; }

    [Parameter]
    public EventCallback OnCountdownComplete { get; set; }

    [Parameter]
    public EventCallback OnWipeEnd { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _self = DotNetObjectReference.Create(this);
            await JS.InvokeVoidAsync("shopPurchaseDialog", _self);
        }
    }

    [JSInvokable]
    public Task CountdownComplete()
    {
        return OnCountdownComplete.InvokeAsync();
    }

    [JSInvokable]
    public async Task WipeEnded()
    {
        if (Phase == PurchasePhase.Reveal)
        {
            await OnWipeEnd.InvokeAsync();
        }
    }

    public void Dispose()
    {
        _self?.Dispose();
    }

    private string Title()
    {
        string name = Store.Localise(Block.NameKey, Language);
        return Block.Countable ? $"\"{name}\" × {Count}" : name;
    }

    private async Task Dismiss()
    {
        if (Phase == PurchasePhase.Confirm)
        {
            await OnCancel.InvokeAsync();
        }
    }
}
