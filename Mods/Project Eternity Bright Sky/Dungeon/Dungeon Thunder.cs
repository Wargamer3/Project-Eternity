using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// EdThunderEffect, every frame on Dark Heaven Castle's maps (the game's 40, 50 and 24: gedit/s30, s40 and s14) while EdThunderEffectFlag
    /// is set (at the map's start, _DRAW_THUNDER): the "inazuma" frame shows for 4 ticks, the first two lights flash to 255 and fade by 6 a
    /// tick back to the map's own, with a random rumble (SE 67 to 72) and, on the first flash, the clap (SE 74); the next comes 10 to 209
    /// ticks later, the first 60 ticks after the map starts.
    /// </summary>
    public class DungeonThunder
    {
        public const string LightningObjectName = "inazuma";
        private static readonly int[] ArrayThunderMap = { 41, 51, 25 };
        private const int FirstThunderTicks = 60;
        private const int FlashTicks = 4;
        private const float FlashColor = 255f;
        private const float FadeStep = 6f;
        private const int RumbleSound = 67;
        private const int RumbleSoundCount = 6;
        private const int ClapSound = 74;
        private const int ThunderSpacing = 200;
        private const int ThunderMinimumTicks = 10;
        private const int FlashedLightCount = 2;

        public bool IsOn;
        private int FlashTicksLeft;
        private int NextThunderTicks;
        private bool IsStarted;
        private readonly Vector3[] ArrayMapColor;
        private readonly Vector3[] ArrayThunderColor;

        public DungeonThunder()
        {
            ArrayMapColor = new Vector3[FlashedLightCount];
            ArrayThunderColor = new Vector3[FlashedLightCount];
            Reset();
        }

        /// <summary>
        /// EdInitThunderEffect and the flag set as a map starts.
        /// </summary>
        public void Reset()
        {
            IsOn = true;
            FlashTicksLeft = 0;
            NextThunderTicks = FirstThunderTicks;
            IsStarted = false;
        }

        public static bool HasThunder(int MapNumber)
        {
            return Array.IndexOf(ArrayThunderMap, MapNumber) >= 0;
        }

        public void Update(DungeonFloor Floor, DungeonSounds Sounds, Random ThunderRandom)
        {
            if (!IsOn)
            {
                return;
            }

            DungeonLighting MapLighting = Floor.PartSet.Lighting;
            if (!IsStarted)
            {
                for (int L = 0; L < FlashedLightCount; ++L)
                {
                    ArrayMapColor[L] = MapLighting.ArrayLightColor[L];
                    ArrayThunderColor[L] = ArrayMapColor[L];
                }
            }

            if (FlashTicksLeft > 0)
            {
                Floor.SetObjectShown(LightningObjectName, true);
            }
            else
            {
                FlashTicksLeft = 0;
                if (NextThunderTicks == 0)
                {
                    FlashTicksLeft = FlashTicks;
                    for (int L = 0; L < FlashedLightCount; ++L)
                    {
                        ArrayThunderColor[L] = new Vector3(FlashColor);
                    }

                    Sounds.Play(RumbleSound + ThunderRandom.Next(RumbleSoundCount));
                    if (!IsStarted)
                    {
                        Sounds.Play(ClapSound);
                        IsStarted = true;
                    }

                    NextThunderTicks = ThunderRandom.Next(ThunderSpacing) + ThunderMinimumTicks;
                }

                Floor.SetObjectShown(LightningObjectName, false);
            }

            --FlashTicksLeft;
            --NextThunderTicks;
            for (int L = 0; L < FlashedLightCount; ++L)
            {
                ArrayThunderColor[L] = Vector3.Max(ArrayThunderColor[L] - new Vector3(FadeStep), ArrayMapColor[L]);
                MapLighting.ArrayLightColor[L] = ArrayThunderColor[L];
            }
        }
    }
}
