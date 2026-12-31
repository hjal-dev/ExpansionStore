using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Models.Common;

namespace ExpansionStore.Server.Shop.Web.Components;

public class ExchangeToast
{
    public string Text { get; set; } = "";

    public bool Failed { get; set; }
}

public class ExchangePanel : ComponentBase
{
    [Inject]
    private ExchangeService Exchange { get; set; } = null!;

    [Inject]
    private ISptLogger<ExchangePanel> Logger { get; set; } = null!;

    [Parameter]
    public string? Token { get; set; }

    [Parameter]
    public EventCallback<ExchangeToast> OnDone { get; set; }

    private const string GoldTarCoin = "/ExpansionStore.Server/shop/ExpansionsHub_Currency_TC_Icon_2.png";

    private ExchangeInfo? _info;
    private int _currencyIndex;
    private int _tarCoins;
    private bool _busy;
    private int _entryVersion;
    private bool _confirming;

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

    private static long AmountFor(ExchangeCurrency currency, int tarCoins)
    {
        int step = Math.Max(1, currency.TarCoinStep);
        return tarCoins / step * currency.AmountPerStep;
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

    private Task CancelConfirm()
    {
        _confirming = false;
        return Task.CompletedTask;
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

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "xs-exchange");

        ExchangeCurrency? currency = Selected;
        if (_info == null || currency == null)
        {
            builder.AddMarkupContent(2, "<div class=\"xs-exchange__empty\">The exchange isn't available right now.</div>");
            builder.CloseElement();
            return;
        }

        int max = MaxTarCoins();

        builder.AddMarkupContent(3, "<div class=\"xs-exchange__title\">Currency exchange</div>");

        builder.OpenElement(4, "div");
        builder.AddAttribute(5, "class", "xs-exchange__row");

        builder.OpenElement(6, "div");
        builder.AddAttribute(7, "class", "xs-exchange__side");
        builder.AddMarkupContent(8, "<div class=\"xs-exchange__label\">I have</div>");
        builder.OpenElement(9, "label");
        builder.AddAttribute(10, "class", "xs-exchange__entry");
        builder.AddMarkupContent(11, "<img class=\"xs-exchange__tc\" src=\"" + GoldTarCoin + "\" alt=\"\" draggable=\"false\">");
        builder.OpenElement(12, "input");
        builder.SetKey(_entryVersion);
        builder.AddAttribute(13, "class", "xs-exchange__entry-input");
        builder.AddAttribute(82, "type", "text");
        builder.AddAttribute(83, "inputmode", "numeric");
        builder.AddAttribute(84, "autocomplete", "off");
        builder.AddAttribute(85, "value", _tarCoins.ToString());
        builder.AddAttribute(86, "disabled", max <= 0);
        builder.AddAttribute(87, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, OnTyped));
        builder.CloseElement();
        builder.CloseElement();

        builder.OpenElement(14, "input");
        builder.AddAttribute(15, "class", "xs-exchange__slider");
        builder.AddAttribute(16, "type", "range");
        builder.AddAttribute(17, "min", "0");
        builder.AddAttribute(18, "max", max.ToString());
        builder.AddAttribute(19, "step", Step.ToString());
        builder.AddAttribute(20, "value", _tarCoins.ToString());
        builder.AddAttribute(21, "disabled", max <= 0);
        builder.AddAttribute(22, "oninput", EventCallback.Factory.Create<ChangeEventArgs>(this, OnSlide));
        builder.CloseElement();

        builder.CloseElement();

        builder.OpenElement(41, "div");
        builder.AddAttribute(142, "class", "xs-exchange__rate");
        builder.AddMarkupContent(143, "<div class=\"xs-exchange__label\">Rate</div>");
        builder.OpenElement(43, "div");
        builder.AddAttribute(44, "class", "xs-exchange__ratio");
        builder.AddContent(45, Step.ToString());
        builder.AddMarkupContent(47, "<img class=\"xs-exchange__ratio-tc\" src=\"" + GoldTarCoin + "\" alt=\"TC\" draggable=\"false\">");
        builder.AddContent(48, ": " + Number(currency.AmountPerStep) + " " + currency.Symbol);
        builder.CloseElement();
        builder.AddMarkupContent(46, "<div class=\"xs-exchange__arrow\"></div>");
        builder.CloseElement();

        builder.OpenElement(50, "div");
        builder.AddAttribute(51, "class", "xs-exchange__side");
        builder.AddMarkupContent(52, "<div class=\"xs-exchange__label\">I want</div>");
        builder.OpenElement(56, "div");
        builder.AddAttribute(57, "class", "xs-exchange__currencies");
        for (int i = 0; i < _info.Currencies.Count; i++)
        {
            int index = i;
            ExchangeCurrency option = _info.Currencies[i];
            builder.OpenElement(58, "button");
            builder.SetKey(option.Tpl);
            builder.AddAttribute(
                59,
                "class",
                "xs-exchange__currency" + (index == _currencyIndex ? " xs-exchange__currency--selected" : "")
            );
            builder.AddAttribute(60, "title", option.Name);
            builder.AddAttribute(61, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PickCurrency(index)));
            builder.OpenElement(62, "img");
            builder.AddAttribute(63, "src", option.Image);
            builder.AddAttribute(64, "alt", "");
            builder.AddAttribute(65, "draggable", "false");
            builder.CloseElement();
            builder.OpenElement(66, "span");
            builder.AddAttribute(68, "class", "xs-exchange__currency-name");
            builder.AddContent(67, option.Name);
            builder.CloseElement();
            builder.OpenElement(69, "span");
            builder.AddAttribute(80, "class", "xs-exchange__currency-amount");
            builder.AddContent(81, Number(AmountFor(option, _tarCoins)) + " " + option.Symbol);
            builder.CloseElement();
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.CloseElement();

        builder.CloseElement();

        builder.OpenElement(70, "div");
        builder.AddAttribute(71, "class", "xs-exchange__budget");
        builder.AddContent(72, BudgetText());
        builder.CloseElement();

        builder.OpenElement(73, "div");
        builder.AddAttribute(74, "class", "xs-exchange__action");
        builder.OpenComponent<StoreButton>(75);
        builder.AddComponentParameter(76, "Text", "Exchange");
        builder.AddComponentParameter(79, "Filled", true);
        builder.AddComponentParameter(77, "Disabled", _busy || _tarCoins <= 0);
        builder.AddComponentParameter(78, "OnClick", EventCallback.Factory.Create(this, AskToConfirm));
        builder.CloseComponent();
        builder.CloseElement();
        builder.CloseElement();

        if (_confirming && _tarCoins > 0)
        {
            BuildConfirm(builder, currency);
        }
    }

    private void BuildConfirm(RenderTreeBuilder builder, ExchangeCurrency currency)
    {
        builder.OpenElement(90, "div");
        builder.AddAttribute(91, "class", "s-dialog");
        builder.OpenElement(92, "div");
        builder.AddAttribute(93, "class", "s-dialog__mask");
        builder.AddAttribute(94, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, CancelConfirm));
        builder.CloseElement();
        builder.OpenElement(95, "div");
        builder.AddAttribute(96, "class", "s-dialog__panel xs-confirm");
        builder.AddMarkupContent(97, "<div class=\"s-dialog__header\"><div class=\"text-2xl\">Confirm exchange</div></div>");
        builder.OpenElement(98, "div");
        builder.AddAttribute(99, "class", "s-dialog__content xs-confirm__trade");
        builder.OpenElement(100, "div");
        builder.AddAttribute(101, "class", "xs-confirm__side");
        builder.AddMarkupContent(102, "<img src=\"" + GoldTarCoin + "\" alt=\"\" draggable=\"false\">");
        builder.AddContent(103, Number(_tarCoins));
        builder.CloseElement();
        builder.AddMarkupContent(104, "<div class=\"xs-exchange__arrow\"></div>");
        builder.OpenElement(105, "div");
        builder.AddAttribute(106, "class", "xs-confirm__side");
        builder.OpenElement(107, "img");
        builder.AddAttribute(108, "src", currency.Image);
        builder.AddAttribute(109, "alt", "");
        builder.AddAttribute(110, "draggable", "false");
        builder.CloseElement();
        builder.AddContent(111, Number(AmountFor(currency, _tarCoins)) + " " + currency.Symbol);
        builder.CloseElement();
        builder.CloseElement();
        builder.OpenElement(112, "div");
        builder.AddAttribute(113, "class", "s-dialog__footer");
        builder.OpenRegion(114);
        BuildConfirmButton(builder, "Exchange", "btn--primary", "ExpansionsHub_MainButton_220_Background_2.png", DoExchange);
        builder.CloseRegion();
        builder.OpenRegion(115);
        BuildConfirmButton(builder, "Back", "btn--secondary", "ExpansionsHub_MainButton_220_Background_1.png", CancelConfirm);
        builder.CloseRegion();
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
    }

    private void BuildConfirmButton(RenderTreeBuilder builder, string text, string style, string picture, Func<Task> onClick)
    {
        builder.OpenElement(0, "button");
        builder.AddAttribute(1, "class", "btn " + style + " btn--size--lg min-w-[220px]");
        builder.AddAttribute(2, "disabled", _busy);
        builder.AddAttribute(3, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, onClick));
        builder.OpenElement(4, "span");
        builder.AddAttribute(5, "class", "btn-text");
        builder.AddContent(6, text);
        builder.CloseElement();
        builder.AddMarkupContent(
            7,
            "<div class=\"texture btn-texture\" style=\"background-image: url(/ExpansionStore.Server/shop/" + picture + ");\"></div>"
        );
        builder.CloseElement();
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
