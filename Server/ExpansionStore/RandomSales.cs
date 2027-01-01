using System.Text.Json;
using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;

namespace ExpansionStore.Server;

public class RandomSalesData
{
    [JsonPropertyName("ends")]
    public DateTime Ends { get; set; }

    [JsonPropertyName("percents")]
    public Dictionary<string, int> Percents { get; set; } = new Dictionary<string, int>();
}

[Injectable(InjectionType.Singleton)]
public class RandomSales(ModSettings settings, ISptLogger<RandomSales> logger)
{
    private const int PercentStep = 5;
    private const int HighestPercent = 90;

    private readonly object _lock = new object();
    private RandomSalesData? _data;

    private string DataPath
    {
        get { return Path.Combine(settings.DataFolder, "random-sales.json"); }
    }

    public bool Enabled
    {
        get { return settings.Config.RandomSales && settings.Config.RandomSaleCards > 0; }
    }

    public bool NeedsNewCards(DateTime now)
    {
        lock (_lock)
        {
            return Enabled && Load().Ends <= now;
        }
    }

    public void Pick(List<string> offerIds, DateTime now)
    {
        lock (_lock)
        {
            RandomSalesData old = Load();
            if (!Enabled || old.Ends > now)
            {
                return;
            }

            int wanted = Math.Min(settings.Config.RandomSaleCards, offerIds.Count);
            List<string> fresh = new List<string>();
            List<string> repeats = new List<string>();
            foreach (string offerId in offerIds)
            {
                (old.Percents.ContainsKey(offerId) ? repeats : fresh).Add(offerId);
            }

            RandomSalesData data = new RandomSalesData();
            data.Ends = now.ToLocalTime().Date.AddDays(1).ToUniversalTime();
            while (data.Percents.Count < wanted)
            {
                List<string> pool = fresh.Count > 0 ? fresh : repeats;
                int index = Random.Shared.Next(pool.Count);
                data.Percents[pool[index]] = PickPercent();
                pool.RemoveAt(index);
            }

            _data = data;
            Save(data);
        }
    }

    public Dictionary<string, int> GetPercents(DateTime now)
    {
        lock (_lock)
        {
            RandomSalesData data = Load();
            return Enabled && data.Ends > now ? new Dictionary<string, int>(data.Percents) : new Dictionary<string, int>();
        }
    }

    public int GetPercent(string offerId, DateTime now)
    {
        lock (_lock)
        {
            RandomSalesData data = Load();
            return Enabled && data.Ends > now && data.Percents.TryGetValue(offerId, out int percent) ? percent : 0;
        }
    }

    public TimeSpan GetTimeLeft(DateTime now)
    {
        lock (_lock)
        {
            return Load().Ends - now;
        }
    }

    private int PickPercent()
    {
        int lowest = Math.Clamp(settings.Config.RandomSaleMinPercent, 1, HighestPercent);
        int highest = Math.Clamp(settings.Config.RandomSaleMaxPercent, lowest, HighestPercent);
        int steps = (highest - lowest) / PercentStep;
        return lowest + Random.Shared.Next(steps + 1) * PercentStep;
    }

    private RandomSalesData Load()
    {
        if (_data != null)
        {
            return _data;
        }

        try
        {
            if (File.Exists(DataPath))
            {
                _data = JsonSerializer.Deserialize<RandomSalesData>(File.ReadAllText(DataPath));
            }
        }
        catch (Exception error)
        {
            logger.Warning("[ExpansionStore] couldn't read random-sales.json, new sales are picked: " + error.Message);
        }

        _data ??= new RandomSalesData();
        _data.Percents ??= new Dictionary<string, int>();
        return _data;
    }

    private void Save(RandomSalesData data)
    {
        try
        {
            Directory.CreateDirectory(settings.DataFolder);
            string temp = DataPath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, DataPath, true);
        }
        catch (Exception error)
        {
            logger.Warning("[ExpansionStore] couldn't save random-sales.json, a server restart picks new sales: " + error.Message);
        }
    }
}
