using System;
using System.Collections.Generic;
using System.Linq;

namespace SuperBuild.Core
{
    /// <summary>A type of round.</summary>
    public sealed class Ammo
    {
        public Ammo(string id, string name)
        {
            Id = id;
            Name = name;
        }

        public string Id { get; }
        public string Name { get; }
        public int Penetration { get; set; }

        /// <summary>How quickly the round wears armour down, in percent.</summary>
        public int ArmorDamage { get; set; }

        /// <summary>Flesh damage per projectile.</summary>
        public int Damage { get; set; }

        /// <summary>Muzzle speed in metres per second, or 0 if unknown.</summary>
        public double Speed { get; set; }

        /// <summary>Slower than sound. A round of unknown speed does not count.</summary>
        public bool IsSubsonic => Speed > 0 && Speed < 343;
    }

    public enum AmmoChoice
    {
        /// <summary>The most effective against armour.</summary>
        Best,
        /// <summary>The cheapest with at least half the penetration of the best.</summary>
        Balanced,
        /// <summary>The BOSS round, if the weapon can fire one. The other choices never pick BOSS rounds.</summary>
        Boss
    }

    public sealed class AmmoOptions
    {
        /// <summary>Magazines to buy for besides the loaded one.</summary>
        public int SpareMagazines { get; set; } = 2;

        /// <summary>Exact number of rounds wanted. When set, overrides the magazine-based amount.</summary>
        public int? Rounds { get; set; }

        /// <summary>Roubles the player has. The plan never costs more than this.</summary>
        public long Money { get; set; } = long.MaxValue;
    }

    /// <summary>Rounds taken from one offer.</summary>
    public sealed class AmmoPurchase
    {
        public AmmoPurchase(Offer offer, int rounds)
        {
            Offer = offer;
            Rounds = rounds;
        }

        public Offer Offer { get; }
        public int Rounds { get; }
        public long Cost => Offer.PriceRoubles * Rounds;
    }

    public sealed class AmmoPlan
    {
        public bool Success { get; internal set; }
        public string? FailureReason { get; internal set; }
        public Ammo? Ammo { get; internal set; }
        public int RoundsWanted { get; internal set; }
        public IReadOnlyList<AmmoPurchase> Purchases { get; internal set; } = Array.Empty<AmmoPurchase>();
        public int Rounds => Purchases.Sum(p => p.Rounds);
        public long TotalCost => Purchases.Sum(p => p.Cost);

        /// <summary>Rounds that could not be obtained or afforded.</summary>
        public int Shortfall => RoundsWanted - Rounds;
    }

    /// <summary>
    /// Chooses one type of round for a weapon and where to get it. A type that can supply every round wanted
    /// is always preferred over one that cannot. Subsonic types are skipped unless no other type can do as
    /// well on that count. Types are never mixed. BOSS rounds are only ever picked by <see cref="AmmoChoice.Boss"/>;
    /// Best and Budget choose from the rest.
    /// </summary>
    public static class AmmoPlanner
    {
        /// <param name="compatible">Rounds that fit both the weapon's chamber and its magazine.</param>
        /// <param name="offers">
        /// Offers usable right now, priced per round, with quantity in rounds. Stash offers are used first.
        /// </param>
        public static AmmoPlan Plan(
            AmmoChoice choice,
            int magazineCapacity,
            IEnumerable<Ammo> compatible,
            IEnumerable<Offer> offers,
            AmmoOptions? options = null)
        {
            options ??= new AmmoOptions();
            if (options.SpareMagazines < 0)
                throw new ArgumentOutOfRangeException(nameof(options), "Spare magazines cannot be negative.");
            if (options.Rounds.HasValue && options.Rounds.Value <= 0)
                throw new ArgumentOutOfRangeException(nameof(options), "Rounds must be positive.");
            if (magazineCapacity <= 0 && !options.Rounds.HasValue)
                return new AmmoPlan { FailureReason = "The weapon has no magazine." };

            int wanted = options.Rounds ?? checked(magazineCapacity * (1 + options.SpareMagazines));
            var offersById = offers.Where(o => o.Quantity > 0).ToLookup(o => o.PartId);

            bool wantBoss = choice == AmmoChoice.Boss;
            var kind = compatible.Where(a => BossAmmo.IsBoss(a.Id) == wantBoss).ToList();
            if (wantBoss && kind.Count == 0)
                return new AmmoPlan { RoundsWanted = wanted, FailureReason = "No BOSS round fits this weapon." };

            var plans = kind
                // Training and airsoft rounds do next to no damage.
                .Where(a => a.Damage > 1)
                .Select(a => Fill(a, wanted, offersById[a.Id], options.Money))
                .Where(p => p.Rounds > 0)
                .ToList();

            if (plans.Count == 0)
                return new AmmoPlan
                {
                    RoundsWanted = wanted,
                    FailureReason = wantBoss
                        ? "No BOSS round for this weapon can be obtained or afforded."
                        : "No suitable ammunition can be obtained or afforded."
                };

            // First, whether every round can be supplied; within that, faster-than-sound types come first.
            var pool = plans
                .GroupBy(p => (Complete: p.Shortfall == 0, Supersonic: !p.Ammo!.IsSubsonic))
                .OrderByDescending(g => g.Key.Complete)
                .ThenByDescending(g => g.Key.Supersonic)
                .First()
                .ToList();

            var best = pool
                .OrderByDescending(p => p.Ammo!.Penetration)
                .ThenByDescending(p => p.Ammo!.ArmorDamage)
                .ThenByDescending(p => p.Rounds)
                .ThenByDescending(p => p.Ammo!.Damage)
                .ThenBy(p => p.TotalCost)
                .First();
            if (choice != AmmoChoice.Balanced) return best;

            return pool
                .Where(p => p.Ammo!.Penetration * 2 >= best.Ammo!.Penetration)
                // Per round, so that a partly filled plan does not look cheap just for being small.
                .OrderBy(p => (double)p.TotalCost / p.Rounds)
                .ThenByDescending(p => p.Rounds)
                .ThenByDescending(p => p.Ammo!.Penetration)
                .First();
        }

        private static AmmoPlan Fill(Ammo ammo, int wanted, IEnumerable<Offer> offers, long money)
        {
            var purchases = new List<AmmoPurchase>();
            int remaining = wanted;

            foreach (var offer in offers.OrderBy(o => o.PriceRoubles).ThenBy(o => o.Source))
            {
                if (remaining == 0) break;
                long rounds = Math.Min(remaining, offer.Quantity);
                if (offer.PriceRoubles > 0) rounds = Math.Min(rounds, money / offer.PriceRoubles);
                if (rounds <= 0) continue;

                var purchase = new AmmoPurchase(offer, (int)rounds);
                purchases.Add(purchase);
                remaining -= purchase.Rounds;
                money -= purchase.Cost;
            }

            return new AmmoPlan
            {
                Success = purchases.Count > 0,
                Ammo = ammo,
                RoundsWanted = wanted,
                Purchases = purchases
            };
        }
    }
}
