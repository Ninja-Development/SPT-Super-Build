using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.WeaponModding;
using HarmonyLib;
using SPT.Reflection.Patching;
using SuperCraft.Plugin.UI;

namespace SuperCraft.Plugin.Patches
{
    /// <summary>The screen opened with right-click → Modding on a weapon.</summary>
    internal class WeaponModdingScreenPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(WeaponModdingScreen), nameof(WeaponModdingScreen.Show),
                new[] { typeof(Item), typeof(InventoryController), typeof(CompoundItem[]) });

        [PatchPostfix]
        private static void Postfix(WeaponModdingScreen __instance, Item item)
        {
            ModdingButtons.Attach(__instance, __instance._backButton, item);
        }
    }

    /// <summary>The weapon presets screen (Edit Build / Weapon Builds).</summary>
    internal class EditBuildScreenPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(EditBuildScreen), nameof(EditBuildScreen.Show),
                new[] { typeof(Item), typeof(Item), typeof(InventoryController), typeof(IEftSession) });

        [PatchPostfix]
        private static void Postfix(EditBuildScreen __instance, Item buildItem)
        {
            ModdingButtons.Attach(__instance, __instance._backButton, buildItem);
        }
    }
}
