using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The middle of a steep bank, with a column every half metre: where it is, which way it faces, and the ground measured across it.
    internal sealed class CliffLine
    {
        // How far across a bank the ground is measured on each side, and how often, in metres.
        internal const float ProfileReach = 4.5f;
        internal const float ProfileStep = 0.15f;
        internal const int ProfileCount = 61;

        internal readonly int Count;
        // The line goes all around a hill.
        internal readonly bool Closed;
        internal readonly float[] ArrayX;
        internal readonly float[] ArrayZ;
        // Toward the open air.
        internal readonly float[] ArrayOutX;
        internal readonly float[] ArrayOutZ;
        internal readonly float[] ArrayCrestHeight;
        internal readonly float[] ArrayFootReach;
        internal readonly float[] ArrayFootHeight;
        // From 0 at the ends of the line, where the bank gives way to grass, to 1 where its rock is whole.
        internal readonly float[] ArrayPresence;
        // The ground heights across each column, from the top of the bank outward.
        internal readonly float[][] ArrayProfile;

        internal CliffLine(int Count, bool Closed)
        {
            this.Count = Count;
            this.Closed = Closed;
            ArrayX = new float[Count];
            ArrayZ = new float[Count];
            ArrayOutX = new float[Count];
            ArrayOutZ = new float[Count];
            ArrayCrestHeight = new float[Count];
            ArrayFootReach = new float[Count];
            ArrayFootHeight = new float[Count];
            ArrayPresence = new float[Count];
            ArrayProfile = new float[Count][];
        }

        internal static float GetProfilePlace(int Step)
        {
            return Step * ProfileStep - ProfileReach;
        }

        // How far each column lies along the line, in metres.
        internal float[] GetLengths()
        {
            float[] ArrayLength = new float[Count];
            for (int C = 1; C < Count; C++)
            {
                float StepX = ArrayX[C] - ArrayX[C - 1];
                float StepZ = ArrayZ[C] - ArrayZ[C - 1];
                ArrayLength[C] = ArrayLength[C - 1] + MathF.Sqrt(StepX * StepX + StepZ * StepZ) / PracticeMath.UnitsPerMeter;
            }

            return ArrayLength;
        }
    }
}
