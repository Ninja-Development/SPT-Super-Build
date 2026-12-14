using SPTarkov.Server.Core.Models.Spt.Mod;

namespace SuperBuild.Server;

/// <summary>Read by the SPT server when it loads the mod.</summary>
public record ModMetadata : IModMetadata
{
    // The same GUID as the client plugin: the two parts are one mod.
    public string ModGuid { get; init; } = "com.superbuild.weaponbuilder";
    public string Name { get; init; } = "Super Build";
    public string Author { get; init; } = "Ninja-Development";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("1.1.0");
    // The minimum must match the SPTushonka NuGet version in the .csproj.
    public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.6");
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; } = "https://github.com/Ninja-Development/SPT-Super-Build";
    public string License { get; init; } = "MIT";
    public bool HasPrepatcher { get; init; } = false;
}
