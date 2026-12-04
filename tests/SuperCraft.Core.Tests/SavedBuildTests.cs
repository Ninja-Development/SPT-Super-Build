using SuperCraft.Core;
using Xunit;

public sealed class SavedBuildTests : IDisposable
{
    private readonly Dictionary<string, Part> _catalog = new();
    private readonly List<Offer> _offers = new();
    private readonly Weapon _gun = new("gun", "gun") { Ergonomics = 50, BaseRecoilVertical = 100, BaseRecoilHorizontal = 200 };
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "supercraft-" + Guid.NewGuid().ToString("N"));

    private string File_ => Path.Combine(_folder, "saved-builds.json");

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

    private static Slot Optional(string name, params string[] ids) => new(name, false, ids);

    private static SavedBuild Saved(params (string Path, string Id)[] parts) =>
        new() { Id = "1", Name = "mine", WeaponTemplateId = "gun", Parts = parts.ToDictionary(p => p.Path, p => p.Id) };

    private BuildResult Run(SavedBuild? saved, long money = long.MaxValue) =>
        BuildOptimizer.Optimize(_gun, _catalog, _offers, new BuildOptions { Money = money }, saved);

    private static string[] Ids(BuildResult r) => r.Steps.Select(s => s.Part.Id).OrderBy(i => i).ToArray();

    [Fact]
    public void UsesSavedScopeEvenWithWorseStatsAndKeepsEmptySlotsEmpty()
    {
        Add("myScope", ergo: -10, price: 50_000);
        Add("lightScope", ergo: -1);
        Add("grip", recoil: -10);
        _gun.Slots.Add(Optional("mod_scope", "myScope", "lightScope"));
        _gun.Slots.Add(Optional("mod_foregrip", "grip"));

        var r = Run(Saved(("mod_scope", "myScope")));

        Assert.Equal(new[] { "myScope" }, Ids(r));
        Assert.Empty(r.Substitutions);
        Assert.Equal(new[] { "grip" }, Ids(Run(null)));
    }

    [Fact]
    public void SubstitutesTheBestAlternativeWhenSavedPartIsUnavailable()
    {
        Add("gone", price: null);
        Add("heavy", ergo: -8);
        Add("light", ergo: -2);
        _gun.Slots.Add(Optional("mod_scope", "gone", "heavy", "light"));

        var r = Run(Saved(("mod_scope", "gone")));

        Assert.Equal(new[] { "light" }, Ids(r));
        var s = Assert.Single(r.Substitutions);
        Assert.Equal("gone", s.SavedPartId);
        Assert.Equal("light", s.Replacement!.Id);
    }

    [Fact]
    public void KeepsSavedChildPartOnASubstituteParent()
    {
        Add("goneMount", price: null).Slots.Add(Optional("mod_scope", "myScope"));
        Add("otherMount").Slots.Add(Optional("mod_scope", "myScope"));
        Add("noRail", recoil: -30);
        Add("myScope", ergo: -3);
        _gun.Slots.Add(Optional("mod_mount", "goneMount", "otherMount", "noRail"));

        var r = Run(Saved(("mod_mount", "goneMount"), ("mod_mount/mod_scope", "myScope")));

        Assert.Equal(new[] { "myScope", "otherMount" }, Ids(r));
        Assert.Single(r.Substitutions);
    }

    [Fact]
    public void SubstitutesWhenSavedPartIsTooExpensive()
    {
        Add("dear", price: 1000);
        Add("cheap", price: 100);
        _gun.Slots.Add(Optional("mod_tactical", "dear", "cheap"));

        var r = Run(Saved(("mod_tactical", "dear")), money: 500);

        Assert.Equal(new[] { "cheap" }, Ids(r));
        Assert.Single(r.Substitutions);
    }

    [Fact]
    public void KeepsSavedSmallMagazine()
    {
        Add("small").MagazineCapacity = 10;
        Add("standard").MagazineCapacity = 30;
        _gun.Slots.Add(Optional("mod_magazine", "small", "standard"));

        Assert.Equal(new[] { "small" }, Ids(Run(Saved(("mod_magazine", "small")))));
    }

    [Fact]
    public void RejectsBuildSavedForAnotherWeapon()
    {
        var other = Saved();
        other.WeaponTemplateId = "other";

        Assert.Throws<ArgumentException>(() => Run(other));
    }

    [Fact]
    public void StorePersistsAndNewestSaveBecomesActive()
    {
        var store = new SavedBuildStore(File_);
        var first = store.Save("Night", "gun", BuildRange.Mid, new Dictionary<string, string> { ["mod_scope"] = "a" });
        var second = store.Save("Day", "gun", BuildRange.Mid, new Dictionary<string, string> { ["mod_scope"] = "b" });

        var reloaded = new SavedBuildStore(File_);
        Assert.Equal(second.Id, reloaded.ActiveFor("gun", BuildRange.Mid)!.Id);
        Assert.Equal(2, reloaded.ForWeapon("gun").Count());
        Assert.Null(reloaded.ActiveFor("otherGun", BuildRange.Mid));

        reloaded.SetActive(first.Id);
        Assert.Equal("a", new SavedBuildStore(File_).ActiveFor("gun", BuildRange.Mid)!.Parts["mod_scope"]);
    }

    [Fact]
    public void SavingSameNameReplacesTheBuildAndKeepsItsId()
    {
        var store = new SavedBuildStore(File_);
        var first = store.Save("Night", "gun", BuildRange.Mid, new Dictionary<string, string> { ["mod_scope"] = "a" });
        var again = store.Save("night", "gun", BuildRange.Mid, new Dictionary<string, string> { ["mod_scope"] = "b" });

        Assert.Equal(first.Id, again.Id);
        Assert.Equal("b", Assert.Single(store.All).Parts["mod_scope"]);
    }

    [Fact]
    public void DeletingOrClearingGoesBackToDefault()
    {
        var store = new SavedBuildStore(File_);
        var build = store.Save("Night", "gun", BuildRange.Mid, new Dictionary<string, string>());
        store.ClearActive("gun", BuildRange.Mid);
        Assert.Null(store.ActiveFor("gun", BuildRange.Mid));
        store.Delete(build.Id);
        Assert.Empty(new SavedBuildStore(File_).All);
    }
}
