using System.Collections.Generic;
using EFT.InventoryLogic;

namespace SuperBuild.Plugin.Game
{
    /// <summary>Reads the parts fitted to a weapon.</summary>
    internal static class WeaponParts
    {
        /// <summary>Every fitted part on the weapon by slot path, such as "mod_reciever/mod_scope".</summary>
        public static Dictionary<string, Item> Fitted(Weapon weapon)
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
            Walk(weapon, "");
            return map;
        }
    }
}
