using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Keeps the rock walls up to date with the terrain brushes: once a stroke ends, the steep banks painted as rock in the chunks it changed get
    // their walls again, on ground detailed enough to hold them.
    internal static class CliffFollow
    {
        // A wall needs a ground sample every 2 metres.
        private const float WallSpacing = 64f;
        private const float LeastRock = 0.5f;
        private const float LeastSlope = 1f;

        // The edits already applied for the chunks, in order. Empty when no wall stands or is wanted there.
        internal static List<WorldEdit> Follow(WorldSlot Slot, List<Point> ListChangedCell)
        {
            List<WorldEdit> ListEdit = new List<WorldEdit>();
            List<Point> ListRockyCell = new List<Point>();
            foreach (Point Cell in ListChangedCell)
            {
                if (HasSteepRock(WorldStream.ChunkAt(Cell.X, Cell.Y, true)))
                {
                    ListRockyCell.Add(Cell);
                }
            }

            GroundDetailEdit Detail = new GroundDetailEdit(Slot, ListRockyCell, WallSpacing, true);
            if (Detail.Switch() && Detail.GetChangedCount() > 0)
            {
                ListEdit.Add(Detail);
            }

            if (ListRockyCell.Count > 0 || CliffEdit.HasWalls(Slot, ListChangedCell))
            {
                CliffEdit Walls = new CliffEdit(Slot, ListChangedCell);
                if (Walls.Switch() && Walls.HasChanged())
                {
                    ListEdit.Add(Walls);
                }
            }

            return ListEdit;
        }

        private static bool HasSteepRock(MapInfo Chunk)
        {
            HeightField Field = Chunk.Heights;
            if (Field == null || Chunk.Kind != GroundKind.Heightmap)
            {
                return false;
            }

            for (int Z = 0; Z + 1 < Field.SamplesZ; Z++)
            {
                for (int X = 0; X + 1 < Field.SamplesX; X++)
                {
                    if (Field.Blends[Field.Index(X, Z)].Z < LeastRock)
                    {
                        continue;
                    }

                    float SlopeX = (Field.At(X + 1, Z) - Field.At(X, Z)) / Field.Spacing;
                    float SlopeZ = (Field.At(X, Z + 1) - Field.At(X, Z)) / Field.Spacing;
                    if (MathF.Sqrt(SlopeX * SlopeX + SlopeZ * SlopeZ) > LeastSlope)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
