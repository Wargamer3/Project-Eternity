using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How long a body takes to get into each motion from the pose it leaves. A blow that lands shows at once, a body throws itself into a roll, and it settles slowly into a guard.
    public static class MotionEase
    {
        private const float UsualSeconds = .2f;

        // By what the names of the clips start with, for the motions that differ from the others.
        private static readonly Dictionary<string, float> DicSecondsByMotionName = new Dictionary<string, float>
        {
            { "Pain Flinch", .08f },
            { "Prone Flinch", .08f },
            { "Heavy Stagger", .1f },
            { "Shield Block", .1f },
            { "Caught From Behind", .12f },
            { "Fall Prone", .12f },
            { "Dodge ", .1f },
            { "Roll Forward", .1f },
            { "Belly Roll", .12f },
            { "Slide ", .12f },
            { "Crawl ", .3f },
            { "Belly Idle", .35f },
            { "Ground Sitting Idle", .35f },
            { "Back Lying Idle", .35f },
            { "Fatigued Stance", .35f },
            { "Frightened Stance", .3f },
            { "Sickened Stance", .35f },
            { "Stunned Stance", .3f },
            { "Cover High Idle", .3f },
            { "Cover Low Idle", .3f },
            { "Cover Tucked Idle", .3f },
            { "Fly ", .35f },
        };

        public static float GetSeconds(string Clip)
        {
            foreach (KeyValuePair<string, float> MotionSeconds in DicSecondsByMotionName)
            {
                if (Clip != null && Clip.StartsWith(MotionSeconds.Key, StringComparison.Ordinal))
                {
                    return MotionSeconds.Value;
                }
            }

            return UsualSeconds;
        }
    }
}
