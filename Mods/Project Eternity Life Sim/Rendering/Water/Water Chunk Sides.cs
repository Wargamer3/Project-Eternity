using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The sides of a chunk under its water. Beside a chunk drawn by the far ground, the eye can look through the water of this one, past the end of its bed.
    // The far water is already there, whole. These sides mark that part of the picture, so the water of the chunk is not drawn over it a second time.
    internal sealed class WaterChunkSides
    {
        // What the marked part of the picture holds in the stencil.
        internal const int Mark = 1;
        // How far down the sides go. The bed hides what is under it.
        private const float Depth = 2000f;

        // Triangles under the water of each side: before the chunk in X, before it in Z, then after.
        private readonly List<List<VertexPosition>> ListVertexBySide;

        internal WaterChunkSides(IList<WaterVolume> ListWater, HeightField Ground)
        {
            float SizeX = (Ground.SamplesX - 1) * Ground.Spacing;
            float SizeZ = (Ground.SamplesZ - 1) * Ground.Spacing;
            ListVertexBySide = new List<List<VertexPosition>>();
            ListVertexBySide.Add(CreateSide(ListWater, Ground, Vector2.Zero, new Vector2(0f, SizeZ)));
            ListVertexBySide.Add(CreateSide(ListWater, Ground, Vector2.Zero, new Vector2(SizeX, 0f)));
            ListVertexBySide.Add(CreateSide(ListWater, Ground, new Vector2(SizeX, 0f), new Vector2(SizeX, SizeZ)));
            ListVertexBySide.Add(CreateSide(ListWater, Ground, new Vector2(0f, SizeZ), new Vector2(SizeX, SizeZ)));
        }

        private static List<VertexPosition> CreateSide(IList<WaterVolume> ListWater, HeightField Ground, Vector2 Start, Vector2 End)
        {
            List<VertexPosition> ListVertex = new List<VertexPosition>();
            int Steps = Convert.ToInt32(Vector2.Distance(Start, End) / Ground.Spacing);
            Vector2 Previous = Start;
            bool WasWet = GetLevel(ListWater, Ground, Previous, out float PreviousLevel);
            for (int S = 1; S <= Steps; S++)
            {
                Vector2 Place = Vector2.Lerp(Start, End, S / Convert.ToSingle(Steps));
                bool IsWet = GetLevel(ListWater, Ground, Place, out float Level);
                if (WasWet || IsWet)
                {
                    // Up to a dry sample, the water keeps its level. The ground hides what goes past the shore.
                    float StartLevel = PreviousLevel;
                    float EndLevel = Level;
                    if (!WasWet)
                    {
                        StartLevel = Level;
                    }

                    if (!IsWet)
                    {
                        EndLevel = PreviousLevel;
                    }

                    AddStep(ListVertex, new Vector3(Previous.X, StartLevel, Previous.Y), new Vector3(Place.X, EndLevel, Place.Y));
                }

                Previous = Place;
                PreviousLevel = Level;
                WasWet = IsWet;
            }

            return ListVertex;
        }

        private static bool GetLevel(IList<WaterVolume> ListWater, HeightField Ground, Vector2 Place, out float Level)
        {
            Ground.Sample(Place.X, Place.Y, out float Height, out _, out _);
            Level = HorizonSheet.WaterLevelAt(ListWater, Place.X, Place.Y, Height);
            return Level > Height;
        }

        private static void AddStep(List<VertexPosition> ListVertex, Vector3 Start, Vector3 End)
        {
            Vector3 Down = Vector3.Down * Depth;
            ListVertex.Add(new VertexPosition(Start));
            ListVertex.Add(new VertexPosition(End));
            ListVertex.Add(new VertexPosition(End + Down));
            ListVertex.Add(new VertexPosition(Start));
            ListVertex.Add(new VertexPosition(End + Down));
            ListVertex.Add(new VertexPosition(Start + Down));
        }

        // The triangles of the sides past which the far ground is drawn. FarSides comes from HeightDraw.GetFarSides.
        internal VertexPosition[] GetVertices(Vector4 FarSides)
        {
            List<VertexPosition> ListVertex = new List<VertexPosition>();
            float[] ArrayFar = new float[] { FarSides.X, FarSides.Y, FarSides.Z, FarSides.W };
            for (int S = 0; S < ArrayFar.Length; S++)
            {
                if (ArrayFar[S] > 0f)
                {
                    ListVertex.AddRange(ListVertexBySide[S]);
                }
            }

            return ListVertex.ToArray();
        }
    }
}
