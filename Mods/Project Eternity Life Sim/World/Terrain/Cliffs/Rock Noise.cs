using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A smooth noise through space, between -1 and 1, that always gives the same value at the same place.
    internal static class RockNoise
    {
        internal static float Get(float X, float Y, float Z)
        {
            int CellX = Convert.ToInt32(MathF.Floor(X));
            int CellY = Convert.ToInt32(MathF.Floor(Y));
            int CellZ = Convert.ToInt32(MathF.Floor(Z));
            float ShareX = RowFilter.Ease(X - CellX);
            float ShareY = RowFilter.Ease(Y - CellY);
            float ShareZ = RowFilter.Ease(Z - CellZ);
            float Sum = 0f;
            for (int C = 0; C < 8; C++)
            {
                int CornerX = C & 1;
                int CornerY = (C >> 1) & 1;
                int CornerZ = C >> 2;
                Sum += GetCorner(CellX + CornerX, CellY + CornerY, CellZ + CornerZ) * GetWeight(ShareX, CornerX) * GetWeight(ShareY, CornerY) * GetWeight(ShareZ, CornerZ);
            }

            return Sum * 2f - 1f;
        }

        private static float GetWeight(float Share, int Corner)
        {
            if (Corner == 1)
            {
                return Share;
            }

            return 1f - Share;
        }

        private static float GetCorner(int X, int Y, int Z)
        {
            uint Mixed = unchecked((uint)(X * 73856093 ^ Y * 19349663 ^ Z * 83492791));
            Mixed = unchecked((Mixed ^ (Mixed >> 13)) * 1274126177u);
            Mixed ^= Mixed >> 16;
            return (Mixed & 0xFFFFFF) / 16777215f;
        }
    }
}
