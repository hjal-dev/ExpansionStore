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

    [JsonPropertyName("randomSales")]
    public bool RandomSales { get; set; } = true;

    [JsonPropertyName("randomSaleCards")]
    public int RandomSaleCards { get; set; } = 8;

    [JsonPropertyName("randomSaleMinPercent")]
    public int RandomSaleMinPercent { get; set; } = 15;

    [JsonPropertyName("randomSaleMaxPercent")]
    public int RandomSaleMaxPercent { get; set; } = 35;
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
