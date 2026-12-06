using System;
using System.Collections.Generic;

namespace SuperCraft.Core
{
    public sealed class Slot
    {
        public Slot(string name, bool required, IEnumerable<string> allowedIds)
        {
            Name = name;
            Required = required;
            AllowedIds = new List<string>(allowedIds);
        }

        public string Name { get; }
        public bool Required { get; }
        public IReadOnlyList<string> AllowedIds { get; }
    }

    /// <summary>A weapon part template.</summary>
    public class Part
    {
        public Part(string id, string name)
        {
            Id = id;
            Name = name;
        }

        public string Id { get; }
        public string Name { get; }
        public double Ergonomics { get; set; }

        /// <summary>Percent change to the weapon's base recoil. Negative is better.</summary>
        public double RecoilPercent { get; set; }

        /// <summary>Percent change to bullet speed. Positive is better.</summary>
        public double VelocityPercent { get; set; }

        /// <summary>Percent change to accuracy. Positive is better.</summary>
        public double AccuracyPercent { get; set; }

        /// <summary>A barrel's own spread (smaller is better). 0 for anything that is not a barrel.</summary>
        public double BarrelSpread { get; set; }

        public SightKind Sight { get; set; }
        public double MinZoom { get; set; } = 1;
        public double MaxZoom { get; set; } = 1;

        /// <summary>0 for anything that is not a magazine.</summary>
        public int MagazineCapacity { get; set; }

        /// <summary>Has a visible red aiming laser. See <see cref="TacticalDevices"/>.</summary>
        public bool HasRedLaser { get; set; }

        /// <summary>Has a white-light flashlight (not only infrared). See <see cref="TacticalDevices"/>.</summary>
        public bool HasLight { get; set; }

        /// <summary>A suppressor (the game's "Silencer" item type).</summary>
        public bool IsSuppressor { get; set; }

        public List<Slot> Slots { get; } = new List<Slot>();
        public HashSet<string> ConflictingIds { get; } = new HashSet<string>();
    }

    /// <summary>Suppressor or not.</summary>
    public enum MuzzleChoice
    {
        /// <summary>Whichever gives the better stats.</summary>
        Any,
        /// <summary>No suppressor, unless the weapon cannot work without one (an integral suppressor).</summary>
        Loud,
        /// <summary>A suppressor wherever one fits and can be had, even at a cost in stats.</summary>
        Silenced
    }

    public sealed class Weapon : Part
    {
        public Weapon(string id, string name) : base(id, name) { }

        public double BaseRecoilVertical { get; set; }
        public double BaseRecoilHorizontal { get; set; }
    }

    public enum SourceKind
    {
        /// <summary>Pinned by the caller and already on the weapon.</summary>
        Installed,
        Stash,
        Trader,
        Flea
    }

    /// <summary>
    /// One way to obtain a part. Only pass offers the player can really use right now
    /// (trader loyalty level, flea unlock level and flea bans are the caller's job).
    /// </summary>
    public sealed class Offer
    {
        public const int Unlimited = int.MaxValue;

        public Offer(string partId, SourceKind source, string seller, long priceRoubles, int quantity = Unlimited)
        {
            if (priceRoubles < 0) throw new ArgumentOutOfRangeException(nameof(priceRoubles));
            PartId = partId;
            Source = source;
            Seller = seller;
            PriceRoubles = priceRoubles;
            Quantity = quantity;
        }

        public string PartId { get; }
        public SourceKind Source { get; }
        public string Seller { get; }
        public long PriceRoubles { get; }
        public int Quantity { get; }

        public static Offer FromStash(string partId, int quantity) =>
            new Offer(partId, SourceKind.Stash, "Stash", 0, quantity);
    }

    public sealed class BuildOptions
    {
        /// <summary>
        /// The chosen range, or null for none. With a range, one optic that suits it is added where possible
        /// and unsuitable optics are not used. Start from <see cref="RangeProfile.Options"/>.
        /// </summary>
        public BuildRange? Range { get; set; }

        /// <summary>Score gained per 1% of bullet speed.</summary>
        public double VelocityWeight { get; set; }

        /// <summary>Score gained per 1% of accuracy.</summary>
        public double AccuracyWeight { get; set; }

        /// <summary>Score lost per 0.001 of barrel spread.</summary>
        public double BarrelPrecisionWeight { get; set; }

        /// <summary>Score gained per 1% of recoil removed.</summary>
        public double RecoilWeight { get; set; } = 1.0;

        /// <summary>Score gained per point of ergonomics.</summary>
        public double ErgonomicsWeight { get; set; } = 0.5;

        /// <summary>
        /// Fit a part with a red laser where one fits and can be had, even at a cost in stats. One is enough.
        /// </summary>
        public bool WantRedLaser { get; set; }

        /// <summary>Fit a flashlight where one fits and can be had, even at a cost in stats. One is enough.</summary>
        public bool WantLight { get; set; }

        /// <summary>Whether the build must carry a suppressor, must not, or may go either way.</summary>
        public MuzzleChoice Muzzle { get; set; }

        /// <summary>Slots filled even though the game does not require them.</summary>
        public HashSet<string> AlwaysFill { get; } = new HashSet<string> { "mod_magazine" };

        /// <summary>
        /// Smallest magazine wanted. Where no available magazine is that big, <see cref="MagazineFloor"/> applies
        /// instead, and where none reaches that either, any magazine will do.
        /// </summary>
        public int MinMagazineCapacity { get; set; } = 20;

        /// <summary>Smallest magazine to accept when none reaches <see cref="MinMagazineCapacity"/>.</summary>
        public int MagazineFloor { get; set; } = 20;

        /// <summary>Score gained per round a magazine holds, up to <see cref="MagazineRoundsCap"/> rounds.</summary>
        public double MagazineRoundWeight { get; set; }

        /// <summary>Rounds beyond this add nothing to a magazine's score.</summary>
        public int MagazineRoundsCap { get; set; } = 30;

        /// <summary>
        /// Parts to keep, such as the player's sight. Key is the slot path from the weapon,
        /// for example "mod_reciever/mod_scope"; value is the part id.
        /// </summary>
        public Dictionary<string, string> Pinned { get; } = new Dictionary<string, string>();

        /// <summary>Roubles the player has. The build never costs more than this.</summary>
        public long Money { get; set; } = long.MaxValue;

        /// <summary>Search effort limit. If reached, the best build found so far is returned.</summary>
        public int MaxSearchSteps { get; set; } = 2_000_000;
    }

    public sealed class BuildStep
    {
        public BuildStep(string slotPath, Part part, Offer offer)
        {
            SlotPath = slotPath;
            Part = part;
            Offer = offer;
        }

        public string SlotPath { get; }
        public Part Part { get; }
        public Offer Offer { get; }
    }

    public sealed class BuildResult
    {
        public bool Success { get; internal set; }
        public string? FailureReason { get; internal set; }

        /// <summary>In install order: a parent part always comes before the parts attached to it.</summary>
        public IReadOnlyList<BuildStep> Steps { get; internal set; } = Array.Empty<BuildStep>();

        public long TotalCost { get; internal set; }
        public double Ergonomics { get; internal set; }
        public double RecoilVertical { get; internal set; }
        public double RecoilHorizontal { get; internal set; }

        /// <summary>The optic in the build, if a range was chosen and one could be fitted.</summary>
        public BuildStep? Optic { get; internal set; }

        /// <summary>True when a range was chosen but no optic could be fitted.</summary>
        public bool OpticMissing { get; internal set; }

        /// <summary>True when a red laser was wanted but none could be fitted.</summary>
        public bool LaserMissing { get; internal set; }

        /// <summary>True when a flashlight was wanted but none could be fitted.</summary>
        public bool LightMissing { get; internal set; }

        /// <summary>True when a suppressed build was asked for but no suppressor could be fitted.</summary>
        public bool SuppressorMissing { get; internal set; }

        /// <summary>The saved build that was followed, or null for a default best build.</summary>
        public SavedBuild? SavedBuild { get; internal set; }

        /// <summary>Saved parts that could not be used.</summary>
        public IReadOnlyList<Substitution> Substitutions { get; internal set; } = Array.Empty<Substitution>();

        /// <summary>False when the search limit was hit, so a better build may exist.</summary>
        public bool ProvenBest { get; internal set; }
    }
}
