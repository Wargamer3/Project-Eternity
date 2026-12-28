namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class DungeonOrders
    {
        // Its floors stand in the world. A drawn one stays closed until its drawing is finished.
        static bool EnterDungeon(PlaySession Session, PlayerCharacter Who, string Id, DungeonRun Run, int FloorIndex)
        {
            if (Run.Drawing != null && !DungeonDrawnCheck.IsReady(Run))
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
            return JoinParty(Home, Session, Who, out Id) && EnterDungeon(Session, Who, Id, Run, FloorIndex);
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

        // Goes to the first floor of the dungeon the entrance leads to, with the party.
        public static bool Enter(HouseholdState Home, PlaySession Session, PlayerCharacter Who, MapInfo Area, FurnitureItem Entrance)
        {
            string Id;
            if (!JoinParty(Home, Session, Who, out Id))
            {
                return false;
            }

            DungeonRun Run = Home.Entrances.Open(Entrance, Home, Area);
            if (Run.Floors.Count == 0)
            {
                Run.Wing = Biomes.Wing(Area, Home);
            }

            return EnterDungeon(Session, Who, Id, Run, 0);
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
    }
}
