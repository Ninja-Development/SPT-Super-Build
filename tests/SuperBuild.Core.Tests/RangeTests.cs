using SuperBuild.Core;
using Xunit;

public sealed class RangeTests : IDisposable
{
    private readonly Dictionary<string, Part> _catalog = new();
    private readonly List<Offer> _offers = new();
    private readonly Weapon _gun = new("gun", "gun") { Ergonomics = 40, BaseRecoilVertical = 100, BaseRecoilHorizontal = 200 };
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "superbuild-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    private Part Add(string id, double ergo = 0, double recoil = 0, long? price = 100)
    {
        var part = new Part(id, id) { Ergonomics = ergo, RecoilPercent = recoil };
        _catalog[id] = part;
        if (price != null) _offers.Add(new Offer(id, SourceKind.Trader, "Mechanic", price.Value));
        return part;
    }

    private Part Optic(string id, double min, double max, double ergo = -3, long? price = 100)
    {
        var part = Add(id, ergo, price: price);
        part.Sight = SightKind.Optic;
        part.MinZoom = min;
        part.MaxZoom = max;
        return part;
    }

    private static Slot Optional(string name, params string[] ids) => new(name, false, ids);

    private BuildResult Run(BuildRange range, SavedBuild? saved = null) =>
        BuildOptimizer.Optimize(_gun, _catalog, _offers, RangeProfile.Options(range), saved);

    private static string[] Ids(BuildResult r) => r.Steps.Select(s => s.Part.Id).OrderBy(i => i).ToArray();

    [Theory]
    [InlineData(BuildRange.Close, "dot")]
    [InlineData(BuildRange.Mid, "lpvo")]
    [InlineData(BuildRange.Long, "sniper")]
    public void PicksAnOpticThatSuitsTheRange(BuildRange range, string expected)
    {
        Optic("dot", 1, 1);
        Optic("lpvo", 1, 6);
        Optic("sniper", 5, 25);
        _gun.Slots.Add(Optional("mod_scope", "dot", "lpvo", "sniper"));

        var r = Run(range);

        Assert.Equal(expected, r.Optic!.Part.Id);
        Assert.False(r.OpticMissing);
    }

    [Fact]
    public void FitsOnlyOneOpticEvenWithSeveralPlacesForOne()
    {
        Optic("dot", 1, 1, ergo: 5);
        _gun.Slots.Add(Optional("mod_scope", "dot"));
        _gun.Slots.Add(Optional("mod_scope_000", "dot"));

        Assert.Equal(new[] { "dot" }, Ids(Run(BuildRange.Close)));
    }

    [Fact]
    public void BuysAMountWhenTheOpticNeedsOne()
    {
        Add("mount", ergo: -2).Slots.Add(Optional("mod_scope", "sniper"));
        Optic("sniper", 5, 25, ergo: -8);
        _gun.Slots.Add(Optional("mod_mount", "mount"));

        Assert.Equal(new[] { "mount", "sniper" }, Ids(Run(BuildRange.Long)));
    }

    [Fact]
    public void ReportsWhenNoOpticSuitsTheRange()
    {
        Optic("dot", 1, 1, ergo: 5);
        _gun.Slots.Add(Optional("mod_scope", "dot"));

        var r = Run(BuildRange.Long);

        Assert.True(r.Success);
        Assert.True(r.OpticMissing);
        Assert.Empty(r.Steps);
    }

    [Fact]
    public void NeverPicksThermalOnItsOwn()
    {
        Optic("thermal", 1, 1, ergo: 20).Sight = SightKind.Special;
        _gun.Slots.Add(Optional("mod_scope", "thermal"));

        Assert.Empty(Run(BuildRange.Close).Steps);
    }

    [Fact]
    public void RangeChangesWhichStockWins()
    {
        Add("light", ergo: 20, recoil: -10);
        Add("heavy", ergo: 0, recoil: -22);
        _gun.Slots.Add(Optional("mod_stock", "light", "heavy"));

        Assert.Equal(new[] { "light" }, Ids(Run(BuildRange.Close)));
        Assert.Equal(new[] { "heavy" }, Ids(Run(BuildRange.Long)));
    }

    [Fact]
    public void LongRangePrefersTheFasterMorePreciseBarrel()
    {
        var shortBarrel = Add("short", ergo: -5);
        shortBarrel.VelocityPercent = -15;
        shortBarrel.BarrelSpread = 0.07;
        var longBarrel = Add("long", ergo: -25);
        longBarrel.BarrelSpread = 0.05;
        _gun.Slots.Add(new Slot("mod_barrel", true, new[] { "short", "long" }));

        Assert.Equal(new[] { "short" }, Ids(Run(BuildRange.Close)));
        Assert.Equal(new[] { "long" }, Ids(Run(BuildRange.Long)));
    }

    [Fact]
    public void SavedOpticIsKeptEvenIfItDoesNotSuitTheRange()
    {
        Optic("dot", 1, 1);
        Optic("sniper", 5, 25);
        _gun.Slots.Add(Optional("mod_scope", "dot", "sniper"));
        var saved = new SavedBuild { WeaponTemplateId = "gun", Range = BuildRange.Long, Parts = { ["mod_scope"] = "dot" } };

        var r = Run(BuildRange.Long, saved);

        Assert.Equal(new[] { "dot" }, Ids(r));
        Assert.Empty(r.Substitutions);
    }

    [Fact]
    public void UnavailableSavedScopeIsReplacedWithOneForTheRange()
    {
        Optic("gone", 5, 25, price: null);
        Optic("dot", 1, 1, ergo: 0);
        Optic("sniper", 5, 25, ergo: -8);
        _gun.Slots.Add(Optional("mod_scope", "gone", "dot", "sniper"));
        var saved = new SavedBuild { WeaponTemplateId = "gun", Range = BuildRange.Long, Parts = { ["mod_scope"] = "gone" } };

        Assert.Equal(new[] { "sniper" }, Ids(Run(BuildRange.Long, saved)));
    }

    [Fact]
    public void SavedBuildsAreKeptSeparatelyPerRange()
    {
        string file = Path.Combine(_folder, "saved-builds.json");
        var store = new SavedBuildStore(file);
        var close = store.Save("Mine", "gun", BuildRange.Close, new Dictionary<string, string> { ["mod_scope"] = "dot" });
        var far = store.Save("Mine", "gun", BuildRange.Long, new Dictionary<string, string> { ["mod_scope"] = "sniper" });

        var reloaded = new SavedBuildStore(file);
        Assert.NotEqual(close.Id, far.Id);
        Assert.Equal(close.Id, reloaded.ActiveFor("gun", BuildRange.Close)!.Id);
        Assert.Equal(far.Id, reloaded.ActiveFor("gun", BuildRange.Long)!.Id);
        Assert.Null(reloaded.ActiveFor("gun", BuildRange.Mid));
    }

    [Fact]
    public void RejectsSavedBuildFromAnotherRange()
    {
        var saved = new SavedBuild { WeaponTemplateId = "gun", Range = BuildRange.Close };

        Assert.Throws<ArgumentException>(() => Run(BuildRange.Long, saved));
    }
}
