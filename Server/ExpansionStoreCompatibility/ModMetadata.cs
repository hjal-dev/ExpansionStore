using SPTarkov.Server.Core.Models.Spt.Mod;

namespace ExpansionStore.Compatibility;

// Mods made for 1.0 ask for this id, and many only accept 1.0.x.
public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.hj.expansionstore.server";
    public string Name { get; init; } = "Expansion Store Compatibility";
    public string Author { get; init; } = "hj";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("1.0.99");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.0");
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; } =
        new Dictionary<string, SemanticVersioning.Range> { { "com.hj.expansionstore", new("^1.1.0") } };
    public string? Url { get; init; }
    public string License { get; init; } = "CC-BY-NC-SA-4.0";
    public bool HasPrepatcher { get; init; } = false;
}
