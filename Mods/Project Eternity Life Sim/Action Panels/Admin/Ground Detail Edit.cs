using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Changes how close together the ground samples of chunks are, so the terrain brushes can shape narrower things there. The ground keeps its
    // shape. Undo and redo swap the two grounds back and forth.
    internal sealed class GroundDetailEdit : WorldEdit
    {
        readonly WorldSlot Slot;
        readonly List<Point> ListCell;
        readonly float Spacing;
        // Leaves the chunks that already have closer samples as they are.
        readonly bool OnlyFiner;
        // The ground each changed chunk had before the last switch.
        readonly Dictionary<Point, HeightField> DicGroundByCell;
        bool Applied;

        internal GroundDetailEdit(WorldSlot Slot, List<Point> ListCell, float Spacing, bool OnlyFiner)
            : base("Ground detail")
        {
            this.Slot = Slot;
            this.ListCell = ListCell;
            this.Spacing = Spacing;
            this.OnlyFiner = OnlyFiner;
            DicGroundByCell = new Dictionary<Point, HeightField>();
        }

        internal int GetChangedCount()
        {
            return DicGroundByCell.Count;
        }

        internal override bool Switch()
        {
            if (Slot != WorldStream.Slot)
            {
                return false;
            }

            if (!Applied)
            {
                foreach (Point Cell in ListCell)
                {
                    HeightField Field = GetGround(Cell);
                    if (Field != null && Field.Spacing != Spacing && (!OnlyFiner || Field.Spacing > Spacing))
                    {
                        DicGroundByCell.Add(Cell, Field.CopyWithSpacing(Spacing));
                    }
                }

                Applied = true;
            }

            List<Point> ListChangedCell = new List<Point>(DicGroundByCell.Keys);
            foreach (Point Cell in ListChangedCell)
            {
                if (GetGround(Cell) == null)
                {
                    return false;
                }
            }

            foreach (Point Cell in ListChangedCell)
            {
                MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
                HeightField Replaced = Chunk.Heights;
                Chunk.Heights = DicGroundByCell[Cell];
                DicGroundByCell[Cell] = Replaced;
                Chunk.Heights.Rebuild();
                WorldStream.Submit(Chunk);
                WorldStream.QueueChunkSave(Chunk);
            }

            foreach (Point Cell in ListChangedCell)
            {
                WorldStream.WeldGround(WorldStream.ChunkAt(Cell.X, Cell.Y, true));
            }

            return true;
        }

        HeightField GetGround(Point Cell)
        {
            if (!Slot.Holds(Cell.X, Cell.Y))
            {
                return null;
            }

            MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
            if (Chunk.Kind != GroundKind.Heightmap)
            {
                return null;
            }

            return Chunk.Heights;
        }
    }
}
