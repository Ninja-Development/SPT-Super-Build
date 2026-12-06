using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace SuperCraft.Core
{
    /// <summary>A build the player saved for one weapon type.</summary>
    public sealed class SavedBuild
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";

        /// <summary>The weapon's template id, so the build applies to every copy of that weapon.</summary>
        public string WeaponTemplateId { get; set; } = "";

        /// <summary>The range this build was saved for.</summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public BuildRange Range { get; set; } = BuildRange.Mid;

        /// <summary>True for the one build per weapon and range that "Build Best" follows.</summary>
        public bool IsActive { get; set; }

        /// <summary>Slot path (for example "mod_reciever/mod_scope") to part template id.</summary>
        public Dictionary<string, string> Parts { get; set; } = new Dictionary<string, string>();
    }

    /// <summary>A saved part that did not end up in the build.</summary>
    public sealed class Substitution
    {
        public Substitution(string slotPath, string savedPartId, Part? replacement)
        {
            SlotPath = slotPath;
            SavedPartId = savedPartId;
            Replacement = replacement;
        }

        public string SlotPath { get; }
        public string SavedPartId { get; }

        /// <summary>What was used instead, or null if the slot is left without a part.</summary>
        public Part? Replacement { get; }
    }
}
