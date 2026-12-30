using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Brings the rivers to the level of the lakes they run through. A lake is flat up to its round limit, so the river lies at its level from the place it
    // comes inside the limit to the place it goes out.
    internal static class RiverMouths
    {
        // A lake added to a river that is already there changes its level by this much at the most, in units.
        private const float MostChange = 16f;
        // Closer than this share of its width to a point of the river, the limit of the lake uses that point instead of a new one.
        private const float MergedShare = 0.5f;
        // How far from the middle of the river its sides are looked at, as a share of its half width.
        private const float SideShare = 0.8f;
        // How little the level of a river can change for its banks to stay, in units.
        private const float SmallestChange = 0.05f;

        // The rivers at about the level of a lake where they run through it, whole and in the frame of the world.
        internal static List<WaterVolume> GetRivers(WorldSlot Slot, Lake CrossedLake)
        {
            List<WaterVolume> ListRiver = new List<WaterVolume>();
            HashSet<Guid> SetReadId = new HashSet<Guid>();
            foreach (Point Cell in CrossedLake.SetCell)
            {
                foreach (WaterVolume Volume in WorldStream.ChunkAt(Cell.X, Cell.Y, true).Water)
                {
                    if (Volume.Course == null || !SetReadId.Add(Volume.Course.Id))
                    {
                        continue;
                    }

                    WaterVolume River = WaterEdit.Offset(Volume, new Vector3(Cell.X * Slot.ChunkSize, Cell.Y * Slot.ChunkSize, 0f), 0f);
                    if (IsNearLevel(River, CrossedLake) && RunsThrough(River, CrossedLake))
                    {
                        ListRiver.Add(River);
                    }
                }
            }

            return ListRiver;
        }

        private static bool IsNearLevel(WaterVolume River, Lake CrossedLake)
        {
            foreach (Vector3 Middle in River.Course.ListSamples)
            {
                if (CrossedLake.GetInside(new Vector2(Middle.X, Middle.Y)) > 0f && MathF.Abs(Middle.Z - CrossedLake.GetLevel()) > MostChange)
                {
                    return false;
                }
            }

            return true;
        }

        // Whether the river comes over the water of the lake, in its middle or on one of its sides.
        private static bool RunsThrough(WaterVolume River, Lake CrossedLake)
        {
            List<Vector3> ListMiddle = River.Course.ListSamples;
            for (int M = 0; M < ListMiddle.Count; M++)
            {
                Vector2 Middle = new Vector2(ListMiddle[M].X, ListMiddle[M].Y);
                if (CrossedLake.GetInside(Middle) <= -River.Width)
                {
                    continue;
                }

                Vector3 Along = ListMiddle[Math.Min(ListMiddle.Count - 1, M + 1)] - ListMiddle[Math.Max(0, M - 1)];
                Vector2 Sideways = Vector2.Normalize(new Vector2(-Along.Y, Along.X)) * River.Width * 0.5f * SideShare;
                if (CrossedLake.IsWet(Middle) || CrossedLake.IsWet(Middle + Sideways) || CrossedLake.IsWet(Middle - Sideways))
                {
                    return true;
                }
            }

            return false;
        }

        // The river, in the frame of the world, at the level of the lakes it runs through and with their look. The same one when it runs through none.
        internal static WaterVolume GetLevelled(WaterVolume River, List<Lake> ListLake)
        {
            WaterVolume Levelled = River;
            foreach (Lake CrossedLake in ListLake)
            {
                if (RunsThrough(Levelled, CrossedLake))
                {
                    List<RiverPoint> ListPoint = GetLevelledPoints(Levelled, CrossedLake);
                    WaterVolume Next = WaterEdit.Offset(Levelled, Vector3.Zero, 0f);
                    Next.Course = new RiverCourse(River.Course.Id, ListPoint, 0f, River.Width * 0.5f);
                    Next.Start = ListPoint[0].Position;
                    Next.End = ListPoint[ListPoint.Count - 1].Position;
                    Next.Look = CrossedLake.ListBasin[0].Look;
                    Levelled = Next;
                }
            }

            return Levelled;
        }

        // The chunks where a river is no longer at the level it had.
        internal static List<Point> GetChangedCells(WorldSlot Slot, WaterVolume River, WaterVolume Levelled)
        {
            HashSet<Point> SetCell = new HashSet<Point>();
            foreach (Vector3 Middle in Levelled.Course.ListSamples)
            {
                River.Course.Distance(GetPlace(Middle), out float Level, out _);
                if (MathF.Abs(Middle.Z - Level) < SmallestChange)
                {
                    continue;
                }

                Vector2 Reach = new Vector2(River.Width * 0.5f);
                Point Low = GetCell(Slot, GetPlace(Middle) - Reach);
                Point High = GetCell(Slot, GetPlace(Middle) + Reach);
                for (int Z = Low.Y; Z <= High.Y; Z++)
                {
                    for (int X = Low.X; X <= High.X; X++)
                    {
                        if (Slot.Holds(X, Z))
                        {
                            SetCell.Add(new Point(X, Z));
                        }
                    }
                }
            }

            return new List<Point>(SetCell);
        }

        private static Point GetCell(WorldSlot Slot, Vector2 Place)
        {
            return new Point(Convert.ToInt32(MathF.Floor(Place.X / Slot.ChunkSize)), Convert.ToInt32(MathF.Floor(Place.Y / Slot.ChunkSize)));
        }

        private static List<RiverPoint> GetLevelledPoints(WaterVolume River, Lake CrossedLake)
        {
            RiverCourse Course = River.Course;
            float MergedReach = River.Width * MergedShare;
            List<RiverPoint> ListPoint = new List<RiverPoint>();
            float PreviousInside = CrossedLake.GetInside(GetPlace(Course.ListSamples[0]));
            AddPoint(ListPoint, Course.ListPoints[0], CrossedLake, PreviousInside > 0f);
            // Whether the next point of the river stands for the limit of the lake.
            bool IsNextLevelled = false;
            for (int S = 1; S < Course.ListSamples.Count; S++)
            {
                RiverPoint NextPoint = Course.ListPoints[Course.GetReach(S)];
                float Inside = CrossedLake.GetInside(GetPlace(Course.ListSamples[S]));
                if (Inside > 0f != PreviousInside > 0f)
                {
                    Vector3 Limit = Vector3.Lerp(Course.ListSamples[S - 1], Course.ListSamples[S], PreviousInside / (PreviousInside - Inside));
                    if (Vector2.Distance(GetPlace(Limit), GetPlace(ListPoint[ListPoint.Count - 1].Position)) < MergedReach)
                    {
                        RiverPoint LastPoint = ListPoint[ListPoint.Count - 1];
                        ListPoint.RemoveAt(ListPoint.Count - 1);
                        AddPoint(ListPoint, LastPoint, CrossedLake, true);
                    }
                    else if (Vector2.Distance(GetPlace(Limit), GetPlace(NextPoint.Position)) < MergedReach)
                    {
                        IsNextLevelled = true;
                    }
                    else
                    {
                        AddPoint(ListPoint, new RiverPoint(Limit, NextPoint.Curved, Course.GetGravel(S)), CrossedLake, true);
                    }
                }

                if (S == Course.ListSamples.Count - 1 || Course.GetReach(S + 1) != Course.GetReach(S))
                {
                    AddPoint(ListPoint, NextPoint, CrossedLake, IsNextLevelled || Inside > 0f);
                    IsNextLevelled = false;
                }

                PreviousInside = Inside;
            }

            return ListPoint;
        }

        private static void AddPoint(List<RiverPoint> ListPoint, RiverPoint Point, Lake CrossedLake, bool IsLevelled)
        {
            if (IsLevelled)
            {
                Point.Position.Z = CrossedLake.GetLevel();
            }

            ListPoint.Add(Point);
        }

        private static Vector2 GetPlace(Vector3 Middle)
        {
            return new Vector2(Middle.X, Middle.Y);
        }
    }
}
