using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Diz.LanguageExtensions;
using EFT;
using EFT.InventoryLogic;
using EFT.Trading;
using EFT.UI;
using SuperCraft.Core;
using SuperCraft.Plugin.UI;
using CoreWeapon = SuperCraft.Core.Weapon;
using Item = EFT.InventoryLogic.Item;
using Slot = EFT.InventoryLogic.Slot;
using Weapon = EFT.InventoryLogic.Weapon;

namespace SuperCraft.Plugin.Game
{
    /// <summary>
    /// Build Best on a real weapon: choose the parts, buy the missing ones from traders with roubles, then fit
    /// them. Everything is bought before the weapon is touched, so a failed purchase leaves the weapon as it was.
    /// </summary>
    internal sealed class BuildRunner
    {
        private static bool _busy;

        private readonly Weapon _weapon;
        private readonly InventoryController _controller;
        private readonly Stash _stash;

        /// <summary>Parts taken off the weapon, with whatever is still attached to them. Searched before spares.</summary>
        private readonly List<Item> _detached = new List<Item>();
        private readonly List<Item> _spares;
        private readonly HashSet<Item> _used = new HashSet<Item>();

        private BuildRunner(Weapon weapon, InventoryController controller)
        {
            _weapon = weapon;
            _controller = controller;
            _stash = controller.Inventory.Stash;
            _spares = FindSpares();
        }

        public static async void Run(Weapon weapon, InventoryController controller, BuildRange range, MuzzleChoice muzzle,
            Action? refreshScreen)
        {
            if (_busy)
            {
                Actions.Warn("Build Best is already running.");
                return;
            }
            _busy = true;
            try
            {
                await new BuildRunner(weapon, controller).Execute(range, muzzle);
            }
            catch (Exception e)
            {
                SuperCraftPlugin.Log.LogError($"Build Best failed: {e}");
                Actions.Warn("Build Best failed. See BepInEx\\LogOutput.log for details.");
            }
            finally
            {
                _busy = false;
                try
                {
                    refreshScreen?.Invoke();
                }
                catch (Exception e)
                {
                    SuperCraftPlugin.Log.LogWarning($"Could not refresh the modding screen: {e.Message}");
                }
            }
        }

        private async Task Execute(BuildRange range, MuzzleChoice muzzle)
        {
            var catalog = Catalog.Parts;
            if (!catalog.TryGetValue(_weapon.StringTemplateId, out var found) || !(found is CoreWeapon coreWeapon))
            {
                Actions.Warn("Build Best does not know this weapon.");
                return;
            }
            if (_stash == null || !_controller.Inventory.AllRealPlayerItems.Contains(_weapon))
            {
                Actions.Warn("Build Best only works on a weapon in your stash or equipment.");
                return;
            }

            string label = muzzle == MuzzleChoice.Any ? range.ToString() : $"{range} {muzzle.ToString().ToLowerInvariant()}";
            Actions.Notify($"Finding the best {label} build for {_weapon.ShortName.Localized()}...");

            var offers = new OfferSet();
            offers.AddOnWeapon(_weapon, catalog);
            offers.AddSpares(_spares.Where(i => catalog.ContainsKey(i.StringTemplateId)));
            var session = ItemUiContext.Instance?.Session;
            var reachable = OfferSet.Reachable(coreWeapon, catalog);
            await offers.AddTraders(session?.Traders ?? Enumerable.Empty<Trader>(), reachable);
            await offers.AddFlea(session, reachable);

            var options = RangeProfile.Options(range);
            options.Money = Money.Total(_stash);
            options.Muzzle = muzzle;
            var saved = SuperCraftPlugin.Store?.ActiveFor(coreWeapon.Id, range);

            // The search can take seconds on weapons with many parts, so keep it off the game's main thread.
            var result = await Task.Run(() => BuildOptimizer.Optimize(coreWeapon, catalog, offers.Offers, options, saved));
            if (!result.Success)
            {
                Actions.Warn($"No build found: {result.FailureReason}");
                return;
            }
            SuperCraftPlugin.Log.LogInfo($"Chosen {label} build ({result.TotalCost} roubles, proven best: {result.ProvenBest}):\n  " +
                string.Join("\n  ", result.Steps.Select(s => $"{s.SlotPath} = {s.Part.Name} [{s.Offer.Seller}, {s.Offer.PriceRoubles}]")));

            // 1. Buy. Nothing on the weapon changes until every purchase has gone through.
            var bought = new Dictionary<BuildStep, Item>();
            foreach (var step in result.Steps)
            {
                if (!offers.Purchases.TryGetValue(step.Offer, out var purchase))
                {
                    continue;
                }
                var item = await Buy(purchase);
                if (item == null)
                {
                    Actions.Warn($"Could not buy {step.Part.Name} from {step.Offer.Seller}. " +
                                 $"{bought.Count} part(s) already bought are in your stash; the weapon was not changed.");
                    return;
                }
                bought[step] = item;
            }

            // 2. Take off everything that is not part of the new build.
            var target = result.Steps.ToDictionary(s => s.SlotPath, s => s.Part.Id);
            if (!await Strip(target))
            {
                return;
            }

            // 3. Fit the parts, parents first (the order the optimizer gives).
            foreach (var step in result.Steps)
            {
                if (!await Install(step, target, bought))
                {
                    return;
                }
            }

            string summary = bought.Count == 0
                ? $"{label} build fitted using parts you already had."
                : $"{label} build fitted. Bought {bought.Count} part(s) for {result.TotalCost:N0} roubles.";
            if (result.OpticMissing)
            {
                summary += " No suitable optic was available.";
            }
            if (result.LaserMissing)
            {
                summary += " No red laser could be fitted.";
            }
            if (result.LightMissing)
            {
                summary += " No flashlight could be fitted.";
            }
            if (result.SuppressorMissing)
            {
                summary += " No suppressor could be fitted.";
            }
            if (result.Substitutions.Count > 0)
            {
                summary += $" {result.Substitutions.Count} saved part(s) were unavailable and replaced.";
            }
            Actions.Notify(summary);
        }

        // ---- Buying ----

        private async Task<Item?> Buy(Purchase purchase)
        {
            var payment = Money.PickPayment(_stash, purchase.Price);
            if (payment == null)
            {
                SuperCraftPlugin.Log.LogWarning($"Not enough roubles in the stash for {purchase.Price}.");
                return null;
            }

            string templateId = purchase.TemplateId;
            var before = new HashSet<string>(_stash.GetAllItems().Select(i => i.Id));
            var result = await purchase.Confirm(payment);
            if (result.Failed)
            {
                SuperCraftPlugin.Log.LogWarning($"Purchase of {templateId} refused: {result.Error}");
                return null;
            }

            // The server's reply adds the item to the stash; give it a moment to arrive.
            for (int attempt = 0; attempt < 30; attempt++)
            {
                var item = _stash.GetAllItems().FirstOrDefault(i => !before.Contains(i.Id) && i.StringTemplateId == templateId);
                if (item != null)
                {
                    SuperCraftPlugin.Log.LogInfo($"Bought {templateId} for {purchase.Price} roubles.");
                    return item;
                }
                await Task.Delay(100);
            }
            SuperCraftPlugin.Log.LogWarning($"Bought {templateId}, but it did not appear in the stash.");
            return null;
        }

        // ---- Fitting ----

        /// <summary>Loose parts lying in the stash grids, not fitted to anything and with nothing attached.</summary>
        private List<Item> FindSpares() =>
            _stash.GetAllItems()
                .Where(i => i is Mod && !(i.CurrentAddress?.Container is Slot) && !i.GetAllItems().Skip(1).Any() &&
                            i.PinLockState != EItemPinLockState.Locked)
                .ToList();

        /// <summary>Every fitted part on the weapon by slot path, such as "mod_reciever/mod_scope".</summary>
        private Dictionary<string, Item> Fitted()
        {
            var map = new Dictionary<string, Item>();
            void Walk(CompoundItem parent, string prefix)
            {
                foreach (var slot in parent.Slots)
                {
                    var child = slot.ContainedItem;
                    if (child == null)
                    {
                        continue;
                    }
                    string path = prefix.Length == 0 ? slot.ID : prefix + "/" + slot.ID;
                    map[path] = child;
                    if (child is CompoundItem compound)
                    {
                        Walk(compound, path);
                    }
                }
            }
            Walk(_weapon, "");
            return map;
        }

        /// <summary>Moves parts off the weapon that do not match the build, keeping anything under them attached.</summary>
        private Task<bool> Strip(Dictionary<string, string> target) => StripUnder("", target);

        private async Task<bool> Install(BuildStep step, Dictionary<string, string> target, Dictionary<BuildStep, Item> bought)
        {
            int cut = step.SlotPath.LastIndexOf('/');
            string parentPath = cut < 0 ? "" : step.SlotPath.Substring(0, cut);
            string slotName = cut < 0 ? step.SlotPath : step.SlotPath.Substring(cut + 1);

            Item? parent = parentPath.Length == 0 ? _weapon : Fitted().TryGetValue(parentPath, out var p) ? p : null;
            var slot = (parent as CompoundItem)?.Slots.FirstOrDefault(s => s.ID == slotName);
            if (slot == null)
            {
                return Fail($"Slot {step.SlotPath} not found on the weapon.");
            }
            if (slot.ContainedItem != null && slot.ContainedItem.StringTemplateId == step.Part.Id)
            {
                return true; // already fitted
            }
            if (slot.ContainedItem != null && !await MoveToStash(slot.ContainedItem))
            {
                return false;
            }

            var item = bought.TryGetValue(step, out var b) ? b : FindOwned(step.Part.Id);
            if (item == null)
            {
                return Fail($"Could not find {step.Part.Name} in your stash to fit.");
            }
            _used.Add(item);

            var move = ItemManipulator.Move(item, slot.CreateItemAddress(), _controller, simulate: true);
            if (move.Failed)
            {
                return Fail($"Cannot fit {step.Part.Name} to {step.SlotPath}: {move.Error}");
            }
            var done = await _controller.TryRunNetworkTransaction(move);
            if (done.Failed)
            {
                return Fail($"Fitting {step.Part.Name} to {step.SlotPath} failed: {done.Error}");
            }

            // A reused part may bring its own attachments; take off any the build does not want there.
            return await StripUnder(step.SlotPath, target);
        }

        private async Task<bool> StripUnder(string prefix, Dictionary<string, string> target)
        {
            var removed = new List<string>();
            foreach (var entry in Fitted().OrderBy(e => e.Key.Count(c => c == '/')))
            {
                if (prefix.Length > 0 && !entry.Key.StartsWith(prefix + "/", StringComparison.Ordinal))
                {
                    continue;
                }
                if (removed.Any(r => entry.Key.StartsWith(r + "/", StringComparison.Ordinal)))
                {
                    continue; // already went with its parent
                }
                if (target.TryGetValue(entry.Key, out var wanted) && wanted == entry.Value.StringTemplateId)
                {
                    continue;
                }
                if (!await MoveToStash(entry.Value))
                {
                    return false;
                }
                _detached.Add(entry.Value);
                removed.Add(entry.Key);
            }
            return true;
        }

        /// <summary>A part the player already has: one taken off the weapon first, otherwise a spare.</summary>
        private Item? FindOwned(string templateId)
        {
            var onWeapon = new HashSet<Item>(Fitted().Values);
            return _detached.SelectMany(d => d.GetAllItems())
                .Concat(_spares)
                .FirstOrDefault(i => i.StringTemplateId == templateId && !_used.Contains(i) && !onWeapon.Contains(i));
        }

        private async Task<bool> MoveToStash(Item item)
        {
            var place = ItemManipulator.QuickFindAppropriatePlace(item, _controller, new CompoundItem[] { _stash },
                ItemManipulator.EMoveItemOrder.MoveToAnotherSide | ItemManipulator.EMoveItemOrder.IgnoreItemParent,
                simulate: true);
            if (place.Failed)
            {
                return Fail($"No room in the stash for {item.ShortName.Localized()}: {place.Error}");
            }
            var done = await _controller.TryRunNetworkTransaction(place);
            return done.Succeed || Fail($"Moving {item.ShortName.Localized()} to the stash failed: {done.Error}");
        }

        private static bool Fail(string message)
        {
            SuperCraftPlugin.Log.LogWarning(message);
            Actions.Warn(message + " Bought parts are in your stash.");
            return false;
        }
    }
}
