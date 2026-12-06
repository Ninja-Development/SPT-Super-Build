using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace SuperCraft.Core
{
    /// <summary>Saved builds kept in a JSON file.</summary>
    public sealed class SavedBuildStore
    {
        private readonly string _file;
        private readonly List<SavedBuild> _builds;

        /// <summary>Loads the file if it exists. A damaged file throws, so it is never silently overwritten.</summary>
        public SavedBuildStore(string file)
        {
            _file = Path.GetFullPath(file);
            if (!File.Exists(_file))
            {
                _builds = new List<SavedBuild>();
                return;
            }

            _builds = JsonConvert.DeserializeObject<List<SavedBuild>>(File.ReadAllText(_file))
                      ?? throw new InvalidDataException($"Saved builds file is empty: {_file}");
        }

        public IReadOnlyList<SavedBuild> All => _builds;

        public IEnumerable<SavedBuild> ForWeapon(string weaponTemplateId) =>
            _builds.Where(b => b.WeaponTemplateId == weaponTemplateId);

        public SavedBuild? ActiveFor(string weaponTemplateId, BuildRange range) =>
            ForWeapon(weaponTemplateId).FirstOrDefault(b => b.Range == range && b.IsActive);

        /// <summary>
        /// Saves a build and makes it the active one for its weapon and range. Saving under a name already used
        /// for that weapon and range replaces that build and keeps its id.
        /// </summary>
        public SavedBuild Save(string name, string weaponTemplateId, BuildRange range,
            IReadOnlyDictionary<string, string> parts)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) throw new ArgumentException("A saved build needs a name.", nameof(name));

            var build = ForWeapon(weaponTemplateId)
                .FirstOrDefault(b => b.Range == range && string.Equals(b.Name, name, StringComparison.OrdinalIgnoreCase));
            if (build == null)
            {
                build = new SavedBuild
                {
                    Id = Guid.NewGuid().ToString("N"),
                    WeaponTemplateId = weaponTemplateId,
                    Range = range
                };
                _builds.Add(build);
            }

            build.Name = name;
            build.Parts = parts.ToDictionary(p => p.Key, p => p.Value);
            Activate(build);
            Write();
            return build;
        }

        public void SetActive(string id)
        {
            Activate(Find(id));
            Write();
        }

        /// <summary>Stops following saved builds for a weapon and range without deleting them.</summary>
        public void ClearActive(string weaponTemplateId, BuildRange range)
        {
            foreach (var build in ForWeapon(weaponTemplateId).Where(b => b.Range == range)) build.IsActive = false;
            Write();
        }

        public void Delete(string id)
        {
            _builds.Remove(Find(id));
            Write();
        }

        private SavedBuild Find(string id) =>
            _builds.FirstOrDefault(b => b.Id == id) ?? throw new KeyNotFoundException($"No saved build with id {id}.");

        private void Activate(SavedBuild active)
        {
            foreach (var build in ForWeapon(active.WeaponTemplateId).Where(b => b.Range == active.Range))
                build.IsActive = build == active;
        }

        private void Write()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            // Write beside the real file first, so a crash cannot leave it half written.
            string temp = _file + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(_builds, Formatting.Indented));
            if (File.Exists(_file)) File.Replace(temp, _file, null);
            else File.Move(temp, _file);
        }
    }
}
