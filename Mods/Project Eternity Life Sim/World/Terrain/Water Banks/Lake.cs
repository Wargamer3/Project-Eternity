using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One or more basins of the editor that make a single sheet of water, across the chunks they reach, with the rivers that run into it or out of it.
    internal sealed class Lake
    {
        // How far apart the levels of two basins of the same lake can be, in units.
        private const float SameLevel = 0.5f;
        // How far from the lake's level a river can be where it runs into it, in units.
        private const float JoinedLevel = 2f;
        // A river narrower than this many samples of the ground has no banks of its own there.
        private const float NarrowestRiver = 3f;

        private readonly WorldSlot Slot;
        // In the frame of the world.
        internal readonly List<WaterVolume> ListBasin;
        internal readonly HashSet<Point> SetCell;
        // The courses of the rivers that join the lake.
        private readonly HashSet<Guid> SetRiverId;

        internal Lake(WorldSlot Slot, WaterVolume FirstBasin)
        {
            this.Slot = Slot;
            ListBasin = new List<WaterVolume>();
            SetCell = new HashSet<Point>();
            SetRiverId = new HashSet<Guid>();
            Queue<WaterVolume> QueueBasin = new Queue<WaterVolume>();
            QueueBasin.Enqueue(FirstBasin);
            while (QueueBasin.Count > 0)
            {
                WaterVolume AddedBasin = QueueBasin.Dequeue();
                if (Holds(AddedBasin))
                {
                    continue;
                }

                ListBasin.Add(AddedBasin);
                foreach (Point Cell in WaterEdit.Chunks(Slot, AddedBasin).Keys)
                {
                    SetCell.Add(Cell);
                    foreach (WaterVolume OtherBasin in GetBasins(Slot, Cell))
                    {
                        if (IsJoined(AddedBasin, OtherBasin))
                        {
                            QueueBasin.Enqueue(OtherBasin);
                        }
                    }
                }
            }

            foreach (Point Cell in SetCell)
            {
                AddRivers(Cell);
            }
        }

        private void AddRivers(Point Cell)
        {
            MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
            if (Chunk.Heights == null)
            {
                return;
            }

            foreach (WaterVolume River in Chunk.Water)
            {
                if (River.Course != null && River.Width >= Chunk.Heights.Spacing * NarrowestRiver && RunsAtLevel(River, new Vector2(Cell.X, Cell.Y) * Slot.ChunkSize))
                {
                    SetRiverId.Add(River.Course.Id);
                }
            }
        }

        // Whether a river is at the lake's level somewhere inside its limit. Corner is where the chunk that holds the river starts.
        private bool RunsAtLevel(WaterVolume River, Vector2 Corner)
        {
            foreach (Vector3 Middle in River.Course.ListSamples)
            {
                if (MathF.Abs(Middle.Z - GetLevel()) <= JoinedLevel && GetInside(Corner + new Vector2(Middle.X, Middle.Y)) > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        internal bool IsJoinedBy(WaterVolume River)
        {
            return SetRiverId.Contains(River.Course.Id);
        }

        // The lakes over some chunks and those beside them.
        internal static List<Lake> GetLakes(WorldSlot Slot, List<Point> ListCell)
        {
            List<Lake> ListLake = new List<Lake>();
            HashSet<Point> SetReadCell = new HashSet<Point>();
            foreach (Point Cell in ListCell)
            {
                for (int N = 0; N < 9; N++)
                {
                    Point ReadCell = new Point(Cell.X + N % 3 - 1, Cell.Y + N / 3 - 1);
                    if (!Slot.Holds(ReadCell.X, ReadCell.Y) || !SetReadCell.Add(ReadCell))
                    {
                        continue;
                    }

                    foreach (WaterVolume Basin in GetBasins(Slot, ReadCell))
                    {
                        if (!IsInOneOf(ListLake, Basin))
                        {
                            ListLake.Add(new Lake(Slot, Basin));
                        }
                    }
                }
            }

            return ListLake;
        }

        private static bool IsInOneOf(List<Lake> ListLake, WaterVolume Basin)
        {
            foreach (Lake KnownLake in ListLake)
            {
                if (KnownLake.Holds(Basin))
                {
                    return true;
                }
            }

            return false;
        }

        // The basins a chunk holds a piece of, whole and in the frame of the world.
        private static List<WaterVolume> GetBasins(WorldSlot Slot, Point Cell)
        {
            List<WaterVolume> ListFoundBasin = new List<WaterVolume>();
            Vector3 Corner = new Vector3(Cell.X * Slot.ChunkSize, Cell.Y * Slot.ChunkSize, 0f);
            foreach (WaterVolume Volume in WorldStream.ChunkAt(Cell.X, Cell.Y, true).Water)
            {
                if (Volume.Kind == WaterKind.Basin)
                {
                    ListFoundBasin.Add(WaterEdit.Offset(Volume, Corner, 0f));
                }
            }

            return ListFoundBasin;
        }

        internal bool Holds(WaterVolume Basin)
        {
            foreach (WaterVolume KnownBasin in ListBasin)
            {
                if (Vector3.Distance(KnownBasin.Start, Basin.Start) < 0.1f && MathF.Abs(KnownBasin.Radius - Basin.Radius) < 0.1f)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsJoined(WaterVolume First, WaterVolume Second)
        {
            float Distance = Vector2.Distance(new Vector2(First.Start.X, First.Start.Y), new Vector2(Second.Start.X, Second.Start.Y));
            return MathF.Abs(First.Start.Z - Second.Start.Z) <= SameLevel && Distance < First.Radius + Second.Radius;
        }

        // How far a place is inside the round limit of the closest basin, under 0 past all of them.
        internal float GetInside(Vector2 Place)
        {
            float Deepest = float.MinValue;
            foreach (WaterVolume Basin in ListBasin)
            {
                Deepest = Math.Max(Deepest, Basin.Radius - Vector2.Distance(Place, new Vector2(Basin.Start.X, Basin.Start.Y)));
            }

            return Deepest;
        }

        internal float GetLevel()
        {
            return ListBasin[0].Start.Z;
        }

        // The level of the lake at a place, or of a river that joins it, up to RiverReach past the limit of the lake. Depth is over 0 inside their edges and under
        // 0 out of them. The ground makes the edge of the lake. The river has its own, half its width away from its middle.
        internal float GetSurface(Vector2 Place, float GroundHeight, float RiverReach, out float Depth)
        {
            float LakeInside = GetInside(Place);
            float Inside = LakeInside;
            float Level = GetLevel();
            Depth = Math.Min(LakeInside, Level - GroundHeight);
            Point Cell = GetCell(Place);
            if (SetRiverId.Count == 0 || !Slot.Holds(Cell.X, Cell.Y))
            {
                return Level;
            }

            Vector2 Local = Place - new Vector2(Cell.X, Cell.Y) * Slot.ChunkSize;
            foreach (WaterVolume River in WorldStream.ChunkAt(Cell.X, Cell.Y, true).Water)
            {
                if (River.Course == null || !IsJoinedBy(River))
                {
                    continue;
                }

                float RiverInside = River.Width * 0.5f - River.Course.Distance(Local, out float RiverLevel, out _);
                RiverInside = Math.Min(RiverInside, LakeInside + RiverReach);
                Depth = Math.Max(Depth, RiverInside);
                if (RiverInside > Inside)
                {
                    Inside = RiverInside;
                    Level = RiverLevel;
                }
            }

            return Level;
        }

        // How far a place is from the closest side of its chunk.
        internal float GetSideDistance(Vector2 Place)
        {
            Point Cell = GetCell(Place);
            Vector2 Local = Place - new Vector2(Cell.X, Cell.Y) * Slot.ChunkSize;
            return Math.Min(Math.Min(Local.X, Slot.ChunkSize - Local.X), Math.Min(Local.Y, Slot.ChunkSize - Local.Y));
        }

        private Point GetCell(Vector2 Place)
        {
            return new Point(Convert.ToInt32(MathF.Floor(Place.X / Slot.ChunkSize)), Convert.ToInt32(MathF.Floor(Place.Y / Slot.ChunkSize)));
        }

        // Whether the water of the lake covers the place, whatever the rivers do.
        internal bool IsWet(Vector2 Place)
        {
            Point Cell = GetCell(Place);
            if (GetInside(Place) <= 0f || !Slot.Holds(Cell.X, Cell.Y))
            {
                return false;
            }

            HeightField Field = WorldStream.ChunkAt(Cell.X, Cell.Y, true).Heights;
            return Field != null && Field.Sample(Place.X - Cell.X * Slot.ChunkSize, Place.Y - Cell.Y * Slot.ChunkSize, out float Height, out _, out _) && Height < GetLevel();
        }

        // Whether another water than the lake and its rivers covers the place.
        internal bool IsUnderOtherWater(Vector2 Place)
        {
            Point Cell = GetCell(Place);
            if (!Slot.Holds(Cell.X, Cell.Y))
            {
                return false;
            }

            MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
            Vector3 Corner = new Vector3(Cell.X * Slot.ChunkSize, Cell.Y * Slot.ChunkSize, 0f);
            foreach (WaterVolume Volume in Chunk.Water)
            {
                bool IsOwn = Volume.Kind == WaterKind.Basin && Holds(WaterEdit.Offset(Volume, Corner, 0f)) || Volume.Course != null && IsJoinedBy(Volume);
                if (!IsOwn && Volume.Covers(Chunk.Heights, Place.X - Corner.X, Place.Y - Corner.Y))
                {
                    return true;
                }
            }

            return false;
        }

        // Whether a pit or a cave is dug where the lake lies. Its water then follows the pit, not the ground.
        internal bool IsInPit()
        {
            foreach (Point Cell in SetCell)
            {
                HeightField Field = WorldStream.ChunkAt(Cell.X, Cell.Y, true).Heights;
                if (Field == null || Field.Excavation == null)
                {
                    continue;
                }

                Vector2 Corner = new Vector2(Cell.X, Cell.Y) * Slot.ChunkSize;
                foreach (WaterVolume Basin in ListBasin)
                {
                    Vector2 Middle = new Vector2(Basin.Start.X, Basin.Start.Y) - Corner;
                    if (Field.Excavation.Affects(Middle.X - Basin.Radius, Middle.Y - Basin.Radius, Middle.X + Basin.Radius, Middle.Y + Basin.Radius))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
