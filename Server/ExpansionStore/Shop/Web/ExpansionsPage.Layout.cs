#nullable enable annotations
#nullable disable warnings
using ExpansionStore.Server.Shop.Web.Components;
using ExpansionStore.Server.Shop.Web.Generated;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace ExpansionStore.Server.Shop.Web;

public partial class ExpansionsPage
{
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenComponent<HeadContent>(0);
        builder.AddAttribute(
            1,
            "ChildContent",
            (RenderFragment)
                delegate(RenderTreeBuilder renderTreeBuilder)
                {
                    renderTreeBuilder.OpenElement(2, "link");
                    renderTreeBuilder.AddAttribute(3, "rel", "stylesheet");
                    renderTreeBuilder.AddAttribute(4, "href", "/ExpansionStore.Server/css/expansions-shop.css?v=" + AssetVersion);
                    renderTreeBuilder.AddAttribute(5, "b-312weuew2y");
                    renderTreeBuilder.CloseElement();
                    renderTreeBuilder.AddMarkupContent(6, "\n    ");
                    renderTreeBuilder.OpenElement(7, "link");
                    renderTreeBuilder.AddAttribute(8, "rel", "stylesheet");
                    renderTreeBuilder.AddAttribute(9, "href", "/ExpansionStore.Server/css/expansions-shop-host.css?v=" + AssetVersion);
                    renderTreeBuilder.AddAttribute(10, "b-312weuew2y");
                    renderTreeBuilder.CloseElement();
                    renderTreeBuilder.AddMarkupContent(11, "\n    ");
                    renderTreeBuilder.OpenElement(900, "link");
                    renderTreeBuilder.AddAttribute(901, "rel", "stylesheet");
                    renderTreeBuilder.AddAttribute(902, "href", "/ExpansionStore.Server/css/expansions-shop-page.css?v=" + AssetVersion);
                    renderTreeBuilder.CloseElement();
                    renderTreeBuilder.OpenElement(906, "link");
                    renderTreeBuilder.AddAttribute(907, "rel", "stylesheet");
                    renderTreeBuilder.AddAttribute(908, "href", "/ExpansionStore.Server/css/expansions-exchange.css?v=" + AssetVersion);
                    renderTreeBuilder.CloseElement();
                    renderTreeBuilder.OpenElement(12, "script");
                    renderTreeBuilder.AddAttribute(13, "src", "/ExpansionStore.Server/js/expansions-shop.js?v=" + AssetVersion);
                    renderTreeBuilder.AddAttribute(14, "defer");
                    renderTreeBuilder.AddAttribute(15, "b-312weuew2y");
                    renderTreeBuilder.CloseElement();
                }
        );
        builder.CloseComponent();
        builder.AddMarkupContent(16, "\n\n");
        builder.OpenComponent<PageTitle>(17);
        builder.AddAttribute(
            18,
            "ChildContent",
            (RenderFragment)
                delegate(RenderTreeBuilder renderTreeBuilder)
                {
                    renderTreeBuilder.AddContent(19, "Expansion Hub");
                }
        );
        builder.CloseComponent();
        builder.AddMarkupContent(20, "\n\n");
        TypeInference.CreateCascadingValue_0(
            builder,
            21,
            22,
            "ShopLanguage",
            23,
            _language,
            24,
            delegate(RenderTreeBuilder renderTreeBuilder)
            {
                renderTreeBuilder.OpenElement(25, "div");
                renderTreeBuilder.AddAttribute(26, "class", "shop-page");
                renderTreeBuilder.AddAttribute(27, "b-312weuew2y");
                renderTreeBuilder.OpenElement(28, "div");
                renderTreeBuilder.AddAttribute(29, "class", "app-bg w-screen");
                renderTreeBuilder.AddAttribute(30, "b-312weuew2y");
                string? ownBackground = TabBackground();
                renderTreeBuilder.AddMarkupContent(
                    31,
                    ownBackground != null
                        ? "<div class=\"parallax-wrapper\" b-312weuew2y><div class=\"texture parallax-background\" style=\"background-image: url("
                            + System.Net.WebUtility.HtmlEncode(ownBackground)
                            + "); background-size: cover; background-position: center center; background-repeat: no-repeat; width: calc(150px + 100vw); left: -75px;\" b-312weuew2y></div></div>\n\n        "
                        : "<div class=\"parallax-wrapper\" b-312weuew2y><div class=\"texture parallax-background\" style=\"background-image: url(/ExpansionStore.Server/shop/ExpansionsHub_Background_Paralax_Store.jpg); background-size: contain; background-position: center center; background-repeat: no-repeat; width: calc(150px + 100vw); left: -75px;\" b-312weuew2y></div></div>\n\n        "
                );
                renderTreeBuilder.OpenElement(32, "div");
                renderTreeBuilder.AddAttribute(33, "class", "loader-container");
                renderTreeBuilder.AddAttribute(34, "b-312weuew2y");
                renderTreeBuilder.OpenElement(35, "div");
                renderTreeBuilder.AddAttribute(36, "class", "main-layout");
                renderTreeBuilder.AddAttribute(37, "b-312weuew2y");
                renderTreeBuilder.OpenComponent<ShopHeader>(38);
                renderTreeBuilder.AddComponentParameter(39, "Balance", RuntimeHelpers.TypeCheck(_balance));
                renderTreeBuilder.AddComponentParameter(906, "OnBalanceClick", EventCallback.Factory.Create(this, OpenExchange));
                renderTreeBuilder.CloseComponent();
                renderTreeBuilder.AddMarkupContent(
                    40,
                    "\n                <div class=\"main-layout__global-header__border\" b-312weuew2y></div>\n\n                "
                );
                renderTreeBuilder.OpenElement(41, "div");
                renderTreeBuilder.AddAttribute(42, "class", "main-layout__body");
                renderTreeBuilder.AddAttribute(43, "b-312weuew2y");
                renderTreeBuilder.OpenElement(44, "div");
                renderTreeBuilder.AddAttribute(45, "class", "catalog-shell main-layout__section-host");
                renderTreeBuilder.AddAttribute(46, "b-312weuew2y");
                renderTreeBuilder.OpenComponent<CategoryTree>(47);
                renderTreeBuilder.AddComponentParameter(48, "Menu", RuntimeHelpers.TypeCheck(RailMenu()));
                renderTreeBuilder.AddComponentParameter(49, "Selected", RuntimeHelpers.TypeCheck(_selected));
                renderTreeBuilder.AddComponentParameter(50, "Children", RuntimeHelpers.TypeCheck(OpenBranch()));
                renderTreeBuilder.AddComponentParameter(
                    51,
                    "OnSelectRoot",
                    RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<ShopMenuItem>)SelectRootFromRail))
                );
                renderTreeBuilder.AddComponentParameter(
                    52,
                    "OnSelect",
                    RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<ShopMenuItem>)SelectFromRail))
                );
                renderTreeBuilder.CloseComponent();
                renderTreeBuilder.AddMarkupContent(53, "\n\n                        ");
                renderTreeBuilder.OpenComponent<ShopPageHost>(54);
                renderTreeBuilder.AddAttribute(
                    55,
                    "HeaderContent",
                    (RenderFragment)
                        delegate(RenderTreeBuilder renderTreeBuilder2)
                        {
                            renderTreeBuilder2.OpenComponent<ShopCategoryBar>(56);
                            renderTreeBuilder2.AddComponentParameter(57, "Parent", RuntimeHelpers.TypeCheck(BreadcrumbParent()));
                            renderTreeBuilder2.AddComponentParameter(58, "Title", RuntimeHelpers.TypeCheck(BreadcrumbTitle()));
                            renderTreeBuilder2.AddComponentParameter(
                                59,
                                "BackUrl",
                                RuntimeHelpers.TypeCheck(((object)_openBlock == null) ? null : ("/shop/" + Token + "?code=" + _language))
                            );
                            renderTreeBuilder2.CloseComponent();
                        }
                );
                renderTreeBuilder.AddAttribute(
                    60,
                    "ChildContent",
                    (RenderFragment)
                        delegate(RenderTreeBuilder renderTreeBuilder2)
                        {
                            if ((object)_openBlock != null)
                            {
                                renderTreeBuilder2.OpenComponent<CatalogItemPurchasePanel>(61);
                                renderTreeBuilder2.AddComponentParameter(62, "Block", RuntimeHelpers.TypeCheck(_openBlock));
                                renderTreeBuilder2.AddComponentParameter(63, "Offer", RuntimeHelpers.TypeCheck(_openOffer));
                                renderTreeBuilder2.AddComponentParameter(64, "Price", RuntimeHelpers.TypeCheck(_openPrice));
                                renderTreeBuilder2.AddComponentParameter(65, "Token", RuntimeHelpers.TypeCheck(Token));
                                renderTreeBuilder2.AddComponentParameter(
                                    66,
                                    "Category",
                                    RuntimeHelpers.TypeCheck(TarcoinStoreService.Localise(_selected?.NameKey, _language))
                                );
                                renderTreeBuilder2.AddComponentParameter(67, "CanBuy", RuntimeHelpers.TypeCheck(CanAfford(_openPrice, 1)));
                                renderTreeBuilder2.AddComponentParameter(
                                    68,
                                    "Purchased",
                                    RuntimeHelpers.TypeCheck(
                                        (object)_openBlock != null
                                            && !_openBlock.Countable
                                            && _purchased.Contains(_openBlock.OfferId.ToString())
                                    )
                                );
                                renderTreeBuilder2.AddComponentParameter(69, "PurchasedOffers", RuntimeHelpers.TypeCheck(_purchased));
                                renderTreeBuilder2.AddComponentParameter(
                                    70,
                                    "OnBuy",
                                    RuntimeHelpers.TypeCheck(
                                        EventCallback.Factory.Create(
                                            this,
                                            delegate(int count)
                                            {
                                                Confirm(_openBlock.OfferId.ToString(), count);
                                            }
                                        )
                                    )
                                );
                                renderTreeBuilder2.CloseComponent();
                            }
                            else if ((object)_selected != null && _selected.Id.ToString() == StoreLayout.Tokens)
                            {
                                renderTreeBuilder2.OpenComponent<TokenPanel>(910);
                                renderTreeBuilder2.AddComponentParameter(911, "Blocks", _blocks);
                                renderTreeBuilder2.AddComponentParameter(912, "Prices", _prices);
                                renderTreeBuilder2.AddComponentParameter(913, "Owned", _tokens);
                                renderTreeBuilder2.AddComponentParameter(914, "Language", _language);
                                renderTreeBuilder2.AddComponentParameter(
                                    915,
                                    "OnBuy",
                                    EventCallback.Factory.Create(
                                        this,
                                        delegate(string offerId)
                                        {
                                            Confirm(offerId, 1);
                                        }
                                    )
                                );
                                renderTreeBuilder2.SetKey(_selected?.Id);
                                renderTreeBuilder2.CloseComponent();
                            }
                            else if ((object)_selected != null && _selected.Id.ToString() == StoreLayout.DiscountCodes)
                            {
                                renderTreeBuilder2.OpenComponent<RedeemCodeBox>(920);
                                renderTreeBuilder2.AddComponentParameter(921, "SessionId", _sessionId);
                                renderTreeBuilder2.CloseComponent();
                            }
                            else if (IsExchange(_selected))
                            {
                                renderTreeBuilder2.OpenComponent<ExchangePanel>(903);
                                renderTreeBuilder2.AddComponentParameter(904, "Token", RuntimeHelpers.TypeCheck(Token));
                                renderTreeBuilder2.AddComponentParameter(
                                    905,
                                    "OnDone",
                                    RuntimeHelpers.TypeCheck(
                                        EventCallback.Factory.Create((object)this, (Action<ExchangeToast>)OnExchangeDone)
                                    )
                                );
                                renderTreeBuilder2.SetKey(_selected?.Id);
                                renderTreeBuilder2.CloseComponent();
                            }
                            else
                            {
                                renderTreeBuilder2.OpenComponent<ShopMosaic>(71);
                                renderTreeBuilder2.AddComponentParameter(72, "Blocks", RuntimeHelpers.TypeCheck(_blocks));
                                renderTreeBuilder2.AddComponentParameter(73, "Prices", RuntimeHelpers.TypeCheck(_prices));
                                renderTreeBuilder2.AddComponentParameter(74, "Token", RuntimeHelpers.TypeCheck(Token));
                                renderTreeBuilder2.AddComponentParameter(75, "Balance", RuntimeHelpers.TypeCheck(_balance));
                                renderTreeBuilder2.AddComponentParameter(76, "PurchasedOffers", RuntimeHelpers.TypeCheck(_purchased));
                                renderTreeBuilder2.AddComponentParameter(
                                    77,
                                    "OnBuy",
                                    RuntimeHelpers.TypeCheck(
                                        EventCallback.Factory.Create(
                                            this,
                                            delegate(string offerId)
                                            {
                                                Confirm(offerId, 1);
                                            }
                                        )
                                    )
                                );
                                renderTreeBuilder2.SetKey(_selected?.Id);
                                renderTreeBuilder2.CloseComponent();
                            }
                        }
                );
                renderTreeBuilder.CloseComponent();
                renderTreeBuilder.CloseElement();
                renderTreeBuilder.CloseElement();
                renderTreeBuilder.CloseElement();
                renderTreeBuilder.CloseElement();
                renderTreeBuilder.AddMarkupContent(78, "\n\n        <div class=\"app-glow-overlay\" b-312weuew2y></div>");
                renderTreeBuilder.CloseElement();
                if ((object)_confirming != null)
                {
                    renderTreeBuilder.OpenComponent<PurchaseConfirmation>(79);
                    renderTreeBuilder.AddComponentParameter(80, "Block", RuntimeHelpers.TypeCheck(_confirming));
                    renderTreeBuilder.AddComponentParameter(81, "Price", RuntimeHelpers.TypeCheck(_confirmPrice));
                    renderTreeBuilder.AddComponentParameter(82, "Count", RuntimeHelpers.TypeCheck(_confirmCount));
                    renderTreeBuilder.AddComponentParameter(
                        83,
                        "CanBuy",
                        RuntimeHelpers.TypeCheck(CanAfford(_confirmPrice, _confirmCount))
                    );
                    renderTreeBuilder.AddComponentParameter(84, "Phase", RuntimeHelpers.TypeCheck(_phase));
                    renderTreeBuilder.AddComponentParameter(
                        85,
                        "OnConfirm",
                        RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)BuyAsync))
                    );
                    renderTreeBuilder.AddComponentParameter(
                        86,
                        "OnCancel",
                        RuntimeHelpers.TypeCheck(
                            EventCallback.Factory.Create(
                                (object)this,
                                (Action)
                                    delegate
                                    {
                                        _confirming = null;
                                    }
                            )
                        )
                    );
                    renderTreeBuilder.AddComponentParameter(
                        87,
                        "OnCountdownComplete",
                        RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)StartReveal))
                    );
                    renderTreeBuilder.AddComponentParameter(
                        88,
                        "OnWipeEnd",
                        RuntimeHelpers.TypeCheck(
                            EventCallback.Factory.Create(
                                (object)this,
                                (Action)
                                    delegate
                                    {
                                        SetPurchasePhase(PurchasePhase.Accepted);
                                    }
                            )
                        )
                    );
                    renderTreeBuilder.AddComponentParameter(
                        89,
                        "OnAccepted",
                        RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)CompletePurchaseFlow))
                    );
                    renderTreeBuilder.CloseComponent();
                }
                renderTreeBuilder.CloseElement();
            }
        );
    }
}
