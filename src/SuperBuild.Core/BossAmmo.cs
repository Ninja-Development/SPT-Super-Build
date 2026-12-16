using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace SuperBuild.Core
{
    /// <summary>What the BOSS rule needs to know about a round.</summary>
    public sealed class RoundStats
    {
        public RoundStats(string id, double damage, int penetration, double price)
        {
            Id = id;
            Damage = damage;
            Penetration = penetration;
            Price = price;
        }

        public string Id { get; }
        public double Damage { get; }
        public int Penetration { get; }

        /// <summary>Flea price in roubles.</summary>
        public double Price { get; }
    }

    /// <summary>
    /// The BOSS round for a caliber: the best round already in the game, with double the damage, 50% more
    /// penetration and double the price.
    /// </summary>
    public static class BossAmmo
    {
        public const double DamageFactor = 2.0;
        public const double PenetrationFactor = 1.5;
        public const double PriceFactor = 2.0;

        /// <summary>
        /// Every BOSS item id starts with this. Ids are 24 hex characters, and no real item's id starts like this
        /// (the first characters of a game item id are a date, and this one is far in the future).
        /// </summary>
        public const string IdPrefix = "b055";

        /// <summary>True for the id of any BOSS round, whatever its caliber. Needs no list, so the game plugin and
        /// the server agree without sharing one.</summary>
        public static bool IsBoss(string itemId) =>
            itemId != null && itemId.Length == 24 && itemId.StartsWith(IdPrefix, StringComparison.Ordinal);

        /// <summary>
        /// The id of a caliber's BOSS round. The same caliber always gives the same id, so profiles that hold a
        /// BOSS round keep working across restarts and updates. Never change this formula once released.
        /// </summary>
        public static string IdFor(string caliber)
        {
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes("superbuild-boss:" + caliber));
                var hex = new StringBuilder(IdPrefix);
                for (int i = 0; hex.Length < 24; i++) hex.Append(hash[i].ToString("x2"));
                return hex.ToString();
            }
        }

        private static readonly Dictionary<string, string> Labels = new Dictionary<string, string>
        {
            ["Caliber545x39"] = "5.45x39",
            ["Caliber556x45NATO"] = "5.56x45",
            ["Caliber762x39"] = "7.62x39",
            ["Caliber762x51"] = "7.62x51",
            ["Caliber762x54R"] = "7.62x54R",
            ["Caliber762x35"] = ".300 BLK",
            ["Caliber9x39"] = "9x39",
            ["Caliber366TKM"] = ".366 TKM",
            ["Caliber68x51"] = "6.8x51",
            ["Caliber127x55"] = "12.7x55",
            ["Caliber86x70"] = ".338 LM",
            ["Caliber9x19PARA"] = "9x19",
            ["Caliber9x18PM"] = "9x18 PM",
            ["Caliber9x21"] = "9x21",
            ["Caliber1143x23ACP"] = ".45 ACP",
            ["Caliber57x28"] = "5.7x28",
            ["Caliber46x30"] = "4.6x30",
            ["Caliber762x25TT"] = "7.62x25 TT",
            ["Caliber9x33R"] = ".357 Magnum",
            ["Caliber12g"] = "12/70",
            ["Caliber20g"] = "20/70",
            ["Caliber23x75"] = "23x75",
            ["Caliber127x108"] = "12.7x108",
            ["Caliber127x33"] = ".50 AE",
            ["Caliber40x46"] = "40x46",
            ["Caliber127x99"] = ".50 BMG",
        };

        /// <summary>What players see after "BOSS". A caliber not in the list above shows the game's own name.</summary>
        /// <remarks>The server's data says "Caliber762x39", the game client says "762x39"; both give the same label.</remarks>
        public static string LabelFor(string caliber)
        {
            if (Labels.TryGetValue(caliber, out var label)) return label;
            if (Labels.TryGetValue("Caliber" + caliber, out label)) return label;
            return caliber.StartsWith("Caliber", StringComparison.Ordinal) && caliber.Length > 7
                ? caliber.Substring(7)
                : caliber;
        }

        /// <summary>A short name safe to use in an item's internal name, such as "762x39".</summary>
        public static string SlugFor(string caliber)
        {
            var slug = new StringBuilder();
            foreach (var c in LabelFor(caliber))
                if (char.IsLetterOrDigit(c)) slug.Append(char.ToLowerInvariant(c));
            return slug.ToString();
        }

        /// <summary>
        /// Ammo types that get a BOSS round. Grenades and flares are not rounds you buy for a gun, so they are left out.
        /// </summary>
        public static bool IsBossType(string? ammoType) =>
            string.Equals(ammoType, "bullet", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(ammoType, "buckshot", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Whether a round can be the model for a BOSS round. The game files grenade fragments ("shrapnel_...") as
        /// 9x18 bullets, and flares and the toy round have no penetration, so all of those are left out.
        /// </summary>
        public static bool IsRealRound(string? itemName, string? ammoType, int penetration) =>
            IsBossType(ammoType) &&
            penetration > 0 &&
            !(itemName ?? "").StartsWith("shrapnel", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// The best round of a caliber: most penetration, then most damage, then the higher price. Null if there
        /// are none. The order of the list does not matter.
        /// </summary>
        public static RoundStats? Best(IEnumerable<RoundStats> rounds) =>
            rounds.OrderByDescending(r => r.Penetration)
                .ThenByDescending(r => r.Damage)
                .ThenByDescending(r => r.Price)
                .ThenBy(r => r.Id, StringComparer.Ordinal)
                .FirstOrDefault();

        /// <summary>The BOSS round that goes above <paramref name="best"/>.</summary>
        public static RoundStats Above(RoundStats best, string bossId) =>
            new RoundStats(
                bossId,
                best.Damage * DamageFactor,
                (int)Math.Round(best.Penetration * PenetrationFactor, MidpointRounding.AwayFromZero),
                Math.Round(best.Price * PriceFactor, MidpointRounding.AwayFromZero));
    }
}
