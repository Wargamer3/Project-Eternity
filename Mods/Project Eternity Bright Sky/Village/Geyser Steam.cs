using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The steam of Heim Rada's geysers (CGeyserEffect): four fountains that blow now and then, shared among all the geysers of the village.
    /// </summary>
    public class GeyserSteam
    {
        private const int FountainCount = 4;
        private const int PuffCount = 48;
        private const int FewestWaitTicks = 100;
        private const int WaitTicksSpread = 150;
        private const int FewestPuffs = 48;
        private const int PuffsSpread = 32;

        /// <summary>
        /// A fountain rests one tick out of these.
        /// </summary>
        private const int RestPeriod = 12;
        private const float PuffSize = 15f;
        private const float ScaleGain = 0.1f;
        private const float FadeStep = 0.02f;
        private const float PuffBrightness = 0.5f;
        private const int PictureSize = 64;

        private readonly GlowSpriteMesh Mesh;
        private readonly Random SteamRandom;
        private readonly int[] ArrayWaitTicks;
        private readonly bool[] ArrayIsBlowing;
        private readonly int[] ArrayBlowTick;
        private readonly int[] ArrayPuffsLeft;

        /// <summary>
        /// The puffs of the four fountains, one after the other; one without opacity is free.
        /// </summary>
        private readonly float[] ArrayOpacity;
        private readonly float[] ArrayHeight;
        private readonly float[] ArrayRiseSpeed;
        private readonly float[] ArrayScale;
        private readonly Vector2[] ArraySway;
        private readonly float[] ArrayPhase;
        private readonly float[] ArrayPhaseSpeed;

        public GeyserSteam(GraphicsDevice g, Texture2D Sheet)
        {
            Mesh = new GlowSpriteMesh(g, Sheet);
            SteamRandom = new Random();
            ArrayWaitTicks = new int[FountainCount];
            ArrayIsBlowing = new bool[FountainCount];
            ArrayBlowTick = new int[FountainCount];
            ArrayPuffsLeft = new int[FountainCount];
            for (int F = 0; F < FountainCount; ++F)
            {
                SetWait(F);
            }

            int AllPuffCount = FountainCount * PuffCount;
            ArrayOpacity = new float[AllPuffCount];
            ArrayHeight = new float[AllPuffCount];
            ArrayRiseSpeed = new float[AllPuffCount];
            ArrayScale = new float[AllPuffCount];
            ArraySway = new Vector2[AllPuffCount];
            ArrayPhase = new float[AllPuffCount];
            ArrayPhaseSpeed = new float[AllPuffCount];
        }

        private void SetWait(int Fountain)
        {
            ArrayWaitTicks[Fountain] = SteamRandom.Next(WaitTicksSpread) + FewestWaitTicks;
            ArrayBlowTick[Fountain] = 0;
            ArrayPuffsLeft[Fountain] = SteamRandom.Next(PuffsSpread) + FewestPuffs;
        }

        public void Step()
        {
            for (int F = 0; F < FountainCount; ++F)
            {
                StepFountain(F);
            }

            for (int P = 0; P < ArrayOpacity.Length; ++P)
            {
                if (ArrayOpacity[P] > 0f)
                {
                    ArrayOpacity[P] -= FadeStep;
                    ArrayHeight[P] += ArrayRiseSpeed[P];
                    ArrayScale[P] += ScaleGain;
                    ArrayPhase[P] = MathHelper.WrapAngle(ArrayPhase[P] + ArrayPhaseSpeed[P]);
                }
            }
        }

        private void StepFountain(int Fountain)
        {
            if (ArrayWaitTicks[Fountain] <= 0)
            {
                ArrayIsBlowing[Fountain] = true;
                SetWait(Fountain);
            }

            --ArrayWaitTicks[Fountain];
            if (!ArrayIsBlowing[Fountain])
            {
                return;
            }

            if (ArrayBlowTick[Fountain] % RestPeriod != 0)
            {
                --ArrayPuffsLeft[Fountain];
                AddPuff(Fountain * PuffCount);
            }

            ++ArrayBlowTick[Fountain];
            if (ArrayPuffsLeft[Fountain] <= 0)
            {
                ArrayIsBlowing[Fountain] = false;
            }
        }

        private void AddPuff(int FirstPuff)
        {
            for (int P = FirstPuff; P < FirstPuff + PuffCount; ++P)
            {
                if (ArrayOpacity[P] <= 0f)
                {
                    ArrayOpacity[P] = 1f;
                    ArrayHeight[P] = 0f;
                    ArrayRiseSpeed[P] = 2.6f + 0.4f * (float)SteamRandom.NextDouble();
                    ArrayScale[P] = 1f;
                    ArraySway[P] = new Vector2(4f * (float)SteamRandom.NextDouble() - 2f, 4f * (float)SteamRandom.NextDouble() - 2f);
                    ArrayPhase[P] = 0f;
                    ArrayPhaseSpeed[P] = 0.1f + 0.1f * (float)SteamRandom.NextDouble();
                    return;
                }
            }
        }

        /// <summary>
        /// Each geyser of the village has the steam of one of the fountains; the map's fog darkens it until it is gone.
        /// </summary>
        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection, VillageMap Map, GridMapLight MapLight)
        {
            Mesh.Begin(View);
            List<VillagePlacedPart> ListGeyser = Map.GetPlacedParts(VillagePart.Geyser);
            for (int G = 0; G < ListGeyser.Count; ++G)
            {
                AddFountain(ListGeyser[G].Position, G % FountainCount * PuffCount, MapLight);
            }

            Mesh.End(g, Projection);
        }

        private void AddFountain(Vector3 Center, int FirstPuff, GridMapLight MapLight)
        {
            for (int P = FirstPuff; P < FirstPuff + PuffCount; ++P)
            {
                if (ArrayOpacity[P] <= 0f)
                {
                    continue;
                }

                Vector2 Sway = ArraySway[P] * ArrayScale[P] * (float)Math.Sin(ArrayPhase[P]);
                Vector3 Position = Center + new Vector3(Sway.X, ArrayHeight[P], Sway.Y);
                float Depth = Mesh.GetDepth(Position);
                float Clearness = 1f;
                if (MapLight.HasFog)
                {
                    Clearness = MathHelper.Clamp((MapLight.FogFar - Depth) / (MapLight.FogFar - MapLight.FogNear), 0f, 1f);
                }

                if (Depth > 0f && Clearness > 0f)
                {
                    Mesh.Add(Position, PuffSize * ArrayScale[P], new Rectangle(0, 0, PictureSize, PictureSize), PuffBrightness * ArrayOpacity[P] * Clearness);
                }
            }
        }

        public void Dispose()
        {
            Mesh.Dispose();
        }
    }
}
