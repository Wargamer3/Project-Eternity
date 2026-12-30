using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Who can see whom on a floor. The rock and higher ground stop a look, the pillars and the furniture don't.
    public sealed class DungeonSight
    {
        const float RangeFeet = 60f;
        const float EyeHeight = 1.5f * PracticeMath.UnitsPerMeter;
        const float LookStep = 4f;
        const float SoundStep = 8f;
        // How many cells around the stairs a group stands on when it arrives.
        const int ArrivalSpread = 3;
        // How near the middle of a pillar a look may pass and still see the whole width of a body.
        const float PillarReach = DungeonKit.CellSize * 0.75f;
        // How far from the middle of a body a look still has to be free, with some room for what sticks out of the walls.
        const float SideReach = 0.5f * PracticeMath.UnitsPerMeter;

        readonly DungeonFloorPlan Plan;
        // What closes the rooms above the mouths of lower halls.
        readonly List<DungeonWallRun> ListBrow;
        // Where a group arrives: around the stairs up on its way down, and around the stairs down on its way up.
        readonly List<DungeonCell> ListArrivalCell;

        public DungeonSight(DungeonFloorPlan Plan)
        {
            this.Plan = Plan;
            ListBrow = new List<DungeonWallRun>();
            foreach (DungeonWallRun MouthRun in new DungeonOutline(Plan, Plan.GetMouthSides()).GetRuns())
            {
                if (MouthRun.Top > MouthRun.Base)
                {
                    ListBrow.Add(Plan.Ground.GetWidened(MouthRun));
                }
            }

            ListArrivalCell = new List<DungeonCell>();
            foreach (DungeonCell FloorCell in Plan.Floor.Cells)
            {
                if (FloorCell.Walkable() && (IsBeside(FloorCell, Plan.Floor.UpX, Plan.Floor.UpY) || IsBeside(FloorCell, Plan.Floor.DownX, Plan.Floor.DownY)))
                {
                    ListArrivalCell.Add(FloorCell);
                }
            }
        }

        // How far people see each other in a dungeon.
        public static float GetRange()
        {
            return PracticeMath.ToUnits(RangeFeet);
        }

        // Between someone who stands at the first point and the second one, in the floor's units. Nobody sees a point in the rock.
        public bool IsOpen(Vector3 From, Vector3 To)
        {
            Vector3 Eye = From + new Vector3(0f, 0f, EyeHeight);
            Vector3 Look = To - From;
            int StepCount = Convert.ToInt32(MathF.Ceiling(Look.Length() / LookStep));
            for (int S = 1; S <= StepCount; S++)
            {
                if (IsBlocked(Eye + Look * S / StepCount))
                {
                    return false;
                }
            }

            return true;
        }

        // How much rock a sound goes through on its way from one point to the other, in units. The pillars and the furniture let it by.
        public float GetRockBetween(Vector3 From, Vector3 To)
        {
            Vector3 Ear = From + new Vector3(0f, 0f, EyeHeight);
            Vector3 Way = To - From;
            float Length = Way.Length();
            int StepCount = Convert.ToInt32(MathF.Ceiling(Length / SoundStep));
            int BlockedCount = 0;
            for (int S = 1; S <= StepCount; S++)
            {
                if (IsBlocked(Ear + Way * S / StepCount))
                {
                    BlockedCount++;
                }
            }

            return BlockedCount * Length / Math.Max(1, StepCount);
        }

        // Whether the point is between the floor and the ceiling of a room or a hall.
        public bool IsInHalls(Vector3 Point)
        {
            return !IsBlocked(Point) && Point.Z < Plan.GetCeiling(GetCell(Point));
        }

        // Whether a wall, a ceiling, a pillar or the rock stands between the eye of a camera and what it watches in the halls.
        public bool IsCutOff(Vector3 Eye, Vector3 Watched)
        {
            if (!IsInHalls(Eye))
            {
                return true;
            }

            if (!IsInHalls(Watched))
            {
                return false;
            }

            // It looks from under a high vault into a lower hall.
            if (Eye.Z >= Plan.GetCeiling(GetCell(Watched)))
            {
                return true;
            }

            Vector3 Look = Watched - Eye;
            Vector3 Side = Vector3.Zero;
            if (Look.X != 0f || Look.Y != 0f)
            {
                Side = Vector3.Normalize(new Vector3(-Look.Y, Look.X, 0f)) * SideReach;
            }

            return IsBesideRock(Eye) || IsBehindPillar(Eye, Look) || IsLookCutOff(Eye, Look) || IsLookCutOff(Eye - Side, Look) || IsLookCutOff(Eye + Side, Look);
        }

        // What sticks out of a wall or a corner could stand right around the eye.
        bool IsBesideRock(Vector3 Eye)
        {
            for (int Y = -1; Y <= 1; Y++)
            {
                for (int X = -1; X <= 1; X++)
                {
                    if (!IsInHalls(Eye + new Vector3(X, Y, 0f) * SideReach))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        bool IsLookCutOff(Vector3 Eye, Vector3 Look)
        {
            int StepCount = Convert.ToInt32(MathF.Ceiling(Look.Length() / LookStep));
            for (int S = 0; S < StepCount; S++)
            {
                Vector3 Passed = Eye + Look * S / StepCount;
                if (!IsInHalls(Passed) || Passed.Z >= Plan.Ground.GetLowestCeiling(new Vector2(Passed.X, Passed.Y)) || IsInBrow(Passed))
                {
                    return true;
                }
            }

            return false;
        }

        bool IsBehindPillar(Vector3 Eye, Vector3 Look)
        {
            Vector2 EyePoint = new Vector2(Eye.X, Eye.Y);
            Vector2 LookOnGround = new Vector2(Look.X, Look.Y);
            foreach (Point PillarCell in Plan.Ground.ListPillar)
            {
                Vector2 Middle = DungeonKit.GetCenter(PillarCell);
                float Along = MathHelper.Clamp(Vector2.Dot(Middle - EyePoint, LookOnGround) / MathF.Max(LookOnGround.LengthSquared(), 1f), 0f, 1f);
                if (Vector2.Distance(Middle, EyePoint + LookOnGround * Along) < PillarReach)
                {
                    return true;
                }
            }

            return false;
        }

        bool IsInBrow(Vector3 Point)
        {
            foreach (DungeonWallRun Brow in ListBrow)
            {
                Vector2 FromStart = new Vector2(Point.X, Point.Y) - Brow.Start;
                float Depth = -Vector2.Dot(FromStart, Brow.GetFacing());
                float Along = Vector2.Dot(FromStart, Brow.GetDirection());
                if (Depth >= 0f && Depth <= DungeonKit.WallThickness && Along >= 0f && Along <= Brow.GetLength() && Point.Z >= Brow.Base && Point.Z <= Brow.Top)
                {
                    return true;
                }
            }

            return false;
        }

        // Whether someone who arrives by the stairs of the floor sees who stands on the cell.
        public bool IsSeenFromStairs(DungeonCell Cell)
        {
            foreach (DungeonCell ArrivalCell in ListArrivalCell)
            {
                if (IsInRange(ArrivalCell, Cell) && IsOpen(GetStandPoint(ArrivalCell), GetStandPoint(Cell)))
                {
                    return true;
                }
            }

            return false;
        }

        static bool IsBeside(DungeonCell Cell, int StairX, int StairY)
        {
            return StairX >= 0 && Math.Abs(Cell.X - StairX) <= ArrivalSpread && Math.Abs(Cell.Y - StairY) <= ArrivalSpread;
        }

        bool IsInRange(DungeonCell Viewer, DungeonCell Seen)
        {
            return Vector3.Distance(GetStandPoint(Viewer), GetStandPoint(Seen)) <= GetRange();
        }

        Vector3 GetStandPoint(DungeonCell Cell)
        {
            return new Vector3(DungeonFloorLayout.GetCenter(Cell), Plan.GetLevel(Cell));
        }

        bool IsBlocked(Vector3 Point)
        {
            DungeonCell Cell = GetCell(Point);
            return Cell == null || (!Cell.Walkable() && Cell.Role != DungeonRole.Sea) || Plan.GetLevel(Cell) > Point.Z;
        }

        DungeonCell GetCell(Vector3 Point)
        {
            return Plan.Ground.GetCell(new Vector2(Point.X, Point.Y));
        }
    }
}
