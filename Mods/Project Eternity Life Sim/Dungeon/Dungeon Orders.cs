using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class DungeonOrders
    {
        // Its floors stand in the world. It stays closed until its drawing is finished.
        static bool EnterDrawnDungeon(PlaySession Session, PlayerCharacter Who, string Id, DungeonRun Run, int FloorIndex)
        {
            if (!DungeonDrawnCheck.IsReady(Run))
            {
                Session.PracticeNote = "This dungeon is still being dug.";
                Who.Logs.AddLog(Session.PracticeNote);
                return false;
            }

            Who.PartyId = Id;
            Session.PartyId = Id;
            Session.PracticeNote = "";
            DungeonVisit.Start(Who.SharedMapContex.RootMapContainer, Session, Run, Run.Visit(FloorIndex));
            return true;
        }

        // Goes straight to a floor of the dungeon, to see what was drawn.
        public static bool VisitDrawnFloor(HouseholdState Home, PlaySession Session, PlayerCharacter Who, DungeonRun Run, int FloorIndex)
        {
            string Id;
            return JoinParty(Home, Session, Who, out Id) && EnterDrawnDungeon(Session, Who, Id, Run, FloorIndex);
        }

        // Whether the character is the session's own in the party. The first one to go starts it.
        static bool JoinParty(HouseholdState Home, PlaySession Session, PlayerCharacter Who, out string Id)
        {
            Id = Who.PartyId;
            if (string.IsNullOrEmpty(Id))
            {
                Id = Who.Name;
            }

            PartyMember Member = Home.Party.Find(Id);
            if (Member == null && !Home.Party.Started)
            {
                Member = Home.Party.Pick(Session.Seat, Id, Who.Name);
                if (Member != null)
                {
                    Member.Body = Who;
                }
            }

            if (Member == null || Member.Body != Who || Member.Seat != Session.Seat || !Member.InParty)
            {
                Session.PracticeNote = "Cannot enter: select your seated party character first.";
                Who.Logs.AddLog(Session.PracticeNote);
                return false;
            }

            return true;
        }

        public static bool Enter(HouseholdState Home, PlaySession Session, PlayerCharacter Who, MapInfo Area, FurnitureItem Stair = null)
        {
            if (Home == null || Session == null || Who == null)
            {
                throw new System.ArgumentException("Dungeon entry requires a household, session and character.");
            }

            string Id;
            if (!JoinParty(Home, Session, Who, out Id))
            {
                return false;
            }

            DungeonRun Run;
            if (Stair != null)
            {
                Run = Home.Entrances.Open(Stair, Home, Area);
            }
            else
            {
                Run = Home.Run();
            }
            if (Run.Floors.Count == 0)
            {
                Run.Wing = Biomes.Wing(Area, Home);
            }

            if (Run.Drawing != null)
            {
                return EnterDrawnDungeon(Session, Who, Id, Run, 0);
            }

            if (!Run.Enter(Id))
            {
                Session.PracticeNote = "Cannot enter the dungeon with this party character.";
                Who.Logs.AddLog(Session.PracticeNote);
                return false;
            }

            Session.EnteredDungeon = Run;
            Who.PartyId = Id;
            Session.PartyId = Id;
            Session.LifeSelection = Who;
            Session.PracticeNote = "";
            Session.InDungeon = true;
            Session.DungeonAimX = Run.CellX[Id];
            Session.DungeonAimY = Run.CellY[Id];
            return true;
        }

        public static void Confirm(NavMapGameManager Manager, PlaySession Session, int X, int Y, Vector2? Position = null)
        {
            if (Manager == null || Session == null || string.IsNullOrEmpty(Session.PartyId))
            {
                return;
            }
        
        
            DungeonRun Run = Manager.Home.RunFor(Session);
            int FloorIndex;
            if (!Run.FloorOf.TryGetValue(Session.PartyId, out FloorIndex))
            {
                return;
            }
        
        
            DungeonFloor Floor = Run.Visit(FloorIndex);
            DungeonCell Cell;
            if (Floor == null)
            {
                Cell = null;
            }
            else
            {
                Cell = Floor.At(X, Y);
            }
            if (Cell == null)
            {
                return;
            }
        
        
            DungeonObject Chest = Floor.Objects.Find(O => O.X == X && O.Y == Y);
            if (Chest != null)
            {
                PlayerCharacter SelectedCharacter;

                PartyMember SelectedPartyMember = Run.Party.Find(Session.PartyId);

                if (SelectedPartyMember != null)
                {
                    SelectedCharacter = SelectedPartyMember.Body;
                }
                else
                {
                    SelectedCharacter = null;
                }
                if ((SelectedCharacter == null || SelectedCharacter.DungeonMind == null) || SelectedCharacter.Combat.Incapacitated)
                {
                    return;
                }
        
                int[] ArrayDX =
                { 0, 1, 0, -1 }, ArrayDY =
                { -1, 0, 1, 0 };
                Vector3? Goal = null;
                float Best = float.MaxValue;
                for (int D = 0; D < 4; D++)
                {
                    DungeonCell Near = Floor.At(X + ArrayDX[D], Y + ArrayDY[D]);
                    if ((Near == null || Near.Walkable() != true) || DungeonObjects.Occupied(Floor, Near) || Near.Height != Cell.Height)
                    {
                        continue;
                    }
        
                    Vector3 At = new Vector3((Near.X + 0.5f) * DungeonView.Cell, (Near.Y + 0.5f) * DungeonView.Cell, Near.Height * DungeonView.Rise);
                    At.Z = DungeonRun.GroundAt(Floor, At.X, At.Y);
                    float Distance = Vector3.DistanceSquared(At, SelectedCharacter.Position);
                    if (Distance < Best && Floor.Reaches((int)(SelectedCharacter.Position.X / DungeonView.Cell), (int)(SelectedCharacter.Position.Y / DungeonView.Cell), Near.X, Near.Y))
                    {
                        Best = Distance;
                        Goal = At;
                    }
                }
        
                if (Goal.HasValue)
                {
                    SelectedCharacter.Orders.GiveOrder("Open chest", new System.Collections.Generic.List<AutomatedAction> { new DungeonChestStep(SelectedCharacter, Goal.Value, Chest, Session, Manager.Home, Floor.Index) });
                }
                else
                {
                    Session.PracticeNote = "Cannot reach that chest.";
                }
        
                return;
            }
        
            DungeonSpawn Spawn = SpawnAt(Floor, X, Y);
            if (Spawn != null && Spawn.Kind == DungeonPersonKind.Monster && Spawn.HP > 0)
            {
                Strike(Run, Session.PartyId, Spawn);
                return;
            }
        
        
            if (Spawn != null && Spawn.Kind == DungeonPersonKind.Captive)
            {
                PartyMember Saver = Run.Party.Find(Session.PartyId);
                bool SentHome;
                PlayerCharacter SelectedSaver;

                if (Saver == null)
                {
                    SelectedSaver = null;
                }
                else
                {
                    SelectedSaver = Saver.Body;
                }

                Rescue.Free(Run.Party, Spawn, SelectedSaver, out SentHome);
                return;
            }
        
        
            if (Spawn != null && Spawn.Kind == DungeonPersonKind.Explorer && Spawn.Body != null)
            {
                PartyMember Saver = Run.Party.Find(Session.PartyId);
                if (Saver != null && Saver.Body != null)
                {
                    Social.Talk(Saver.Body.RelationshipWith(Spawn.Body), 15f);
                }
        
        
                return;
            }
        
        
            if (Cell.Role == DungeonRole.StairUp || Cell.Role == DungeonRole.StairDown)
            {
                Walk(Run, Session.PartyId, X, Y, Session);
                return;
            }
        
        
            Walk(Run, Session.PartyId, X, Y, null, Position);
        }

        public static bool Walk(DungeonRun Run, string Id, int X, int Y, PlaySession StairSession = null, Vector2? Position = null)
        {
            PartyMember Member = Run.Party.Find(Id);
            if ((Member == null || Member.Body == null))
            {
                throw new System.InvalidOperationException("Dungeon movement requires an existing party character.");
            }
            if (Member.Body.DungeonMind == null || Member.Body.Combat.Incapacitated)
            {
                Member.Body.Logs.AddLog("Cannot move: character is incapacitated or has not joined an active dungeon floor.");
                return false;
            }

            DungeonFloor Floor = Member.Body.DungeonMind.Floor;
            DungeonCell SelectedDungeonCell = Floor.At(X, Y);

            bool? Walkable2 = null;

            if (SelectedDungeonCell != null)
            {
                Walkable2 = SelectedDungeonCell.Walkable();
            }

            if (Walkable2 != true || DungeonObjects.Occupied(Floor, Floor.At(X, Y)))
            {
                Member.Body.Logs.AddLog("Dungeon destination is not walkable.");
                return false;
            }

            Vector2 Goal;

            if (Position != null)
            {
                Goal = Position.Value;
            }
            else
            {
                Goal = new Vector2((X + 0.5f) * DungeonView.Cell, (Y + 0.5f) * DungeonView.Cell);
            }
            if (!float.IsFinite(Goal.X) || !float.IsFinite(Goal.Y) || (int)System.Math.Floor(Goal.X / DungeonView.Cell) != X || (int)System.Math.Floor(Goal.Y / DungeonView.Cell) != Y)
            {
                throw new System.ArgumentException("Dungeon destination must lie inside its selected cell.");
            }
            Member.Body.Orders.GiveOrder("Dungeon Move", new System.Collections.Generic.List<AutomatedAction>
            {
                new DungeonWalkStep(Member.Body, new Vector3(Goal.X, Goal.Y, DungeonRun.GroundAt(Floor, Goal.X, Goal.Y)), StairSession)
            });
            return true;
        }

        public static void Step(NavMapGameManager Manager, PlaySession Session, float DX, float DY, float Seconds, bool Attack, bool Interact, PlayerCharacter Who, float Strength, bool Jump,
            bool HoldFacing = false, float FacingYaw = 0f)
        {
            if (Manager == null || Session == null || string.IsNullOrEmpty(Session.PartyId))
            {
                return;
            }

            DungeonRun Run = Manager.Home.RunFor(Session);
            if ((DX != 0f || DY != 0f || Jump) && Who != null)
            {
                AIObjective CurrentObjective = Who.Orders.TopObjective();
                if (CurrentObjective != null && (CurrentObjective.GoalName == "Dungeon Move" || CurrentObjective.GoalName == "Open chest"))
                {
                    Who.Orders.PopTopObjective();
                }
            }
            Run.Stride(Session.PartyId, Who, DX, DY, Strength, Seconds, Jump, float.PositiveInfinity, HoldFacing, FacingYaw);
            int FloorIndex;
            int X;
            int Y;
            if (!Run.FloorOf.TryGetValue(Session.PartyId, out FloorIndex) || !Run.CellX.TryGetValue(Session.PartyId, out X) || !Run.CellY.TryGetValue(Session.PartyId, out Y))
            {
                return;
            }

            DungeonFloor Floor = Run.Visit(FloorIndex);
            if (Attack)
            {
                AttackNearest(Run, Session.PartyId);
            }

            if (Interact)
            {
                InteractHere(Run, Session, Manager.Home);
            }
        }

        public static void InteractHere(DungeonRun Run, PlaySession Session, HouseholdState Home = null)
        {
            PlayerCharacter Character;

            PartyMember SelectedPartyMember5 = Run.Party.Find(Session.PartyId);

            if (SelectedPartyMember5 != null)
            {
                Character = SelectedPartyMember5.Body;
            }
            else
            {
                Character = null;
            }
            if (Character == null)
            {
                throw new System.InvalidOperationException("Dungeon interaction requires a party character.");
            }
            if (Character.Combat.Incapacitated)
            {
                Session.PracticeNote = "Cannot interact while incapacitated.";
                Character.Logs.AddLog(Session.PracticeNote);
                return;
            }
            if (!Run.FloorOf.TryGetValue(Session.PartyId, out int FloorIndex) || !Run.CellX.TryGetValue(Session.PartyId, out int X) || !Run.CellY.TryGetValue(Session.PartyId, out int Y))
            {
                throw new System.InvalidOperationException("Dungeon interaction requires a character on a dungeon floor.");
            }
            DungeonFloor Floor = Run.Visit(FloorIndex);
            DungeonCell Cell = Floor.At(X, Y);
            DungeonCell Cell2 = Cell;

            DungeonRole? Role2 = null;

            if (Cell2 != null)
            {
                Role2 = Cell2.Role;
            }

            bool RoleCondition = Role2 == DungeonRole.StairUp;

            if (!RoleCondition)
            {
                DungeonCell Cell3 = Cell;
                DungeonRole? Role3 = null;
                if (Cell3 != null)
                {
                    Role3 = Cell3.Role;
                }
            
                RoleCondition = Role3 == DungeonRole.StairDown;
            }

            if (RoleCondition)
            {
                if (!Run.Climb(Session.PartyId))
                {
                    Session.PracticeNote = "Could not use dungeon stair.";
                    PartyMember SelectedPartyMember2 = Run.Party.Find(Session.PartyId);
                    if (SelectedPartyMember2 != null)
                    {
                        PlayerCharacter Body2 = SelectedPartyMember2.Body;
                        if (Body2 != null)
                        {
                            Body2.Logs.AddLog(Session.PracticeNote);
                        }
                    }
                }
                else
                {
                    Session.PracticeNote = "";
                }
            
                Session.InDungeon = Run.FloorOf.ContainsKey(Session.PartyId);
                return;
            }
            HouseholdState Home2 = Home;

            HouseholdState HomeOrDefault;

            if (Home2 != null)
            {
                HomeOrDefault = Home2;
            }
            else
            {
                HomeOrDefault = LifeSync.Home;
            }

            if (DungeonObjects.Open(Run, Session.PartyId, HomeOrDefault, out string ChestNote))
            {
                Session.PracticeNote = ChestNote;
                Character.Logs.AddLog(ChestNote);
                return;
            }
            DungeonSpawn Spawn = SpawnAt(Floor, X, Y);
            DungeonSpawn Spawn2 = Spawn;

            DungeonPersonKind? Kind2 = null;

            if (Spawn2 != null)
            {
                Kind2 = Spawn2.Kind;
            }

            if (Kind2 == DungeonPersonKind.Captive)
            {
                DungeonParty PartyBeforeSelection = Run.Party;
                PartyMember SelectedPartyMember3 = Run.Party.Find(Session.PartyId);
                PlayerCharacter Body3 = null;
                if (SelectedPartyMember3 != null)
                {
                    Body3 = SelectedPartyMember3.Body;
                }
            
                Rescue.Free(PartyBeforeSelection, Spawn, Body3, out bool SentHome);
                Session.PracticeNote = "";
                return;
            }
            DungeonSpawn Spawn3 = Spawn;

            DungeonPersonKind? Kind3 = null;

            if (Spawn3 != null)
            {
                Kind3 = Spawn3.Kind;
            }

            if (Kind3 == DungeonPersonKind.Explorer && Spawn.Body != null)
            {
                PlayerCharacter SelectedCharacter;
                PartyMember SelectedPartyMember4 = Run.Party.Find(Session.PartyId);
                if (SelectedPartyMember4 != null)
                {
                    SelectedCharacter = SelectedPartyMember4.Body;
                }
                else
                {
                    SelectedCharacter = null;
                }
            
                if (SelectedCharacter != null)
                {
                    Social.Talk(SelectedCharacter.RelationshipWith(Spawn.Body), 15f);
                    Session.PracticeNote = "";
                    return;
                }
            }
            Session.PracticeNote = "Nothing to use here. F attacks; X / Enter uses stairs, chests or people.";
        }

        sealed class DungeonChestStep : LifeSimStep
        {
            readonly Vector3 Goal; readonly DungeonObject Chest; readonly PlaySession Session; readonly HouseholdState Home; readonly int Level;
            public DungeonChestStep(PlayerCharacter Owner, Vector3 Goal, DungeonObject Chest, PlaySession Session, HouseholdState Home, int Level)
                : base("Open chest", Owner, 0)
            {
                this.Goal = Goal;
                this.Chest = Chest;
                this.Session = Session;
                this.Home = Home;
                this.Level = Level;
            }
            public override bool Update(GameTime Time)
            {
                DungeonCharacterMind Mind = Owner.DungeonMind;
                if (Mind == null || Mind.Floor.Index != Level || !Mind.Floor.Objects.Contains(Chest))
                {
                    return false;
                }
            
                if (Mind.WalkOrder(Goal, Time))
                {
                    return true;
                }
            
                if (DungeonObjects.Open(Mind.Run, Session.PartyId, Home, out string Note, Chest))
                {
                    Session.PracticeNote = Note;
                    Owner.Logs.AddLog(Note);
                }
                else
                {
                    Session.PracticeNote = "Cannot reach that chest.";
                }
            
                return false;
            }
            protected override AutomatedAction Copy()
            {
                return new DungeonChestStep(Owner, Goal, Chest, Session, Home, Level);
            }
        }

        sealed class DungeonWalkStep : LifeSimStep
        {
            readonly Vector3 Goal;
            readonly PlaySession StairSession;
            readonly DungeonFloor OrderedFloor;

            public DungeonWalkStep(PlayerCharacter Owner, Vector3 Goal, PlaySession StairSession)
                : base("Dungeon Move", Owner, 0d)
            {
                this.Goal = Goal;
                this.StairSession = StairSession;
                if (Owner.DungeonMind != null)
                {
                    OrderedFloor = Owner.DungeonMind.Floor;
                }
            }

            public override bool Update(GameTime Time)
            {
                DungeonCharacterMind Mind = Owner.DungeonMind;
                if (Mind == null || Mind.Floor != OrderedFloor)
                {
                    return false;
                }
                if (Mind.WalkOrder(Goal, Time))
                {
                    return true;
                }
                if (StairSession != null && Vector2.Distance(new Vector2(Goal.X, Goal.Y), new Vector2(Owner.Position.X, Owner.Position.Y)) <= 2f)
                {
                    if (!Mind.Run.Climb(StairSession.PartyId))
                    {
                        StairSession.PracticeNote = "Could not use dungeon stair.";
                        Owner.Logs.AddLog(StairSession.PracticeNote);
                    }
                    StairSession.InDungeon = Mind.Run.FloorOf.ContainsKey(StairSession.PartyId);
                }
                return false;
            }

            protected override AutomatedAction Copy()
            {
                return new DungeonWalkStep(Owner, Goal, StairSession);
            }
        }

        public static bool Buy(PlaySession Session, BuildingZone Zone)
        {
            if (Session == null)
            {
                return false;
            }

            int Funds = Session.Funds;
            bool Bought = PlotSale.TryBuy(Zone, Session.HouseholdId, ref Funds);
            if (Bought)
            {
                Session.Funds = Funds;
                Biomes.AfterBuy(Session.Home, Zone);
                WorldStream.QueueLotsSave(WorldStream.Lots);
            }

            return Bought;
        }

        public static void WorkHere(PlayerCharacter Who, FurnitureItem Box, HouseholdState Home)
        {
            if (Who == null || Box == null || Home == null || Who.Life.Away.Busy)
            {
                return;
            }

            if (Box.Interaction == "Garden Plot")
            {
                Work.Tend(Who.Life, LifeSkill.Gardening, Home.Pantry);
            }
            else if (Box.Interaction == "Fishing Spot")
            {
                Work.Tend(Who.Life, LifeSkill.Fishing, Home.Pantry);
            }
            else if (Box.Interaction == "Forge")
            {
                Recipe Next = Cookbook.BestSmith(Who.Life, Home.Pantry);
                Recipe Next2 = Next;

                Recipe NextOrDefault;

                if (Next2 != null)
                {
                    NextOrDefault = Next2;
                }
                else
                {
                    NextOrDefault = Cookbook.Blade;
                }

                Work.Craft(Who.Life, NextOrDefault, Home.Pantry, Home.Reserved);
            }
            else if (Box.Interaction == "Alchemy Bench")
            {
                Work.Craft(Who.Life, Cookbook.Tonic, Home.Pantry, Home.Reserved);
            }
        }

        public static void WorkHere(PlayerCharacter Who, GatherNode Node, HouseholdState Home)
        {
            if (Who == null || Node == null || Home == null || Who.Life.Away.Busy || Node.Skill != LifeSkill.Mining)
            {
                return;
            }

            Gather.Take(Who.Life, Node, Home, Who.SimHour);
        }

        public static void SendAway(PlayerCharacter Who, LifeSkill Skill, HouseholdState Home, double Now)
        {
            if (Who == null || Home == null)
            {
                return;
            }

            if (Work.StartAway(Who.Life, Skill, Now))
            {
                Home.Track(Who.Life);
            }
        }

        public static void AttackNearest(DungeonRun Run, string Id)
        {
            Strike(Run, Id, Run.VisibleFoe(Id));
        }

        static void Strike(DungeonRun Run, string Id, DungeonSpawn Foe)
        {
            PartyMember Who = Run.Party.Find(Id);
            if (Who == null || Who.Body == null || Foe == null || Foe.Body == null)
            {
                return;
            }

            Run.OrderStrike(Id, Foe);
        }

        static DungeonSpawn SpawnAt(DungeonFloor Floor, int X, int Y)
        {
            if (Floor == null)
            {
                return null;
            }

            for (int S = 0; S < Floor.Spawns.Count; S++)
            {
                DungeonSpawn Spawn = Floor.Spawns[S];
                if (Spawn.X == X && Spawn.Y == Y)
                {
                    return Spawn;
                }
            }

            return null;
        }
    }
}
