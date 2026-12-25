using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a drawn floor is like once it is dug: the way its walls stand, and what keeps people from walking all over it. Nothing for a floor without a room or without the
    // stairs people come from.
    public sealed class DungeonDrawnSurvey
    {
        public readonly List<DungeonIssue> ListIssue;
        public readonly List<DungeonWallRun> ListWall;
        public readonly List<DungeonGate> ListGate;

        public DungeonDrawnSurvey(DungeonDrawnFloor Drawn)
        {
            ListIssue = new List<DungeonIssue>();
            ListWall = new List<DungeonWallRun>();
            ListGate = new List<DungeonGate>();
            if (Drawn.ListRoom.Count == 0 || !Drawn.HasMark(DungeonDrawnMark.Kinds.StairsUp))
            {
                return;
            }

            DungeonFloor Floor = new DungeonDrawnBuilder(Drawn, 0, 0).BuildGround();
            CheckGround(Floor);
            if (ListIssue.Count == 0)
            {
                DungeonFloorPlan Plan = new DungeonFloorPlan(Floor);
                CheckWays(Plan);
                ListWall.AddRange(Plan.Ground.GetWallRuns());
                foreach (DungeonLock FloorLock in Floor.ListLock)
                {
                    ListGate.AddRange(FloorLock.ListGate);
                }

                CheckGates(Drawn, Floor);
            }
        }

        void CheckGates(DungeonDrawnFloor Drawn, DungeonFloor Floor)
        {
            foreach (DungeonDrawnMark FloorMark in Drawn.ListMark)
            {
                DungeonCell MarkedCell = Floor.At(FloorMark.Cell.X, FloorMark.Cell.Y);
                if (FloorMark.Kind == DungeonDrawnMark.Kinds.Gate && !Floor.HasGate(MarkedCell))
                {
                    AddIssue("The hall is too wide for a gate here", MarkedCell);
                }
            }

            DungeonDrawnKeys Keys = new DungeonDrawnKeys(Drawn);
            foreach (Point LostKeyCell in Keys.ListLostKeyCell)
            {
                ListIssue.Add(new DungeonIssue("No creature and no chest for this key", LostKeyCell));
            }

            foreach (DungeonGate KeylessGate in new DungeonKeySurvey(Floor, Keys).FindKeylessGates())
            {
                foreach (Point GateCell in KeylessGate.GetCells())
                {
                    ListIssue.Add(new DungeonIssue("No key left for this gate", GateCell));
                }
            }
        }

        void CheckGround(DungeonFloor Floor)
        {
            int[] ArrayDistance = DungeonGenerator.Distances(Floor);
            foreach (DungeonCell FloorCell in Floor.Cells)
            {
                if (FloorCell.Walkable() && ArrayDistance[FloorCell.Y * Floor.Width + FloorCell.X] < 0)
                {
                    AddIssue("Nobody can walk here", FloorCell);
                }
                else if (FloorCell.Role == DungeonRole.Step && !DungeonRun.StairAim(Floor, FloorCell, true, out _, out _, out _, out _))
                {
                    AddIssue("This step leads nowhere", FloorCell);
                }
            }
        }

        // Around the furniture, and up the steps only from their foot.
        void CheckWays(DungeonFloorPlan Plan)
        {
            HashSet<DungeonCell> SetFurnished = GetFurnishedCells(Plan.Floor);
            HashSet<DungeonCell> SetWalked = GetWalkedCells(Plan, SetFurnished);
            foreach (DungeonCell FloorCell in Plan.Floor.Cells)
            {
                if (!FloorCell.Walkable())
                {
                    continue;
                }

                // The corners between two flights rise with them, and nobody misses one that a chest closes.
                bool IsRisenCorner = FloorCell.Height == 0 && Plan.GetLevel(FloorCell) > 0f;
                if (SetFurnished.Contains(FloorCell))
                {
                    if (!IsUsedFrom(Plan, FloorCell, SetWalked))
                    {
                        AddIssue("No room to reach what stands here", FloorCell);
                    }
                }
                else if (!SetWalked.Contains(FloorCell) && !IsRisenCorner)
                {
                    AddIssue("The way here is closed", FloorCell);
                }
                else if (FloorCell.Height > 0 && Plan.GetLevel(FloorCell) == 0f)
                {
                    AddIssue("The steps around this close the way", FloorCell);
                }
            }
        }

        void AddIssue(string Text, DungeonCell FloorCell)
        {
            ListIssue.Add(new DungeonIssue(Text, new Point(FloorCell.X, FloorCell.Y)));
        }

        static HashSet<DungeonCell> GetFurnishedCells(DungeonFloor Floor)
        {
            HashSet<DungeonCell> SetFurnished = new HashSet<DungeonCell>();
            SetFurnished.Add(Floor.At(Floor.UpX, Floor.UpY));
            if (Floor.DownX >= 0)
            {
                SetFurnished.Add(Floor.At(Floor.DownX, Floor.DownY));
            }

            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                SetFurnished.Add(Floor.At(FloorChest.X, FloorChest.Y));
            }

            foreach (DungeonFountain FloorFountain in Floor.ListFountain)
            {
                SetFurnished.Add(Floor.At(FloorFountain.X, FloorFountain.Y));
            }

            return SetFurnished;
        }

        // From one side of the stairs up. The other sides are then walked to around them, or not at all.
        static HashSet<DungeonCell> GetWalkedCells(DungeonFloorPlan Plan, HashSet<DungeonCell> SetFurnished)
        {
            HashSet<DungeonCell> SetWalked = new HashSet<DungeonCell>();
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            foreach (DungeonCell FirstCell in Plan.GetNextCells(Plan.Floor.At(Plan.Floor.UpX, Plan.Floor.UpY)))
            {
                if (!SetFurnished.Contains(FirstCell))
                {
                    SetWalked.Add(FirstCell);
                    ListReached.Enqueue(FirstCell);
                    break;
                }
            }

            while (ListReached.Count > 0)
            {
                foreach (DungeonCell NextCell in Plan.GetNextCells(ListReached.Dequeue()))
                {
                    if (!SetFurnished.Contains(NextCell) && SetWalked.Add(NextCell))
                    {
                        ListReached.Enqueue(NextCell);
                    }
                }
            }

            return SetWalked;
        }

        static bool IsUsedFrom(DungeonFloorPlan Plan, DungeonCell FurnishedCell, HashSet<DungeonCell> SetWalked)
        {
            foreach (DungeonCell NextCell in Plan.GetNextCells(FurnishedCell))
            {
                if (SetWalked.Contains(NextCell))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
