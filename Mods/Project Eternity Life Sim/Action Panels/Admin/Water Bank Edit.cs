using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Replaces the banks of the rivers and the lakes in some chunks with those their ground and water call for now. Undo and redo swap the two back and forth.
    internal sealed class WaterBankEdit : WorldEdit
    {
        // How little a bank can move to be worth it, in units.
        private const float SmallestChange = 0.05f;

        private readonly WorldSlot Slot;
        private readonly List<Point> ListCell;
        // The banks to put back at the next switch, for each chunk. Null before the first one.
        private Dictionary<Point, List<GroundStrip>> DicWaitingByCell;
        private bool Changed;

        internal WaterBankEdit(WorldSlot Slot, List<Point> ListCell)
            : base("Water banks")
        {
            this.Slot = Slot;
            this.ListCell = GetReachedCells(Slot, ListCell);
        }

        // The chunks and, around those a river or a lake reaches, the chunks its banks can come over.
        private static List<Point> GetReachedCells(WorldSlot Slot, List<Point> ListCell)
        {
            HashSet<Point> SetReached = new HashSet<Point>(ListCell);
            foreach (Point Cell in ListCell)
            {
                if (!HasBankedWater(WorldStream.ChunkAt(Cell.X, Cell.Y, true)))
                {
                    continue;
                }

                for (int N = 0; N < 9; N++)
                {
                    Point Beside = new Point(Cell.X + N % 3 - 1, Cell.Y + N / 3 - 1);
                    if (Slot.Holds(Beside.X, Beside.Y))
                    {
                        SetReached.Add(Beside);
                    }
                }
            }

            return new List<Point>(SetReached);
        }

        private static bool HasBankedWater(MapInfo Chunk)
        {
            foreach (WaterVolume Volume in Chunk.Water)
            {
                if (Volume.Course != null || Volume.Kind == WaterKind.Basin)
                {
                    return true;
                }
            }

            return false;
        }

        // Whether the strips draw the same faces, however they are cut.
        private static bool HasSameFaces(List<GroundStrip> ListStrip, List<GroundStrip> ListOtherStrip)
        {
            List<Vector3> ListCorner = GetFaceCorners(ListStrip);
            List<Vector3> ListOtherCorner = GetFaceCorners(ListOtherStrip);
            if (ListCorner.Count != ListOtherCorner.Count)
            {
                return false;
            }

            for (int C = 0; C < ListCorner.Count; C++)
            {
                if (Vector3.DistanceSquared(ListCorner[C], ListOtherCorner[C]) > SmallestChange * SmallestChange)
                {
                    return false;
                }
            }

            return true;
        }

        private static List<Vector3> GetFaceCorners(List<GroundStrip> ListStrip)
        {
            List<Vector3> ListCorner = new List<Vector3>();
            foreach (GroundStrip Strip in ListStrip)
            {
                Strip.AddFaceCorners(ListCorner);
            }

            return ListCorner;
        }

        // The edit already applied for the chunks, once their ground or their water changed. Empty when no water with banks reaches them.
        internal static List<WorldEdit> Follow(WorldSlot Slot, List<Point> ListChangedCell)
        {
            List<WorldEdit> ListEdit = new List<WorldEdit>();
            WaterBankEdit Banks = new WaterBankEdit(Slot, ListChangedCell);
            if (Banks.Switch() && Banks.HasChanged())
            {
                ListEdit.Add(Banks);
            }

            return ListEdit;
        }

        internal bool HasChanged()
        {
            return Changed;
        }

        internal override bool Switch()
        {
            if (Slot != WorldStream.Slot)
            {
                return false;
            }

            if (DicWaitingByCell == null)
            {
                DicWaitingByCell = new WaterBankGenerator(Slot, ListCell).Build();
            }

            foreach (Point Cell in ListCell)
            {
                MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
                if (Chunk.Heights == null)
                {
                    continue;
                }

                // The strips of the rock walls belong to CliffEdit.
                List<GroundStrip> ListReplaced = new List<GroundStrip>();
                List<GroundStrip> ListStanding = new List<GroundStrip>();
                foreach (GroundStrip Strip in Chunk.Heights.ListStrip)
                {
                    if (Strip.IsFromWall())
                    {
                        ListStanding.Add(Strip);
                    }
                    else
                    {
                        ListReplaced.Add(Strip);
                    }
                }

                if (HasSameFaces(ListReplaced, DicWaitingByCell[Cell]))
                {
                    continue;
                }

                ListStanding.AddRange(DicWaitingByCell[Cell]);
                Chunk.Heights.ListStrip = ListStanding;
                DicWaitingByCell[Cell] = ListReplaced;
                Changed = true;
                Chunk.Heights.Rebuild();
                WorldStream.Submit(Chunk);
                WorldStream.QueueChunkSave(Chunk);
                WorldStream.WeldGround(Chunk);
            }

            return true;
        }
    }
}
