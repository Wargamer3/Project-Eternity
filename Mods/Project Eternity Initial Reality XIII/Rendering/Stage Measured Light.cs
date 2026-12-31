using System;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The light that comes from everywhere in a part of a place, measured on a grid of points: a character has the one of where it stands.
    /// </summary>
    public sealed class StageMeasuredLight
    {
        // How a measure says the light of every side: nine numbers for each colour (spherical harmonics).
        public const int NumberCount = 9;

        // The first and the last points of the grid, on the ground.
        private readonly Vector2 FirstPoint;
        private readonly Vector2 LastPoint;
        private readonly int AcrossCount;
        private readonly int DeepCount;
        // The numbers of a point after those of the one before it, row by row.
        private readonly Vector4[] ArrayNumber;

        public StageMeasuredLight(JsonNode Grid)
        {
            Vector4 Bounds = StagePlace.ReadSetting(Grid["Bounds"]);
            FirstPoint = new Vector2(Bounds.X, Bounds.Y);
            LastPoint = new Vector2(Bounds.Z, Bounds.W);
            AcrossCount = Grid["Across"].GetValue<int>();
            float[] ArrayValue = StagePlace.ReadNumbers(Grid, "Numbers");
            ArrayNumber = new Vector4[ArrayValue.Length / 3];
            for (int N = 0; N < ArrayNumber.Length; N++)
            {
                ArrayNumber[N] = new Vector4(ArrayValue[N * 3], ArrayValue[N * 3 + 1], ArrayValue[N * 3 + 2], 0);
            }

            DeepCount = ArrayNumber.Length / (AcrossCount * NumberCount);
        }

        public bool Holds(Vector3 Position)
        {
            return Position.X >= FirstPoint.X && Position.X <= LastPoint.X && Position.Z >= FirstPoint.Y && Position.Z <= LastPoint.Y;
        }

        /// <summary>
        /// The light between the four points around a position, which the grid must hold.
        /// </summary>
        public void Read(Vector3 Position, float Strength, Vector4[] ArrayLight)
        {
            float Across = (Position.X - FirstPoint.X) / (LastPoint.X - FirstPoint.X) * (AcrossCount - 1);
            float Deep = (Position.Z - FirstPoint.Y) / (LastPoint.Y - FirstPoint.Y) * (DeepCount - 1);
            int AcrossIndex = Math.Min((int)Across, AcrossCount - 2);
            int DeepIndex = Math.Min((int)Deep, DeepCount - 2);
            float AcrossShare = Across - AcrossIndex;
            float DeepShare = Deep - DeepIndex;
            int NearIndex = (DeepIndex * AcrossCount + AcrossIndex) * NumberCount;
            int FarIndex = NearIndex + AcrossCount * NumberCount;
            for (int N = 0; N < NumberCount; N++)
            {
                Vector4 NearLight = Vector4.Lerp(ArrayNumber[NearIndex + N], ArrayNumber[NearIndex + NumberCount + N], AcrossShare);
                Vector4 FarLight = Vector4.Lerp(ArrayNumber[FarIndex + N], ArrayNumber[FarIndex + NumberCount + N], AcrossShare);
                ArrayLight[N] = Vector4.Lerp(NearLight, FarLight, DeepShare) * Strength;
            }
        }
    }
}
