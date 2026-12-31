using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The land people see far under a floor in the open sky: an island of hills, woods and bare mountains in the sea. Nobody ever goes there.
    public sealed class WorldBelow : LandSurface
    {
        const float Meter = PracticeMath.UnitsPerMeter;
        const float SeaBed = -9f;
        const float LowLand = 5f;
        const float HillHeight = 16f;
        const float RangeHeight = 105f;
        // The land goes under the sea this far from its sides, about.
        const float ShoreStart = 60f;
        const float ShoreEnd = 190f;
        const float BayDepth = 70f;
        const float SandStart = 0.3f;
        const float SandEnd = 1.8f;
        const float SnowStart = 72f;
        const float SnowEnd = 92f;

        readonly Vector2 LandStart;
        readonly Vector2 LandEnd;
        readonly Vector2 Drift;

        public WorldBelow(DungeonFloor Floor, Vector2 LandStart, Vector2 LandEnd)
        {
            this.LandStart = LandStart;
            this.LandEnd = LandEnd;
            Drift = new Vector2(Floor.VisualHash(2, 0) % 8192, Floor.VisualHash(0, 2) % 8192);
        }

        public override float GetHeight(float X, float Y)
        {
            Vector2 Place = new Vector2(X, Y) / Meter + Drift;
            float Height = LowLand + (GetWave(Place, 140f) * 0.7f + GetWave(Place, 47f) * 0.3f + 0.35f) * HillHeight;
            float RangeShare = Fade(GetWave(Place, 430f), -0.15f, 0.55f);
            Height += RangeShare * RangeHeight * GetRidges(Place);
            float Shore = Fade(GetSeaDistance(X, Y) + GetWave(Place, 230f) * BayDepth + GetWave(Place, 74f) * 22f + GetWave(Place, 26f) * 6f, ShoreStart, ShoreEnd);
            return MathHelper.Lerp(SeaBed, MathF.Max(1.2f, Height), Shore) * Meter;
        }

        public override Vector4 GetPaint(float X, float Y, float Height, float Slope)
        {
            Vector2 Place = new Vector2(X, Y) / Meter + Drift;
            float Snow = Fade(Height / Meter + GetWave(Place, 26f) * 7f, SnowStart, SnowEnd) * (1f - Fade(Slope, 0.9f, 1.5f));
            float Rock = Fade(Slope + GetWave(Place, 11f) * 0.1f, 0.6f, 1f) * (1f - Snow);
            float Cover = MathF.Max(0f, 1f - Snow - Rock);
            float Sand = 1f - Fade((Height - Ocean.Level) / Meter + GetWave(Place, 17f) * 0.5f, SandStart, SandEnd);
            float Bare = Fade(GetWave(Place, 63f) * 0.7f + GetWave(Place, 19f) * 0.3f, 0.3f, 0.8f) * 0.6f;
            float Earth = Cover * MathF.Max(Sand, Bare);
            return new Vector4(Cover - Earth, Earth, Rock, Snow);
        }

        // From 0 in the valleys to 1 on the crests.
        static float GetRidges(Vector2 Place)
        {
            float Ridges = 0f;
            float Share = 0.62f;
            float Length = 270f;
            for (int R = 0; R < 4; R++)
            {
                float Ridge = 1f - MathF.Abs(GetWave(Place + new Vector2(R * 913f), Length));
                Ridges += Ridge * Ridge * Share;
                Share *= 0.42f;
                Length *= 0.46f;
            }

            return Ridges;
        }

        // How far the side of the land is, in meters, for a land with round corners.
        float GetSeaDistance(float X, float Y)
        {
            Vector2 Half = (LandEnd - LandStart) * 0.5f;
            Vector2 Share = (new Vector2(X, Y) - LandStart - Half) / Half;
            float Reach = MathF.Pow(MathF.Pow(MathF.Abs(Share.X), 3f) + MathF.Pow(MathF.Abs(Share.Y), 3f), 1f / 3f);
            return (1f - Reach) * Half.X / Meter;
        }

        // From -1 to 1, over waves about this long, in meters.
        static float GetWave(Vector2 Place, float Length)
        {
            return LandNoise.Get(Place.X / Length, Place.Y / Length);
        }

        static float Fade(float Value, float Start, float End)
        {
            return MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((Value - Start) / (End - Start), 0f, 1f));
        }
    }
}
