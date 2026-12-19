using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Osmond's bar of fire (CSHOT_FIREBAR): 24 particles strung 2 apart from the gun's muzzle. Lit, they start along the gun; each tick the
    /// gun holds them they pull toward their place along it, the far ones slower, so the bar bends as he turns. Each step they dim by 4 and
    /// grow by 0.06, and one at 32 or less hides. Every 30th tick of a counter that never stops, each particle still seen leaves a hit.
    /// </summary>
    public class DungeonFlameBar
    {
        public const int ParticleCount = 24;
        public const float Spacing = 2f;
        public const float StartSpeed = 0.01f;
        public const float FirstSize = 3f;
        public const float SizeStep = 0.3f;
        public const float SizeRandom = 3f;
        public const float SizeGrowth = 0.06f;
        public const float FirstOpacity = 180f;
        public const float OpacityStep = 8f;
        public const float OpacityFade = 4f;
        public const float HiddenOpacity = 32f;
        public const float LagStep = 0.5f;
        public const int PulseTicks = 30;
        public const float HitRadius = 4f;

        public readonly Vector3[] ArrayPosition;
        public readonly Vector3[] ArrayVelocity;
        public readonly float[] ArraySize;
        public readonly float[] ArrayOpacity;
        public readonly bool[] ArrayIsShown;

        /// <summary>
        /// The element of the weapon that lit the bar, which picks its picture: -1 without any.
        /// </summary>
        public int Element;
        public int Damage;
        public int Character;
        public int HitId;
        public bool Flinches;

        private int PulseCounter;

        public DungeonFlameBar()
        {
            ArrayPosition = new Vector3[ParticleCount];
            ArrayVelocity = new Vector3[ParticleCount];
            ArraySize = new float[ParticleCount];
            ArrayOpacity = new float[ParticleCount];
            ArrayIsShown = new bool[ParticleCount];
            Element = -1;
            Damage = 0;
            Character = 0;
            HitId = 0;
            Flinches = false;
            PulseCounter = 0;
        }

        /// <summary>
        /// OzumondFire.Init: the bar lights along Direction from Origin.
        /// </summary>
        public void Light(Vector3 Origin, Vector3 Direction)
        {
            for (int P = 0; P < ParticleCount; ++P)
            {
                ArrayPosition[P] = Origin + Direction * (Spacing * P);
                ArrayVelocity[P] = Direction * StartSpeed;
                ArraySize[P] = FirstSize + SizeStep * P;
                ArrayOpacity[P] = FirstOpacity - OpacityStep * P;
                ArrayIsShown[P] = true;
            }
        }

        /// <summary>
        /// OzumondFire.Set: the gun holds the bar this tick, pulling each particle toward its place along Direction, its size a little random.
        /// </summary>
        public void Hold(Vector3 Origin, Vector3 Direction, Random GameRandom)
        {
            for (int P = 0; P < ParticleCount; ++P)
            {
                ArrayVelocity[P] = (Origin + Direction * (Spacing * P) - ArrayPosition[P]) / (1f + LagStep * P);
                ArraySize[P] = FirstSize + SizeStep * P + (float)GameRandom.NextDouble() * SizeRandom;
                ArrayOpacity[P] = FirstOpacity - OpacityStep * P;
                ArrayIsShown[P] = true;
            }
        }

        /// <summary>
        /// OzumondFire.Rset: letting go of the gun hides the bar at once.
        /// </summary>
        public void PutOut()
        {
            for (int P = 0; P < ParticleCount; ++P)
            {
                ArrayIsShown[P] = false;
            }
        }

        /// <summary>
        /// OzumondFire.Step, every tick whether lit or not.
        /// </summary>
        public void Update(List<DungeonShotHit> ListShotHit)
        {
            ++PulseCounter;
            bool IsPulse = PulseCounter % PulseTicks == 0;
            for (int P = 0; P < ParticleCount; ++P)
            {
                if (!ArrayIsShown[P])
                {
                    continue;
                }

                ArrayOpacity[P] -= OpacityFade;
                ArraySize[P] += SizeGrowth;
                ArrayPosition[P] += ArrayVelocity[P];
                if (ArrayOpacity[P] <= HiddenOpacity)
                {
                    ArrayIsShown[P] = false;
                    continue;
                }

                if (IsPulse)
                {
                    ListShotHit.Add(new DungeonShotHit(ArrayPosition[P], HitRadius, Damage, Character, HitId, Flinches));
                }
            }
        }
    }
}
