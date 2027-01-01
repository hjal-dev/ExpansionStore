using Microsoft.AspNetCore.Components;
using SPTarkov.Server.Core.Models.Common;

namespace ExpansionStore.Server.Shop.Web.Components;

public partial class ExchangePanel
{
    private const string GoldTarCoin = "/ExpansionStore.Server/shop/ExpansionsHub_Currency_TC_Icon_2.png";

    private ExchangeInfo? _info;
    private int _currencyIndex;
    private int _tarCoins;
    private bool _busy;
    private int _entryVersion;
    private bool _confirming;

    [Parameter]
    public string? Token { get; set; }

    [Parameter]
    public EventCallback<ExchangeToast> OnDone { get; set; }

    protected override void OnParametersSet()
    {
        Refresh();
    }

    private void Refresh()
    {
        if (string.IsNullOrEmpty(Token) || !MongoId.IsValidMongoId(Token))
        {
            _info = null;
            return;
        }

        _info = Exchange.GetInfo(new MongoId(Token));
        _tarCoins = Math.Min(_tarCoins, MaxTarCoins());
    }

    private ExchangeCurrency? Selected
    {
        get
        {
            if (_info == null || _info.Currencies.Count == 0)
            {
                return null;
            }

            return _info.Currencies[Math.Min(_currencyIndex, _info.Currencies.Count - 1)];
        }
    }

    private int Step
    {
        get { return Math.Max(1, Selected?.TarCoinStep ?? 1); }
    }

    private int MaxTarCoins()
    {
        if (_info == null)
        {
            return 0;
        }

        long max = Math.Min(_info.Remaining, _info.Balance);
        return (int)(max / Step * Step);
    }

    private string AmountText(ExchangeCurrency currency)
    {
        int step = Math.Max(1, currency.TarCoinStep);
        return Number(_tarCoins / step * currency.AmountPerStep) + " " + currency.Symbol;
    }

    private static string Number(long value)
    {
        return value.ToString("N0").Replace(",", " ");
    }

    private void SetTarCoins(int value)
    {
        int max = MaxTarCoins();
        value = Math.Max(0, Math.Min(value, max));
        _tarCoins = value / Step * Step;
    }

    private void OnSlide(ChangeEventArgs args)
    {
        if (int.TryParse(args.Value?.ToString(), out int value))
        {
            SetTarCoins(value);
        }
    }

    private void OnTyped(ChangeEventArgs args)
    {
        string text = args.Value?.ToString() ?? "";
        string digits = "";
        foreach (char c in text)
        {
            if (c >= '0' && c <= '9')
            {
                digits += c;
            }
        }

        if (digits.Length > 9)
        {
            digits = digits.Substring(0, 9);
        }

        _entryVersion++;
        long typed = digits.Length == 0 ? 0 : long.Parse(digits);
        SetTarCoins((int)Math.Min(typed, int.MaxValue));
    }

    private void PickCurrency(int index)
    {
        _currencyIndex = index;
        SetTarCoins(_tarCoins);
    }

    private void AskToConfirm()
    {
        if (!_busy && _tarCoins > 0)
        {
            _confirming = true;
        }
    }

    private void CancelConfirm()
    {
        _confirming = false;
    }

    private async Task DoExchange()
    {
        ExchangeCurrency? currency = Selected;
        if (_busy || currency == null || _tarCoins <= 0 || string.IsNullOrEmpty(Token))
        {
            return;
        }

        _busy = true;
        _confirming = false;
        ExchangeResult result;
        try
        {
            result = await Exchange.ExchangeAsync(new MongoId(Token), currency.Tpl, _tarCoins, Guid.NewGuid().ToString("N"), default);
        }
        catch (Exception error)
        {
            Logger.Error("[ExpansionStore] exchange failed for " + PlayerName.Of(new MongoId(Token)) + ": " + error);
            result = new ExchangeResult { Message = "the server couldn't finish it" };
        }
        _busy = false;

        ExchangeToast toast = new ExchangeToast();
        toast.Failed = !result.Ok;
        toast.Text = result.Ok ? result.Message + " purchased" : "Exchange refused: " + result.Message;

        Refresh();
        await OnDone.InvokeAsync(toast);
    }

    private string BudgetText()
    {
        if (_info == null)
        {
            return "";
        }

        string text = "Limit " + Number(_info.Remaining) + " / " + Number(_info.Limit) + " TC";
        if (_info.NextFreeSeconds.HasValue && _info.Remaining < _info.Limit)
        {
            text += ", more in " + ExchangeLimiter.FormatWait(TimeSpan.FromSeconds(_info.NextFreeSeconds.Value));
        }

        return text;
    }
}
