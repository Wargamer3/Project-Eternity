using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class SnowCover
    {
        public const float MaximumDepth = 8f;
        public static float Depth;
        public static float Fallen;
        public static double Seconds;
        public static int Revision
        {
            get
            {
                return Convert.ToInt32(Math.Floor(Depth * 8f));
            }
        }
        public static float SurfaceDepth
        {
            get
            {
                return Revision / 8f;
            }
        }

        public static void Reset()
        {
            Depth = 0f;
            Fallen = 0f;
            Seconds = 0d;
        }

        public static void Advance(float Dt, float Snow, float Rain)
        {
            if (Dt <= 0f)
            {
                return;
            }
            Seconds += Dt;
            float Fresh = MathHelper.Clamp(Snow, 0f, 1f) * Dt * 0.025f;
            Fallen += Fresh;
            Depth = MathHelper.Clamp(Depth + Fresh, 0f, MaximumDepth);
            if (Snow <= 0.01f)
            {
                Depth = Math.Max(0f, Depth - Dt * (0.002f + MathHelper.Clamp(Rain, 0f, 1f) * 0.025f));
            }
            GroundFootprints.RemoveCoveredSnow();
        }

        public static float Height(float WorldX, float WorldZ, float GroundHeight, float NormalY)
        {
            if (SurfaceDepth <= 0f || GroundHeight <= Ocean.Level + 0.15f || WeatherDraw.CeilingAbove(WorldX, WorldZ, 0))
            {
                return 0f;
            }
            float Facing = MathHelper.Clamp((NormalY - 0.45f) / 0.45f, 0f, 1f);
            return SurfaceDepth * Facing * ForestScatter.Shade(WorldX, WorldZ) * GetThickness(WorldX, WorldZ);
        }

        // How thick the snow lies in the region, next to the rest of the world.
        private static float GetThickness(float WorldX, float WorldZ)
        {
            if (WorldStream.Slot == null)
            {
                return 1f;
            }

            return WorldStream.Slot.Meadows.GetSnowThickness(new Vector2(WorldX, WorldZ));
        }

        public static HeightVertex Cover(HeightVertex Vertex, Vector3 Origin)
        {
            float Snow = Height(Vertex.Position.X + Origin.X, Vertex.Position.Z + Origin.Z, Vertex.Position.Y, Vertex.Normal.Y);
            float Weight = MathHelper.Clamp(Snow / 0.5f, 0f, 1f);
            Vertex.Position.Y += Snow;
            Vertex.Blend = Vector4.Lerp(Vertex.Blend, Vector4.UnitW, Weight);
            Vertex.Wet *= 1f - Weight;
            Vertex.WaterDepth *= 1f - Weight;
            return Vertex;
        }
    }
}
