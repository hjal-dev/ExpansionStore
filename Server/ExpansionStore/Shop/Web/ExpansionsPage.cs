#nullable enable annotations
#nullable disable warnings
using System.Collections.Specialized;
using System.Web;
using ExpansionStore.Server.Shop.Web.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SPTarkov.Server.Core.Models.Common;

namespace ExpansionStore.Server.Shop.Web;

[Layout(typeof(EmptyLayout))]
[Route("/shop/{Token}")]
[Route("/shop/{Token}/catalog-item/{OfferId}")]
[Route("/shop/{Token}/item/{OfferId}")]
public partial class ExpansionsPage : ComponentBase
{
    private string _language = "en";

    private static readonly string AssetVersion = File.GetLastWriteTimeUtc(typeof(ExpansionsPage).Assembly.Location).Ticks.ToString();

    private MongoId _sessionId;

    private int _balance;

    private HashSet<string> _purchased = new HashSet<string>();

    private Dictionary<string, int> _tokens = new Dictionary<string, int>();

    private List<ShopMenuItem> _menu = new List<ShopMenuItem>();

    private ShopMenuItem? _selected;

    private ShopMenuItem? _openRoot;

    private List<ShopBlock> _blocks = new List<ShopBlock>();

    private Dictionary<string, ShopPrice> _prices = new Dictionary<string, ShopPrice>();

    private ShopBlock? _confirming;

    private PurchasePhase _phase;

    private ShopPurchaseReceipt? _receipt;

    private int _purchaseFlow;

    private ShopPrice? _confirmPrice;

    private int _confirmCount = 1;

    private ShopBlock? _openBlock;

    private ShopOffer? _openOffer;

    private ShopPrice? _openPrice;

    [Parameter]
    public string? Token { get; set; }

    [Parameter]
    public string? OfferId { get; set; }

    [Inject]
    private IJSRuntime JS { get; set; }

    [Inject]
    private NavigationManager Navigation { get; set; }

    [Inject]
    private TarcoinStoreService TarcoinStoreService { get; set; }

    protected override void OnParametersSet()
    {
        if (!string.IsNullOrWhiteSpace(Token))
        {
            _sessionId = new MongoId(Token);
            ReadWallet();
        }
        NameValueCollection nameValueCollection = HttpUtility.ParseQueryString(new Uri(Navigation.Uri).Query);
        string text = nameValueCollection["code"];
        _language = (string.IsNullOrWhiteSpace(text) ? "en" : text);
        _menu = TarcoinStoreService.GetShownMenu();
        if ((object)_selected == null)
        {
            string pageId = nameValueCollection["pageId"];
            ShopMenuItem target = (
                string.IsNullOrWhiteSpace(pageId) ? null : _menu.FirstOrDefault((ShopMenuItem tab) => tab.PageId?.ToString() == pageId)
            );
            if ((object)target != null)
            {
                _openRoot = (
                    (target.ParentId == null)
                        ? target
                        : (_menu.FirstOrDefault((ShopMenuItem tab) => tab.Id.ToString() == target.ParentId) ?? target)
                );
                Select(target);
            }
            else
            {
                SelectRoot(
                    _menu.FirstOrDefault(
                        (ShopMenuItem tab) =>
                            tab.ParentId == null
                            && tab.PageId.HasValue
                            && (object)TarcoinStoreService.GetPage(tab.PageId.ToString()) != null
                    )
                );
            }
        }
        LoadOffer();
    }

    private void ReadWallet()
    {
        StateResponse wallet = TarcoinStoreService.GetWallet(_sessionId);
        _balance = (int)wallet.Balance;
        _tokens = wallet.Tokens;
        _purchased = new HashSet<string>(wallet.OwnedOffers);
    }

    private List<ShopMenuItem> ChildrenOf(ShopMenuItem? tab)
    {
        if ((object)tab != null)
        {
            return _menu.Where((ShopMenuItem item) => item.ParentId == tab.Id.ToString()).ToList();
        }
        return new List<ShopMenuItem>();
    }

    private static bool IsExchange(ShopMenuItem? tab)
    {
        return (object)tab != null && tab.Labels != null && tab.Labels.Contains(StoreLayout.ExchangeLabel);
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

    private List<ShopMenuItem> OpenBranch()
    {
        return ChildrenOf(_openRoot);
    }

    private void SelectRootFromRail(ShopMenuItem? tab)
    {
        SelectRoot(tab);
        LeaveOpenItem();
    }

    private void SelectFromRail(ShopMenuItem? tab)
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
            Navigation.NavigateTo("/shop/" + Token + "?code=" + _language);
        }
    }

    private void SelectRoot(ShopMenuItem? tab)
    {
        if ((object)tab != null)
        {
            _openRoot = tab;
            List<ShopMenuItem> list = ChildrenOf(tab);
            Select((!tab.PageId.HasValue && list.Count > 0) ? list[0] : tab);
        }
    }

    private void Select(ShopMenuItem? tab)
    {
        _selected = tab;
        _blocks = (
            (!(tab?.PageId).HasValue)
                ? new List<ShopBlock>()
                : (TarcoinStoreService.GetPage(_sessionId, tab.PageId.ToString())?.Blocks ?? new List<ShopBlock>())
        );
        _prices = TarcoinStoreService
            .GetPrices(_sessionId, _blocks.Select((ShopBlock block) => block.OfferId.ToString()))
            .ToDictionary((ShopPrice price) => price.Id.ToString());
    }

    private string? TabBackground()
    {
        if (!string.IsNullOrEmpty(_selected?.BackgroundUrl))
        {
            return _selected.BackgroundUrl;
        }
        if (_selected?.ParentId == null)
        {
            return null;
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
        if ((object)_openBlock != null)
        {
            return TarcoinStoreService.Localise(_selected?.NameKey, _language);
        }
        if (_selected?.ParentId != null)
        {
            return TarcoinStoreService.Localise(_openRoot?.NameKey, _language);
        }
        return null;
    }

    private string? BreadcrumbTitle()
    {
        if ((object)_openBlock == null)
        {
            return TarcoinStoreService.Localise(_selected?.NameKey, _language);
        }
        return TarcoinStoreService.Localise(_openBlock.NameKey, _language);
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
            _openOffer = TarcoinStoreService.GetOffer(OfferId);
            _openPrice = TarcoinStoreService.GetPrices(_sessionId, new string[] { OfferId }).FirstOrDefault();
        }
    }
}
