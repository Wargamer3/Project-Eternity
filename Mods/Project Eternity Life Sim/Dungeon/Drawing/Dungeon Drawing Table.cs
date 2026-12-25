using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The drawing of a dungeon while someone works on it: the floor that lies on the table, the pen, the versions to go back to, and what is left to mend.
    public sealed class DungeonDrawingTable
    {
        const int MostVersions = 100;

        public readonly DungeonRun Run;
        public readonly DungeonPen Pen;
        // What keeps people from walking all over the floor.
        public readonly List<DungeonIssueGroup> ListIssueGroup;
        // The walls the way they will stand. None while people can't walk all over the floor.
        public readonly List<DungeonWallRun> ListWall;
        public readonly List<DungeonGate> ListGate;
        // The floors with something left to mend.
        public readonly List<int> ListUnfinishedFloor;
        // Those of the floors of the version on the table: the ones that stay the same are looked at once.
        readonly Dictionary<DungeonDrawnFloor, DungeonDrawnSurvey> DicSurveyByFloor;
        readonly List<DungeonDrawing> ListVersion;
        int VersionIndex;
        // The floor on the table. ShowFloor changes it.
        public int FloorIndex;
        // What came of the last room to keep, until the next stroke.
        public string Message;

        public DungeonDrawingTable(DungeonRun Run)
        {
            this.Run = Run;
            Pen = new DungeonPen();
            ListIssueGroup = new List<DungeonIssueGroup>();
            ListWall = new List<DungeonWallRun>();
            ListGate = new List<DungeonGate>();
            ListUnfinishedFloor = new List<int>();
            DicSurveyByFloor = new Dictionary<DungeonDrawnFloor, DungeonDrawnSurvey>();
            ListVersion = new List<DungeonDrawing>();
            ListVersion.Add(Run.Drawing);
            Message = string.Empty;
            SurveyFloors();
            FindIssues();
        }

        public DungeonDrawnFloor GetFloor()
        {
            return Run.Drawing.ListFloor[FloorIndex];
        }

        public void ShowFloor(int NewFloorIndex)
        {
            Pen.Cancel();
            FloorIndex = Math.Clamp(NewFloorIndex, 0, Run.Drawing.ListFloor.Count - 1);
            FindIssues();
        }

        // Lifts the pen: its stroke becomes part of the floor.
        public void Lift()
        {
            DungeonDrawnFloor DrawnFloor = new DungeonDrawnFloor(GetFloor());
            if (Pen.Lift(DrawnFloor))
            {
                ReplaceFloor(DrawnFloor);
            }
        }

        // Writes the room to a file of its own, for this dungeon and all the others. The room of the sheet becomes one of that kind.
        public void KeepRoom(int RoomId, string Name)
        {
            DungeonDrawnRoom SourceRoom = GetFloor().ListRoom[RoomId];
            DungeonRoomKeeper Keeper = new DungeonRoomKeeper(SourceRoom, DungeonRoomDrawing.CutOut(GetFloor(), RoomId));
            Message = Keeper.FindIssue(Name);
            if (Message.Length > 0)
            {
                return;
            }

            DungeonRoomKind KeptKind = Keeper.Keep(Name);
            DungeonDrawnFloor DrawnFloor = new DungeonDrawnFloor(GetFloor());
            DrawnFloor.ListRoom[RoomId] = new DungeonDrawnRoom(SourceRoom.Theme, KeptKind);
            ReplaceFloor(DrawnFloor);
            Message = Keeper.GetResult(KeptKind);
        }

        public void ClearFloor()
        {
            ReplaceFloor(new DungeonDrawnFloor());
        }

        public bool CanAddFloor()
        {
            return Run.Drawing.ListFloor.Count < DungeonDrawing.MostFloors;
        }

        // An empty one, under the one on the table.
        public void AddFloor()
        {
            DungeonDrawing NewVersion = new DungeonDrawing(Run.Drawing);
            NewVersion.ListFloor.Insert(FloorIndex + 1, new DungeonDrawnFloor());
            AddVersion(NewVersion, FloorIndex + 1);
        }

        public bool CanRemoveFloor()
        {
            return Run.Drawing.ListFloor.Count > 1;
        }

        public void RemoveFloor()
        {
            DungeonDrawing NewVersion = new DungeonDrawing(Run.Drawing);
            NewVersion.ListFloor.RemoveAt(FloorIndex);
            AddVersion(NewVersion, FloorIndex);
        }

        public bool CanUndo()
        {
            return VersionIndex > 0;
        }

        public void Undo()
        {
            ShowVersion(VersionIndex - 1, GetChangedFloor(VersionIndex - 1));
        }

        public bool CanRedo()
        {
            return VersionIndex < ListVersion.Count - 1;
        }

        public void Redo()
        {
            ShowVersion(VersionIndex + 1, GetChangedFloor(VersionIndex + 1));
        }

        void ReplaceFloor(DungeonDrawnFloor DrawnFloor)
        {
            DungeonDrawing NewVersion = new DungeonDrawing(Run.Drawing);
            NewVersion.ListFloor[FloorIndex] = DrawnFloor;
            AddVersion(NewVersion, FloorIndex);
        }

        void AddVersion(DungeonDrawing NewVersion, int ShownFloorIndex)
        {
            ListVersion.RemoveRange(VersionIndex + 1, ListVersion.Count - VersionIndex - 1);
            ListVersion.Add(NewVersion);
            if (ListVersion.Count > MostVersions)
            {
                ListVersion.RemoveAt(0);
            }

            ShowVersion(ListVersion.Count - 1, ShownFloorIndex);
        }

        // Nobody stays on a floor that changes: whoever is in the dungeon finds themselves outside.
        void ShowVersion(int NewVersionIndex, int ShownFloorIndex)
        {
            WorldStream.DungeonPlaces.SendOutside(Run);
            VersionIndex = NewVersionIndex;
            Run.SetDrawing(ListVersion[VersionIndex]);
            SurveyFloors();
            ShowFloor(ShownFloorIndex);
        }

        // The first floor that is not the same in the other version.
        int GetChangedFloor(int OtherVersionIndex)
        {
            int ChangedIndex = 0;
            while (ListVersion[OtherVersionIndex].HasSameFloor(Run.Drawing, ChangedIndex))
            {
                ChangedIndex++;
            }

            return ChangedIndex;
        }

        void SurveyFloors()
        {
            foreach (DungeonDrawnFloor SurveyedFloor in new List<DungeonDrawnFloor>(DicSurveyByFloor.Keys))
            {
                if (!Run.Drawing.ListFloor.Contains(SurveyedFloor))
                {
                    DicSurveyByFloor.Remove(SurveyedFloor);
                }
            }

            foreach (DungeonDrawnFloor DrawnFloor in Run.Drawing.ListFloor)
            {
                if (!DicSurveyByFloor.ContainsKey(DrawnFloor))
                {
                    DicSurveyByFloor.Add(DrawnFloor, new DungeonDrawnSurvey(DrawnFloor));
                }
            }
        }

        void FindIssues()
        {
            ListIssueGroup.Clear();
            ListWall.Clear();
            ListGate.Clear();
            ListUnfinishedFloor.Clear();
            for (int F = 0; F < Run.Drawing.ListFloor.Count; F++)
            {
                List<DungeonIssue> ListIssue = DungeonDrawnCheck.FindIssues(Run.Drawing, F, DicSurveyByFloor[Run.Drawing.ListFloor[F]]);
                if (ListIssue.Count > 0)
                {
                    ListUnfinishedFloor.Add(F);
                }

                if (F == FloorIndex)
                {
                    ListIssueGroup.AddRange(DungeonIssueGroup.GetGroups(ListIssue));
                }
            }

            ListWall.AddRange(DicSurveyByFloor[GetFloor()].ListWall);
            ListGate.AddRange(DicSurveyByFloor[GetFloor()].ListGate);
        }
    }
}
