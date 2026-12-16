using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using SuperBuild.Core;
using SuperBuild.Plugin.Patches;

namespace SuperBuild.Plugin
{
    /// <summary>
    /// Entry point loaded by the game. Adds Build Best and Save Build to the weapon modding screens, and
    /// Buy Ammo to a weapon's right-click menu.
    /// </summary>
    [BepInPlugin("com.superbuild.weaponbuilder", "Super Build", "1.1.0")]
    [BepInDependency("com.SPT.core", BepInDependency.DependencyFlags.HardDependency)]
    public class SuperBuildPlugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log = null!;
        internal static SavedBuildStore? Store;

        private void Awake()
        {
            Log = Logger;

            // Kept outside the plugin folder, so reinstalling the mod does not remove the player's builds.
            string file = Path.Combine(BepInEx.Paths.ConfigPath, "SuperBuild", "saved-builds.json");
            try
            {
                Store = new SavedBuildStore(file);
            }
            catch (Exception e)
            {
                Logger.LogError($"SuperBuild could not read {file}: {e}");
            }

            // Each patch is enabled on its own, so one that no longer matches the game does not stop the others.
            Enable(new WeaponModdingScreenPatch());
            Enable(new EditBuildScreenPatch());
            Enable(new ItemContextMenuPatch());
            Enable(new ShowContextMenuPatch());
            Enable(new BuyAmmoPositionPatch());
            Enable(new BossItemIconPatch());
            Enable(new BossItemSpritePatch());

            Logger.LogInfo($"SuperBuild loaded with {Store?.All.Count ?? 0} saved build(s).");
        }

        private void Enable(SPT.Reflection.Patching.ModulePatch patch)
        {
            try
            {
                patch.Enable();
            }
            catch (Exception e)
            {
                Logger.LogError($"SuperBuild could not enable {patch.GetType().Name}: {e}");
            }
        }
    }
}
