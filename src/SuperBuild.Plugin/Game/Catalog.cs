using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using CorePart = SuperCraft.Core.Part;
using CoreSlot = SuperCraft.Core.Slot;
using CoreWeapon = SuperCraft.Core.Weapon;
using SightKind = SuperCraft.Core.SightKind;

namespace SuperCraft.Plugin.Game
{
    /// <summary>
    /// Turns the game's item templates into the optimizer's parts. Same rules as the command-line tool, which
    /// reads the same data from items.json. Built once, on first use.
    /// </summary>
    internal static class Catalog
    {
        private static Dictionary<string, CorePart>? _parts;

        public static IReadOnlyDictionary<string, CorePart> Parts => _parts ??= Build();

        private static Dictionary<string, CorePart> Build()
        {
            var parts = new Dictionary<string, CorePart>();
            foreach (var entry in Singleton<ItemFactory>.Instance.ItemTemplates)
            {
                var template = entry.Value;
                string id = entry.Key.ToString();
                string name = template._name ?? id;

                CorePart part;
                if (template is WeaponTemplate weapon)
                {
                    part = new CoreWeapon(id, name)
                    {
                        BaseRecoilVertical = weapon.RecoilForceUp,
                        BaseRecoilHorizontal = weapon.RecoilForceBack,
                        Ergonomics = weapon.Ergonomics
                    };
                }
                else if (template is ModTemplate mod)
                {
                    part = new CorePart(id, name)
                    {
                        Ergonomics = mod.Ergonomics,
                        RecoilPercent = mod.Recoil,
                        VelocityPercent = mod.Velocity,
                        AccuracyPercent = mod.Accuracy
                    };
                }
                else
                {
                    continue;
                }

                if (template is CompoundItemTemplate compound && compound.Slots != null)
                {
                    foreach (var slot in compound.Slots)
                    {
                        var allowed = (slot.Filters ?? new ItemFilter[0])
                            .SelectMany(f => f.Filter ?? new MongoID[0])
                            .Select(f => f.ToString());
                        part.Slots.Add(new CoreSlot(slot.ID, slot.Required, allowed));
                    }
                }

                if (template.ConflictingItems != null)
                {
                    foreach (var conflict in template.ConflictingItems)
                    {
                        part.ConflictingIds.Add(conflict);
                    }
                }

                if (template is MagazineTemplate magazine && magazine.Cartridges != null && magazine.Cartridges.Length > 0)
                {
                    part.MagazineCapacity = magazine.Cartridges[0].MaxCount;
                }

                if (template is BarrelTemplate barrel)
                {
                    part.BarrelSpread = barrel.CenterOfImpact;
                }

                if (template is SightModTemplate sight && !(template is IronSightTemplate))
                {
                    SetSight(part, sight, name);
                }

                part.IsSuppressor = template is SilencerTemplate;
                SuperCraft.Core.TacticalDevices.Classify(part);
                parts[id] = part;
            }
            SuperCraftPlugin.Log.LogInfo($"SuperCraft catalog: {parts.Count} weapons and parts.");
            return parts;
        }

        private static void SetSight(CorePart part, SightModTemplate sight, string name)
        {
            part.Sight = sight is SpecialScopeTemplate ? SightKind.Special : SightKind.Optic;
            var zooms = (sight.Zooms ?? new float[0][])
                .Where(mode => mode != null)
                .SelectMany(mode => mode)
                .Select(z => (double)z)
                .ToList();

            // Some magnified scopes are listed as 1x in the data; their names carry the real figure.
            if ((sight is OpticScopeTemplate || sight is AssaultScopeTemplate) && zooms.All(z => z <= 1))
            {
                var named = Regex.Match(name, @"(?:(\d+(?:,\d+)?)-)?(\d+(?:,\d+)?)x(?=\d|_|$)");
                if (named.Success)
                {
                    zooms = named.Groups.Cast<Group>().Skip(1).Where(g => g.Success)
                        .Select(g => double.Parse(g.Value.Replace(',', '.'), CultureInfo.InvariantCulture))
                        .ToList();
                }
            }

            if (zooms.Count > 0)
            {
                part.MinZoom = zooms.Min();
                part.MaxZoom = zooms.Max();
            }
        }
    }
}
