using EFT;
using EFT.Communications;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.WeaponModding;
using SuperCraft.Core;
using SuperCraft.Plugin.Game;
using UnityEngine;
using Weapon = EFT.InventoryLogic.Weapon;

namespace SuperCraft.Plugin.UI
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
                menu.MoveAbove(above);
            }
        }

        public static void SaveBuild(Item? item)
        {
            if (!(item is Weapon weapon))
            {
                Warn("Save Build: choose a weapon first.");
                return;
            }
            Notify($"Save Build clicked for {weapon.ShortName.Localized()}. Saving is not implemented yet.");
        }

        public static void Notify(string message)
        {
            SuperCraftPlugin.Log.LogInfo(message);
            NotificationManager.DisplayMessageNotification(message);
        }

        public static void Warn(string message)
        {
            SuperCraftPlugin.Log.LogInfo(message);
            NotificationManager.DisplayWarningNotification(message);
        }
    }
}
