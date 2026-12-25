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

        readonly DungeonFloorPlan Plan;
        readonly DungeonRoomLayout Room;
        readonly DungeonLamp Lamp;
        readonly List<DungeonWallRun> ListRun;
        // Where the lamps already hang, on the front of their walls.
        readonly List<Vector2> ListLampPoint;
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

        bool CanHang(DungeonWallRun Run, Vector2 FrontPoint)
        {
            DungeonCell LitCell = GetLitCell(Run, FrontPoint);
            bool IsOpenGround = LitCell != null && !Plan.IsStep(LitCell) && LitCell.Role != DungeonRole.Door;
            if (!IsOpenGround || ListLampPoint.Count >= StructureLightBaker.MaxLamps)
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
