using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The fog of a moment of a scene. A place can have a second fog on one side of the world, and some shots have a fog of their own.
    /// </summary>
    public sealed class StageFog
    {
        // The numbers that describe the fog of a shot: frame, share, start, end, how it thickens, the most it hides, red, green and blue.
        public const int ChangeSize = 9;

        public Vector4 Color;
        // Start, end, the most it hides and how it thickens between the two.
        public Vector4 Range;

        public void Read(CinematicScene Route, int Frame, Matrix View, StagePlace Place)
        {
            Color = new Vector4(CinematicScene.ReadVector(Route.Fog.Color, new Vector3(0.6f, 0.65f, 0.7f)), 1);
            Range = Vector4.Zero;
            if (!Route.Fog.Enabled || !Route.Fog.HasValidDistances())
            {
                return;
            }

            Range = new Vector4(Route.Fog.StartDistance, Route.Fog.EndDistance, 1, 1);
            if (Place == null)
            {
                return;
            }

            Range.Z = Place.FogCurve.Y;
            Range.W = Place.FogCurve.X;
            AddSecondFog(View, Place);
            AddShotFog(Frame, Place.ArrayFogChange);
        }

        /// <summary>
        /// The more the camera looks toward the side of the second fog, the more there is of it.
        /// </summary>
        private void AddSecondFog(Matrix View, StagePlace Place)
        {
            float Spread = Place.SecondFogColor.W;
            if (Spread <= 0)
            {
                return;
            }

            float Share = StagePlace.GetSideShare(View, Place.SecondFogDirection, Spread);
            Color = Vector4.Lerp(Color, new Vector4(Place.SecondFogColor.X, Place.SecondFogColor.Y, Place.SecondFogColor.Z, 1), Share);
            Range = Vector4.Lerp(Range, Place.SecondFog, Share);
        }

        private void AddShotFog(int Frame, float[] ArrayChange)
        {
            int ActiveChange = -1;
            for (int C = 0; C < ArrayChange.Length && ArrayChange[C] <= Frame; C += ChangeSize)
            {
                ActiveChange = C;
            }

            if (ActiveChange < 0)
            {
                return;
            }

            float[] ArrayValue = new float[ChangeSize];
            Array.Copy(ArrayChange, ActiveChange, ArrayValue, 0, ChangeSize);
            int NextChange = ActiveChange + ChangeSize;
            if (NextChange < ArrayChange.Length)
            {
                // Two entries on frames that follow each other are a cut: nothing is between them.
                float Progress = (Frame - ArrayChange[ActiveChange]) / Math.Max(1, ArrayChange[NextChange] - ArrayChange[ActiveChange]);
                for (int V = 1; V < ChangeSize; V++)
                {
                    ArrayValue[V] = MathHelper.Lerp(ArrayValue[V], ArrayChange[NextChange + V], Progress);
                }
            }

            Range = Vector4.Lerp(Range, new Vector4(ArrayValue[2], ArrayValue[3], ArrayValue[5], ArrayValue[4]), ArrayValue[1]);
            Color = Vector4.Lerp(Color, new Vector4(ArrayValue[6], ArrayValue[7], ArrayValue[8], 1), ArrayValue[1]);
        }
    }
}
