using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A posture of a body behind a wall, and the height of the walls its clips are made for (Tools/Blender/create_cover_clips.py). In between, CoverPose blends the two nearest.
    public sealed class CoverPosture
    {
        public static readonly CoverPosture Tucked = new CoverPosture("Cover Tucked ", .72f, .75f, .32f);
        public static readonly CoverPosture Low = new CoverPosture("Cover Low ", 1.07f, 1.05f, .44f);
        public static readonly CoverPosture High = new CoverPosture("Cover High ", 1.82f, 1.45f, .52f);
        public static readonly List<CoverPosture> ListPosture = new List<CoverPosture> { Tucked, Low, High };
        // Behind a lower wall, the body is as low as a crouched one.
        public const float CrouchedBelow = 1.4f * PracticeMath.UnitsPerMeter;

        public readonly string ClipPrefix;
        // The wall that just hides the body, and the one it looks over the top of.
        public readonly float HiddenHeight;
        public readonly float LookedOverHeight;
        // How far a cycle of its walk takes the body.
        public readonly float StrideMeters;

        private CoverPosture(string ClipPrefix, float HiddenMeters, float LookedOverMeters, float StrideMeters)
        {
            this.ClipPrefix = ClipPrefix;
            this.StrideMeters = StrideMeters;
            HiddenHeight = HiddenMeters * PracticeMath.UnitsPerMeter;
            LookedOverHeight = LookedOverMeters * PracticeMath.UnitsPerMeter;
        }

        public float GetHeight(bool LooksOver)
        {
            if (LooksOver)
            {
                return LookedOverHeight;
            }

            return HiddenHeight;
        }
    }
}
