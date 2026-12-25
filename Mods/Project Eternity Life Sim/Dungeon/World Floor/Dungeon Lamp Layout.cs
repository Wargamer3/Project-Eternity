using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hangs the lamps of a room and its halls: from the middle of each wall outward, never two close together, nor beside one of the next room.
    public sealed class DungeonLampLayout
    {
        // How much closer than two of its own a lamp hangs to one of another room.
        const float OtherRoomShare = 0.45f;
        // How far over the ground lamps hang: they stick out of the walls, so people pass below them.
        const float HangingHeight = 1.9f * PracticeMath.UnitsPerMeter;
        // How much of its reach the light of a lamp is still strong for.
        const float StrongShare = 0.6f;
        // How near the front of a gate its lamp hangs.
        const float GateLampDistance = 3f * DungeonKit.CellSize;
        // How many dark cells of a room are worth a lamp.
        const int FewestDarkCells = 2;
        // How far in front of its wall a lamp shines from.
        const float LightGap = 0.3f * PracticeMath.UnitsPerMeter;

        readonly DungeonFloorPlan Plan;
        readonly DungeonRoomLayout Room;
        readonly DungeonLamp Lamp;
        readonly List<DungeonWallRun> ListRun;
        // Where the lamps already hang, on the front of their walls.
        readonly List<Vector2> ListLampPoint;
        // The ground right below them.
        readonly List<Vector3> ListLampGround;
        // The same for the whole floor, which its rooms share.
        readonly List<Vector2> ListFloorLampPoint;
        // The way the room faces, and whether it keeps the middle of that wall for something else.
        readonly DungeonRoomFacing Facing;
        readonly bool KeepsMiddle;

        public DungeonLampLayout(DungeonFloorPlan Plan, DungeonRoomLayout Room, DungeonLamp Lamp, List<Vector2> ListFloorLampPoint, DungeonRoomFacing Facing, bool KeepsMiddle)
        {
            this.Plan = Plan;
            this.Room = Room;
            this.Lamp = Lamp;
            this.ListFloorLampPoint = ListFloorLampPoint;
            this.Facing = Facing;
            this.KeepsMiddle = KeepsMiddle;
            ListRun = new List<DungeonWallRun>();
            ListLampPoint = new List<Vector2>();
            ListLampGround = new List<Vector3>();
        }

        // Along one of the room's walls.
        public void HangLamps(DungeonWallRun Run)
        {
            ListRun.Add(Run);
            if (!IsShort(Run))
            {
                HangLampsAlong(Run);
            }
        }

        // Once every wall is seen: the short ones get a lamp where no other hangs around. A round end or a slanted side has no others.
        public void HangLampsOnShortWalls()
        {
            foreach (DungeonWallRun Run in ListRun)
            {
                if (IsShort(Run))
                {
                    HangLampsAlong(Run);
                }
            }
        }

        // Then: a room still without one, whose walls are short or beside the lamps of another, gets a lamp on the longest one that can hold it.
        public void HangLeastLamp()
        {
            if (ListLampPoint.Count > 0)
            {
                return;
            }

            DungeonWallRun LongestRun = null;
            foreach (DungeonWallRun Run in ListRun)
            {
                bool IsLonger = LongestRun == null || Run.GetLength() > LongestRun.GetLength();
                if (IsLonger && CanHang(Run, GetMiddle(Run)))
                {
                    LongestRun = Run;
                }
            }

            if (LongestRun != null)
            {
                AddLamp(LongestRun, GetMiddle(LongestRun));
            }
        }

        // Last: the parts of the room that its own walls keep in the dark get lamps of their own, each where it lights the most of them. The halls keep their shadows.
        public void HangLampsInTheDark(DungeonSight Sight)
        {
            List<DungeonCell> ListDarkCell = GetDarkCells(Sight);
            while (ListDarkCell.Count >= FewestDarkCells)
            {
                DungeonWallRun BestRun = null;
                Vector2 BestPoint = Vector2.Zero;
                int MostLitCells = FewestDarkCells - 1;
                foreach (DungeonWallRun Run in ListRun)
                {
                    foreach (Vector2 FrontPoint in GetHangingPoints(Run))
                    {
                        if (!CanHang(Run, FrontPoint))
                        {
                            continue;
                        }

                        int LitCellCount = CountLitCells(ListDarkCell, GetLampGround(Run, FrontPoint), Sight);
                        if (LitCellCount > MostLitCells)
                        {
                            BestRun = Run;
                            BestPoint = FrontPoint;
                            MostLitCells = LitCellCount;
                        }
                    }
                }

                if (BestRun == null)
                {
                    return;
                }

                AddLamp(BestRun, BestPoint);
                Vector3 LampGround = GetLampGround(BestRun, BestPoint);
                ListDarkCell.RemoveAll(DarkCell => IsLit(DarkCell, LampGround, Sight));
            }
        }

        // After that, a gate without a lamp of the room before it gets one of its own, so that people see what stops them.
        public void HangLampsByGates(DungeonSight Sight)
        {
            foreach (DungeonLock FloorLock in Plan.Floor.ListLock)
            {
                foreach (DungeonGate LockedGate in FloorLock.ListGate)
                {
                    DungeonCell FrontCell = Plan.Floor.At(LockedGate.FirstCell.X, LockedGate.FirstCell.Y);
                    bool IsInRoom = ListRun.Count > 0 && Plan.GetGroupIndex(FrontCell) == ListRun[0].GroupIndex;
                    if (IsInRoom && !ListLampGround.Exists(LampGround => IsLitFromFront(LockedGate, LampGround, Sight)))
                    {
                        HangLampBy(LockedGate, Sight);
                    }
                }
            }
        }

        // One step before the gate when there is a wall for it, but not on top of another lamp.
        void HangLampBy(DungeonGate LockedGate, DungeonSight Sight)
        {
            DungeonWallRun NearestRun = null;
            Vector2 NearestPoint = Vector2.Zero;
            float NearestDistance = float.MaxValue;
            Vector2 BestPlace = LockedGate.GetMiddle() - DungeonSides.GetOutward(LockedGate.ClosedSide).ToVector2() * DungeonKit.CellSize;
            foreach (DungeonWallRun Run in ListRun)
            {
                foreach (Vector2 FrontPoint in GetHangingPoints(Run))
                {
                    float Distance = Vector2.Distance(FrontPoint, BestPlace);
                    if (Distance < NearestDistance && CanHold(Run, FrontPoint) && IsLitFromFront(LockedGate, GetLampGround(Run, FrontPoint), Sight))
                    {
                        NearestRun = Run;
                        NearestPoint = FrontPoint;
                        NearestDistance = Distance;
                    }
                }
            }

            if (NearestRun != null && !HangsNear(ListFloorLampPoint, NearestPoint, DungeonKit.CellSize))
            {
                AddLamp(NearestRun, NearestPoint);
            }
        }

        bool IsLitFromFront(DungeonGate LockedGate, Vector3 LampGround, DungeonSight Sight)
        {
            Vector2 LampPoint = new Vector2(LampGround.X, LampGround.Y);
            DungeonCell FrontCell = Plan.Floor.At(LockedGate.FirstCell.X, LockedGate.FirstCell.Y);
            bool IsBeforeGate = LockedGate.IsInFront(LampPoint) && LockedGate.IsInLine(LampPoint) && Vector2.Distance(LampPoint, LockedGate.GetMiddle()) <= GateLampDistance;
            return IsBeforeGate && IsLit(FrontCell, LampGround, Sight);
        }

        // The ground of the room, without its halls, that none of its lamps lights well.
        List<DungeonCell> GetDarkCells(DungeonSight Sight)
        {
            List<DungeonCell> ListDarkCell = new List<DungeonCell>();
            foreach (DungeonCell RoomCell in Plan.Floor.Cells)
            {
                bool IsInRoom = ListRun.Count > 0 && RoomCell.RoomId >= 0 && RoomCell.RoomId == ListRun[0].GroupIndex && RoomCell.Walkable();
                if (IsInRoom && !IsLitByAny(RoomCell, Sight))
                {
                    ListDarkCell.Add(RoomCell);
                }
            }

            return ListDarkCell;
        }

        bool IsLitByAny(DungeonCell RoomCell, DungeonSight Sight)
        {
            foreach (Vector3 LampGround in ListLampGround)
            {
                if (IsLit(RoomCell, LampGround, Sight))
                {
                    return true;
                }
            }

            return false;
        }

        int CountLitCells(List<DungeonCell> ListCell, Vector3 LampGround, DungeonSight Sight)
        {
            int LitCellCount = 0;
            foreach (DungeonCell RoomCell in ListCell)
            {
                if (IsLit(RoomCell, LampGround, Sight))
                {
                    LitCellCount++;
                }
            }

            return LitCellCount;
        }

        // The ground right below a lamp at that point of the wall.
        Vector3 GetLampGround(DungeonWallRun Run, Vector2 FrontPoint)
        {
            return new Vector3(FrontPoint + Run.GetFacing() * LightGap, Plan.GetLevel(GetLitCell(Run, FrontPoint)));
        }

        // Whether the light of a lamp over that ground is strong on the cell.
        bool IsLit(DungeonCell RoomCell, Vector3 LampGround, DungeonSight Sight)
        {
            Vector3 RoomGround = new Vector3(DungeonFloorLayout.GetCenter(RoomCell), Plan.GetLevel(RoomCell));
            return Vector3.Distance(LampGround, RoomGround) <= Lamp.Reach * StrongShare && Sight.IsOpen(LampGround, RoomGround);
        }

        bool IsShort(DungeonWallRun Run)
        {
            return GetCellCount(Run) < Lamp.ShortestWallCells;
        }

        void HangLampsAlong(DungeonWallRun Run)
        {
            foreach (Vector2 FrontPoint in GetHangingPoints(Run))
            {
                HangLamp(Run, FrontPoint);
            }
        }

        // The middle of each cell along the wall: the middle one first, one after, one before, two after, and so on.
        static List<Vector2> GetHangingPoints(DungeonWallRun Run)
        {
            List<Vector2> ListPoint = new List<Vector2>();
            int CellCount = GetCellCount(Run);
            int CellIndex = CellCount / 2;
            for (int C = 0; C < CellCount; C++)
            {
                if (C % 2 == 0)
                {
                    CellIndex -= C;
                }
                else
                {
                    CellIndex += C;
                }

                if (CellIndex >= 0 && CellIndex < CellCount)
                {
                    ListPoint.Add(Vector2.Lerp(Run.Start, Run.End, (CellIndex + 0.5f) / CellCount));
                }
            }

            return ListPoint;
        }

        static int GetCellCount(DungeonWallRun Run)
        {
            return Convert.ToInt32(Run.GetLength() / DungeonKit.CellSize);
        }

        static Vector2 GetMiddle(DungeonWallRun Run)
        {
            return (Run.Start + Run.End) * 0.5f;
        }

        void HangLamp(DungeonWallRun Run, Vector2 FrontPoint)
        {
            if (HangsNear(ListLampPoint, FrontPoint, Lamp.Spacing) || HangsNear(ListFloorLampPoint, FrontPoint, Lamp.Spacing * OtherRoomShare))
            {
                return;
            }

            if (CanHang(Run, FrontPoint))
            {
                AddLamp(Run, FrontPoint);
            }
        }

        // The cell in front of the point of the wall, or null.
        DungeonCell GetLitCell(DungeonWallRun Run, Vector2 FrontPoint)
        {
            return Plan.Ground.GetCell(FrontPoint + Run.GetFacing() * DungeonKit.CellSize * 0.5f);
        }

        // Doorways do without.
        bool CanHang(DungeonWallRun Run, Vector2 FrontPoint)
        {
            return CanHold(Run, FrontPoint) && GetLitCell(Run, FrontPoint).Role != DungeonRole.Door;
        }

        // Whether there is room for one more lamp on the wall.
        bool CanHold(DungeonWallRun Run, Vector2 FrontPoint)
        {
            DungeonCell LitCell = GetLitCell(Run, FrontPoint);
            if (LitCell == null || Plan.IsStep(LitCell) || ListLampPoint.Count >= StructureLightBaker.MaxLamps || Plan.Floor.HasFountain(LitCell))
            {
                return false;
            }

            return !KeepsMiddle || LitCell.RoomId < 0 || !Facing.IsBeforeMiddle(LitCell);
        }

        void AddLamp(DungeonWallRun Run, Vector2 FrontPoint)
        {
            Vector2 Facing = Run.GetFacing();
            DungeonCell LitCell = GetLitCell(Run, FrontPoint);
            FurnitureItem HungLamp = BuildPlan.MakeFurniture(Lamp.Name, Vector3.Zero, 0, false, PracticeMath.UnitsPerMeter);
            HungLamp.Angle = DungeonKit.GetAngle(Facing);
            HungLamp.Position = new Vector3(FrontPoint + Facing * HungLamp.Length * 0.5f, Plan.GetLevel(LitCell) + HangingHeight);
            HungLamp.LightColor = Lamp.Color;
            HungLamp.LightReach = Lamp.Reach;
            HungLamp.LightIntensity = Lamp.Intensity;
            Room.ListFurniture.Add(HungLamp);
            ListLampPoint.Add(FrontPoint);
            ListLampGround.Add(GetLampGround(Run, FrontPoint));
            ListFloorLampPoint.Add(FrontPoint);
        }

        static bool HangsNear(List<Vector2> ListPoint, Vector2 FrontPoint, float Distance)
        {
            foreach (Vector2 LampPoint in ListPoint)
            {
                if (Vector2.DistanceSquared(LampPoint, FrontPoint) < Distance * Distance)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
