using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using SuperCraft.Core;
using SuperCraft.Plugin.Patches;

namespace SuperCraft.Plugin
{
    /// <summary>
    /// Entry point loaded by the game. Adds Build Best and Save Build to the weapon modding screens, and
    /// Buy Ammo to a weapon's right-click menu. The buttons are placeholders for now: they confirm they
    /// were clicked, but do not buy or attach anything yet.
    /// </summary>
    [BepInPlugin("com.supercraft.weaponbuilder", "SuperCraft", "0.1.0")]
    [BepInDependency("com.SPT.core", BepInDependency.DependencyFlags.HardDependency)]
    public class SuperCraftPlugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log = null!;
        internal static SavedBuildStore? Store;

        private void Awake()
        {
            Log = Logger;

            // Kept outside the plugin folder, so reinstalling the mod does not remove the player's builds.
            string file = Path.Combine(BepInEx.Paths.ConfigPath, "SuperCraft", "saved-builds.json");
            try
            {
                Store = new SavedBuildStore(file);
            }
            catch (Exception e)
            {
                Logger.LogError($"SuperCraft could not read {file}: {e}");
            }

            // Each patch is enabled on its own, so one that no longer matches the game does not stop the others.
            Enable(new WeaponModdingScreenPatch());
            Enable(new EditBuildScreenPatch());
            Enable(new ItemContextMenuPatch());
            Enable(new ShowContextMenuPatch());
            Enable(new BuyAmmoPositionPatch());

            Logger.LogInfo($"SuperCraft loaded with {Store?.All.Count ?? 0} saved build(s).");
        }

        private void Enable(SPT.Reflection.Patching.ModulePatch patch)
        {
            try
            {
                patch.Enable();
            }
            catch (Exception e)
            {
                Logger.LogError($"SuperCraft could not enable {patch.GetType().Name}: {e}");
            }
        }
    }
}
