using ExpansionStore.Server.Shop.Web.Components;
using Microsoft.JSInterop;

namespace ExpansionStore.Server.Shop.Web;

public partial class ExpansionsPage
{
    private ShopBlock? _confirming;
    private ShopPrice? _confirmPrice;
    private int _confirmCount = 1;
    private PurchasePhase _phase;
    private ShopPurchaseReceipt? _receipt;
    private int _purchaseFlow;

    private bool CanAfford(ShopPrice? price, int count)
    {
        return !_sessionId.IsEmpty && price != null && _balance >= price.AmountWithDiscount * count;
    }

    private void Confirm(string offerId, int count)
    {
        _confirming = FindBlock(offerId);
        _confirmPrice = PriceOf(offerId);
        _confirmCount = _confirming != null && _confirming.Countable ? count : 1;
    }

    private async Task BuyAsync(string offerId)
    {
        if (_sessionId.IsEmpty || _phase != PurchasePhase.Confirm)
        {
            return;
        }

        _purchaseFlow++;
        _receipt = null;
        SetPurchasePhase(PurchasePhase.Transfer, "PurchaseTimerStart");
        await Task.Yield();
        ShopPurchaseReceipt receipt = await Store.TryPurchaseAsync(_sessionId, offerId, _confirmCount, _confirmPrice?.AmountWithDiscount);
        if (receipt.Outcome != ShopPurchaseOutcome.Success)
        {
            SetPurchasePhase(PurchasePhase.Confirm, "PurchaseAnimationStop", "PurchaseTimerStop");
            _confirmPrice = PriceOf(offerId);
            Reload();
            string outcome = receipt.Outcome.NotificationKey();
            Notify(NotificationText(outcome, "summary"), NotificationText(outcome, "detail"));
            return;
        }

        _receipt = receipt;
        int wanted = _confirmCount;
        _confirmCount = receipt.Bought;
        string name = Store.Localise(_confirming?.NameKey, _language);
        await Task.Delay(2000);
        _ = JS.InvokeVoidAsync("shopPurchased", name, receipt.Bought);
        if (receipt.Bought < wanted)
        {
            string reason = NotificationText(receipt.StoppedBy.NotificationKey(), "summary");
            Notify("Only " + receipt.Bought + " of " + wanted + " bought", reason);
        }

        _ = JS.InvokeVoidAsync("shopSignTransaction", receipt.TransactionId);
    }

    private void StartReveal()
    {
        if (_phase == PurchasePhase.Transfer)
        {
            SetPurchasePhase(PurchasePhase.Reveal, "PurchaseTimerStop", "PurchaseAnimationStart");
            _ = CompletePurchaseFlowAfter(_purchaseFlow, 5000);
        }
    }

    private async Task CompletePurchaseFlowAfter(int flow, int delayMs)
    {
        await Task.Delay(delayMs);
        if (flow == _purchaseFlow)
        {
            await InvokeAsync(CompletePurchaseFlow);
        }
    }

    private void CompletePurchaseFlow()
    {
        if (_confirming == null || _phase == PurchasePhase.Confirm || _phase == PurchasePhase.Transfer)
        {
            return;
        }

        _purchaseFlow++;
        if (_receipt != null)
        {
            Reload();
        }

        _confirming = null;
        SetPurchasePhase(PurchasePhase.Confirm, "PurchaseTimerStop");
    }

    private void Reload()
    {
        ReadWallet();
        if (_selected != null)
        {
            Select(_selected);
        }

        LoadOffer();
    }

    private void OnExchangeDone(ExchangeToast toast)
    {
        ReadWallet();
        if (toast.Failed)
        {
            Notify("Exchange refused", toast.Text);
        }
        else
        {
            _ = JS.InvokeVoidAsync("shopNotifyText", toast.Text);
        }
    }

    private string NotificationText(string outcome, string part)
    {
        return Store.Localise("common.notification." + outcome + "." + part, _language);
    }

    private void Notify(string summary, string detail)
    {
        _ = JS.InvokeVoidAsync("shopNotify", summary, detail);
    }

    private void SetPurchasePhase(PurchasePhase phase, params string[] sounds)
    {
        _phase = phase;
        StateHasChanged();
        foreach (string sound in sounds)
        {
            _ = JS.InvokeVoidAsync("shopSound", sound);
        }
    }
}
