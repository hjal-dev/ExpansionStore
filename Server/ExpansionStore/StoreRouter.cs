using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Commerce;
using SPTarkov.Server.Core.Utils;

namespace ExpansionStore.Server;

public record CatalogRequest : IRequestData
{
    [JsonPropertyName("language")]
    public string? Language { get; set; }
}

public record PurchaseRequest : IRequestData
{
    [JsonPropertyName("price")]
    public int? Price { get; set; }

    [JsonPropertyName("offerId")]
    public string? OfferId { get; set; }

    [JsonPropertyName("requestId")]
    public string? RequestId { get; set; }
}

public record GrantRequest : IRequestData
{
    [JsonPropertyName("amount")]
    public long Amount { get; set; }
}

public record GiftArtRequest : IRequestData { }

public record ResetBalanceRequest : IRequestData { }

public record ExchangeRequest : IRequestData
{
    [JsonPropertyName("tpl")]
    public string? Tpl { get; set; }

    [JsonPropertyName("tarCoins")]
    public int TarCoins { get; set; }

    [JsonPropertyName("requestId")]
    public string? RequestId { get; set; }
}

public class GiftArtEntry
{
    [JsonPropertyName("gift")]
    public string Gift { get; set; } = "";

    [JsonPropertyName("templates")]
    public List<string> Templates { get; set; } = new List<string>();
}

public class GiftArtResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; } = true;

    [JsonPropertyName("gifts")]
    public List<GiftArtEntry> Gifts { get; set; } = new List<GiftArtEntry>();
}

public class GiftItemsEntry
{
    [JsonPropertyName("gift")]
    public string Gift { get; set; } = "";

    [JsonPropertyName("items")]
    public List<Item> Items { get; set; } = new List<Item>();
}

public class GiftItemsResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; } = true;

    [JsonPropertyName("gifts")]
    public List<GiftItemsEntry> Gifts { get; set; } = new List<GiftItemsEntry>();
}

public class KitPricesResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; } = true;

    [JsonPropertyName("prices")]
    public Dictionary<string, double> Prices { get; set; } = new Dictionary<string, double>();
}

[Injectable(TypePriority = OnLoadOrder.Routers)]
public class StoreRouter(JsonUtil jsonUtil, StoreCallbacks callbacks)
    : StaticRouter(
        jsonUtil,
        [
            new RouteAction<CatalogRequest>("/expansionstore/store/catalog", async (url, info, sessionId, output, cancellationToken) =>
                await callbacks.GetCatalog(sessionId, info)
            ),
            new RouteAction<PurchaseRequest>("/expansionstore/store/purchase", async (url, info, sessionId, output, cancellationToken) =>
                await callbacks.Purchase(sessionId, info, cancellationToken)
            ),
            new RouteAction<GrantRequest>("/expansionstore/debug/grant", async (url, info, sessionId, output, cancellationToken) =>
                await callbacks.Grant(sessionId, info, cancellationToken)
            ),
            new RouteAction<ResetBalanceRequest>("/expansionstore/balance/reset", async (url, info, sessionId, output, cancellationToken) =>
                await callbacks.ResetBalance(sessionId, cancellationToken)
            ),
            new RouteAction<GiftArtRequest>("/expansionstore/debug/giftart", async (url, info, sessionId, output, cancellationToken) =>
                await callbacks.GetGiftArt()
            ),
            new RouteAction<GiftArtRequest>("/expansionstore/debug/giftitems", async (url, info, sessionId, output, cancellationToken) =>
                callbacks.GetGiftItems()
            ),
            new RouteAction<GiftArtRequest>("/expansionstore/debug/kitprices", async (url, info, sessionId, output, cancellationToken) =>
                callbacks.GetKitPrices(sessionId)
            ),
            new RouteAction<GiftArtRequest>("/expansionstore/exchange/info", async (url, info, sessionId, output, cancellationToken) =>
                callbacks.GetExchangeInfo(sessionId)
            ),
            new RouteAction<ExchangeRequest>("/expansionstore/exchange/buy", async (url, info, sessionId, output, cancellationToken) =>
                await callbacks.Exchange(sessionId, info, cancellationToken)
            ),
        ]
    ) { }

[Injectable]
public class StoreCallbacks(
    StoreCatalog catalog,
    StoreService store,
    RequirementChecker requirements,
    GiftService giftService,
    HandbookHelper handbookHelper,
    ExchangeService exchange,
    SaveServer saveServer,
    HttpResponseUtil httpResponseUtil,
    ISptLogger<StoreCallbacks> logger
)
{
    public string GetKitPrices(MongoId sessionId)
    {
        KitPricesResponse response = new KitPricesResponse();
        try
        {
            SptProfile? profile = saveServer.GetProfile(sessionId);
            List<List<Item>> trees = new List<List<Item>>();
            List<EquipmentBuild>? builds = profile?.UserBuildData?.EquipmentBuilds;
            if (builds != null)
            {
                foreach (EquipmentBuild build in builds)
                {
                    if (build.Items != null)
                    {
                        trees.Add(build.Items);
                    }
                }
            }

            List<WeaponBuild>? weapons = profile?.UserBuildData?.WeaponBuilds;
            if (weapons != null)
            {
                foreach (WeaponBuild weapon in weapons)
                {
                    if (weapon.Items != null)
                    {
                        trees.Add(weapon.Items);
                    }
                }
            }

            foreach (List<Item> tree in trees)
            {
                foreach (Item item in tree)
                {
                    string tpl = item.Template.ToString();
                    if (!response.Prices.ContainsKey(tpl))
                    {
                        response.Prices[tpl] = handbookHelper.GetTemplatePrice(item.Template);
                    }
                }
            }
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] kit prices failed for " + PlayerName.Of(sessionId) + ": " + error);
            response.Ok = false;
        }

        return httpResponseUtil.NoBody(response);
    }

    public string GetExchangeInfo(MongoId sessionId)
    {
        return httpResponseUtil.NoBody(exchange.GetInfo(sessionId));
    }

    public async ValueTask<string> Exchange(MongoId sessionId, ExchangeRequest? request, CancellationToken cancellationToken)
    {
        ExchangeResult result;
        try
        {
            result = await exchange.ExchangeAsync(sessionId, request?.Tpl, request?.TarCoins ?? 0, request?.RequestId, cancellationToken);
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] exchange failed for " + PlayerName.Of(sessionId) + ": " + error);
            result = new ExchangeResult
            {
                Ok = false,
                Error = "server_error",
                Message = error.Message,
            };
        }

        return httpResponseUtil.NoBody(result);
    }

    public string GetGiftItems()
    {
        GiftItemsResponse response = new GiftItemsResponse();
        HashSet<string> added = new HashSet<string>();
        foreach (OfferGrant grant in catalog.GetAllGrants().Values)
        {
            if (string.IsNullOrEmpty(grant.Gift) || !added.Add(grant.Gift))
            {
                continue;
            }

            Gift? gift = giftService.GetGiftById(grant.Gift);
            if (gift == null || gift.Items == null)
            {
                continue;
            }

            GiftItemsEntry entry = new GiftItemsEntry();
            entry.Gift = grant.Gift;
            entry.Items = gift.Items;
            response.Gifts.Add(entry);
        }

        return httpResponseUtil.NoBody(response);
    }

    private const int GiftArtItems = 6;

    public ValueTask<string> GetGiftArt()
    {
        GiftArtResponse response = new GiftArtResponse();

        foreach (KeyValuePair<string, Gift> entry in giftService.GetGifts())
        {
            List<Item> items = entry.Value.Items ?? new List<Item>();

            Dictionary<string, Item> byId = new Dictionary<string, Item>();
            foreach (Item item in items)
            {
                byId[item.Id.ToString()] = item;
            }

            Dictionary<string, double> valueByRoot = new Dictionary<string, double>();
            foreach (Item item in items)
            {
                Item root = item;
                int guard = 0;
                while (root.ParentId != null && byId.ContainsKey(root.ParentId) && guard < 50)
                {
                    root = byId[root.ParentId];
                    guard++;
                }

                double count = item.Upd?.StackObjectsCount ?? 1;
                double value = handbookHelper.GetTemplatePrice(item.Template) * count;
                string rootId = root.Id.ToString();
                valueByRoot.TryGetValue(rootId, out double total);
                valueByRoot[rootId] = total + value;
            }

            List<KeyValuePair<string, double>> ranked = new List<KeyValuePair<string, double>>(valueByRoot);
            ranked.Sort(
                delegate(KeyValuePair<string, double> a, KeyValuePair<string, double> b)
                {
                    return b.Value.CompareTo(a.Value);
                }
            );

            GiftArtEntry art = new GiftArtEntry();
            art.Gift = entry.Key;
            foreach (KeyValuePair<string, double> root in ranked)
            {
                string template = byId[root.Key].Template.ToString();
                if (!art.Templates.Contains(template))
                {
                    art.Templates.Add(template);
                }

                if (art.Templates.Count >= GiftArtItems)
                {
                    break;
                }
            }

            response.Gifts.Add(art);
        }

        return new ValueTask<string>(httpResponseUtil.NoBody(response));
    }

    public async ValueTask<string> Purchase(MongoId sessionId, PurchaseRequest? request, CancellationToken cancellationToken)
    {
        PurchaseResponse response;

        try
        {
            string? offerId = request == null ? null : request.OfferId;
            string? requestId = request == null ? null : request.RequestId;
            response = await store.PurchaseAsync(sessionId, offerId, requestId, request?.Price, cancellationToken);
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] purchase failed for " + PlayerName.Of(sessionId) + ": " + error);
            response = new PurchaseResponse();
            response.Error = "server_error";
            response.Message = error.Message;
        }

        return httpResponseUtil.NoBody(response);
    }

    public async ValueTask<string> Grant(MongoId sessionId, GrantRequest? request, CancellationToken cancellationToken)
    {
        PurchaseResponse response;

        try
        {
            long amount = request == null ? 0 : request.Amount;
            response = await store.GrantAsync(sessionId, amount, cancellationToken);
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] debug grant failed for " + PlayerName.Of(sessionId) + ": " + error);
            response = new PurchaseResponse();
            response.Error = "server_error";
            response.Message = error.Message;
        }

        return httpResponseUtil.NoBody(response);
    }

    public async ValueTask<string> ResetBalance(MongoId sessionId, CancellationToken cancellationToken)
    {
        PurchaseResponse response;

        try
        {
            response = await store.ResetBalanceAsync(sessionId, cancellationToken);
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] couldn't reset the TarCoins of " + PlayerName.Of(sessionId) + ": " + error);
            response = new PurchaseResponse();
            response.Error = "server_error";
            response.Message = error.Message;
        }

        return httpResponseUtil.NoBody(response);
    }

    public ValueTask<string> GetCatalog(MongoId sessionId, CatalogRequest? request)
    {
        CatalogResponse response;

        try
        {
            string? language = request == null ? null : request.Language;
            response = catalog.GetCatalog(language);
            response.Menu = StoreOptionalTabs.WithoutEmpty(response.Menu, response.Pages);

            response.Availability = requirements.ApplyTo(sessionId, response.Availability);
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] could not build the store catalog: " + error);
            response = new CatalogResponse();
            response.Ok = false;
            response.Error = error.Message;
        }

        return new ValueTask<string>(httpResponseUtil.NoBody(response));
    }
}
