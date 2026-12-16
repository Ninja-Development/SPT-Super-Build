using System;
using System.Reflection;
using System.Threading.Tasks;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using SPT.Reflection.Patching;
using SuperBuild.Plugin.Game;
using UnityEngine;

namespace SuperBuild.Plugin.Patches
{
    /// <summary>Gives BOSS rounds their own icon in the inventory, stash and trade screens.</summary>
    internal class BossItemIconPatch : ModulePatch
    {
        private static bool _failed;

        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(ItemViewFactory), nameof(ItemViewFactory.LoadItemIcon));

        [PatchPostfix]
        private static void Postfix(Item item, int scaleFactor, ref ItemIcon __result)
        {
            try
            {
                var sprite = BossIcons.For(item, scaleFactor);
                if (sprite != null)
                {
                    // A new icon, so the game's own (shared, and possibly still rendering) icon is left alone.
                    __result = new ItemIcon(__result?.Hash ?? sprite.GetHashCode()) { Sprite = sprite };
                }
            }
            catch (Exception e)
            {
                if (!_failed)
                {
                    _failed = true;
                    SuperBuildPlugin.Log.LogError($"BOSS icon failed: {e}");
                }
            }
        }
    }

    /// <summary>The same for screens that ask for the picture on its own, such as the flea market.</summary>
    internal class BossItemSpritePatch : ModulePatch
    {
        private static bool _failed;

        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(ItemViewFactory), nameof(ItemViewFactory.GetItemSpriteAsync));

        [PatchPostfix]
        private static void Postfix(Item item, int scaleFactor, ref Task<Sprite> __result)
        {
            try
            {
                var sprite = BossIcons.For(item, scaleFactor);
                if (sprite != null)
                {
                    __result = Task.FromResult(sprite);
                }
            }
            catch (Exception e)
            {
                if (!_failed)
                {
                    _failed = true;
                    SuperBuildPlugin.Log.LogError($"BOSS icon failed: {e}");
                }
            }
        }
    }
}
