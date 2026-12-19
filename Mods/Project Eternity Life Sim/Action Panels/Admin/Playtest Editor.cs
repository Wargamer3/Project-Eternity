using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class PlaytestEditor
    {
        internal enum Commands { Select, AddWalk, AddOrder, AddSit, AddDrink, Up, Down, Remove, AnySeat, FloorSeat, PickSeat, PickTarget, FloorDown, FloorUp, ScrollUp, ScrollDown, Save, Cancel }
        internal readonly List<PlaytestStep> ListSteps;
        internal SavedNpcPlaytest Test;
        internal readonly List<PlaytestStart> ListPartners;
        internal readonly List<PlaytestStart> ListPeople;
        internal bool Roster;
        internal int FirstPerson;
        internal PlaytestStart PendingPerson;
        internal int Selected, First;
        internal bool Picking;
        internal string Message;
        // The hour and weather being edited, saved to the test with its steps.
        public float StartHour;
        public int WeatherPreset;

        internal PlaytestEditor()
        {
            ListSteps = new List<PlaytestStep>();
            ListPartners = new List<PlaytestStart>();
            ListPeople = new List<PlaytestStart>();
        }

        internal PlaytestStep Current
        {
            get
            {
                if (Selected >= 0 && Selected < ListSteps.Count)
                {
                    return ListSteps[Selected];
                }
                return null;
            }
        }

        internal void Open(SavedNpcPlaytest Saved)
        {
            Test = Saved;
            Roster = false;
            PendingPerson = null;
            ListPartners.Clear();
            ListPartners.AddRange(Saved.ListPartners);
            ListSteps.Clear();
            foreach (PlaytestStep Step in Saved.ListSteps)
            {
                ListSteps.Add(Step.Copy());
            }
            Selected = 0;
            First = 0;
            Picking = false;
            Message = "";
            StartHour = Saved.StartHour;
            WeatherPreset = Saved.WeatherPreset;
        }

        // Moves the start hour by whole hours, around the clock.
        public void ChangeHour(int Step)
        {
            float Day = 24f;
            if (WorldStream.Slot != null && WorldStream.Slot.HoursInDay > 0f)
            {
                Day = WorldStream.Slot.HoursInDay;
            }
            StartHour = ((StartHour + Step) % Day + Day) % Day;
        }

        // Steps through the world's weather, then each preset.
        public void ChangeWeather(int Step)
        {
            int Options = WorldWeather.ArrayNames.Length + 1;
            WeatherPreset = ((WeatherPreset + 1 + Step) % Options + Options) % Options - 1;
        }

        internal void OpenRoster()
        {
            Picking = false;
            Roster = true;
            PendingPerson = null;
            Message = "";
            FirstPerson = 0;
            ListPeople.Clear();
            ListPeople.AddRange(ListPartners);
            HashSet<string> Seen = new HashSet<string> { Test.PersonKey };
            foreach (PlaytestStart Member in ListPartners)
            {
                Seen.Add(Member.PersonKey);
            }
            foreach (MapInfo Loaded in WorldStream.ByCoord.Values)
            {
                foreach (PlayerCharacter Person in Loaded.People)
                {
                    string Key = PlaytestStart.Key(Person);
                    if (Key.Length > 0 && TownLife.CanPlace(Person) && Seen.Add(Key))
                    {
                        ListPeople.Add(new PlaytestStart { PersonKey = Key, PersonName = Person.Name });
                    }
                }
            }
            if (TownLife.Book != null)
            {
                foreach (TownPerson Resident in TownLife.Book.People)
                {
                    string Key = "town/" + Resident.Id;
                    if (Resident.Playable && !Resident.Traveling && Seen.Add(Key))
                    {
                        ListPeople.Add(new PlaytestStart { PersonKey = Key, PersonName = Resident.Name });
                    }
                }
            }
            ListPeople.Sort(ComparePeople);
        }

        static int ComparePeople(PlaytestStart Left, PlaytestStart Right)
        {
            return string.Compare(Left.PersonName, Right.PersonName, StringComparison.OrdinalIgnoreCase);
        }

        internal void ChoosePerson(int Index)
        {
            PlaytestStart Member = ListPeople[Index];
            PendingPerson = null;
            Message = "";
            if (!ListPartners.Remove(Member))
            {
                PendingPerson = Member;
            }
        }

        internal static string StandingRoom(ChunkSurfaceHit Hit)
        {
            if (Hit.Chunk == null || Hit.Furniture != null || Hit.ScatterIndex.HasValue || Hit.Normal.Y < .7f)
            {
                return "Pick a walkable starting point.";
            }
            Vector3 Feet = CursorGround.From(Hit.LocalPosition);
            List<BoxVolume> ListSolids = new List<BoxVolume>();
            float Radius = PhysicsManager.CharacterRadius;
            StructureWorld.SolidsWithin(Hit.Chunk, Feet.X - Radius, Feet.Y - Radius, Feet.X + Radius, Feet.Y + Radius, ListSolids);
            if (!SeatMotion.RoomToStand(Feet, ListSolids))
            {
                return "There is no standing room here.";
            }
            return "";
        }

        internal void SetStart(ChunkSurfaceHit Hit)
        {
            Message = StandingRoom(Hit);
            Vector3 Feet = CursorGround.From(Hit.LocalPosition);
            if (Message.Length > 0)
            {
                return;
            }
            // Copy the row so positioning a previously removed NPC cannot mutate the saved test before Save.
            PlaytestStart Partner = new PlaytestStart { PersonName = PendingPerson.PersonName, PersonKey = PendingPerson.PersonKey,
                StartX = Hit.Chunk.ChunkX, StartZ = Hit.Chunk.ChunkZ, Feet = Feet };
            ListPartners.Add(Partner);
            ListPeople[ListPeople.IndexOf(PendingPerson)] = Partner;
            PendingPerson = null;
            Message = "";
        }

        internal void Close()
        {
            Test = null;
            Roster = false;
            PendingPerson = null;
            ListSteps.Clear();
            Picking = false;
            Message = "";
        }

        internal string Hint()
        {
            if (Message.Length > 0)
            {
                return Message;
            }
            if (Picking && Current != null)
            {
                switch (Current.Kind)
                {
                    case PlaytestStep.Kinds.Walk:
                        return "Click the ground, floor or landing the NPC should walk to.";

                    case PlaytestStep.Kinds.Order:
                        return "Click the bar counter where the NPC should order.";

                    default:
                        return "Click the exact chair or bench in the world. Change the view floor to see upstairs.";
                }
            }
            return PlaytestStep.Validate(ListSteps);
        }

        internal void Edit(Commands Command, int Value, int ViewFloor)
        {
            Message = "";
            PlaytestStep Step = Current;
            if (Command == Commands.ScrollUp || Command == Commands.ScrollDown)
            {
                First = Math.Clamp(First + Value, 0, Math.Max(0, ListSteps.Count - 1));
                return;
            }
            Picking = false;
            switch (Command)
            {
                case Commands.Select:
                    Selected = Value;
                    break;

                case Commands.AddWalk:
                    Add(new PlaytestStep { Kind = PlaytestStep.Kinds.Walk });
                    Picking = true;
                    break;

                case Commands.AddOrder:
                    PlaytestStop Bar = null;
                    if (Test.Goal.Role == SceneRoute.AleGoal)
                    {
                        Bar = Test.Goal;
                    }
                    Add(new PlaytestStep { Kind = PlaytestStep.Kinds.Order, Target = Bar });
                    Picking = Bar == null;
                    break;

                case Commands.AddSit:
                    Add(new PlaytestStep { Kind = PlaytestStep.Kinds.Sit });
                    break;

                case Commands.AddDrink:
                    Add(new PlaytestStep { Kind = PlaytestStep.Kinds.Drink });
                    break;

                case Commands.Remove:
                    if (Step != null)
                    {
                        ListSteps.RemoveAt(Selected);
                        Selected = Math.Min(Selected, ListSteps.Count - 1);
                    }
                    break;

                case Commands.Up:
                case Commands.Down:
                    int Next = Selected + Value;
                    if (Step != null && Next >= 0 && Next < ListSteps.Count)
                    {
                        ListSteps.RemoveAt(Selected);
                        ListSteps.Insert(Next, Step);
                        Selected = Next;
                    }
                    break;

                case Commands.AnySeat:
                case Commands.FloorSeat:
                case Commands.PickSeat:
                    if (Step != null && Step.Kind == PlaytestStep.Kinds.Sit)
                    {
                        if (Command == Commands.PickSeat)
                        {
                            Step.Seat = PlaytestStep.Seats.Chair;
                            Picking = true;
                        }
                        else
                        {
                            Step.Seat = PlaytestStep.Seats.Any;
                            if (Command == Commands.FloorSeat)
                            {
                                Step.Seat = PlaytestStep.Seats.Floor;
                                Step.Floor = ViewFloor;
                            }
                            Step.Target = null;
                            Step.Picked = null;
                            Step.PickedMap = null;
                        }
                    }
                    break;

                case Commands.FloorUp:
                case Commands.FloorDown:
                    if (Step != null && Step.Seat == PlaytestStep.Seats.Floor)
                    {
                        Step.Floor = BuildFloor.Shift(Step.Floor, Value);
                    }
                    break;

                case Commands.PickTarget:
                    Picking = Step != null;
                    break;
            }
        }

        void Add(PlaytestStep Step)
        {
            Selected = Math.Clamp(Selected + 1, 0, ListSteps.Count);
            ListSteps.Insert(Selected, Step);
        }

        internal void Pick(ChunkSurfaceHit Hit)
        {
            PlaytestStep Step = Current;
            if (!Picking || Step == null || Hit.Chunk == null)
            {
                return;
            }
            if (Step.Kind == PlaytestStep.Kinds.Walk)
            {
                if (Hit.Normal.Y < .5f || Hit.Furniture != null)
                {
                    Message = "Pick a walkable surface.";
                    return;
                }
                Step.Target = new PlaytestStop { Role = "Walk", Label = "Point", House = -1, ChunkX = Hit.Chunk.ChunkX, ChunkZ = Hit.Chunk.ChunkZ,
                    Position = CursorGround.From(Hit.LocalPosition), First = CursorGround.From(Hit.WorldPosition) };
                Step.Floor = ActionPanelLifeCursor.FloorUnder(Hit.Chunk, Step.Target.Position);
            }
            else
            {
                FurnitureItem Piece = Hit.Furniture;
                bool Chair = Step.Kind == PlaytestStep.Kinds.Sit;
                if (Piece == null || (Chair && !FurnitureUse.IsSeat(Piece)) || (!Chair && !TavernLife.ServesDrinks(Piece.Interaction)))
                {
                    Message = "Pick a serving counter.";
                    if (Chair)
                    {
                        Message = "Pick a chair or bench.";
                    }
                    return;
                }
                Step.Picked = Piece;
                Step.PickedMap = Hit.Chunk;
                Step.Floor = Piece.Floor;
                Step.Target = PlaytestStop.From(Step.Kind.ToString(), Piece, Hit.Chunk, CursorGround.From(Hit.WorldPosition));
            }
            Message = "";
            Picking = false;
        }

        internal bool Save()
        {
            Message = PlaytestStep.Validate(ListSteps);
            if (Message.Length > 0)
            {
                return false;
            }
            foreach (PlaytestStep Step in ListSteps)
            {
                if (Step.Picked != null && !LifeKnowledge.FurniturePresent(Step.PickedMap, Step.Picked))
                {
                    Message = "A picked piece was removed. Pick its replacement before saving.";
                    return false;
                }
            }
            List<PlaytestStep> Saved = new List<PlaytestStep>();
            foreach (PlaytestStep Step in ListSteps)
            {
                if (Step.Picked != null)
                {
                    Step.Target.BindFurniture(Step.Picked, Step.PickedMap);
                }
                Saved.Add(Step.Copy());
            }
            List<PlaytestStep> Previous = Test.ListSteps;
            List<PlaytestStart> PreviousPartners = Test.ListPartners;
            float PreviousHour = Test.StartHour;
            int PreviousWeather = Test.WeatherPreset;
            Test.ListPartners = new List<PlaytestStart>(ListPartners);
            Test.ListSteps = Saved;
            Test.StartHour = StartHour;
            Test.WeatherPreset = WeatherPreset;
            Message = WorldStream.SaveWorld();
            if (!string.IsNullOrEmpty(Message))
            {
                Test.ListPartners = PreviousPartners;
                Test.ListSteps = Previous;
                Test.StartHour = PreviousHour;
                Test.WeatherPreset = PreviousWeather;
                return false;
            }
            return true;
        }
    }
}
