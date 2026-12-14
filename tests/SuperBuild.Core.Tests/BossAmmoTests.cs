using System.Linq;
using SuperBuild.Core;
using Xunit;

public class BossAmmoTests
{
    [Fact]
    public void BestIsTheMostPenetratingRoundWhateverTheOrder()
    {
        var rounds = new[]
        {
            new RoundStats("fmj", 57, 35, 90),
            new RoundStats("bp", 58, 47, 400),
            new RoundStats("hp", 80, 20, 150),
        };

        Assert.Equal("bp", BossAmmo.Best(rounds)!.Id);
        Assert.Equal("bp", BossAmmo.Best(rounds.Reverse())!.Id);
    }

    [Fact]
    public void EqualPenetrationFallsBackToDamageThenPrice()
    {
        var byDamage = new[] { new RoundStats("a", 50, 40, 500), new RoundStats("b", 60, 40, 100) };
        Assert.Equal("b", BossAmmo.Best(byDamage)!.Id);

        var byPrice = new[] { new RoundStats("a", 60, 40, 100), new RoundStats("b", 60, 40, 500) };
        Assert.Equal("b", BossAmmo.Best(byPrice)!.Id);
    }

    [Fact]
    public void NoRoundsGivesNoBest()
    {
        Assert.Null(BossAmmo.Best(new RoundStats[0]));
    }

    [Fact]
    public void BossHasDoubleDamageHalfAgainPenetrationAndDoublePrice()
    {
        var boss = BossAmmo.Above(new RoundStats("bp", 58, 47, 400), "boss");

        Assert.Equal("boss", boss.Id);
        Assert.Equal(116, boss.Damage);
        Assert.Equal(71, boss.Penetration);   // 47 x 1.5 = 70.5, rounded up
        Assert.Equal(800, boss.Price);
    }

    [Fact]
    public void BossIsAlwaysAboveTheBestRound()
    {
        foreach (var pen in new[] { 1, 2, 10, 33, 61, 79 })
        {
            var best = new RoundStats("x", 40, pen, 100);
            var boss = BossAmmo.Above(best, "boss");
            Assert.True(boss.Penetration > best.Penetration);
            Assert.True(boss.Damage > best.Damage);
            Assert.True(boss.Price > best.Price);
        }
    }

    [Fact]
    public void BossIdsAreStableValidAndRecognisable()
    {
        var id = BossAmmo.IdFor("Caliber762x39");

        Assert.Equal(id, BossAmmo.IdFor("Caliber762x39"));            // same caliber, same id
        Assert.NotEqual(id, BossAmmo.IdFor("Caliber545x39"));          // different caliber, different id
        Assert.Equal(24, id.Length);
        Assert.Matches("^[0-9a-f]{24}$", id);
        Assert.True(BossAmmo.IsBoss(id));
        Assert.False(BossAmmo.IsBoss("5656d7c34bdc2d9d198b4587"));    // a real item id
        Assert.False(BossAmmo.IsBoss(""));
    }

    [Fact]
    public void IdsForEveryCaliberAreUnique()
    {
        var calibers = new[] { "Caliber762x39", "Caliber762x51", "Caliber9x19PARA", "Caliber12g", "Caliber1143x23ACP" };
        Assert.Equal(calibers.Length, calibers.Select(BossAmmo.IdFor).Distinct().Count());
    }

    [Fact]
    public void LabelsUseKnownNamesAndFallBackToTheGamesOwn()
    {
        Assert.Equal("7.62x39", BossAmmo.LabelFor("Caliber762x39"));
        Assert.Equal(".45 ACP", BossAmmo.LabelFor("Caliber1143x23ACP"));
        Assert.Equal("77x77XYZ", BossAmmo.LabelFor("Caliber77x77XYZ"));
        Assert.Equal("762x39", BossAmmo.SlugFor("Caliber762x39"));
        Assert.Equal("45acp", BossAmmo.SlugFor("Caliber1143x23ACP"));
    }

    [Theory]
    [InlineData("bullet", true)]
    [InlineData("buckshot", true)]
    [InlineData("grenade", false)]
    [InlineData("flare", false)]
    [InlineData(null, false)]
    public void OnlyBulletsAndBuckshotGetABossRound(string? type, bool expected) =>
        Assert.Equal(expected, BossAmmo.IsBossType(type));
}
