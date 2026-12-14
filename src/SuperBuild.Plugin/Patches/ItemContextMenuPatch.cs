using System;
using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using SPT.Reflection.Patching;
using SuperBuild.Core;
using SuperBuild.Plugin.Game;
using UnityEngine;
using Weapon = EFT.InventoryLogic.Weapon;

namespace SuperBuild.Plugin.Patches
{
    /// <summary>
    /// The Buy Ammo entries on a weapon's right-click menu in the inventory and stash. The menu's entries come
    /// from a fixed list, but it also shows "dynamic" entries, which is where these go.
    /// </summary>
    internal static class BuyAmmoEntry
    {
        public const string BossKey = "Buy Ammo: BOSS";
        public const string BestKey = "Buy Ammo: Best";
        public const string BudgetKey = "Buy Ammo: Budget";

        /// <summary>In the order they appear, right under Inspect.</summary>
        public static readonly string[] Keys = { BossKey, BestKey, BudgetKey };

        /// <summary>Adds the entries if this is a weapon menu for the player's own items. True if added now.</summary>
        public static bool TryAdd(ContextInteractions<EItemInfoButton>? menu, ItemContext? itemContext)
        {
            if (!(menu is InventoryItemContextInteractions) || !(itemContext?.Item is Weapon weapon))
            {
                return false;
            }
            if (menu._dynamicInteractions.ContainsKey(BestKey))
            {
                return false;
            }
            menu._dynamicInteractions[BossKey] = new DynamicContextInteraction("superbuild_ammo_boss", BossKey,
                () => AmmoBuyer.Start(weapon, AmmoChoice.Boss));
            menu._dynamicInteractions[BestKey] = new DynamicContextInteraction("superbuild_ammo_best", BestKey,
                () => AmmoBuyer.Start(weapon, AmmoChoice.Best));
            menu._dynamicInteractions[BudgetKey] = new DynamicContextInteraction("superbuild_ammo_budget", BudgetKey,
                () => AmmoBuyer.Start(weapon, AmmoChoice.Balanced));
            return true;
        }
    }

    /// <summary>
    /// Moves the Buy Ammo buttons up under Inspect. Extra entries are otherwise drawn last, right next to
    /// Discard. Every menu button is made here, and again on each redraw.
    /// </summary>
    internal class BuyAmmoPositionPatch : ModulePatch
    {
        private const string NamePrefix = "SuperBuild ";

        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(InteractionButtonsContainer), nameof(InteractionButtonsContainer.CreateContextButton),
                new[]
                {
                    typeof(string), typeof(string), typeof(SimpleContextMenuButton), typeof(RectTransform),
                    typeof(Sprite), typeof(Action), typeof(Action), typeof(bool), typeof(bool)
                });

        [PatchPostfix]
        private static void Postfix(string key, SimpleContextMenuButton __result, RectTransform container)
        {
            try
            {
                int order = Array.IndexOf(BuyAmmoEntry.Keys, key);
                if (order < 0 || __result == null || container == null)
                {
                    return;
                }
                __result.gameObject.name = NamePrefix + key;
                // After the first visible button that is not ours (Inspect on a weapon), in our own order.
                for (int i = 0; i < container.childCount; i++)
                {
                    var child = container.GetChild(i);
                    if (child.gameObject.activeSelf && !child.name.StartsWith(NamePrefix, StringComparison.Ordinal))
                    {
                        __result.transform.SetSiblingIndex(Math.Min(i + 1 + order, container.childCount - 1));
                        return;
                    }
                }
            }
            catch (Exception e)
            {
                SuperBuildPlugin.Log.LogError($"SuperBuild could not move Buy Ammo: {e}");
            }
        }
    }

    /// <summary>Where every item menu is created.</summary>
    internal class ItemContextMenuPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(ItemUiContext), nameof(ItemUiContext.GetItemContextInteractions),
                new[] { typeof(ItemContext), typeof(Action) });

        [PatchPostfix]
        private static void Postfix(ContextInteractions<EItemInfoButton> __result, ItemContext itemContext)
        {
            try
            {
                BuyAmmoEntry.TryAdd(__result, itemContext);
            }
            catch (Exception e)
            {
                SuperBuildPlugin.Log.LogError($"SuperBuild could not add Buy Ammo: {e}");
            }
        }
    }

    /// <summary>
    /// Where the right-click menu is shown. Starts loading ammo offers for the weapon straight away, so the slider
    /// can open at once when an entry is picked. Also a backstop in case the entries are missing.
    /// </summary>
    internal class ShowContextMenuPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(ItemUiContext), nameof(ItemUiContext.ShowContextMenu),
                new[] { typeof(ItemContext), typeof(Vector2) });

        [PatchPostfix]
        private static void Postfix(ItemContext itemContext, ContextInteractions<EItemInfoButton> ____currentContextInteractions)
        {
            try
            {
                var menu = ____currentContextInteractions;
                if (!(menu is InventoryItemContextInteractions) || !(itemContext?.Item is Weapon weapon))
                {
                    return;
                }
                if (BuyAmmoEntry.TryAdd(menu, itemContext))
                {
                    menu.method_0(); // redraw
                }
                AmmoBuyer.Prefetch(weapon);
            }
            catch (Exception e)
            {
                SuperBuildPlugin.Log.LogError($"SuperBuild could not add Buy Ammo: {e}");
            }
        }
    }
}
