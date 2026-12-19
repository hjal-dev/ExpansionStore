using System.Text.Json;
using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;

namespace ExpansionStore.Server;

public class AddonInfo
{
    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; } = 1;

    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("author")]
    public string Author { get; set; } = "";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0.0";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("requiresStoreVersion")]
    public string RequiresStoreVersion { get; set; } = "1.0.0";

    [JsonIgnore]
    public string Folder { get; set; } = "";

    [JsonIgnore]
    public string? Problem { get; set; }

    [JsonIgnore]
    public bool Disabled { get; set; }

    [JsonIgnore]
    public bool FromCode { get; set; }
}

public class AddonOverrides
{
    [JsonPropertyName("disabledAddons")]
    public List<string>? DisabledAddons { get; set; } = new List<string>();

    [JsonPropertyName("prices")]
    public Dictionary<string, int>? Prices { get; set; } = new Dictionary<string, int>();
}

[Injectable(InjectionType.Singleton)]
public class StoreAddons(ModSettings settings, CodeAddons codeAddons, ISptLogger<StoreAddons> logger)
{
    public const string InfoFileName = "addon.json";
    public const string ModSubFolder = "expansion-store";
    public const int SupportedSchema = 1;

    private readonly object _lock = new object();
    private List<AddonInfo>? _addons;
    private AddonOverrides? _overrides;

    public string AddonsFolder
    {
        get { return Path.Combine(settings.ModFolder, "addons"); }
    }

    public string OverridesPath
    {
        get { return Path.Combine(settings.ModFolder, "addon-overrides.json"); }
    }

    public string StoreVersion
    {
        get { return new ModMetadata().Version.ToString(); }
    }

    public AddonOverrides Overrides
    {
        get
        {
            GetAll();
            return _overrides!;
        }
    }

    public List<AddonInfo> GetAll()
    {
        lock (_lock)
        {
            if (_addons == null)
            {
                _overrides = LoadOverrides();
                _addons = FindAddons();
            }

            return _addons;
        }
    }

    public AddonInfo? FindByFolder(string folder)
    {
        foreach (AddonInfo addon in GetAll())
        {
            if (addon.Folder == folder)
            {
                return addon;
            }
        }

        return null;
    }

    private AddonOverrides LoadOverrides()
    {
        try
        {
            if (!File.Exists(OverridesPath))
            {
                JsonSerializerOptions indented = new JsonSerializerOptions();
                indented.WriteIndented = true;
                File.WriteAllText(OverridesPath, JsonSerializer.Serialize(new AddonOverrides(), indented));
            }

            AddonOverrides loaded = JsonSerializer.Deserialize<AddonOverrides>(File.ReadAllText(OverridesPath)) ?? new AddonOverrides();
            loaded.DisabledAddons ??= new List<string>();
            loaded.Prices ??= new Dictionary<string, int>();
            return loaded;
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] addon-overrides.json unreadable, no overrides used: " + error.Message);
            return new AddonOverrides();
        }
    }

    private List<AddonInfo> FindAddons()
    {
        List<string> folders = new List<string>();
        AddFoldersWithInfo(Path.Combine(settings.ModFolder, "store", "extensions"), folders);
        AddFoldersWithInfo(AddonsFolder, folders);

        DirectoryInfo? modsFolder = Directory.GetParent(
            settings.ModFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
        );
        if (modsFolder != null)
        {
            string[] mods = Directory.GetDirectories(modsFolder.FullName);
            Array.Sort(mods, string.CompareOrdinal);
            foreach (string mod in mods)
            {
                string folder = Path.Combine(mod, ModSubFolder);
                if (File.Exists(Path.Combine(folder, InfoFileName)))
                {
                    folders.Add(folder);
                }
            }
        }

        List<AddonInfo> found = new List<AddonInfo>();
        foreach (string folder in folders)
        {
            found.Add(ReadInfo(folder));
        }
        found.AddRange(codeAddons.FindInfos());

        List<AddonInfo> addons = new List<AddonInfo>();
        HashSet<string> takenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (AddonInfo addon in found)
        {
            if (addon.Problem == null && !takenIds.Add(addon.Id))
            {
                addon.Problem = "another add-on already uses the id '" + addon.Id + "'";
            }

            foreach (string disabled in _overrides!.DisabledAddons!)
            {
                if (string.Equals(disabled, addon.Id, StringComparison.OrdinalIgnoreCase))
                {
                    addon.Disabled = true;
                }
            }

            if (addon.Problem != null)
            {
                logger.Warning("[ExpansionStore] add-on at " + addon.Folder + " skipped: " + addon.Problem);
            }
            else if (addon.Disabled)
            {
                logger.Info("[ExpansionStore] add-on '" + addon.Name + "' is switched off in addon-overrides.json");
            }

            addons.Add(addon);
        }

        return addons;
    }

    private static void AddFoldersWithInfo(string parent, List<string> into)
    {
        if (!Directory.Exists(parent))
        {
            return;
        }

        string[] folders = Directory.GetDirectories(parent);
        Array.Sort(folders, string.CompareOrdinal);
        foreach (string folder in folders)
        {
            if (File.Exists(Path.Combine(folder, InfoFileName)))
            {
                into.Add(folder);
            }
        }
    }

    private AddonInfo ReadInfo(string folder)
    {
        AddonInfo addon;
        try
        {
            addon = JsonSerializer.Deserialize<AddonInfo>(File.ReadAllText(Path.Combine(folder, InfoFileName))) ?? new AddonInfo();
        }
        catch (Exception error)
        {
            addon = new AddonInfo();
            addon.Problem = InfoFileName + " unreadable: " + error.Message;
        }

        addon.Folder = folder;
        if (string.IsNullOrWhiteSpace(addon.Id))
        {
            addon.Id =
                Path.GetFileName(folder) == ModSubFolder
                    ? Path.GetFileName(Path.GetDirectoryName(folder) ?? folder)
                    : Path.GetFileName(folder);
        }
        if (string.IsNullOrWhiteSpace(addon.Name))
        {
            addon.Name = addon.Id;
        }

        if (addon.Problem == null && addon.SchemaVersion > SupportedSchema)
        {
            addon.Problem = "it was made for a newer Expansion Store (file format " + addon.SchemaVersion + ")";
        }

        if (
            addon.Problem == null
            && Version.TryParse(addon.RequiresStoreVersion, out Version? needed)
            && Version.TryParse(StoreVersion, out Version? current)
            && needed > current
        )
        {
            addon.Problem = "it needs Expansion Store " + addon.RequiresStoreVersion + ", this is " + StoreVersion;
        }

        return addon;
    }
}
