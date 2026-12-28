using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Smooth noise from about -1 to 1 whose hills go in every direction, so that ridges made of it don't run in straight lines.
    public static class LandNoise
    {
        const int DirectionCount = 64;
        const float Gain = 1.45f;
        static readonly Vector2[] ArrayDirection = CreateDirections();

        static Vector2[] CreateDirections()
        {
            Vector2[] ArrayNewDirection = new Vector2[DirectionCount];
            for (int D = 0; D < DirectionCount; D++)
            {
                float Angle = MathHelper.TwoPi * D / DirectionCount;
                ArrayNewDirection[D] = new Vector2(MathF.Cos(Angle), MathF.Sin(Angle));
            }

            return ArrayNewDirection;
        }

        public static float Get(float X, float Y)
        {
            float Column = MathF.Floor(X);
            float Row = MathF.Floor(Y);
            int CellX = Convert.ToInt32(Column);
            int CellY = Convert.ToInt32(Row);
            float Across = X - Column;
            float Along = Y - Row;
            float ShareX = Across * Across * Across * (Across * (Across * 6f - 15f) + 10f);
            float ShareY = Along * Along * Along * (Along * (Along * 6f - 15f) + 10f);
            float Top = MathHelper.Lerp(GetSlope(CellX, CellY, Across, Along), GetSlope(CellX + 1, CellY, Across - 1f, Along), ShareX);
            float Bottom = MathHelper.Lerp(GetSlope(CellX, CellY + 1, Across, Along - 1f), GetSlope(CellX + 1, CellY + 1, Across - 1f, Along - 1f), ShareX);
            return MathHelper.Lerp(Top, Bottom, ShareY) * Gain;
        }

        // How high the corner's own slope is at this offset from it.
        static float GetSlope(int CornerX, int CornerY, float OffsetX, float OffsetY)
        {
            unchecked
            {
                int Hash = CornerX * 374761393 + CornerY * 668265263;
                Hash = (Hash ^ (Hash >> 13)) * 1274126177;
                Vector2 Direction = ArrayDirection[((Hash ^ (Hash >> 16)) & int.MaxValue) % DirectionCount];
                return Direction.X * OffsetX + Direction.Y * OffsetY;
            }
        }
    }
}
