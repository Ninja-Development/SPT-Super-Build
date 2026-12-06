namespace SuperCraft.Core
{
    public enum BuildRange
    {
        Close,
        Mid,
        Long
    }

    public enum SightKind
    {
        /// <summary>Not an optic. Iron sights count as this.</summary>
        None,
        /// <summary>Red dot, holographic or magnified scope.</summary>
        Optic,
        /// <summary>Thermal or night vision. Only used when the player saved or pinned it.</summary>
        Special
    }

    /// <summary>What each range choice means. Tune the numbers here.</summary>
    public static class RangeProfile
    {
        /// <summary>The options for a build made for this range.</summary>
        public static BuildOptions Options(BuildRange range)
        {
            // Every range build carries a red laser and a flashlight where they can be fitted.
            var options = new BuildOptions { Range = range, WantRedLaser = true, WantLight = true };
            switch (range)
            {
                case BuildRange.Close:
                    // Fast aiming and handling first, and a big magazine: fights up close are long bursts.
                    options.RecoilWeight = 0.7;
                    options.ErgonomicsWeight = 1.0;
                    options.MinMagazineCapacity = 30;
                    options.MagazineRoundWeight = 0.6;
                    options.MagazineRoundsCap = 60;
                    break;
                case BuildRange.Mid:
                    options.RecoilWeight = 1.0;
                    options.ErgonomicsWeight = 0.5;
                    options.VelocityWeight = 0.25;
                    options.AccuracyWeight = 0.25;
                    options.BarrelPrecisionWeight = 0.25;
                    options.MinMagazineCapacity = 30;
                    options.MagazineRoundWeight = 0.2;
                    options.MagazineRoundsCap = 40;
                    break;
                case BuildRange.Long:
                    // Handling matters little; bullet speed and grouping matter a lot.
                    options.RecoilWeight = 1.0;
                    options.ErgonomicsWeight = 0.2;
                    options.VelocityWeight = 1.0;
                    options.AccuracyWeight = 1.0;
                    options.BarrelPrecisionWeight = 1.0;
                    // Few, aimed shots: 20 rounds is enough, so size adds nothing and handling picks the magazine.
                    options.MinMagazineCapacity = 20;
                    options.MagazineRoundWeight = 0;
                    break;
            }
            return options;
        }

        /// <summary>
        /// How well an optic's magnification suits a range: higher is better, null means unsuitable.
        /// </summary>
        public static double? OpticPreference(BuildRange range, double minZoom, double maxZoom)
        {
            switch (range)
            {
                case BuildRange.Close:
                    return maxZoom <= 1 ? 0 : (double?)null;
                case BuildRange.Mid:
                    if (maxZoom < 1.5 || maxZoom > 8 || minZoom > 4.5) return null;
                    // A scope that also goes down to about 1x is the most flexible.
                    return maxZoom + (minZoom <= 1.5 ? 5 : 0);
                default:
                    return maxZoom >= 6 ? System.Math.Min(maxZoom, 25) : (double?)null;
            }
        }
    }
}
