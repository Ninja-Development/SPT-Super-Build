using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.Trading;
using EFT.UI;
using HarmonyLib;
using SuperBuild.Core;
using SuperBuild.Plugin.UI;
using UnityEngine;
using Ammo = SuperBuild.Core.Ammo;
using Slot = EFT.InventoryLogic.Slot;
using Weapon = EFT.InventoryLogic.Weapon;

namespace SuperBuild.Plugin.Game
{
    /// <summary>
    /// Buy Ammo: picks the BOSS, Best or Budget round for the weapon, asks how many rounds to buy with a slider, then
    /// buys them for roubles from traders and the flea market, cheapest first.
    /// </summary>
    /// <remarks>
    /// Offers start loading when a weapon is right-clicked, so the slider can open at once when an entry is
    /// picked. They are reused for a short while for the same weapon, and dropped after a purchase.
    /// </remarks>
    internal sealed class AmmoBuyer
    {
        /// <summary>The slider never goes higher than this, so it stays usable with unlimited trader stock.</summary>
        private const int SliderCap = 1000;

        /// <summary>How long loaded offers are reused for the same weapon, in seconds.</summary>
        private const float CacheSeconds = 60f;

        private static readonly AccessTools.FieldRef<ItemUiContext, InventoryController> InventoryControllerRef =
            AccessTools.FieldRefAccess<ItemUiContext, InventoryController>("_inventoryController");

        private static Task<Loaded>? _loading;
        private static string? _loadingWeaponId;
        private static float _loadedAt;
        private static bool _buying;

        private readonly Stash _stash;
        private readonly int _capacity;
        private readonly List<Ammo> _compatible;
        private readonly OfferSet _offers = new OfferSet();

        private AmmoBuyer(Stash stash, int capacity, List<Ammo> compatible)
        {
            _stash = stash;
            _capacity = capacity;
            _compatible = compatible;
        }

        private int DefaultRounds => Math.Max(1, _capacity) * 3; // the loaded magazine and two spares

        // ---- Entry points ----

        /// <summary>Starts loading offers for this weapon, unless recent ones are already loaded or loading.</summary>
        public static void Prefetch(Weapon weapon) => Load(weapon);

        /// <summary>The menu entry was picked: open the slider for the chosen round, then buy.</summary>
        public static async void Start(Weapon weapon, AmmoChoice choice)
        {
            try
            {
                var task = Load(weapon);
                if (!task.IsCompleted)
                {
                    Actions.Notify("Loading ammo offers...");
                }
                var loaded = await task;
                if (loaded.Buyer == null)
                {
                    Forget();
                    Actions.Warn(loaded.Error ?? "Buy Ammo could not load offers.");
                    return;
                }
                // Let the click that picked the entry finish before opening the slider.
                await Task.Yield();
                loaded.Buyer.AskAmount(choice);
            }
            catch (Exception e)
            {
                Forget();
                SuperBuildPlugin.Log.LogError($"Buy Ammo failed: {e}");
                Actions.Warn("Buy Ammo failed. See BepInEx\\LogOutput.log for details.");
            }
        }

        private static Task<Loaded> Load(Weapon weapon)
        {
            bool fresh = _loading != null && _loadingWeaponId == weapon.Id &&
                         !_loading.IsFaulted && Time.realtimeSinceStartup - _loadedAt < CacheSeconds;
            if (!fresh)
            {
                _loadingWeaponId = weapon.Id;
                _loadedAt = Time.realtimeSinceStartup;
                _loading = Prepare(weapon);
            }
            return _loading!;
        }

        private static void Forget()
        {
            _loading = null;
            _loadingWeaponId = null;
        }

        /// <summary>The outcome of loading: a buyer, or why there is none. Silent, as it also runs on right-click.</summary>
        private sealed class Loaded
        {
            public AmmoBuyer? Buyer;
            public string? Error;
        }

        private static async Task<Loaded> Prepare(Weapon weapon)
        {
            var ui = ItemUiContext.Instance;
            var stash = InventoryControllerRef(ui)?.Inventory?.Stash;
            if (stash == null)
            {
                return new Loaded { Error = "Buy Ammo could not find your stash." };
            }

            var magazine = weapon.GetCurrentMagazine();
            int capacity = magazine?.MaxCount ?? Math.Max(1, weapon.Chambers?.Length ?? 0);
            var compatible = CompatibleAmmo(weapon, magazine);
            if (compatible.Count == 0)
            {
                return new Loaded { Error = "No ammunition fits this weapon" + (magazine == null ? ". Fit a magazine first." : ".") };
            }

            var buyer = new AmmoBuyer(stash, capacity, compatible);
            var ids = new HashSet<string>(compatible.Select(a => a.Id));
            await buyer._offers.AddTraders(ui.Session?.Traders ?? Enumerable.Empty<Trader>(), ids);
            await buyer._offers.AddFlea(ui.Session, ids);
            return new Loaded { Buyer = buyer };
        }

        // ---- Choosing the round ----

        /// <summary>Rounds that fit both the chamber and the fitted magazine.</summary>
        private static List<Ammo> CompatibleAmmo(Weapon weapon, Magazine? magazine)
        {
            var chamber = Allowed(weapon.Chambers);
            var fits = magazine != null ? Allowed(new[] { magazine.Cartridges.Filters }) : new HashSet<string>(chamber);
            if (chamber.Count > 0)
            {
                var both = new HashSet<string>(fits);
                both.IntersectWith(chamber);
                // A filter can name an ammo category instead of rounds; fall back to the chamber's list then.
                fits = both.Count > 0 ? both : chamber;
            }

            var templates = Singleton<ItemFactory>.Instance.ItemTemplates;
            var result = new List<Ammo>();
            foreach (var id in fits)
            {
                if (templates.TryGetValue(new MongoID(id), out var template) && template is AmmoTemplate ammo)
                {
                    result.Add(new Ammo(id, ammo.ShortNameLocalizationKey.Localized())
                    {
                        Penetration = ammo.PenetrationPower,
                        ArmorDamage = ammo.ArmorDamage,
                        Damage = ammo.Damage * Math.Max(1, ammo.ProjectileCount),
                        Speed = ammo.InitialSpeed
                    });
                }
            }
            return result;
        }

        private static HashSet<string> Allowed(IEnumerable<Slot>? slots) =>
            Allowed(slots?.Select(s => s.Filters) ?? Enumerable.Empty<ItemFilter[]>());

        private static HashSet<string> Allowed(IEnumerable<ItemFilter[]?> filterSets) =>
            new HashSet<string>(filterSets
                .Where(f => f != null)
                .SelectMany(f => f!)
                .SelectMany(f => f.Filter ?? new MongoID[0])
                .Select(id => id.ToString()));

        /// <summary>Plans a purchase of exactly <paramref name="rounds"/>. Stash ammo is not counted.</summary>
        private AmmoPlan Plan(AmmoChoice choice, int rounds, IEnumerable<Ammo>? only = null) =>
            AmmoPlanner.Plan(choice, _capacity, only ?? _compatible, _offers.Offers,
                new AmmoOptions { Money = Money.Total(_stash), Rounds = rounds });

        // ---- Amount and purchase ----

        private void AskAmount(AmmoChoice choice)
        {
            // The round is chosen for the usual amount, so a round that can only be had in tiny numbers loses.
            var chosen = Plan(choice, DefaultRounds);
            if (!chosen.Success)
            {
                Actions.Warn($"Buy Ammo: {chosen.FailureReason ?? "nothing suitable can be bought."}");
                return;
            }
            var ammo = chosen.Ammo!;

            // The most rounds of this type that can be had and afforded.
            var most = Plan(choice, SliderCap, new[] { ammo });
            int max = Math.Max(1, most.Rounds);
            int start = Math.Min(DefaultRounds, max);
            long each = chosen.Purchases.Count > 0 ? chosen.Purchases[0].Offer.PriceRoubles : 0;

            string title = $"Buy {ammo.Name} (pen {ammo.Penetration}), from {each:N0} RUB each";
            var dialog = ItemUiContext.Instance.SplitDialog;
            dialog.Show(title, 1, max, 1, max, start, Input.mousePosition,
                rounds =>
                {
                    dialog.Hide();
                    Buy(ammo, rounds);
                },
                dialog.Hide,
                SplitDialog.ESplitDialogType.Int);
        }

        private async void Buy(Ammo ammo, int rounds)
        {
            if (_buying)
            {
                Actions.Warn("Buy Ammo is already running.");
                return;
            }
            _buying = true;
            try
            {
                // Only this one round is on the table, so the choice just has to allow it: BOSS rounds need the BOSS choice.
                var plan = Plan(BossAmmo.IsBoss(ammo.Id) ? AmmoChoice.Boss : AmmoChoice.Best, rounds, new[] { ammo });
                if (!plan.Success)
                {
                    Actions.Warn($"Buy Ammo: {plan.FailureReason}");
                    return;
                }

                int bought = 0;
                long spent = 0;
                foreach (var step in plan.Purchases)
                {
                    if (!_offers.Purchases.TryGetValue(step.Offer, out var purchase))
                    {
                        continue;
                    }
                    var payment = Money.PickPayment(_stash, purchase.Price * step.Rounds);
                    if (payment == null)
                    {
                        Actions.Warn($"Not enough roubles for {step.Rounds} rounds from {step.Offer.Seller}.");
                        break;
                    }
                    var result = await purchase.Confirm(payment, step.Rounds);
                    if (result.Failed)
                    {
                        SuperBuildPlugin.Log.LogWarning($"Ammo purchase from {step.Offer.Seller} refused: {result.Error}");
                        Actions.Warn($"{step.Offer.Seller} refused the sale: {result.Error}");
                        break;
                    }
                    bought += step.Rounds;
                    spent += step.Cost;
                    SuperBuildPlugin.Log.LogInfo($"Bought {step.Rounds} x {ammo.Id} from {step.Offer.Seller} for {step.Cost} roubles.");
                }

                string summary = bought > 0
                    ? $"Bought {bought} rounds of {ammo.Name} for {spent:N0} roubles."
                    : $"No rounds of {ammo.Name} bought.";
                if (bought < rounds)
                {
                    summary += $" {rounds - bought} could not be bought.";
                }
                Actions.Notify(summary);
            }
            catch (Exception e)
            {
                SuperBuildPlugin.Log.LogError($"Buy Ammo failed: {e}");
                Actions.Warn("Buy Ammo failed. See BepInEx\\LogOutput.log for details.");
            }
            finally
            {
                // Stock, prices and money have changed.
                Forget();
                _buying = false;
            }
        }
    }
}
