namespace SuperBuild.Server;

/// <summary>What was created at start-up, so the flea market part knows what to sell and for how much.</summary>
public static class BossRegistry
{
    public sealed record Entry(string Label, double Price);

    /// <summary>BOSS item id to its label and flea price in roubles, for every BOSS round that was created.</summary>
    public static readonly Dictionary<string, Entry> Created = new();
}
