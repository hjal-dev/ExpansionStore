using System.Text.Json.Serialization;
using SPTarkov.Server.Core.Models.Common;

namespace ExpansionStore.Server.Shop;

public sealed record ShopContent
{
    [JsonPropertyName("menu")]
    public List<ShopMenuItem> Menu { get; set; } = new List<ShopMenuItem>();

    [JsonPropertyName("pages")]
    public List<ShopPage> Pages { get; set; } = new List<ShopPage>();

    [JsonPropertyName("offers")]
    public List<ShopOffer> Offers { get; set; } = new List<ShopOffer>();

    [JsonPropertyName("prices")]
    public List<ShopPrice> Prices { get; set; } = new List<ShopPrice>();

    [JsonPropertyName("locale")]
    public Dictionary<string, Dictionary<string, string>> Locale { get; set; } = new Dictionary<string, Dictionary<string, string>>();
}

public sealed record ShopMenuItem
{
    [JsonPropertyName("id")]
    public MongoId Id { get; set; }

    [JsonPropertyName("pageId")]
    public MongoId? PageId { get; set; }

    [JsonPropertyName("parentId")]
    public string? ParentId { get; set; }

    [JsonPropertyName("nameKey")]
    public string? NameKey { get; set; }

    [JsonPropertyName("order")]
    public int Order { get; set; }

    [JsonPropertyName("iconUrl")]
    public string? IconUrl { get; set; }

    [JsonPropertyName("selectedIconUrl")]
    public string? SelectedIconUrl { get; set; }

    [JsonPropertyName("soundTheme")]
    public string? SoundTheme { get; set; }

    [JsonPropertyName("backgroundUrl")]
    public string? BackgroundUrl { get; set; }

    [JsonPropertyName("labels")]
    public List<string> Labels { get; set; } = new List<string>();
}

public sealed record ShopPage
{
    [JsonPropertyName("id")]
    public MongoId Id { get; set; }

    [JsonPropertyName("blocks")]
    public List<ShopBlock> Blocks { get; set; } = new List<ShopBlock>();
}

public sealed record ShopBlock
{
    [JsonPropertyName("offerId")]
    public MongoId OfferId { get; set; }

    [JsonPropertyName("nameKey")]
    public string? NameKey { get; set; }

    [JsonPropertyName("subtitleKey")]
    public string? SubtitleKey { get; set; }

    [JsonPropertyName("additionalSubtitleKey")]
    public string? AdditionalSubtitleKey { get; set; }

    [JsonPropertyName("additionalSubtitleLabelKey")]
    public string? AdditionalSubtitleLabelKey { get; set; }

    [JsonPropertyName("purchasePopupImage")]
    public string? PurchasePopupImage { get; set; }

    [JsonPropertyName("images")]
    public List<string> Images { get; set; } = new List<string>();

    [JsonPropertyName("movingImage")]
    public string? MovingImage { get; set; }

    [JsonPropertyName("movingMode")]
    public string? MovingMode { get; set; }

    [JsonPropertyName("position")]
    public ShopGridPosition Position { get; set; } = new ShopGridPosition();

    [JsonPropertyName("aspectRatio")]
    public string AspectRatio { get; set; } = "1:1";

    [JsonPropertyName("purchaseMethod")]
    public string PurchaseMethod { get; set; } = "INTERNAL_CURRENCY";

    [JsonPropertyName("itemsCount")]
    public int ItemsCount { get; set; } = 1;

    [JsonPropertyName("countable")]
    public bool Countable { get; set; }

    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; } = new List<string>();

    [JsonPropertyName("scope")]
    public List<string> Scope { get; set; } = new List<string>();

    [JsonPropertyName("type")]
    public string? Type { get; set; }
}

public sealed record ShopGridPosition
{
    [JsonPropertyName("x")]
    public int X { get; set; }

    [JsonPropertyName("y")]
    public int Y { get; set; }
}

public sealed record ShopOffer
{
    [JsonPropertyName("id")]
    public MongoId Id { get; set; }

    [JsonPropertyName("nameKey")]
    public string? NameKey { get; set; }

    [JsonPropertyName("descriptionKey")]
    public string? DescriptionKey { get; set; }

    [JsonPropertyName("subtitleKey")]
    public string? SubtitleKey { get; set; }

    [JsonPropertyName("purchaseMethod")]
    public string PurchaseMethod { get; set; } = "INTERNAL_CURRENCY";

    [JsonPropertyName("countable")]
    public bool Countable { get; set; }

    [JsonPropertyName("detailImages")]
    public List<ShopDetailImage> DetailImages { get; set; } = new List<ShopDetailImage>();

    [JsonPropertyName("items")]
    public List<ShopOfferItem> Items { get; set; } = new List<ShopOfferItem>();

    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; } = new List<string>();

    [JsonPropertyName("relatedOffers")]
    public List<ShopRelatedOffer> RelatedOffers { get; set; } = new List<ShopRelatedOffer>();

    [JsonPropertyName("showBundleComposition")]
    public bool ShowBundleComposition { get; set; }

    [JsonPropertyName("additionalDemonstrationItems")]
    public List<ShopDemonstrationItem> DemonstrationItems { get; set; } = new List<ShopDemonstrationItem>();

    [JsonPropertyName("showRelatedOffers")]
    public bool ShowRelatedOffers { get; set; }

    [JsonPropertyName("productTint")]
    public string? ProductTint { get; set; }
}

public sealed record ShopDemonstrationItem
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "Image";

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; set; }

    [JsonPropertyName("thumbUrl")]
    public string? ThumbUrl { get; set; }

    [JsonPropertyName("sound")]
    public string? Sound { get; set; }

    [JsonPropertyName("voiceId")]
    public string? VoiceId { get; set; }

    [JsonPropertyName("faction")]
    public string? Faction { get; set; }

    [JsonPropertyName("clips")]
    public List<string> Clips { get; set; } = new List<string>();
}

public static class ShopDemonstrationItemType
{
    public const string Image = "Image";
    public const string Sound = "Sound";
}

public enum ShopPurchaseOutcome
{
    Success,
    OfferNotFound,
    PurchaseLimitExceeded,
    NotDeliverable,
    InsufficientBalance,
    PriceChanged,
}

public sealed record ShopPurchaseReceipt(ShopPurchaseOutcome Outcome, string? TransactionId = null)
{
    public int Bought { get; init; }

    public ShopPurchaseOutcome StoppedBy { get; init; }
}

public static class ShopPurchaseOutcomeExtensions
{
    public static string NotificationKey(this ShopPurchaseOutcome result)
    {
        switch (result)
        {
            case ShopPurchaseOutcome.PriceChanged:
                return "priceChanged";
            case ShopPurchaseOutcome.OfferNotFound:
                return "offerNotFoundError";
            case ShopPurchaseOutcome.PurchaseLimitExceeded:
                return "purchaseLimitExceededError";
            case ShopPurchaseOutcome.InsufficientBalance:
                return "insufficientBalanceError";
            default:
                return "error";
        }
    }
}

public sealed record ShopDetailImage
{
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("thumbUrl")]
    public string? ThumbUrl { get; set; }
}

public sealed record ShopOfferItem
{
    [JsonPropertyName("id")]
    public MongoId? OfferId { get; set; }

    [JsonPropertyName("nameKey")]
    public string? NameKey { get; set; }

    [JsonPropertyName("descriptionKey")]
    public string? DescriptionKey { get; set; }

    [JsonPropertyName("images")]
    public List<ShopRelatedImage> Images { get; set; } = new List<ShopRelatedImage>();

    [JsonPropertyName("customizationId")]
    public string? CustomizationId { get; set; }

    [JsonPropertyName("customizationType")]
    public string? CustomizationType { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("rowsCount")]
    public int RowsCount { get; set; }

    [JsonPropertyName("amount")]
    public int Amount { get; set; }
}

public sealed record ShopRelatedOffer
{
    [JsonPropertyName("id")]
    public MongoId Id { get; set; }

    [JsonPropertyName("nameKey")]
    public string? NameKey { get; set; }

    [JsonPropertyName("descriptionKey")]
    public string? DescriptionKey { get; set; }

    [JsonPropertyName("images")]
    public List<ShopRelatedImage> Images { get; set; } = new List<ShopRelatedImage>();
}

public sealed record ShopRelatedImage
{
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("aspectRatio")]
    public string? AspectRatio { get; set; }
}

public sealed record ShopPrice
{
    [JsonPropertyName("id")]
    public MongoId Id { get; set; }

    [JsonPropertyName("amount")]
    public int Amount { get; set; }

    [JsonPropertyName("amountWithDiscount")]
    public int AmountWithDiscount { get; set; }

    [JsonPropertyName("multiplier")]
    public int Multiplier { get; set; } = 1;

    [JsonPropertyName("status")]
    public string Status { get; set; } = "AVAILABLE";
}
