using System.Text.Json;
using ExpansionStore.Api;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;

namespace ExpansionStore.Server;

[Injectable(TypePriority = OnLoadOrder.Routers)]
public class ApiBackendConnector(StoreApi store, ApiBackend backend) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        store.ConnectBackend(backend);
        return Task.CompletedTask;
    }
}

[Injectable(InjectionType.Singleton)]
public class ApiBackend(TarCoinLedger ledger, StoreService storeService, StoreCatalog catalog, TarCoinNotices notices) : IStoreBackend
{
    private const int RememberedRequests = 200;

    public bool Owns(MongoId sessionId, string offerId)
    {
        return ledger.Load(sessionId.ToString()).OwnedOffers.Contains(offerId);
    }

    public List<string> GetOwnedOffers(MongoId sessionId)
    {
        return new List<string>(ledger.Load(sessionId.ToString()).OwnedOffers);
    }

    public CardResult GrantCard(MongoId sessionId, string offerId, string reason, string requestId)
    {
        CardResult result = new CardResult();
        if (string.IsNullOrWhiteSpace(requestId) || requestId.Length > 64)
        {
            result.Error = "bad_request";
            result.Message = "a request id is needed, up to 64 characters";
            return result;
        }

        if (ledger.IsInsidePurchase)
        {
            result.Error = "inside_purchase";
            result.Message = "this can't run inside a purchase, use store.OnPurchased to act after it";
            return result;
        }

        PurchaseResponse response = storeService
            .GiveCardAsync(sessionId, offerId, "card-" + requestId, reason, CancellationToken.None)
            .GetAwaiter()
            .GetResult();
        result.Ok = response.Ok;
        result.Repeated = response.Repeated;
        result.Error = response.Error ?? "";
        result.Message = response.Message ?? "";
        return result;
    }

    public Dictionary<string, int> GetTokens(MongoId sessionId)
    {
        return new Dictionary<string, int>(ledger.Load(sessionId.ToString()).Tokens);
    }

    public CardResult ChangeTokens(MongoId sessionId, string tokenId, int change, string requestId)
    {
        CardResult result = new CardResult();
        if (string.IsNullOrWhiteSpace(requestId) || requestId.Length > 64)
        {
            result.Error = "bad_request";
            result.Message = "a request id is needed, up to 64 characters";
            return result;
        }

        if (ledger.IsInsidePurchase)
        {
            result.Error = "inside_purchase";
            result.Message = "this can't run inside a purchase, use store.OnPurchased to act after it";
            return result;
        }

        string profileId = sessionId.ToString();
        string key = "token-" + requestId;
        SemaphoreSlim profileLock = ledger.GetLock(profileId);
        profileLock.Wait();
        try
        {
            LedgerData data = ledger.Load(profileId);
            if (data.ModRequests.Contains(key))
            {
                result.Ok = true;
                result.Repeated = true;
                return result;
            }

            data.Tokens.TryGetValue(tokenId, out int have);
            if (have + change < 0)
            {
                result.Error = "not_enough_tokens";
                result.Message = "the player has " + have + " '" + tokenId + "' token(s)";
                return result;
            }

            data.Tokens[tokenId] = have + change;
            data.ModRequests.Add(key);
            if (data.ModRequests.Count > RememberedRequests)
            {
                data.ModRequests.RemoveRange(0, data.ModRequests.Count - RememberedRequests);
            }
            ledger.Save(profileId, data);
            notices.Ping(sessionId);
            result.Ok = true;
            return result;
        }
        finally
        {
            profileLock.Release();
        }
    }

    public string? FindOfferId(string addonId, string cardId)
    {
        if (!MongoId.IsValidMongoId(cardId))
        {
            return null;
        }

        if (!catalog.IsLoaded)
        {
            return cardId;
        }

        return FindAddonOffers(addonId).Contains(cardId) ? cardId : null;
    }

    public List<string> FindAddonOffers(string addonId)
    {
        List<string> result = new List<string>();
        foreach (ExtensionContent extension in catalog.GetExtensions())
        {
            if (extension.Addon == null || extension.Addon.Id != addonId)
            {
                continue;
            }

            foreach (JsonElement offer in extension.Offers)
            {
                result.Add(StoreCatalog.GetString(offer, "id"));
            }
        }

        return result;
    }
}
