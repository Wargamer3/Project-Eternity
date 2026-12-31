using System;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The light the ground around the eye sends back up, in its own color. Sunlit grass, sand or stone lights the sides and the undersides that the sky does not reach.
    /// </summary>
    public sealed class GroundGlow
    {
        // How far around the eye the ground counts, and how far apart its samples are. They stand at fixed places of the world, so the color changes smoothly as the eye moves.
        private const float Reach = 24f * PracticeMath.UnitsPerMeter;
        private const float Step = 8f * PracticeMath.UnitsPerMeter;
        // How far the eye moves before the ground is looked at again.
        private const float StillReach = 0.5f * PracticeMath.UnitsPerMeter;
        // The part of the ground that a side in the shade faces and that the sun reaches: what shades the side shades the ground at its foot too. With this one, the shade keeps the
        // colors of the light baked around ruins.
        private const float SunlitShare = 0.4f;
        // The light that comes from every side whatever the ground, scattered by the air and by all that stands around. The faint light of the night has more of it, which keeps the
        // sides of things apart from the dark.
        private const float DayEvenShare = 0.05f;
        private const float NightEvenShare = 0.5f;
        private const int MaterialCount = 8;

        private readonly Color[] ArrayMaterials;
        // The grounds those were read from, and how many times they had changed.
        private WorldGrounds HeldGrounds;
        private int HeldGroundRevision;
        private bool HasTint;
        private Vector2 TintPlace;
        private Vector3 Tint;

        public GroundGlow()
        {
            ArrayMaterials = new Color[MaterialCount];
            // A plain grey ground, until one is seen.
            Tint = new Vector3(0.12f);
        }

        // The light that reaches what faces the ground, for each unit of the sky's light. Eye is in the frame of the chunks' offsets, and Daylight goes from 0 at night to 1.
        public Vector3 GetSkyShare(Vector2 Eye, Vector3 SkyLight, Vector3 KeyColor, Vector3 KeyDirection, float Daylight)
        {
            if (!HasTint || Vector2.DistanceSquared(Eye, TintPlace) > StillReach * StillReach)
            {
                LookAround(Eye);
            }

            Vector3 Received = SkyLight + KeyColor * (Math.Max(KeyDirection.Y, 0f) * SunlitShare);
            Vector3 GroundShare = Tint * Received / Vector3.Max(SkyLight, new Vector3(0.0001f));
            return Vector3.Lerp(GroundShare, Vector3.One, MathHelper.Lerp(NightEvenShare, DayEvenShare, Daylight));
        }

        private void LookAround(Vector2 Eye)
        {
            Vector3 Sum = Vector3.Zero;
            float Total = 0f;
            MapInfo Chunk = null;
            for (float Z = MathF.Ceiling((Eye.Y - Reach) / Step) * Step; Z <= Eye.Y + Reach; Z += Step)
            {
                for (float X = MathF.Ceiling((Eye.X - Reach) / Step) * Step; X <= Eye.X + Reach; X += Step)
                {
                    float Nearness = 1f - Vector2.DistanceSquared(Eye, new Vector2(X, Z)) / (Reach * Reach);
                    if (Nearness <= 0f)
                    {
                        continue;
                    }

                    if (Chunk == null || !Holds(Chunk, X, Z))
                    {
                        Chunk = ChunkCross.At(X, Z);
                    }

                    if (Chunk == null || Chunk.Heights == null || Chunk.Heights.DrawVertices == null || Chunk.Heights.DrawVertices.Length == 0)
                    {
                        continue;
                    }

                    Sum += GetAlbedo(Chunk, X, Z) * (Nearness * Nearness);
                    Total += Nearness * Nearness;
                }
            }

            // Where no ground is loaded, the last one seen stays.
            if (Total > 0f)
            {
                Tint = Sum / Total;
            }

            TintPlace = Eye;
            HasTint = Total > 0f;
        }

        private static bool Holds(MapInfo Chunk, float X, float Z)
        {
            float LocalX = X - Chunk.MapMapContainer.OffsetX;
            float LocalZ = Z - Chunk.MapMapContainer.OffsetY;
            return LocalX >= 0f && LocalZ >= 0f && LocalX < Chunk.MapMapContainer.SpanX && LocalZ < Chunk.MapMapContainer.SpanY;
        }

        // The share of each color of the light that the ground sends back there.
        private Vector3 GetAlbedo(MapInfo Chunk, float X, float Z)
        {
            WorldGrounds Grounds = GroundPictures.GetGrounds();
            if (Grounds != HeldGrounds || Grounds.Revision != HeldGroundRevision)
            {
                HeldGrounds = Grounds;
                HeldGroundRevision = Grounds.Revision;
                TerrainMaterials.ReadMaterialColors(GameScreen.GraphicsDevice, ArrayMaterials);
            }

            HeightField Field = Chunk.Heights;
            int SampleX = Math.Clamp(Convert.ToInt32((X - Chunk.MapMapContainer.OffsetX) / Field.Spacing), 0, Field.SamplesX - 1);
            int SampleZ = Math.Clamp(Convert.ToInt32((Z - Chunk.MapMapContainer.OffsetY) / Field.Spacing), 0, Field.SamplesZ - 1);
            Color Albedo = GroundMapScene.GroundAlbedo(Field, SampleX, SampleZ, ChunkOrigin.Shift(Chunk), ArrayMaterials);
            return GroundMapScene.LinearGroundAlbedo(Albedo, Albedo, Albedo);
        }
    }
}
