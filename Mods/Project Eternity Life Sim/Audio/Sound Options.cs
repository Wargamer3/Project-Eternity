using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How loud the fights, the steps and the places are, from the options of Life Sim.
    public static class SoundOptions
    {
        public const string FootstepFolder = "Life Sim/Footsteps/";
        public const string AmbienceFolder = "Life Sim/Ambience/";
        private const int StepPercent = 25;

        public static int EffectPercent = 100;
        public static int FootstepPercent = 100;
        public static int AmbiencePercent = 100;

        public static string EffectLabel { get { return EffectPercent + "%"; } }
        public static string FootstepLabel { get { return FootstepPercent + "%"; } }
        public static string AmbienceLabel { get { return AmbiencePercent + "%"; } }

        public static float GetVolume(string SoundPath)
        {
            if (SoundPath.StartsWith(FootstepFolder, StringComparison.OrdinalIgnoreCase))
            {
                return FootstepPercent / 100f;
            }

            if (SoundPath.Contains(AmbienceFolder, StringComparison.OrdinalIgnoreCase))
            {
                return AmbiencePercent / 100f;
            }

            return EffectPercent / 100f;
        }

        public static void CycleEffects(int Direction)
        {
            EffectPercent = MathHelper.Clamp(EffectPercent + Direction * StepPercent, 0, 100);
        }

        public static void CycleFootsteps(int Direction)
        {
            FootstepPercent = MathHelper.Clamp(FootstepPercent + Direction * StepPercent, 0, 100);
        }

        public static void CycleAmbience(int Direction)
        {
            AmbiencePercent = MathHelper.Clamp(AmbiencePercent + Direction * StepPercent, 0, 100);
        }
    }
}
