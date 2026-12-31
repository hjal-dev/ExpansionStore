#nullable enable annotations
#nullable disable warnings
using ExpansionStore.Server.Shop.Web.Components;
using Microsoft.JSInterop;

namespace ExpansionStore.Server.Shop.Web;

public partial class ExpansionsPage
{
    private bool CanAfford(ShopPrice? price, int count)
    {
        if (!_sessionId.IsEmpty && (object)price != null)
        {
            return _balance >= price.AmountWithDiscount * count;
        }
        return false;
    }

    private void Confirm(string offerId, int count)
    {
        _confirming = FindBlock(offerId);
        _confirmPrice = TarcoinStoreService.GetPrices(_sessionId, new string[] { offerId }).FirstOrDefault();
        _confirmCount = (((object)_confirming == null || !_confirming.Countable) ? 1 : count);
    }

    private ShopBlock? FindBlock(string offerId)
    {
        return (from tab in _menu where tab.PageId.HasValue select TarcoinStoreService.GetPage(tab.PageId.ToString()))
            .SelectMany((ShopPage page) => page?.Blocks ?? new List<ShopBlock>())
            .FirstOrDefault((ShopBlock block) => block.OfferId.ToString() == offerId);
    }

    private async Task BuyAsync(string offerId)
    {
        if (!_sessionId.IsEmpty && _phase == PurchasePhase.Confirm)
        {
            _purchaseFlow++;
            _receipt = null;
            SetPurchasePhase(PurchasePhase.Transfer, "PurchaseTimerStart");
            await Task.Yield();
            ShopPurchaseReceipt receipt = await TarcoinStoreService.TryPurchaseAsync(
                _sessionId,
                offerId,
                _confirmCount,
                _confirmPrice?.AmountWithDiscount
            );
            if (receipt.Outcome != ShopPurchaseOutcome.Success)
            {
                SetPurchasePhase(PurchasePhase.Confirm, "PurchaseAnimationStop", "PurchaseTimerStop");
                string text = receipt.Outcome.NotificationKey();
                _confirmPrice = TarcoinStoreService.GetPrices(_sessionId, new string[] { offerId }).FirstOrDefault();
                ReadWallet();
                if ((object)_selected != null)
                {
                    Select(_selected);
                }
                LoadOffer();
                JS.InvokeVoidAsync(
                        "shopNotify",
                        TarcoinStoreService.Localise("common.notification." + text + ".summary", _language),
                        TarcoinStoreService.Localise("common.notification." + text + ".detail", _language)
                    )
                    .AsTask();
            }
            else
            {
                _receipt = receipt;
                int wanted = _confirmCount;
                _confirmCount = receipt.Bought;
                string name = TarcoinStoreService.Localise(_confirming?.NameKey, _language);
                await Task.Delay(2000);
                JS.InvokeVoidAsync("shopPurchased", name, receipt.Bought).AsTask();
                if (receipt.Bought < wanted)
                {
                    JS.InvokeVoidAsync(
                            "shopNotify",
                            "Only " + receipt.Bought + " of " + wanted + " bought",
                            TarcoinStoreService.Localise(
                                "common.notification." + receipt.StoppedBy.NotificationKey() + ".summary",
                                _language
                            )
                        )
                        .AsTask();
                }
                JS.InvokeVoidAsync("shopSignTransaction", receipt.TransactionId).AsTask();
            }
        }
    }

    private void StartReveal()
    {
        if (_phase == PurchasePhase.Transfer)
        {
            SetPurchasePhase(PurchasePhase.Reveal, "PurchaseTimerStop", "PurchaseAnimationStart");
            int purchaseFlow = _purchaseFlow;
            CompletePurchaseFlowAfter(purchaseFlow, 5000);
        }
    }

    private async Task CompletePurchaseFlowAfter(int flow, int delayMs)
    {
        await Task.Delay(delayMs);
        if (flow == _purchaseFlow)
        {
            await InvokeAsync((Action)CompletePurchaseFlow);
        }
    }

    private void CompletePurchaseFlow()
    {
        if ((object)_confirming == null)
        {
            return;
        }
        PurchasePhase phase = _phase;
        if (phase != PurchasePhase.Confirm && phase != PurchasePhase.Transfer)
        {
            _purchaseFlow++;
            if ((object)_receipt != null)
            {
                ReadWallet();
                if ((object)_selected != null)
                {
                    Select(_selected);
                }
                LoadOffer();
            }
            _confirming = null;
            SetPurchasePhase(PurchasePhase.Confirm, "PurchaseTimerStop");
        }
    }

    private void OnExchangeDone(ExchangeToast toast)
    {
        ReadWallet();
        if (toast.Failed)
        {
            JS.InvokeVoidAsync("shopNotify", "Exchange refused", toast.Text).AsTask();
        }
        else
        {
            JS.InvokeVoidAsync("shopNotifyText", toast.Text).AsTask();
        }
    }

    private void SetPurchasePhase(PurchasePhase next, params string[] sounds)
    {
        _phase = next;
        StateHasChanged();
        foreach (string text in sounds)
        {
            JS.InvokeVoidAsync("shopSound", text).AsTask();
        }
    }
}
