using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// What Dark Cloud 2 has in its program about its villages, and not in a file: how it tells that a condition of geo1.cfg is met (AnalyzeSharlot,
    /// AnalyzeStera, AnalyzeBenietio, AnalyzeHeim and AnalyzeMoonFlower), and who accepts which house (CheckLiveChara, MakeNPCList).
    /// </summary>
    public static class DarkCloud2VillageRules
    {
        /// <summary>
        /// The townspeople, by their numbers in npc1.cfg.
        /// </summary>
        private const int Cedric = 1;
        private const int Borneo = 2;
        private const int Gordon = 3;
        private const int Donny = 4;
        private const int Parn = 5;
        private const int DoctorDell = 6;
        private const int Ferdinand = 7;
        private const int Claire = 8;
        private const int Pau = 9;
        private const int Stewart = 10;
        private const int Adel = 11;
        private const int Polly = 12;
        private const int Erik = 13;
        private const int Blinkhorn = 14;
        private const int Milane = 15;
        private const int Gerald = 16;
        private const int MayorNeed = 17;
        private const int Bruno = 18;
        private const int Rufio = 19;
        private const int Fabio = 20;
        private const int Olivie = 21;
        private const int Julia = 22;
        private const int Mina = 23;
        private const int Corinne = 24;
        private const int GrannyRosa = 25;

        /// <summary>
        /// The chapter from which Borneo and Erik leave the train to others.
        /// </summary>
        private const int TrainCrewChapter = 5;

        /// <summary>
        /// Gives a file that is the game's own the rules of every condition and the residents.
        /// </summary>
        public static void Fill(VillageConditionFile Conditions)
        {
            SetRules(Conditions.GetFuture(VillagePlace.SindainNumber), GetSindainRules());
            SetRules(Conditions.GetFuture(VillagePlace.BalanceValleyNumber), GetBalanceValleyRules());
            SetRules(Conditions.GetFuture(VillagePlace.VeniccioNumber), GetVeniccioRules());
            SetRules(Conditions.GetFuture(VillagePlace.HeimRadaNumber), GetHeimRadaRules());
            SetRules(Conditions.GetFuture(VillagePlace.MoonPalaceNumber), GetMoonPalaceRules());
            AddResidents(Conditions);
        }

        private static void SetRules(VillageFuture Future, List<VillageRule> ListRule)
        {
            for (int R = 0; R < ListRule.Count; ++R)
            {
                Future.ListCondition[R].Rule = ListRule[R];
            }
        }

        private static VillageResident AddResident(VillageConditionFile Conditions, int Number, VillageResident.HouseInsides HouseInside, int FirstChapter)
        {
            VillageResident NewResident = new VillageResident(Number, HouseInside, FirstChapter);
            Conditions.ListResident.Add(NewResident);
            return NewResident;
        }

        private static List<VillageRule> GetSindainRules()
        {
            List<VillageRule> ListRule = new List<VillageRule>();
            ListRule.Add(new VillageRule(VillageRule.Kinds.Parts, new int[] { 15, VillagePart.River }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.PartBetween, new int[] { VillagePart.NoseTree, VillagePart.FirstEyeTree, VillagePart.SecondEyeTree, 800, 100 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.RiverNearParts, new int[] { 15, 350, VillagePart.FirstEyeTree, 6, VillagePart.SecondEyeTree, 6, VillagePart.NoseTree, 4 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 2 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 0 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, Gordon }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 3 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 30 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, Adel }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, Polly }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, Milane }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.PartType, new int[] { 10, VillagePart.TypeTree }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 7 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, VillagePart.StrawHouse, (int)VillageRule.HousePaints.Any, VillageRule.Anyone }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.PartOnPart, new int[] { VillagePart.FirbitsHouse, VillagePart.Hill }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.TypeAroundPart, new int[] { 15, VillagePart.TypeFence, VillagePart.FirbitsHouse }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 40 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 50 }));
            return ListRule;
        }

        private static List<VillageRule> GetBalanceValleyRules()
        {
            List<VillageRule> ListRule = new List<VillageRule>();
            ListRule.Add(new VillageRule(VillageRule.Kinds.LevelGrounds));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 20 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 0 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.PartType, new int[] { 15, VillagePart.TypeTree }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 30 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 2 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Parts, new int[] { 4, VillagePart.PotTorch }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, Bruno }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, Stewart }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 40 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, VillagePart.ChineseStand, (int)VillageRule.HousePaints.Any, Ferdinand }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.StoryFlag, new int[] { 330 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, Parn }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.StoryFlag, new int[] { 356 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 1 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 2, 0, (int)VillageRule.HousePaints.Any, VillageRule.Anyone }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Parts, new int[] { 1, VillagePart.StarLamp }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, Blinkhorn }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 50 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 4 }));
            return ListRule;
        }

        private static List<VillageRule> GetVeniccioRules()
        {
            List<VillageRule> ListRule = new List<VillageRule>();
            ListRule.Add(new VillageRule(VillageRule.Kinds.Parts, new int[] { 8, VillagePart.Pier }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, VillageRule.Anyone }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 0 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, VillagePart.IronHouse, (int)VillageRule.HousePaints.NotBlueGreenPurple }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, VillagePart.IronHouse, (int)VillageRule.HousePaints.NotBlueGreenPurple, Claire }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, VillagePart.IronHouse, (int)VillageRule.HousePaints.NotBlueGreenPurple, VillageRule.AnyResident, 0, 0, 0, VillagePart.ShopBoat }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, VillagePart.IronHouse, VillagePaint.Blue }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, VillagePart.IronHouse, VillagePaint.Blue, Donny }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, VillagePart.IronHouse, VillagePaint.Blue, VillageRule.AnyResident, 0, 0, 0, VillagePart.ShopBoat }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, VillagePart.IronHouse, VillagePaint.Purple }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, VillagePart.IronHouse, VillagePaint.Purple, VillageRule.AnyResident, 0, 0, 0, VillagePart.ShopBoat }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, VillagePart.IronHouse, VillagePaint.Green }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, VillagePart.IronHouse, VillagePaint.Green, VillageRule.AnyResident, 0, 0, 0, VillagePart.ShopBoat }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 1, 2, 3, 4 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.StoryFlag, new int[] { 444 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 5 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Parts, new int[] { 8, VillagePart.LunaStoneLight }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Parts, new int[] { 1, VillagePart.Windmill }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 30 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 50 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 60 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 80 }));
            return ListRule;
        }

        private static List<VillageRule> GetHeimRadaRules()
        {
            List<VillageRule> ListRule = new List<VillageRule>();
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 3 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, VillageRule.AnyResident, 125 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 0 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 1 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, Borneo }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 4, 5 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Parts, new int[] { 1, VillagePart.Generator }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, Cedric }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 3 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, VillageRule.Anyone, 0, VillagePart.Crane }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Parts, new int[] { 1, VillagePart.Windmill }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, VillageRule.Anyone, 0, VillagePart.PowerArm }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 6 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Parts, new int[] { 10, VillagePart.Pot, VillagePart.PotTorch }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.StoryFlag, new int[] { VillageAnalysis.FireOutFlag }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, Gerald }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, VillageRule.Anyone, 167 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, VillageRule.Anyone, 0, 0, VillagePart.TypeChimney }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Houses, new int[] { 1, 0, (int)VillageRule.HousePaints.Any, Erik, 0, 0, 0, VillagePart.Windmill }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.StoryFlag, new int[] { 536 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 30 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 60 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 70 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 80 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.CulturePoints, new int[] { 100 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Requests, new int[] { 2 }));
            return ListRule;
        }

        private static List<VillageRule> GetMoonPalaceRules()
        {
            List<VillageRule> ListRule = new List<VillageRule>();
            ListRule.Add(new VillageRule(VillageRule.Kinds.GardenMiddle, new int[] { VillagePart.PalaceFountain, 300 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.GardenColumns, new int[] { 8, VillagePart.PalaceRoad, 0, 50 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.GardenColumns, new int[] { 16, VillagePart.MoonColumn, 150, 250 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.GardenRow, new int[] { 4, VillagePart.GardenRoad, 50 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.GardenSides, new int[] { VillagePart.StarlightStairs, 100, 50 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.PartsByRiver, new int[] { 2, VillagePart.StarlightStairs, 50 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.GardenCorner, new int[] { 2, VillagePart.FlowerBed, (int)VillageRule.GardenCorners.NorthWest, 50 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.GardenCorner, new int[] { 1, VillagePart.PalaceStairs, (int)VillageRule.GardenCorners.NorthEast, 50 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.GardenCorner, new int[] { 1, VillagePart.SilverBench, (int)VillageRule.GardenCorners.NorthEast, 50 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.GardenCorner, new int[] { 1, VillagePart.SorrowHall, (int)VillageRule.GardenCorners.SouthWest, 50 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.GardenCorner, new int[] { 1, VillagePart.StardustPond, (int)VillageRule.GardenCorners.SouthEast, 50 }));
            ListRule.Add(new VillageRule(VillageRule.Kinds.Parts, new int[] { 2, VillagePart.CamelliaTree }));
            return ListRule;
        }

        private static void AddResidents(VillageConditionFile Conditions)
        {
            AddResident(Conditions, Cedric, VillageResident.HouseInsides.A, 0);
            AddResident(Conditions, Borneo, VillageResident.HouseInsides.A, TrainCrewChapter);
            VillageResident NewGordon = AddResident(Conditions, Gordon, VillageResident.HouseInsides.A, 0);
            NewGordon.ListWish.Add(new VillageWish(VillageWish.Kinds.PartType, new int[] { 1, VillagePart.TypeTree }));
            AddResident(Conditions, Donny, VillageResident.HouseInsides.C, 0);
            VillageResident NewParn = AddResident(Conditions, Parn, VillageResident.HouseInsides.C, 0);
            NewParn.ListWish.Add(new VillageWish(VillageWish.Kinds.Paint, new int[] { VillagePaint.Purple, 1 }));
            VillageResident NewDoctorDell = AddResident(Conditions, DoctorDell, VillageResident.HouseInsides.A, 0);
            NewDoctorDell.ListWish.Add(new VillageWish(VillageWish.Kinds.StoryFlag, new int[] { 306 }));
            AddResident(Conditions, Ferdinand, VillageResident.HouseInsides.C, 0);
            VillageResident NewClaire = AddResident(Conditions, Claire, VillageResident.HouseInsides.D, 0);
            NewClaire.ListWish.Add(new VillageWish(VillageWish.Kinds.PartType, new int[] { 1, VillagePart.TypeTorch }));
            VillageResident NewPau = AddResident(Conditions, Pau, VillageResident.HouseInsides.C, 0);
            NewPau.ListWish.Add(new VillageWish(VillageWish.Kinds.Part, new int[] { 1, VillagePart.FruitTree }));
            VillageResident NewStewart = AddResident(Conditions, Stewart, VillageResident.HouseInsides.A, 0);
            NewStewart.ListWish.Add(new VillageWish(VillageWish.Kinds.OtherVillage, new int[] { VillagePlace.VeniccioNumber }));
            NewStewart.ListWish.Add(new VillageWish(VillageWish.Kinds.NoRiver, new int[] { 300 }));
            AddResident(Conditions, Adel, VillageResident.HouseInsides.D, 0);
            VillageResident NewPolly = AddResident(Conditions, Polly, VillageResident.HouseInsides.B, 0);
            NewPolly.ListWish.Add(new VillageWish(VillageWish.Kinds.Part, new int[] { 1, VillagePart.Cart }));
            AddResident(Conditions, Erik, VillageResident.HouseInsides.C, TrainCrewChapter);
            VillageResident NewBlinkhorn = AddResident(Conditions, Blinkhorn, VillageResident.HouseInsides.A, 0);
            NewBlinkhorn.ListWish.Add(new VillageWish(VillageWish.Kinds.PartType, new int[] { 7, VillagePart.TypeFence }));
            NewBlinkhorn.ListWish.Add(new VillageWish(VillageWish.Kinds.PartType, new int[] { 1, VillagePart.TypeGate }));
            VillageResident NewMilane = AddResident(Conditions, Milane, VillageResident.HouseInsides.D, 0);
            NewMilane.ListWish.Add(new VillageWish(VillageWish.Kinds.OtherHouse, new int[] { VillagePart.StrawHouse }));
            VillageResident NewGerald = AddResident(Conditions, Gerald, VillageResident.HouseInsides.A, 0);
            NewGerald.ListWish.Add(new VillageWish(VillageWish.Kinds.CulturePoints, new int[] { 20 }));
            VillageResident NewMayorNeed = AddResident(Conditions, MayorNeed, VillageResident.HouseInsides.A, 0);
            NewMayorNeed.ListWish.Add(new VillageWish(VillageWish.Kinds.Part, new int[] { 1, VillagePart.Mailbox }));
            VillageResident NewBruno = AddResident(Conditions, Bruno, VillageResident.HouseInsides.A, 0);
            NewBruno.ListWish.Add(new VillageWish(VillageWish.Kinds.House, new int[] { VillagePart.Church }));
            VillageResident NewRufio = AddResident(Conditions, Rufio, VillageResident.HouseInsides.C, 0);
            NewRufio.ListWish.Add(new VillageWish(VillageWish.Kinds.Height, new int[] { 84, VillageWish.EveryVillage }));
            NewRufio.ListWish.Add(new VillageWish(VillageWish.Kinds.Height, new int[] { 134, VillagePlace.VeniccioNumber }));
            VillageResident NewFabio = AddResident(Conditions, Fabio, VillageResident.HouseInsides.C, 0);
            NewFabio.ListWish.Add(new VillageWish(VillageWish.Kinds.River, new int[] { 3, 300 }));
            AddResident(Conditions, Olivie, VillageResident.HouseInsides.D, 0);
            AddResident(Conditions, Julia, VillageResident.HouseInsides.B, 0);
            VillageResident NewMina = AddResident(Conditions, Mina, VillageResident.HouseInsides.B, 0);
            NewMina.ListWish.Add(new VillageWish(VillageWish.Kinds.OtherVillage, new int[] { VillagePlace.SindainNumber }));
            VillageResident NewCorinne = AddResident(Conditions, Corinne, VillageResident.HouseInsides.D, 0);
            NewCorinne.ListWish.Add(new VillageWish(VillageWish.Kinds.House, new int[] { VillagePart.BrickHouse }));
            NewCorinne.ListWish.Add(new VillageWish(VillageWish.Kinds.Paint, new int[] { VillagePaint.Pink, 0 }));
            NewCorinne.ListWish.Add(new VillageWish(VillageWish.Kinds.Part, new int[] { 1, VillagePart.Mailbox }));
            AddResident(Conditions, GrannyRosa, VillageResident.HouseInsides.B, 0);
        }
    }
}
