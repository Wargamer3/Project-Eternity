using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How much of the rain reaches each vertex of a chunk's ground: none under a roof, less under the crowns, all of it in the open. Each roof marks the
    // vertices under it. Asking for each vertex which roofs stand over it takes far longer, and houses arrive one by one around a player.
    internal static class GroundRainShares
    {
        private static readonly List<Structure> ListNearStructure = new List<Structure>();
        private static readonly List<PieceGroup> ListNearGroup = new List<PieceGroup>();

        internal static float[] GetShares(MapInfo Info, HeightField Field)
        {
            bool[] ArrayUnderRoof = GetVerticesUnderRoofs(Info, Field);
            float[] ArrayShare = new float[Field.DrawVertices.Length];
            Vector3 Shift = ChunkOrigin.Shift(Info);
            for (int V = 0; V < ArrayShare.Length; V++)
            {
                if (!ArrayUnderRoof[V])
                {
                    Vector3 Position = Field.DrawVertices[V].Position;
                    ArrayShare[V] = ForestScatter.Shade(Position.X + Shift.X, Position.Z + Shift.Z);
                }
            }

            return ArrayShare;
        }

        // As WeatherDraw.CeilingAbove answers for each of them.
        internal static bool[] GetVerticesUnderRoofs(MapInfo Info, HeightField Field)
        {
            bool[] ArrayUnderRoof = new bool[Field.DrawVertices.Length];
            ListNearGroup.Clear();
            StructureWorld.Near(Info, 0f, ListNearStructure, ListNearGroup);
            foreach (PieceGroup ActiveGroup in ListNearGroup)
            {
                foreach (BuildingItem CoverPiece in ActiveGroup.Buildings)
                {
                    if (WeatherDraw.IsCover(CoverPiece, 0))
                    {
                        MarkUnder(CoverPiece, ActiveGroup.Shift, Field, ArrayUnderRoof);
                    }
                }
            }

            return ArrayUnderRoof;
        }

        private static void MarkUnder(BuildingItem CoverPiece, Vector3 Shift, HeightField Field, bool[] ArrayUnderRoof)
        {
            float MiddleX = CoverPiece.Position.X + Shift.X;
            float MiddleZ = CoverPiece.Position.Y + Shift.Y;
            float Reach = new Vector2(CoverPiece.Width, CoverPiece.Length).Length() * 0.5f + 1f;
            Field.Window(MiddleX, MiddleZ, Reach, out int MinX, out int MaxX, out int MinZ, out int MaxZ);
            for (int Z = MinZ; Z <= MaxZ; Z++)
            {
                for (int X = MinX; X <= MaxX; X++)
                {
                    int Sample = Field.Index(X, Z);
                    ArrayUnderRoof[Sample] |= IsUnder(CoverPiece, Shift, Field.DrawVertices[Sample].Position);
                }
            }

            // The walls of a pit and the strips beside the cliffs and the rivers come after the samples of the ground.
            for (int V = Field.SamplesX * Field.SamplesZ; V < ArrayUnderRoof.Length; V++)
            {
                Vector3 Position = Field.DrawVertices[V].Position;
                if (Position.X >= MiddleX - Reach && Position.X <= MiddleX + Reach && Position.Z >= MiddleZ - Reach && Position.Z <= MiddleZ + Reach)
                {
                    ArrayUnderRoof[V] |= IsUnder(CoverPiece, Shift, Position);
                }
            }
        }

        private static bool IsUnder(BuildingItem CoverPiece, Vector3 Shift, Vector3 Position)
        {
            return CoverPiece.FootprintContains(Position.X - Shift.X, Position.Z - Shift.Y);
        }
    }
}
