using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Scene dialog that surveys the selected building: its footprint, rooms by floor, the way from the entrance to the chosen
    // room, and the rooms a prop blocks or no way reaches. It can move the lot entrance to another outside door.
    sealed class InteriorCheck
    {
        public Structure House;
        public InteriorSurvey Survey;
        int HistoryRevision;
        int HouseRevision;
        // Indices into the survey's rooms, Outside left out.
        public readonly List<int> ListShownRooms;
        // Doorways between Outside and a room, the ones the entrance can move to.
        public readonly List<InteriorLink> ListOutsideDoors;
        readonly List<InteriorLink> ListRoute;
        public int SelectedRoom;
        public int FirstRow;
        // The outside door shown as the new entrance, or -1 when none is chosen.
        public int EntranceChoice;
        public bool ShowsPeople;
        public readonly InteriorPeople People;
        // The person chosen on the People tab, by town id so the choice survives the list being gathered again.
        public string SelectedPersonId;
        public int FirstPersonRow;
        double Hour;

        public InteriorCheck()
        {
            ListShownRooms = new List<int>();
            ListOutsideDoors = new List<InteriorLink>();
            ListRoute = new List<InteriorLink>();
            SelectedRoom = -1;
            EntranceChoice = -1;
            People = new InteriorPeople();
            SelectedPersonId = string.Empty;
        }

        public bool IsOpen()
        {
            return House != null;
        }

        public void Open(Structure House, int Revision, double Hour)
        {
            this.House = House;
            this.Hour = Hour;
            SelectedRoom = -1;
            FirstRow = 0;
            FirstPersonRow = 0;
            SelectedPersonId = string.Empty;
            Survey = null;
            Rebuild(Revision);
        }

        public void Close()
        {
            House = null;
            Survey = null;
            ListShownRooms.Clear();
            ListOutsideDoors.Clear();
            ListRoute.Clear();
        }

        // Surveys the building again after an edit and gathers its people every frame. Closes when the building is gone.
        public void Refresh(int Revision, double Hour)
        {
            this.Hour = Hour;
            if (House == null)
            {
                return;
            }
            if (!House.Alive)
            {
                Close();
                return;
            }
            if (Revision != HistoryRevision || House.Revision != HouseRevision)
            {
                Rebuild(Revision);
            }
            if (ShowsPeople)
            {
                People.Gather(House, Hour);
            }
        }

        public void ShowPeople(bool Shown)
        {
            ShowsPeople = Shown;
            if (Shown)
            {
                People.Gather(House, Hour);
            }
        }

        public void ScrollPeople(int Rows, int VisibleRows)
        {
            FirstPersonRow = Math.Clamp(FirstPersonRow + Rows, 0, Math.Max(0, People.ListPeople.Count - VisibleRows));
        }

        public void SelectPerson(int Index)
        {
            SelectedPersonId = People.ListPeople[Index].Person.Id;
        }

        public InteriorPerson GetSelectedPerson()
        {
            int Index = People.IndexOf(SelectedPersonId);
            if (Index < 0)
            {
                return null;
            }
            return People.ListPeople[Index];
        }

        public string GetPeopleSummary()
        {
            int Residents = 0;
            int Staff = 0;
            int OnDuty = 0;
            foreach (InteriorPerson Entry in People.ListPeople)
            {
                if (Entry.LivesHere)
                {
                    Residents++;
                }
                if (Entry.WorksHere)
                {
                    Staff++;
                    if (Entry.Person.IsOnShift(Hour))
                    {
                        OnDuty++;
                    }
                }
            }
            return Residents + " residents, " + Staff + " staff, " + OnDuty + " on duty at " + TownPerson.GetHourLabel(Convert.ToSingle(Hour));
        }

        public string GetPeopleHint()
        {
            InteriorPerson Selected = GetSelectedPerson();
            if (Selected == null)
            {
                return "Seats: green free, orange held by a plan, red taken. Counters say who serves them. Small rings mark where props are used.";
            }
            return People.GetPersonDetails(Selected);
        }

        // Job, work place and shift edits need a building with a lot to work at.
        public bool CanEditSchedule()
        {
            return GetSelectedPerson() != null && House.Lot != null;
        }

        public string GetJobLabel()
        {
            InteriorPerson Selected = GetSelectedPerson();
            if (Selected == null)
            {
                return "Job";
            }
            return TownPerson.GetJobName(Selected.Person.Job);
        }

        public string GetShiftLabel(bool End)
        {
            InteriorPerson Selected = GetSelectedPerson();
            if (Selected == null)
            {
                return "Shift";
            }
            if (End)
            {
                return "Ends " + TownPerson.GetHourLabel(Selected.Person.ShiftEnd);
            }
            return "Starts " + TownPerson.GetHourLabel(Selected.Person.ShiftStart);
        }

        // Steps the selected person's job. A job is done at this building; no job frees them from it.
        public string ChangeJob(int Step, WorldEditHistory History)
        {
            TownPerson Worker = GetSelectedPerson().Person;
            TownScheduleEdit Change = new TownScheduleEdit(Worker);
            int Count = TownPerson.ListJobOrder.Count;
            int Choice = ((TownPerson.ListJobOrder.IndexOf(Worker.Job) + Step) % Count + Count) % Count;
            Worker.Job = TownPerson.ListJobOrder[Choice];
            Worker.WorkLotId = 0;
            if (Worker.Job != TownPerson.Jobs.None)
            {
                Worker.WorkLotId = House.Lot.Id;
                if (Worker.ShiftStart == Worker.ShiftEnd)
                {
                    Worker.ShiftStart = 8f;
                    Worker.ShiftEnd = 18f;
                }
            }
            History.Add(Change);
            return WorkSchedule.GetDutyLabel(Worker, Hour) + ".";
        }

        // Moves the start or the end of the selected person's shift by whole hours, around the clock.
        public string ChangeShift(bool End, int Step, WorldEditHistory History)
        {
            TownPerson Worker = GetSelectedPerson().Person;
            TownScheduleEdit Change = new TownScheduleEdit(Worker);
            float Day = 24f;
            if (WorldStream.Slot != null && WorldStream.Slot.HoursInDay > 0f)
            {
                Day = WorldStream.Slot.HoursInDay;
            }
            if (End)
            {
                Worker.ShiftEnd = ((Worker.ShiftEnd + Step) % Day + Day) % Day;
            }
            else
            {
                Worker.ShiftStart = ((Worker.ShiftStart + Step) % Day + Day) % Day;
            }
            History.Add(Change);
            return WorkSchedule.GetDutyLabel(Worker, Hour) + ".";
        }

        void Rebuild(int Revision)
        {
            HistoryRevision = Revision;
            HouseRevision = House.Revision;
            bool HadSelection = Survey != null && SelectedRoom >= 0 && SelectedRoom < Survey.ListRooms.Count;
            Vector3 SelectedPoint = Vector3.Zero;
            if (HadSelection)
            {
                SelectedPoint = Survey.ListRooms[SelectedRoom].Center;
            }
            Survey = new InteriorSurvey(House, House.Lot);
            ListShownRooms.Clear();
            for (int R = 0; R < Survey.ListRooms.Count; R++)
            {
                if (!Survey.ListRooms[R].Outside)
                {
                    ListShownRooms.Add(R);
                }
            }
            ListOutsideDoors.Clear();
            foreach (InteriorLink ActiveLink in Survey.ListLinks)
            {
                if (ActiveLink.Kind == InteriorLink.Kinds.Door && Survey.OutsideRoom >= 0 && ActiveLink.Joins(Survey.OutsideRoom))
                {
                    ListOutsideDoors.Add(ActiveLink);
                }
            }
            EntranceChoice = -1;
            SelectedRoom = -1;
            if (HadSelection)
            {
                int Room = Survey.GetRoomNear(Survey.GetStorey(SelectedPoint.Z), new Vector2(SelectedPoint.X, SelectedPoint.Y), 1);
                if (Room >= 0 && !Survey.ListRooms[Room].Outside)
                {
                    SelectedRoom = Room;
                }
            }
            if (SelectedRoom < 0)
            {
                SelectedRoom = GetFirstProblemRoom();
            }
            SelectRoom(SelectedRoom);
        }

        // The first room a character cannot reach, or the first room when every room is reachable.
        int GetFirstProblemRoom()
        {
            foreach (int Room in ListShownRooms)
            {
                if (Survey.ListRooms[Room].Access != InteriorRoom.Accesses.Reachable)
                {
                    return Room;
                }
            }
            if (ListShownRooms.Count > 0)
            {
                return ListShownRooms[0];
            }
            return -1;
        }

        public void SelectRoom(int Room)
        {
            SelectedRoom = Room;
            ListRoute.Clear();
            if (Room >= 0)
            {
                Survey.GetRoute(Room, ListRoute);
            }
        }

        public void Scroll(int Rows, int VisibleRows)
        {
            FirstRow = Math.Clamp(FirstRow + Rows, 0, Math.Max(0, ListShownRooms.Count - VisibleRows));
        }

        public void ChooseNextEntrance()
        {
            if (ListOutsideDoors.Count == 0)
            {
                EntranceChoice = -1;
                return;
            }
            EntranceChoice = (EntranceChoice + 1) % ListOutsideDoors.Count;
        }

        public bool CanSetEntrance()
        {
            return EntranceChoice >= 0 && House != null && House.Lot != null;
        }

        // Moves the lot entrance to the outside end of the chosen door, as one undo step.
        public string SetEntrance(WorldEditHistory History)
        {
            BuildingZone Lot = House.Lot;
            if (WorldStream.Lots.Find(Lot.Id) != Lot)
            {
                return "The building's lot is no longer on the map.";
            }
            InteriorLink Doorway = ListOutsideDoors[EntranceChoice];
            Vector3 Point = Doorway.GetPointIn(Survey.OutsideRoom);
            LotEdit Change = new LotEdit("lot entrance", Lot);
            Lot.SetDoor(House.OriginX + Point.X, House.OriginY + Point.Y, Doorway.Piece.Position.Z);
            Change.Commit(History);
            return "The entrance of " + Lot.Name + " moved to " + InteriorSurvey.GetPieceName(Doorway.Piece) + ".";
        }

        // Roles are saved in the structure index, which only lot buildings have.
        public bool CanSetRole()
        {
            return SelectedRoom >= 0 && House.Lot != null;
        }

        // Steps the selected room through Auto, the role its furniture suggests, then each role in turn. One undo step.
        public string ChangeRole(int Step, WorldEditHistory History)
        {
            InteriorRoom Target = Survey.ListRooms[SelectedRoom];
            int Options = RoomRoleMark.ListRoleOrder.Count + 1;
            int Choice = 0;
            if (Target.HasSetRole)
            {
                Choice = RoomRoleMark.ListRoleOrder.IndexOf(Target.Role) + 1;
            }
            Choice = ((Choice + Step) % Options + Options) % Options;

            List<RoomRoleMark> ListMarks = new List<RoomRoleMark>();
            foreach (RoomRoleMark ActiveMark in House.ListRoomRoles)
            {
                if (Survey.GetMarkedRoom(ActiveMark) != SelectedRoom)
                {
                    ListMarks.Add(ActiveMark);
                }
            }
            string Message = Target.Name + " is named from its furniture again.";
            if (Choice > 0)
            {
                RoomRoleMark.Roles Role = RoomRoleMark.ListRoleOrder[Choice - 1];
                ListMarks.Add(new RoomRoleMark(Target.Center, Role));
                Message = Target.Name + " is now a " + RoomRoleMark.GetRoleName(Role).ToLowerInvariant() + ".";
            }
            RoomRoleEdit Change = new RoomRoleEdit(House, ListMarks);
            Change.Switch();
            History.Add(Change);
            return Message;
        }

        public string GetRoleLabel()
        {
            if (SelectedRoom < 0)
            {
                return "Role";
            }
            InteriorRoom Target = Survey.ListRooms[SelectedRoom];
            if (Target.HasSetRole)
            {
                return "Role: " + RoomRoleMark.GetRoleName(Target.Role);
            }
            return "Role: auto (" + RoomRoleMark.GetRoleName(Target.Role) + ")";
        }

        public string GetRoomLabel(int Room)
        {
            InteriorRoom ShownRoom = Survey.ListRooms[Room];
            string Label = InteriorSurvey.GetFloorName(ShownRoom.Storey) + " / " + ShownRoom.Name;
            if (ShownRoom.Access == InteriorRoom.Accesses.Blocked)
            {
                return Label + " - blocked";
            }
            if (ShownRoom.Access == InteriorRoom.Accesses.Disconnected)
            {
                return Label + " - disconnected";
            }
            return Label;
        }

        public string GetSummary()
        {
            string Summary = ListShownRooms.Count + " rooms on " + Survey.ListStoreys.Count + " floors";
            int Blocked = Survey.GetCount(InteriorRoom.Accesses.Blocked);
            int Disconnected = Survey.GetCount(InteriorRoom.Accesses.Disconnected);
            if (Blocked > 0)
            {
                Summary += ", " + Blocked + " blocked";
            }
            if (Disconnected > 0)
            {
                Summary += ", " + Disconnected + " disconnected";
            }
            return Summary;
        }

        string GetEntranceName()
        {
            if (!Survey.HasEntrance)
            {
                return "No entrance set";
            }
            if (Survey.Lot.Public)
            {
                return "Public entrance";
            }
            return "Private entrance";
        }

        public string GetEntranceLabel()
        {
            string Label = GetEntranceName();
            if (Survey.HasEntrance && Survey.StartRoom >= 0)
            {
                Label += ", opens on " + Survey.ListRooms[Survey.StartRoom].Name;
            }
            else if (Survey.HasEntrance)
            {
                Label += ", away from every room";
            }
            return Label + ", " + ListOutsideDoors.Count + " outside doors";
        }

        public string GetEntranceChoiceLabel()
        {
            if (EntranceChoice < 0)
            {
                return "Pick outside door";
            }
            return "Door " + (EntranceChoice + 1) + " of " + ListOutsideDoors.Count;
        }

        // The way to the selected room in words, or what keeps a character out of it.
        public string GetRouteText()
        {
            if (SelectedRoom < 0)
            {
                return "No room found. Walls and floors make rooms; doorways, stairs and ladders join them.";
            }
            InteriorRoom Target = Survey.ListRooms[SelectedRoom];
            if (Target.Access == InteriorRoom.Accesses.Disconnected)
            {
                return "No doorway, stairs or ladder leads to " + Target.Name + " from the " + GetStartName() + ".";
            }
            string Text = GetStartName();
            int Room = Survey.StartRoom;
            foreach (InteriorLink Step in ListRoute)
            {
                Room = Step.GetOtherRoom(Room);
                Text += " > " + GetLinkName(Step, Room) + " > " + Survey.ListRooms[Room].Name;
            }
            if (ListRoute.Count == 0)
            {
                Text += ", already in " + Target.Name;
            }
            if (Target.Access == InteriorRoom.Accesses.Blocked)
            {
                Text += ". Blocked by " + InteriorSurvey.GetPieceName(Target.Blocker) + ".";
            }
            return Text;
        }

        string GetStartName()
        {
            if (Survey.HasEntrance)
            {
                return GetEntranceName().ToLowerInvariant();
            }
            return "outside";
        }

        string GetLinkName(InteriorLink Step, int Arrival)
        {
            switch (Step.Kind)
            {
                case InteriorLink.Kinds.Stairs:
                    return "stairs to " + InteriorSurvey.GetFloorName(Survey.ListRooms[Arrival].Storey);

                case InteriorLink.Kinds.Ladder:
                    return "ladder to " + InteriorSurvey.GetFloorName(Survey.ListRooms[Arrival].Storey);

                default:
                    return "door";
            }
        }

        Vector3 ToRender(Vector3 Local)
        {
            return new Vector3(Convert.ToSingle(House.OriginX + Local.X), Local.Z, Convert.ToSingle(House.OriginY + Local.Y));
        }

        static Color GetAccessColor(InteriorRoom.Accesses Access)
        {
            switch (Access)
            {
                case InteriorRoom.Accesses.Blocked:
                    return Color.Orange;

                case InteriorRoom.Accesses.Disconnected:
                    return Color.Red;

                default:
                    return Color.LimeGreen;
            }
        }

        public void Draw(CustomSpriteBatch Batch, EditorRing Ring)
        {
            if (Survey == null)
            {
                return;
            }
            DrawFootprint(Batch, Ring);
            if (ShowsPeople)
            {
                People.Draw(Batch, Ring, SelectedPersonId);
                return;
            }
            foreach (int Room in ListShownRooms)
            {
                Color Ink = GetAccessColor(Survey.ListRooms[Room].Access);
                if (Room == SelectedRoom)
                {
                    Ink = Color.White;
                }
                DrawRoomEdges(Batch, Ring, Survey.ListRooms[Room], Ink);
            }
            DrawLinks(Batch, Ring);
            DrawRoute(Batch, Ring);
            foreach (int Room in ListShownRooms)
            {
                InteriorRoom ShownRoom = Survey.ListRooms[Room];
                Ring.DrawLabel(Batch, ToRender(ShownRoom.Center + Vector3.UnitZ * 8f), ShownRoom.Name, GetAccessColor(ShownRoom.Access));
            }
            if (Survey.HasEntrance)
            {
                Ring.Draw(Batch, ToRender(Survey.Entrance), PhysicsManager.CharacterRadius * 1.5f, Color.Aquamarine);
                Ring.DrawLabel(Batch, ToRender(Survey.Entrance + Vector3.UnitZ * 16f), GetEntranceName(), Color.Aquamarine);
            }
            if (EntranceChoice >= 0)
            {
                Vector3 Point = ListOutsideDoors[EntranceChoice].GetPointIn(Survey.OutsideRoom);
                Ring.Draw(Batch, ToRender(Point), PhysicsManager.CharacterRadius * 2f, Color.White);
                Ring.DrawLabel(Batch, ToRender(Point + Vector3.UnitZ * 16f), "New entrance", Color.White);
            }
        }

        void DrawFootprint(CustomSpriteBatch Batch, EditorRing Ring)
        {
            BuildingZone Lot = Survey.Lot;
            if (Lot == null)
            {
                return;
            }
            float Height = Lot.Level + 2f;
            foreach (LotRect Shape in Lot.Rects)
            {
                Matrix Turn = Matrix.CreateRotationZ(Shape.Angle);
                for (int C = 0; C < 4; C++)
                {
                    Ring.DrawSegment(Batch, GetLotCorner(Lot, Shape, Turn, C, Height), GetLotCorner(Lot, Shape, Turn, (C + 1) % 4, Height), Color.Khaki);
                }
            }
        }

        static Vector3 GetLotCorner(BuildingZone Lot, LotRect Shape, Matrix Turn, int Corner, float Height)
        {
            Vector2 Offset = Shape.Half;
            if (Corner == 0 || Corner == 3)
            {
                Offset.X = -Offset.X;
            }
            if (Corner < 2)
            {
                Offset.Y = -Offset.Y;
            }
            Vector2 Local = Shape.Center + Vector2.Transform(Offset, Turn);
            return new Vector3(Convert.ToSingle(Lot.OriginX + Local.X), Height, Convert.ToSingle(Lot.OriginY + Local.Y));
        }

        // The outline of the room's cells, drawn a little above its floor.
        void DrawRoomEdges(CustomSpriteBatch Batch, EditorRing Ring, InteriorRoom Room, Color Ink)
        {
            InteriorStorey Grid = Survey.ListStoreys[Room.Storey];
            int Columns = Survey.Columns;
            float Half = Survey.Tile * .5f;
            float Height = Grid.Surface + 4f;
            int RoomIndex = Grid.ArrayRoomByCell[Room.ListCells[0]];
            foreach (int RoomCell in Room.ListCells)
            {
                Vector2 Center = Survey.GetCellCenter(RoomCell);
                int Column = RoomCell % Columns;
                int Row = RoomCell / Columns;
                Vector3 BackLeft = new Vector3(Center.X - Half, Center.Y - Half, Height);
                Vector3 BackRight = new Vector3(Center.X + Half, Center.Y - Half, Height);
                Vector3 FrontLeft = new Vector3(Center.X - Half, Center.Y + Half, Height);
                Vector3 FrontRight = new Vector3(Center.X + Half, Center.Y + Half, Height);
                if (Column == 0 || Grid.ArrayRoomByCell[RoomCell - 1] != RoomIndex)
                {
                    Ring.DrawSegment(Batch, ToRender(BackLeft), ToRender(FrontLeft), Ink);
                }
                if (Column == Columns - 1 || Grid.ArrayRoomByCell[RoomCell + 1] != RoomIndex)
                {
                    Ring.DrawSegment(Batch, ToRender(BackRight), ToRender(FrontRight), Ink);
                }
                if (Row == 0 || Grid.ArrayRoomByCell[RoomCell - Columns] != RoomIndex)
                {
                    Ring.DrawSegment(Batch, ToRender(BackLeft), ToRender(BackRight), Ink);
                }
                if (Row == Survey.Rows - 1 || Grid.ArrayRoomByCell[RoomCell + Columns] != RoomIndex)
                {
                    Ring.DrawSegment(Batch, ToRender(FrontLeft), ToRender(FrontRight), Ink);
                }
            }
        }

        // Doorways as rings, stairs and ladders as lines between their ends, in red when a prop blocks them.
        void DrawLinks(CustomSpriteBatch Batch, EditorRing Ring)
        {
            foreach (InteriorLink ActiveLink in Survey.ListLinks)
            {
                Color Ink = Color.DeepSkyBlue;
                if (ActiveLink.Kind != InteriorLink.Kinds.Door)
                {
                    Ink = Color.Gold;
                }
                if (ActiveLink.IsBlocked())
                {
                    Ink = Color.Red;
                }
                Vector3 Middle = (ActiveLink.FirstPoint + ActiveLink.SecondPoint) * .5f;
                if (ActiveLink.Kind == InteriorLink.Kinds.Door)
                {
                    Ring.Draw(Batch, ToRender(Middle), 6f, Ink);
                }
                else
                {
                    Ring.DrawSegment(Batch, ToRender(ActiveLink.FirstPoint), ToRender(ActiveLink.SecondPoint), Ink);
                    int Top = Math.Max(Survey.ListRooms[ActiveLink.FirstRoom].Storey, Survey.ListRooms[ActiveLink.SecondRoom].Storey);
                    string Kind = "Stairs";
                    if (ActiveLink.Kind == InteriorLink.Kinds.Ladder)
                    {
                        Kind = "Ladder";
                    }
                    Ring.DrawLabel(Batch, ToRender(Middle), Kind + " up to " + InteriorSurvey.GetFloorName(Top), Ink);
                }
                if (ActiveLink.IsBlocked())
                {
                    Ring.DrawLabel(Batch, ToRender(Middle + Vector3.UnitZ * 20f), "Blocked by " + InteriorSurvey.GetPieceName(ActiveLink.Blocker), Color.Red);
                }
            }
        }

        // The way from the entrance to the selected room, through each link's two ends.
        void DrawRoute(CustomSpriteBatch Batch, EditorRing Ring)
        {
            if (SelectedRoom < 0 || Survey.StartRoom < 0 || Survey.ListRooms[SelectedRoom].Access == InteriorRoom.Accesses.Disconnected)
            {
                return;
            }
            Vector3 Lift = Vector3.UnitZ * 10f;
            Vector3 Last = Survey.ListRooms[Survey.StartRoom].Center;
            if (Survey.HasEntrance)
            {
                Last = Survey.Entrance;
            }
            int Room = Survey.StartRoom;
            foreach (InteriorLink Step in ListRoute)
            {
                Color Ink = Color.Cyan;
                if (Step.IsBlocked())
                {
                    Ink = Color.Red;
                }
                Vector3 Entry = Step.GetPointIn(Room);
                Room = Step.GetOtherRoom(Room);
                Vector3 Exit = Step.GetPointIn(Room);
                Ring.DrawSegment(Batch, ToRender(Last + Lift), ToRender(Entry + Lift), Color.Cyan);
                Ring.DrawSegment(Batch, ToRender(Entry + Lift), ToRender(Exit + Lift), Ink);
                Last = Exit;
            }
            Ring.DrawSegment(Batch, ToRender(Last + Lift), ToRender(Survey.ListRooms[SelectedRoom].Center + Lift), Color.Cyan);
        }
    }
}
