using ExpansionStore.Api;
using Microsoft.AspNetCore.Components;

namespace ExpansionStore.Server.Shop.Web.Components;

public partial class TokenPanel
{
    private readonly Dictionary<string, string> _picked = new Dictionary<string, string>();

    [CascadingParameter(Name = "ShopLanguage")]
    public string Language { get; set; } = "en";

    [Parameter]
    public List<ShopBlock> Blocks { get; set; } = new List<ShopBlock>();

    [Parameter]
    public Dictionary<string, ShopPrice> Prices { get; set; } = new Dictionary<string, ShopPrice>();

    [Parameter]
    public Dictionary<string, int> Owned { get; set; } = new Dictionary<string, int>();

    [Parameter]
    public EventCallback<string> OnBuy { get; set; }

    private ShopBlock? FindBlock(TokenPack pack)
    {
        string offerId = TokenOffers.OfferIdFor(pack);
        foreach (ShopBlock block in Blocks)
        {
            if (block.OfferId.ToString() == offerId)
            {
                return block;
            }
        }

        return null;
    }

    private List<TokenPack> ShownPacks(string kind)
    {
        List<TokenPack> shown = new List<TokenPack>();
        foreach (TokenPack pack in TokenOffers.PacksOf(kind))
        {
            if (FindBlock(pack) != null)
            {
                shown.Add(pack);
            }
        }

        return shown;
    }

    private TokenPack PickedPack(string kind, List<TokenPack> packs)
    {
        if (_picked.TryGetValue(kind, out string? offerId))
        {
            foreach (TokenPack pack in packs)
            {
                if (TokenOffers.OfferIdFor(pack) == offerId)
                {
                    return pack;
                }
            }
        }

        return packs[0];
    }

    private void Pick(TokenPack pack)
    {
        _picked[pack.Kind] = TokenOffers.OfferIdFor(pack);
    }

    private TokenKind? SoldToken(string offerId, out int count)
    {
        count = 0;
        OfferGrant? grant = Catalog.GetGrant(offerId);
        if (grant == null || grant.Tokens.Count != 1)
        {
            return null;
        }

        (string tokenId, count) = grant.Tokens.First();
        return count > 0 ? Api.FindToken(tokenId) : null;
    }

    private static string PictureOf(TokenKind token)
    {
        return File.Exists(token.Icon) ? TokenOffers.PictureFor(token.Id) : "";
    }
}
