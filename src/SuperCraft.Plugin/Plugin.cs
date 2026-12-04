using System;
using System.IO;
using BepInEx;
using SuperCraft.Core;

namespace SuperCraft.Plugin
{
    /// <summary>
    /// Entry point loaded by the game. It does not add any buttons yet: that needs the game's own code,
    /// which has to be written and tested against a real SPT install.
    /// </summary>
    [BepInPlugin("com.supercraft.weaponbuilder", "SuperCraft", "0.1.0")]
    public class SuperCraftPlugin : BaseUnityPlugin
    {
        private void Awake()
        {
            // Kept outside the plugin folder, so reinstalling the mod does not remove the player's builds.
            string file = Path.Combine(Paths.ConfigPath, "SuperCraft", "saved-builds.json");
            try
            {
                var store = new SavedBuildStore(file);
                Logger.LogInfo($"SuperCraft loaded with {store.All.Count} saved build(s). " +
                               "In-game buttons are not available in this version.");
            }
            catch (Exception e)
            {
                Logger.LogError($"SuperCraft could not read {file}: {e}");
            }
        }
    }
}
