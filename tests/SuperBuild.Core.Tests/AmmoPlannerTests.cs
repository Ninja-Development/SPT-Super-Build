using SuperBuild.Core;
using Xunit;

public class AmmoPlannerTests
{
    private readonly List<Ammo> _ammo = new();
    private readonly List<Offer> _offers = new();

    private void Add(string id, int pen, long? price = null, int quantity = Offer.Unlimited, int damage = 50,
        int armor = 40, double speed = 800)
    {
        _ammo.Add(new Ammo(id, id) { Penetration = pen, Damage = damage, ArmorDamage = armor, Speed = speed });
        if (price != null) _offers.Add(new Offer(id, SourceKind.Trader, "Peacekeeper", price.Value, quantity));
    }

    private AmmoPlan Plan(AmmoChoice choice, AmmoOptions? options = null, int capacity = 30) =>
        AmmoPlanner.Plan(choice, capacity, _ammo, _offers, options);

    [Fact]
    public void BuysForTheLoadedMagazineAndTwoSpares()
    {
        Add("ap", 50, 1000);

        var plan = Plan(AmmoChoice.Best);

        Assert.True(plan.Success);
        Assert.Equal(90, plan.Rounds);
        Assert.Equal(0, plan.Shortfall);
        Assert.Equal(90_000, plan.TotalCost);
    }

    [Fact]
    public void AnExactRoundCountOverridesTheMagazineAmount()
    {
        Add("ap", 50, 1000);

        var plan = Plan(AmmoChoice.Best, new AmmoOptions { Rounds = 45 });

        Assert.Equal(45, plan.RoundsWanted);
        Assert.Equal(45, plan.Rounds);
        Assert.Equal(45_000, plan.TotalCost);
    }

    [Fact]
    public void AnExactRoundCountWorksWithoutAMagazine()
    {
        Add("ap", 50, 1000);

        var plan = Plan(AmmoChoice.Best, new AmmoOptions { Rounds = 10 }, capacity: 0);

        Assert.True(plan.Success);
        Assert.Equal(10, plan.Rounds);
    }

    [Fact]
    public void BestIsHighestPenetrationThatIsActuallyOnSale()
    {
        Add("locked", 60);
        Add("good", 44, 700);
        Add("weak", 20, 100);

        Assert.Equal("good", Plan(AmmoChoice.Best).Ammo!.Id);
    }

    [Fact]
    public void EqualPenetrationGoesToTheOneThatWearsArmourFaster()
    {
        Add("soft", 40, 100, armor: 35);
        Add("hard", 40, 500, armor: 60);

        Assert.Equal("hard", Plan(AmmoChoice.Best).Ammo!.Id);
    }

    [Fact]
    public void BalancedIsCheapestWithAtLeastHalfTheBestPenetration()
    {
        Add("ap", 56, 1500);
        Add("half", 28, 180);
        Add("justUnder", 27, 90);

        Assert.Equal("half", Plan(AmmoChoice.Balanced).Ammo!.Id);
    }

    [Fact]
    public void BalancedMeasuresAgainstWhatIsAvailable()
    {
        Add("locked", 60);
        Add("good", 30, 400);
        Add("fair", 18, 100);

        Assert.Equal("fair", Plan(AmmoChoice.Balanced).Ammo!.Id);
    }

    [Fact]
    public void PrefersATypeThatCanSupplyEveryRound()
    {
        Add("scarce", 55, 900, quantity: 20);
        Add("plenty", 44, 700);

        Assert.Equal("plenty", Plan(AmmoChoice.Best).Ammo!.Id);
    }

    [Fact]
    public void ReportsShortfallWhenNothingCanSupplyEveryRound()
    {
        Add("scarce", 55, 900, quantity: 20);
        Add("scarcer", 30, 100, quantity: 40);

        var plan = Plan(AmmoChoice.Best);

        Assert.Equal("scarce", plan.Ammo!.Id);
        Assert.Equal(70, plan.Shortfall);
    }

    [Fact]
    public void UsesStashThenCheapestOffersForTheSameRound()
    {
        Add("ap", 50, 1000, quantity: 40);
        _offers.Add(new Offer("ap", SourceKind.Flea, "Flea", 1400));
        _offers.Add(Offer.FromStash("ap", 30));

        var plan = Plan(AmmoChoice.Best);

        Assert.Equal(new[] { 30, 40, 20 }, plan.Purchases.Select(p => p.Rounds));
        Assert.Equal(68_000, plan.TotalCost);
    }

    [Fact]
    public void PicksWhatTheMoneyCanFullyCover()
    {
        Add("dear", 55, 1000);
        Add("affordable", 40, 400);

        var plan = Plan(AmmoChoice.Best, new AmmoOptions { Money = 40_000 });

        Assert.Equal("affordable", plan.Ammo!.Id);
        Assert.True(plan.TotalCost <= 40_000);
    }

    [Fact]
    public void NeverPicksAirsoft()
    {
        Add("airsoft", 1, 10, damage: 1);

        var plan = Plan(AmmoChoice.Balanced);

        Assert.False(plan.Success);
        Assert.NotNull(plan.FailureReason);
    }

    [Fact]
    public void SpareMagazineCountCanBeChanged()
    {
        Add("ap", 50, 10);

        Assert.Equal(100, Plan(AmmoChoice.Best, new AmmoOptions { SpareMagazines = 4 }, capacity: 20).Rounds);
    }

    [Theory]
    [InlineData(AmmoChoice.Best)]
    [InlineData(AmmoChoice.Balanced)]
    public void SkipsSubsonicRounds(AmmoChoice choice)
    {
        Add("quiet", 60, 10, speed: 300);
        Add("fast", 40, 500);

        Assert.Equal("fast", Plan(choice).Ammo!.Id);
    }

    [Fact]
    public void UsesSubsonicWhenNothingElseIsOnSale()
    {
        Add("locked", 60);
        Add("weakQuiet", 20, 100, speed: 290);
        Add("strongQuiet", 38, 300, speed: 299);

        Assert.Equal("strongQuiet", Plan(AmmoChoice.Best).Ammo!.Id);
        Assert.Equal("weakQuiet", Plan(AmmoChoice.Balanced).Ammo!.Id);
    }

    [Fact]
    public void UsesSubsonicWhenOnlyItCanSupplyEveryRound()
    {
        Add("scarce", 50, 500, quantity: 5);
        Add("quiet", 30, 100, speed: 300);

        Assert.Equal("quiet", Plan(AmmoChoice.Best).Ammo!.Id);
    }

    [Fact]
    public void FailsWithoutAMagazine()
    {
        Add("ap", 50, 10);

        Assert.False(Plan(AmmoChoice.Best, capacity: 0).Success);
    }

    private static readonly string Boss = BossAmmo.IdFor("Caliber762x39");

    [Fact]
    public void BestAndBudgetNeverPickBossAmmo()
    {
        Add("bp", 47, 400, damage: 58);
        Add(Boss, 71, 800, damage: 116);

        Assert.Equal("bp", Plan(AmmoChoice.Best).Ammo!.Id);
        Assert.Equal("bp", Plan(AmmoChoice.Balanced).Ammo!.Id);
    }

    [Fact]
    public void BossChoicePicksBossAmmo()
    {
        Add("bp", 47, 400, damage: 58);
        Add(Boss, 71, 800, damage: 116);

        var plan = Plan(AmmoChoice.Boss);

        Assert.True(plan.Success);
        Assert.Equal(Boss, plan.Ammo!.Id);
        Assert.Equal(90, plan.Rounds);
        Assert.Equal(90 * 800, plan.TotalCost);
    }

    [Fact]
    public void BossChoiceFailsClearlyWhenTheWeaponTakesNoBossRound()
    {
        Add("bp", 47, 400);

        var plan = Plan(AmmoChoice.Boss);

        Assert.False(plan.Success);
        Assert.Equal("No BOSS round fits this weapon.", plan.FailureReason);
    }

    [Fact]
    public void BossChoiceFailsClearlyWhenNoBossRoundIsOnSale()
    {
        Add("bp", 47, 400);
        Add(Boss, 71, price: null);

        var plan = Plan(AmmoChoice.Boss);

        Assert.False(plan.Success);
        Assert.Equal("No BOSS round for this weapon can be obtained or afforded.", plan.FailureReason);
    }

    [Fact]
    public void BestIgnoresBossAmmoEvenWhenItIsTheOnlyRoundOnSale()
    {
        Add("bp", 47, price: null);
        Add(Boss, 71, 800);

        var plan = Plan(AmmoChoice.Best);

        Assert.False(plan.Success);
    }
}
