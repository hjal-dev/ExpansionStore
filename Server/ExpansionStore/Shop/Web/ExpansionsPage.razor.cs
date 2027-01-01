using System.Collections.Specialized;
using System.Web;
using Microsoft.AspNetCore.Components;
using SPTarkov.Server.Core.Models.Common;

namespace ExpansionStore.Server.Shop.Web;

public partial class ExpansionsPage
{
    private static readonly string AssetVersion = File.GetLastWriteTimeUtc(typeof(ExpansionsPage).Assembly.Location).Ticks.ToString();

    private string _language = "en";
    private MongoId _sessionId;

    private int _balance;
    private HashSet<string> _purchased = new HashSet<string>();
    private Dictionary<string, int> _tokens = new Dictionary<string, int>();

    private List<ShopMenuItem> _menu = new List<ShopMenuItem>();
    private ShopMenuItem? _selected;
    private ShopMenuItem? _openRoot;
    private List<ShopBlock> _blocks = new List<ShopBlock>();
    private Dictionary<string, ShopPrice> _prices = new Dictionary<string, ShopPrice>();

    private ShopBlock? _openBlock;
    private ShopOffer? _openOffer;
    private ShopPrice? _openPrice;

    [Parameter]
    public string? Token { get; set; }

    [Parameter]
    public string? OfferId { get; set; }

    protected override void OnParametersSet()
    {
        if (!string.IsNullOrWhiteSpace(Token))
        {
            _sessionId = new MongoId(Token);
            ReadWallet();
        }

        NameValueCollection query = HttpUtility.ParseQueryString(new Uri(Navigation.Uri).Query);
        string? language = query["code"];
        _language = string.IsNullOrWhiteSpace(language) ? "en" : language;
        _menu = Store.GetShownMenu();
        if (_selected == null)
        {
            SelectStartTab(query["pageId"]);
        }

        LoadOffer();
    }

    private void SelectStartTab(string? pageId)
    {
        ShopMenuItem? wanted = string.IsNullOrWhiteSpace(pageId) ? null : _menu.Find(tab => tab.PageId?.ToString() == pageId);
        if (wanted != null)
        {
            _openRoot = _menu.Find(tab => tab.Id.ToString() == wanted.ParentId) ?? wanted;
            Select(wanted);
            return;
        }

        foreach (ShopMenuItem tab in _menu)
        {
            if (tab.ParentId == null && tab.PageId.HasValue && Store.GetPage(tab.PageId.Value.ToString()) != null)
            {
                SelectRoot(tab);
                return;
            }
        }
    }

    private void ReadWallet()
    {
        StateResponse wallet = Store.GetWallet(_sessionId);
        _balance = (int)wallet.Balance;
        _tokens = wallet.Tokens;
        _purchased = new HashSet<string>(wallet.OwnedOffers);
    }

    private List<ShopMenuItem> ChildrenOf(ShopMenuItem? parent)
    {
        List<ShopMenuItem> children = new List<ShopMenuItem>();
        if (parent == null)
        {
            return children;
        }

        foreach (ShopMenuItem tab in _menu)
        {
            if (tab.ParentId == parent.Id.ToString())
            {
                children.Add(tab);
            }
        }

        return children;
    }

    private static bool IsExchange(ShopMenuItem? tab)
    {
        return tab?.Labels != null && tab.Labels.Contains(StoreLayout.ExchangeLabel);
    }

    private List<ShopMenuItem> RailMenu()
    {
        List<ShopMenuItem> rail = new List<ShopMenuItem>();
        foreach (ShopMenuItem tab in _menu)
        {
            if (!IsExchange(tab))
            {
                rail.Add(tab);
            }
        }

        return rail;
    }

    private void OpenExchange()
    {
        foreach (ShopMenuItem tab in _menu)
        {
            if (IsExchange(tab))
            {
                _openRoot = tab;
                Select(tab);
                LeaveOpenItem();
                return;
            }
        }
    }

    private void SelectRootFromRail(ShopMenuItem tab)
    {
        SelectRoot(tab);
        LeaveOpenItem();
    }

    private void SelectFromRail(ShopMenuItem tab)
    {
        Select(tab);
        LeaveOpenItem();
    }

    private void LeaveOpenItem()
    {
        if (!string.IsNullOrEmpty(OfferId))
        {
            _openBlock = null;
            _openOffer = null;
            Navigation.NavigateTo(HomeUrl());
        }
    }

    private string HomeUrl()
    {
        return "/shop/" + Token + "?code=" + _language;
    }

    private void SelectRoot(ShopMenuItem tab)
    {
        _openRoot = tab;
        List<ShopMenuItem> children = ChildrenOf(tab);
        Select(!tab.PageId.HasValue && children.Count > 0 ? children[0] : tab);
    }

    private void Select(ShopMenuItem tab)
    {
        _selected = tab;
        _blocks = new List<ShopBlock>();
        if (tab.PageId.HasValue)
        {
            _blocks = Store.GetPage(_sessionId, tab.PageId.Value.ToString())?.Blocks ?? new List<ShopBlock>();
        }

        List<string> offerIds = new List<string>();
        foreach (ShopBlock block in _blocks)
        {
            offerIds.Add(block.OfferId.ToString());
        }

        _prices = new Dictionary<string, ShopPrice>();
        foreach (ShopPrice price in Store.GetPrices(_sessionId, offerIds))
        {
            _prices[price.Id.ToString()] = price;
        }
    }

    private string? TabBackground()
    {
        if (_selected == null)
        {
            return null;
        }

        if (!string.IsNullOrEmpty(_selected.BackgroundUrl))
        {
            return _selected.BackgroundUrl;
        }

        foreach (ShopMenuItem tab in _menu)
        {
            if (tab.Id.ToString() == _selected.ParentId && !string.IsNullOrEmpty(tab.BackgroundUrl))
            {
                return tab.BackgroundUrl;
            }
        }

        return null;
    }

    private string? BreadcrumbParent()
    {
        if (_openBlock != null)
        {
            return Store.Localise(_selected?.NameKey, _language);
        }

        return _selected?.ParentId == null ? null : Store.Localise(_openRoot?.NameKey, _language);
    }

    private string BreadcrumbTitle()
    {
        return Store.Localise(_openBlock == null ? _selected?.NameKey : _openBlock.NameKey, _language);
    }

    private void LoadOffer()
    {
        if (string.IsNullOrEmpty(OfferId))
        {
            _openBlock = null;
            _openOffer = null;
        }
        else
        {
            _openBlock = FindBlock(OfferId);
            _openOffer = Store.GetOffer(OfferId);
            _openPrice = PriceOf(OfferId);
        }
    }

    private ShopBlock? FindBlock(string offerId)
    {
        foreach (ShopMenuItem tab in _menu)
        {
            ShopPage? page = tab.PageId.HasValue ? Store.GetPage(tab.PageId.Value.ToString()) : null;
            ShopBlock? block = page?.Blocks.Find(item => item.OfferId.ToString() == offerId);
            if (block != null)
            {
                return block;
            }
        }

        return null;
    }

    private ShopPrice? PriceOf(string offerId)
    {
        return Store.GetPrices(_sessionId, new string[] { offerId }).FirstOrDefault();
    }
}
