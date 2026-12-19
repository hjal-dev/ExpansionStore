using System.Text.Json;
using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;

namespace ExpansionStore.Server;

public class LedgerData
{
    [JsonPropertyName("version")]
    public int Version { get; set; } = 1;

    [JsonPropertyName("spent")]
    public long Spent { get; set; }

    [JsonPropertyName("bonusCredits")]
    public long BonusCredits { get; set; }

    [JsonPropertyName("ownedOffers")]
    public List<string> OwnedOffers { get; set; } = new List<string>();

    [JsonPropertyName("processedRequests")]
    public List<string> ProcessedRequests { get; set; } = new List<string>();

    [JsonPropertyName("stashRowsBought")]
    public int StashRowsBought { get; set; }

    [JsonPropertyName("stashRowsCharacter")]
    public long StashRowsCharacter { get; set; }

    [JsonPropertyName("tokens")]
    public Dictionary<string, int> Tokens { get; set; } = new Dictionary<string, int>();

    [JsonPropertyName("skippedTasks")]
    public Dictionary<string, long> SkippedTasks { get; set; } = new Dictionary<string, long>();

    [JsonPropertyName("modRequests")]
    public List<string> ModRequests { get; set; } = new List<string>();

    [JsonPropertyName("notices")]
    public List<string> Notices { get; set; } = new List<string>();

    [JsonPropertyName("history")]
    public List<LedgerEntry> History { get; set; } = new List<LedgerEntry>();

    [JsonPropertyName("bought")]
    public Dictionary<string, int> Bought { get; set; } = new Dictionary<string, int>();

    [JsonPropertyName("lastBought")]
    public Dictionary<string, string> LastBought { get; set; } = new Dictionary<string, string>();

    [JsonPropertyName("discountCode")]
    public string? DiscountCode { get; set; }

    [JsonPropertyName("usedCodes")]
    public List<string> UsedCodes { get; set; } = new List<string>();
}

public class LedgerEntry
{
    [JsonPropertyName("time")]
    public string Time { get; set; } = "";

    [JsonPropertyName("kind")]
    public string Kind { get; set; } = "";

    [JsonPropertyName("offerId")]
    public string? OfferId { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("amount")]
    public long Amount { get; set; }

    [JsonPropertyName("requestId")]
    public string? RequestId { get; set; }

    [JsonPropertyName("mod")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Mod { get; set; }
}

public class PurchaseScope
{
    public volatile bool Open = true;
}

[Injectable(InjectionType.Singleton)]
public class TarCoinLedger(ModSettings settings, ISptLogger<TarCoinLedger> logger)
{
    private static readonly JsonSerializerOptions _json = new JsonSerializerOptions { WriteIndented = true };

    private readonly Dictionary<string, SemaphoreSlim> _locks = new Dictionary<string, SemaphoreSlim>();
    private readonly object _locksGuard = new object();
    private readonly AsyncLocal<PurchaseScope?> _purchase = new AsyncLocal<PurchaseScope?>();

    public bool IsInsidePurchase
    {
        get
        {
            PurchaseScope? scope = _purchase.Value;
            return scope != null && scope.Open;
        }
    }

    public PurchaseScope EnterPurchase()
    {
        PurchaseScope scope = new PurchaseScope();
        _purchase.Value = scope;
        return scope;
    }

    public LedgerData Load(string profileId)
    {
        string path = PathFor(profileId);

        if (!File.Exists(path))
        {
            return new LedgerData();
        }

        string text = File.ReadAllText(path);
        LedgerData? data;

        try
        {
            data = JsonSerializer.Deserialize<LedgerData>(text, _json);
        }
        catch (JsonException error)
        {
            logger.Error("[ExpansionStore] TarCoin ledger for " + profileId + " is corrupt, refusing to use it: " + path);
            throw new InvalidDataException("TarCoin ledger is corrupt: " + path, error);
        }

        if (data == null)
        {
            throw new InvalidDataException("TarCoin ledger is empty: " + path);
        }

        if (data.OwnedOffers == null)
        {
            data.OwnedOffers = new List<string>();
        }

        if (data.ProcessedRequests == null)
        {
            data.ProcessedRequests = new List<string>();
        }

        if (data.SkippedTasks == null)
        {
            data.SkippedTasks = new Dictionary<string, long>();
        }

        if (data.ModRequests == null)
        {
            data.ModRequests = new List<string>();
        }

        if (data.Notices == null)
        {
            data.Notices = new List<string>();
        }

        if (data.History == null)
        {
            data.History = new List<LedgerEntry>();
        }

        return data;
    }

    public void Save(string profileId, LedgerData data)
    {
        string path = PathFor(profileId);
        string temp = path + ".tmp";

        File.WriteAllText(temp, JsonSerializer.Serialize(data, _json));

        if (File.Exists(path))
        {
            File.Replace(temp, path, null);
        }
        else
        {
            File.Move(temp, path);
        }
    }

    public SemaphoreSlim GetLock(string profileId)
    {
        ValidateId(profileId);

        lock (_locksGuard)
        {
            if (!_locks.ContainsKey(profileId))
            {
                _locks[profileId] = new SemaphoreSlim(1, 1);
            }

            return _locks[profileId];
        }
    }

    private string PathFor(string profileId)
    {
        ValidateId(profileId);
        return Path.Combine(settings.DataFolder, profileId + ".json");
    }

    private static void ValidateId(string profileId)
    {
        if (string.IsNullOrEmpty(profileId) || profileId.Length != 24)
        {
            throw new ArgumentException("Not a valid profile id: " + profileId);
        }

        foreach (char character in profileId)
        {
            bool isHex =
                (character >= '0' && character <= '9') || (character >= 'a' && character <= 'f') || (character >= 'A' && character <= 'F');

            if (!isHex)
            {
                throw new ArgumentException("Not a valid profile id: " + profileId);
            }
        }
    }
}
