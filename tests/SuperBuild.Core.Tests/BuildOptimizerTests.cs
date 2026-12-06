using SuperBuild.Core;
using Xunit;

public class BuildOptimizerTests
{
    private readonly Dictionary<string, Part> _catalog = new();
    private readonly List<Offer> _offers = new();
    private readonly Weapon _gun = new("gun", "gun") { Ergonomics = 50, BaseRecoilVertical = 100, BaseRecoilHorizontal = 200 };

    private Part Add(string id, double ergo = 0, double recoil = 0, long? price = 100)
    {
        var part = new Part(id, id) { Ergonomics = ergo, RecoilPercent = recoil };
        _catalog[id] = part;
        if (price != null) _offers.Add(new Offer(id, SourceKind.Trader, "Mechanic", price.Value));
        return part;
    }

    private static Slot Optional(string name, params string[] ids) => new(name, false, ids);
    private static Slot Required(string name, params string[] ids) => new(name, true, ids);

    private BuildResult Run(BuildOptions? options = null) => BuildOptimizer.Optimize(_gun, _catalog, _offers, options);

    private static string[] Ids(BuildResult r) => r.Steps.Select(s => s.Part.Id).ToArray();

    private static BuildOptions WantLaserAndLight() => new() { WantRedLaser = true, WantLight = true };

    [Fact]
    public void FitsRedLaserAndLightEvenAtACostInStats()
    {
        Add("laser", ergo: -2).HasRedLaser = true;
        Add("light", ergo: -2).HasLight = true;
        _gun.Slots.Add(Optional("mod_tactical_000", "laser"));
        _gun.Slots.Add(Optional("mod_tactical_001", "light"));

        var r = Run(WantLaserAndLight());

        Assert.Equal(new[] { "laser", "light" }, Ids(r).OrderBy(id => id));
        Assert.False(r.LaserMissing);
        Assert.False(r.LightMissing);
    }

    [Fact]
    public void LeavesLaserAndLightOffWhenNotWanted()
    {
        Add("laser", ergo: -2).HasRedLaser = true;
        Add("light", ergo: -2).HasLight = true;
        _gun.Slots.Add(Optional("mod_tactical_000", "laser"));
        _gun.Slots.Add(Optional("mod_tactical_001", "light"));

        Assert.Empty(Ids(Run()));
    }

    [Fact]
    public void OneComboDeviceCoversBothAndNoSecondDeviceIsAdded()
    {
        var combo = Add("combo", ergo: -1);
        combo.HasRedLaser = combo.HasLight = true;
        Add("light", ergo: -1).HasLight = true;
        _gun.Slots.Add(Optional("mod_tactical_000", "combo", "light"));
        _gun.Slots.Add(Optional("mod_tactical_001", "combo", "light"));

        Assert.Equal(new[] { "combo" }, Ids(Run(WantLaserAndLight())));
    }

    [Fact]
    public void AddsAMountWhenThatIsTheOnlyWayToFitTheLaser()
    {
        Add("mount", ergo: -1).Slots.Add(Optional("mod_tactical", "laser"));
        Add("laser", ergo: -1).HasRedLaser = true;
        _gun.Slots.Add(Optional("mod_mount", "mount"));

        var r = Run(new BuildOptions { WantRedLaser = true });

        Assert.Equal(new[] { "mount", "laser" }, Ids(r));
    }

    [Fact]
    public void ReportsWhenNoLaserOrLightCanBeFitted()
    {
        Add("stock", recoil: -10);
        _gun.Slots.Add(Optional("mod_stock", "stock"));

        var r = Run(WantLaserAndLight());

        Assert.True(r.Success);
        Assert.True(r.LaserMissing);
        Assert.True(r.LightMissing);
    }

    [Fact]
    public void PicksBestScoreAndComputesStats()
    {
        Add("weak", recoil: -5);
        Add("strong", ergo: 4, recoil: -20);
        _gun.Slots.Add(Optional("mod_stock", "weak", "strong"));

        var r = Run();

        Assert.True(r.Success);
        Assert.True(r.ProvenBest);
        Assert.Equal(new[] { "strong" }, Ids(r));
        Assert.Equal(54, r.Ergonomics);
        Assert.Equal(80, r.RecoilVertical, 6);
        Assert.Equal(160, r.RecoilHorizontal, 6);
    }

    [Fact]
    public void CountsChildPartsWhenChoosingParent()
    {
        Add("plain", recoil: -10);
        Add("rail").Slots.Add(Optional("mod_foregrip", "grip"));
        Add("grip", recoil: -15);
        _gun.Slots.Add(Required("mod_handguard", "plain", "rail"));

        Assert.Equal(new[] { "rail", "grip" }, Ids(Run()));
    }

    [Fact]
    public void RespectsConflictsDeclaredOnEitherPart()
    {
        Add("stock", recoil: -20);
        Add("grip", recoil: -10).ConflictingIds.Add("stock");
        Add("otherGrip", recoil: -3);
        _gun.Slots.Add(Optional("mod_pistol_grip", "grip", "otherGrip"));
        _gun.Slots.Add(Optional("mod_stock", "stock"));

        Assert.Equal(new[] { "otherGrip", "stock" }, Ids(Run()).OrderBy(id => id));
    }

    [Fact]
    public void LeavesHarmfulOptionalSlotEmptyButFillsRequiredOne()
    {
        Add("bad", ergo: -5);
        Add("alsoBad", ergo: -2);
        _gun.Slots.Add(Optional("mod_tactical", "bad"));
        _gun.Slots.Add(Required("mod_charge", "bad", "alsoBad"));

        Assert.Equal(new[] { "alsoBad" }, Ids(Run()));
    }

    [Fact]
    public void FailsWhenRequiredPartCannotBeBought()
    {
        Add("receiver", price: null);
        _gun.Slots.Add(Required("mod_reciever", "receiver"));

        var r = Run();

        Assert.False(r.Success);
        Assert.NotNull(r.FailureReason);
    }

    [Fact]
    public void UsesStashFirstThenBuysTheSecondCopy()
    {
        Add("light", recoil: -2, price: 500);
        _offers.Add(new Offer("light", SourceKind.Flea, "Flea", 300));
        _offers.Add(Offer.FromStash("light", 1));
        _gun.Slots.Add(Optional("mod_a", "light"));
        _gun.Slots.Add(Optional("mod_b", "light"));

        var r = Run();

        Assert.Equal(new[] { SourceKind.Stash, SourceKind.Flea }, r.Steps.Select(s => s.Offer.Source));
        Assert.Equal(300, r.TotalCost);
    }

    [Fact]
    public void BreaksStatTiesByPrice()
    {
        Add("dear", recoil: -5, price: 9000);
        Add("cheap", recoil: -5, price: 100);
        _gun.Slots.Add(Optional("mod_muzzle", "dear", "cheap"));

        Assert.Equal(new[] { "cheap" }, Ids(Run()));
    }

    [Fact]
    public void StaysWithinMoney()
    {
        Add("best", recoil: -20, price: 1000);
        Add("good", recoil: -12, price: 600);
        Add("ok", recoil: -8, price: 300);
        _gun.Slots.Add(Optional("mod_stock", "best", "good", "ok"));
        _gun.Slots.Add(Required("mod_charge", "ok"));

        var r = Run(new BuildOptions { Money = 900 });

        Assert.Equal(new[] { "good", "ok" }, Ids(r));
        Assert.Equal(900, r.TotalCost);
    }

    [Fact]
    public void SilencedFitsASuppressorEvenAtACostInStats()
    {
        Add("brake", recoil: -10);
        Add("can", ergo: -5, recoil: -2).IsSuppressor = true;
        _gun.Slots.Add(Optional("mod_muzzle", "brake", "can"));

        Assert.Equal(new[] { "brake" }, Ids(Run()));
        var r = Run(new BuildOptions { Muzzle = MuzzleChoice.Silenced });
        Assert.Equal(new[] { "can" }, Ids(r));
        Assert.False(r.SuppressorMissing);
    }

    [Fact]
    public void LoudNeverFitsASuppressor()
    {
        Add("can", recoil: -20).IsSuppressor = true;
        _gun.Slots.Add(Optional("mod_muzzle", "can"));

        Assert.Equal(new[] { "can" }, Ids(Run()));
        Assert.Empty(Ids(Run(new BuildOptions { Muzzle = MuzzleChoice.Loud })));
    }

    [Fact]
    public void LoudKeepsAnIntegralSuppressorTheWeaponNeeds()
    {
        Add("integral").IsSuppressor = true;
        _gun.Slots.Add(Required("mod_muzzle", "integral"));

        Assert.Equal(new[] { "integral" }, Ids(Run(new BuildOptions { Muzzle = MuzzleChoice.Loud })));
    }

    [Fact]
    public void SilencedSaysSoWhenNoSuppressorFits()
    {
        Add("brake", recoil: -10);
        _gun.Slots.Add(Optional("mod_muzzle", "brake"));

        Assert.True(Run(new BuildOptions { Muzzle = MuzzleChoice.Silenced }).SuppressorMissing);
    }

    [Fact]
    public void FallsBackToTwentyRoundsWhenTheWantedSizeIsNotOnOffer()
    {
        Add("ten", ergo: 5).MagazineCapacity = 10;
        Add("twenty", ergo: -2).MagazineCapacity = 20;
        _gun.Slots.Add(Optional("mod_magazine", "ten", "twenty"));

        Assert.Equal(new[] { "twenty" }, Ids(Run(new BuildOptions { MinMagazineCapacity = 30 })));
    }

    [Fact]
    public void TakesASmallMagazineWhenNothingReachesTwenty()
    {
        Add("ten").MagazineCapacity = 10;
        Add("seventeen").MagazineCapacity = 17;
        _gun.Slots.Add(Optional("mod_magazine", "ten", "seventeen"));

        var r = Run(new BuildOptions { MagazineRoundWeight = 0.1 });

        Assert.Equal(new[] { "seventeen" }, Ids(r));
    }

    [Fact]
    public void CloseRangePrefersABiggerMagazineThanLongRange()
    {
        Add("twenty", ergo: 2).MagazineCapacity = 20;
        Add("thirty").MagazineCapacity = 30;
        Add("sixty", ergo: -8).MagazineCapacity = 60;
        _gun.Slots.Add(Optional("mod_magazine", "twenty", "thirty", "sixty"));

        Assert.Equal(new[] { "sixty" }, Ids(Run(RangeProfile.Options(BuildRange.Close))));
        Assert.Equal(new[] { "twenty" }, Ids(Run(RangeProfile.Options(BuildRange.Long))));
    }

    [Fact]
    public void AlwaysFillsMagazineWithAtLeastMinimumCapacity()
    {
        Add("tiny", ergo: -1).MagazineCapacity = 10;
        Add("standard", ergo: -4).MagazineCapacity = 30;
        _gun.Slots.Add(Optional("mod_magazine", "tiny", "standard"));

        Assert.Equal(new[] { "standard" }, Ids(Run()));
    }

    [Fact]
    public void DoesNotTradeRecoilForErgonomicsAboveTheCap()
    {
        _gun.Ergonomics = 90;
        Add("comfy", ergo: 40);
        Add("steady", ergo: 10, recoil: -10);
        _gun.Slots.Add(Optional("mod_pistol_grip", "comfy", "steady"));

        var r = Run();

        Assert.Equal(new[] { "steady" }, Ids(r));
        Assert.Equal(100, r.Ergonomics);
    }

    [Fact]
    public void KeepsPinnedNestedSightWithoutBuyingIt()
    {
        Add("receiverNoRail", recoil: -10);
        Add("receiverRail", recoil: -2).Slots.Add(Optional("mod_scope", "sight"));
        Add("sight", ergo: -6, price: null);
        _gun.Slots.Add(Required("mod_reciever", "receiverNoRail", "receiverRail"));
        var options = new BuildOptions();
        options.Pinned["mod_reciever/mod_scope"] = "sight";

        var r = Run(options);

        Assert.Equal(new[] { "receiverRail", "sight" }, Ids(r));
        Assert.Equal(SourceKind.Installed, r.Steps[1].Offer.Source);
        Assert.Equal(100, r.TotalCost);
    }
}
