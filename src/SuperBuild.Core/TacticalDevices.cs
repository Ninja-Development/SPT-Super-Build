using System.Collections.Generic;

namespace SuperBuild.Core
{
    /// <summary>
    /// Which tactical devices have a red laser or a flashlight. The game's item data does not say: a device is only
    /// "flashlight", "tactical combo" or "light/laser", and the beam colour lives in its 3D model. So this is a
    /// hand-made list by item id, from the in-game descriptions where they name the colour.
    /// </summary>
    public static class TacticalDevices
    {
        /// <summary>Devices with a visible red laser.</summary>
        public static readonly HashSet<string> RedLaser = new HashSet<string>
        {
            "5d2369418abbc306c62e0c80", // Steiner DBAL-PL: red and green lasers (description)
            // The descriptions below only say "visible laser"; red is how these appear in game.
            "56def37dd2720bec348b456a", // SureFire X400 Ultra
            "560d657b4bdc2da74d8b4572", // Zenit Klesch-2P
            "5a800961159bd4315e3a1657", // Glock GTL 21
            "5c06595c0db834001a66af6c", // L3Harris LA-5B/PEQ
            "544909bb4bdc2d6f028b4577", // L3Harris AN/PEQ-15
            "5c5952732e2216398b5abda2", // Zenit Perst-3
            "61605d88ffa6e502ac5e7eeb", // Wilcox RAPTAR ES
            "5c079ed60db834001a66b372", // DLP Tactical TT laser sight
            // Not red: Holosun LS321 (green), Olight Baldr Pro (green), B.E. Meyers MAWL-C1+ (green),
            // NcSTAR TBL (blue), Insight AN/PEQ-2 and Zenit Klesch-2IKS (infrared only).
        };

        /// <summary>Devices with a white-light flashlight.</summary>
        public static readonly HashSet<string> Light = new HashSet<string>
        {
            "56def37dd2720bec348b456a", // SureFire X400 Ultra
            "560d657b4bdc2da74d8b4572", // Zenit Klesch-2P
            "5a800961159bd4315e3a1657", // Glock GTL 21
            "5d2369418abbc306c62e0c80", // Steiner DBAL-PL
            "6272370ee4013c5d7e31f418", // Olight Baldr Pro
            "6272379924e29f06af4d5ecb", // Olight Baldr Pro (Tan)
            "5a7b483fe899ef0016170d15", // SureFire XC1
            "5b07dd285acfc4001754240d", // Steiner LAS/TAC 2
            "5b3a337e5acfc4704b4a19a0", // Zenit Klesch-2U
            "626becf9582c3e319310b837", // Insight WMX200
            "646f62fee779812413011ab7", // Zenit 2D
            "57d17c5e2459775a5c57d17d", // Ultrafire WF-501B
            "59d790f486f77403cb06aec6", // Armytek Predator Pro v3 XHP35 HI
        };

        /// <summary>Sets <see cref="Part.HasRedLaser"/> and <see cref="Part.HasLight"/> from the lists.</summary>
        public static void Classify(Part part)
        {
            part.HasRedLaser = RedLaser.Contains(part.Id);
            part.HasLight = Light.Contains(part.Id);
        }
    }
}
