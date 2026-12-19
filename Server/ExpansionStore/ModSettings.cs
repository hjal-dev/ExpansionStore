using System.Reflection;
using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Helpers.Server;

namespace ExpansionStore.Server;

public record ModConfig
{
    [JsonPropertyName("stashRowsCap")]
    public int StashRowsCap { get; set; } = 80;

    [JsonPropertyName("debugGrantEnabled")]
    public bool DebugGrantEnabled { get; set; } = false;

    [JsonPropertyName("loadExampleExtension")]
    public bool LoadExampleExtension { get; set; } = false;

    [JsonPropertyName("writeApiSnapshot")]
    public bool WriteApiSnapshot { get; set; } = true;

    [JsonPropertyName("exchangeLimitTarCoins")]
    public int ExchangeLimitTarCoins { get; set; } = 1000;

    [JsonPropertyName("exchangeWindowHours")]
    public double ExchangeWindowHours { get; set; } = 12;
}

[Injectable(InjectionType.Singleton)]
public class ModSettings(ModHelper modHelper, ISptLogger<ModSettings> logger)
{
    private readonly object _loadLock = new object();
    private ModConfig? _config;
    private string? _modFolder;

    public ModConfig Config
    {
        get
        {
            EnsureLoaded();
            return _config!;
        }
    }

    public string ModFolder
    {
        get
        {
            EnsureLoaded();
            return _modFolder!;
        }
    }

    public string DataFolder
    {
        get { return Path.Combine(ModFolder, "data"); }
    }

    public string DescribeChanges()
    {
        ModConfig normal = new ModConfig();
        List<string> changes = new List<string>();
        AddChange(changes, "stashRowsCap", Config.StashRowsCap, normal.StashRowsCap);
        AddChange(changes, "exchangeLimitTarCoins", Config.ExchangeLimitTarCoins, normal.ExchangeLimitTarCoins);
        AddChange(changes, "exchangeWindowHours", Config.ExchangeWindowHours, normal.ExchangeWindowHours);
        AddChange(changes, "debugGrantEnabled", Config.DebugGrantEnabled, normal.DebugGrantEnabled);
        return string.Join(", ", changes);
    }

    private static void AddChange(List<string> changes, string name, object value, object normal)
    {
        if (!value.Equals(normal))
        {
            changes.Add(name + " = " + value);
        }
    }

    private void EnsureLoaded()
    {
        if (_config != null)
        {
            return;
        }

        lock (_loadLock)
        {
            if (_config != null)
            {
                return;
            }

            _modFolder = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());

            ModConfig? loaded = null;
            try
            {
                loaded = modHelper.GetJsonDataFromFile<ModConfig>(_modFolder, "config.json");
            }
            catch (Exception error)
            {
                logger.Error("[ExpansionStore] config.json unreadable, using defaults: " + error.Message);
            }

            ModConfig config = loaded ?? new ModConfig();
            if (config.StashRowsCap < 0)
            {
                config.StashRowsCap = 0;
            }

            string dataFolder = Path.Combine(_modFolder, "data");
            Directory.CreateDirectory(dataFolder);

            _config = config;
        }
    }
}
