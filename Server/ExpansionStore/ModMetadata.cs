using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Web;

namespace ExpansionStore.Server;

public record ModMetadata : IModMetadata, IModBlazorMetadata
{
    public string ModGuid { get; init; } = "com.hj.expansionstore.server";
    public string Name { get; init; } = "Expansion Store";
    public string Author { get; init; } = "hj";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new(StoreReleaseVersion.Value);
    public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.0");
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "CC-BY-NC-SA-4.0";
    public bool HasPrepatcher { get; init; } = false;

    public string? WWWRootUrl { get; init; }

    public string? HomePage { get; init; }
    public string? HomePageDescription { get; init; }
}
