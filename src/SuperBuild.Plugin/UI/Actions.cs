using System.Linq;
using EFT;
using EFT.Communications;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.WeaponModding;
using SuperBuild.Core;
using SuperBuild.Plugin.Game;
using UnityEngine;
using Weapon = EFT.InventoryLogic.Weapon;

namespace SuperBuild.Plugin.UI
{
    /// <summary>What each button does.</summary>
    internal static class Actions
    {
        /// <summary>Shows the Close / Mid / Long choice; picking one buys and fits the parts.</summary>
        /// <param name="above">The button clicked. The menu opens just above it; without it, at the mouse.</param>
        public static void ChooseRange(Component screen, Item? item, RectTransform? above = null)
        {
            if (!(item is Weapon weapon))
            {
                Warn("Build Best: choose a weapon first.");
                return;
            }
            if (!(screen is WeaponModdingScreen modding))
            {
                // The presets screen edits a stand-in copy, not a weapon you own.
                Warn("Build Best works on a weapon you own: right-click it in your stash and choose Modding.");
                return;
            }

            var menu = new RangeMenu(ItemUiContext.Instance, (range, muzzle) =>
                BuildRunner.Run(weapon, modding.InventoryController, range, muzzle, () => modding.UpdateItem(weapon)));
            menu.Show(Input.mousePosition);
            if (above != null)
            {
                RangeMenu.MoveAbove(ItemUiContext.Instance, above);
            }
        }

        /// <summary>Shows the Close / Mid / Long choice; picking one saves the weapon's current parts for it.</summary>
        /// <param name="above">The button clicked. The menu opens just above it; without it, at the mouse.</param>
        public static void SaveBuild(Item? item, RectTransform? above = null)
        {
            if (!(item is Weapon weapon))
            {
                Warn("Save Build: choose a weapon first.");
                return;
            }
            var store = SuperBuildPlugin.Store;
            if (store == null)
            {
                Warn("Save Build: your saved builds file could not be read. See BepInEx\\LogOutput.log.");
                return;
            }

            string weaponId = weapon.StringTemplateId;
            string name = weapon.ShortName.Localized();
            var saved = store.ForWeapon(weaponId).Where(b => b.IsActive).Select(b => b.Range);

            var menu = new SaveMenu(ItemUiContext.Instance, saved,
                range =>
                {
                    var parts = WeaponParts.Fitted(weapon)
                        .Where(p => p.Value is Mod)
                        .ToDictionary(p => p.Key, p => p.Value.StringTemplateId);
                    store.Save($"{range} Range", weaponId, range, parts);
                    Notify($"Saved {parts.Count} part(s) as the {range} Range build for {name}. Build Best will use them.");
                },
                range =>
                {
                    var build = store.ActiveFor(weaponId, range);
                    if (build != null)
                    {
                        store.Delete(build.Id);
                        Notify($"Forgot the saved {range} Range build for {name}.");
                    }
                });
            menu.Show(Input.mousePosition);
            if (above != null)
            {
                RangeMenu.MoveAbove(ItemUiContext.Instance, above);
            }
        }

        public static void Notify(string message)
        {
            SuperBuildPlugin.Log.LogInfo(message);
            NotificationManager.DisplayMessageNotification(message);
        }

        public static void Warn(string message)
        {
            SuperBuildPlugin.Log.LogInfo(message);
            NotificationManager.DisplayWarningNotification(message);
        }
    }
}
