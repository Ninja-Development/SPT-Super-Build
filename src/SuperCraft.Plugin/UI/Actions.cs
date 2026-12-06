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
        public static void ChooseRange(Component screen, Item? item)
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

            var menu = new PopupMenu(ItemUiContext.Instance);
            foreach (var range in new[] { BuildRange.Close, BuildRange.Mid, BuildRange.Long })
            {
                menu.Add(range + " Range",
                    () => BuildRunner.Run(weapon, modding.InventoryController, range, () => modding.UpdateItem(weapon)));
            }
            menu.Show(Input.mousePosition);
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
