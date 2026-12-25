using System.Collections.Generic;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum LifeSkill { None, Cooking, Gardening, Fishing, Hunting, Foraging, Blacksmithing, Alchemy, Mining, }

    public struct DayBonus
    {
        public int Attack;
        public int Craft;
        public double Until;

        public bool On(double Now)
        {
            return Now < Until && (Attack > 0 || Craft > 0);
        }
    }

    public class AwayWork
    {
        public LifeSkill Skill;
        public double ReturnsAt;
        public bool Busy;
    }

    public class LifeSheet
    {
        public int Cooking;
        public int Gardening;
        public int Fishing;
        public int Hunting;
        public int Foraging;
        public int Blacksmithing;
        public int Alchemy;
        public int Mining;
        public string Tool;
        public DayBonus Food;
        public DayBonus Rest;
        public AwayWork Away;
        public bool HasOrder;
        public LifeSkill Order;

        public LifeSheet()
        {
            Away = new AwayWork();
        }


        public int Rank(LifeSkill Skill)
        {
            if (Skill == LifeSkill.Cooking)
            {
                return Cooking;
            }

            if (Skill == LifeSkill.Gardening)
            {
                return Gardening;
            }

            if (Skill == LifeSkill.Fishing)
            {
                return Fishing;
            }

            if (Skill == LifeSkill.Hunting)
            {
                return Hunting;
            }

            if (Skill == LifeSkill.Foraging)
            {
                return Foraging;
            }

            if (Skill == LifeSkill.Blacksmithing)
            {
                return Blacksmithing;
            }

            if (Skill == LifeSkill.Alchemy)
            {
                return Alchemy;
            }

            if (Skill == LifeSkill.Mining)
            {
                return Mining;
            }

            return 0;
        }

        public void AddRank(LifeSkill Skill)
        {
            int Next = Rank(Skill) + 1;
            if (Next > 10)
            {
                Next = 10;
            }

            Set(Skill, Next);
        }

        public void Set(LifeSkill Skill, int Rank)
        {
            if (Skill == LifeSkill.Cooking)
            {
                Cooking = Rank;
            }
            else if (Skill == LifeSkill.Gardening)
            {
                Gardening = Rank;
            }
            else if (Skill == LifeSkill.Fishing)
            {
                Fishing = Rank;
            }
            else if (Skill == LifeSkill.Hunting)
            {
                Hunting = Rank;
            }
            else if (Skill == LifeSkill.Foraging)
            {
                Foraging = Rank;
            }
            else if (Skill == LifeSkill.Blacksmithing)
            {
                Blacksmithing = Rank;
            }
            else if (Skill == LifeSkill.Alchemy)
            {
                Alchemy = Rank;
            }
            else if (Skill == LifeSkill.Mining)
            {
                Mining = Rank;
            }
        }

        public int AttackNow(double Now)
        {
            int Total = 0;
            if (Food.On(Now))
            {
                Total += Food.Attack;
            }

            if (Rest.On(Now))
            {
                Total += Rest.Attack;
            }

            return Total;
        }

        public int CraftNow(double Now)
        {
            int Total = 0;
            if (Food.On(Now))
            {
                Total += Food.Craft;
            }

            if (Rest.On(Now))
            {
                Total += Rest.Craft;
            }

            return Total;
        }
    }

    public class Recipe
    {
        public string Name;
        public int Level;
        public string[] Ingredients;
        public int Quality;

        public Recipe(string Name, int Level, string[] Ingredients, int Quality)
        {
            this.Name = Name;
            this.Level = Level;
            if (Ingredients == null)
            {
                this.Ingredients = new string[0];
            }
            else
            {
                this.Ingredients = Ingredients;
            }
            this.Quality = Quality;
        }
    }

    public class PreparedMeal
    {
        public string Name;
        public int Quality;
        public bool OnTable;
        public double PlacedAt;
    }

    public static class Cookbook
    {
        public static readonly Recipe Scraps;
        public static readonly Recipe Stew;
        public static readonly Recipe Feast;
        public static readonly Recipe Blade;
        public static readonly Recipe BronzeBar;
        public static readonly Recipe BronzePick;
        public static readonly Recipe IronBar;
        public static readonly Recipe IronPick;
        public static readonly Recipe IronBlade;
        public static readonly Recipe Tonic;

        public static readonly Recipe[] Smithing;

        public static readonly Recipe[] Meals;

        static Cookbook()
        {
            Scraps = new Recipe("Scraps", 0, new string[0], 0);
            Stew = new Recipe("Stew", 1, new string[] { "Meat", "Herb" }, 2);
            Feast = new Recipe("Feast", 4, new string[] { "Meat", "Fish", "Herb" }, 4);
            Blade = new Recipe("Blade", 1, new string[] { "Tin" }, 0);
            BronzeBar = new Recipe("Bronze Bar", 1, new string[] { "Tin" }, 0);
            BronzePick = new Recipe("Bronze Pick", 1, new string[] { "Bronze Bar" }, 0);
            IronBar = new Recipe("Iron Bar", 4, new string[] { "Iron" }, 0);
            IronPick = new Recipe("Iron Pick", 4, new string[] { "Iron Bar" }, 0);
            IronBlade = new Recipe("Iron Blade", 4, new string[] { "Iron", "Iron Ingot" }, 0);
            Tonic = new Recipe("Tonic", 1, new string[] { "Herb" }, 0);
            Smithing = new Recipe[] { IronPick, IronBlade, IronBar, BronzePick, BronzeBar, Blade };
            Meals = new Recipe[] { Scraps, Stew, Feast };
        }


        public static Recipe BestSmith(LifeSheet Sheet, Dictionary<string, int> Pantry)
        {
            if (Sheet == null)
            {
                return null;
            }

            int Rank = Sheet.Rank(LifeSkill.Blacksmithing);
            for (int S = 0; S < Smithing.Length; S++)
            {
                Recipe Next = Smithing[S];
                if (Kitchen.CanCook(Rank, Next, Pantry))
                {
                    return Next;
                }
            }

            return null;
        }
    }

    [FirstUpdateMethods(nameof(Tick))]
    public static class Kitchen
    {
        public static PreparedMeal FromNothing()
        {
            PreparedMeal Meal = new PreparedMeal();
            Meal.Name = Cookbook.Scraps.Name;
            Meal.Quality = 0;
            return Meal;
        }

        public static bool CanCook(int Rank, Recipe Recipe, Dictionary<string, int> Pantry)
        {
            return Recipe != null && Rank >= Recipe.Level && Has(Pantry, Recipe);
        }

        public static PreparedMeal Cook(int Rank, Recipe Recipe, Dictionary<string, int> Pantry)
        {
            if (Recipe == null)
            {
                return null;
            }

            if (Recipe.Ingredients.Length == 0)
            {
                return FromNothing();
            }

            if (Rank < Recipe.Level || !Has(Pantry, Recipe))
            {
                return null;
            }

            for (int I = 0; I < Recipe.Ingredients.Length; I++)
            {
                Pantry[Recipe.Ingredients[I]]--;
            }

            PreparedMeal Meal = new PreparedMeal();
            Meal.Name = Recipe.Name;
            int Quality = Recipe.Quality + (Rank - Recipe.Level) / 2;
            if (Quality > 5)
            {
                Quality = 5;
            }

            Meal.Quality = Quality;
            return Meal;
        }

        public static void PlaceOnTable(PreparedMeal Meal, double Now)
        {
            if (Meal == null)
            {
                return;
            }

            Meal.OnTable = true;
            Meal.PlacedAt = Now;
        }

        public static void Tick(List<PreparedMeal> Meals, double Now)
        {
            if (Meals == null)
            {
                return;
            }

            for (int M = Meals.Count - 1; M >= 0; M--)
            {
                PreparedMeal Meal = Meals[M];
                if (Meal != null && Meal.OnTable && Now - Meal.PlacedAt >= 12)
                {
                    Meals.RemoveAt(M);
                }
            }
        }

        public static void Eat(LifeSheet Sheet, PreparedMeal Meal, double Now, PlayerCharacter Who)
        {
            if (Who != null)
            {
                int HungerAdjustment;

                if (Meal != null && Meal.Quality > 0)
                {
                    HungerAdjustment = 40;
                }
                else
                {
                    HungerAdjustment = 25;
                }

                Who.Hunger -= HungerAdjustment;
                if (Who.Hunger < 0)
                {
                    Who.Hunger = 0;
                }
            }

            if (Sheet == null || Meal == null || Meal.Quality <= 0)
            {
                return;
            }
            if (Who != null)
            {
                Who.HealthRecovery.RecoverFromMeal();
            }

            DayBonus Bonus = new DayBonus();
            Bonus.Attack = Meal.Quality;
            if (Meal.Quality >= 3)
            {
                Bonus.Craft = 1;
            }
            else
            {
                Bonus.Craft = 0;
            }
            Bonus.Until = Now + 24;
            Sheet.Food = Bonus;
        }

        static bool Has(Dictionary<string, int> Pantry, Recipe Recipe)
        {
            if (Pantry == null)
            {
                return false;
            }

            for (int I = 0; I < Recipe.Ingredients.Length; I++)
            {
                int Have;
                if (!Pantry.TryGetValue(Recipe.Ingredients[I], out Have) || Have <= 0)
                {
                    return false;
                }
            }

            return true;
        }
    }

    public static class Resting
    {
        public static void Sleep(LifeSheet Sheet, int Comfort, double Now, PlayerCharacter Who)
        {
            if (Who != null)
            {
                Who.Sleep -= 30;
                if (Who.Sleep < 0)
                {
                    Who.Sleep = 0;
                }
            }

            if (Sheet == null || Comfort <= 0)
            {
                return;
            }

            DayBonus Bonus = new DayBonus();
            Bonus.Attack = Comfort / 2;
            Bonus.Craft = Comfort / 4;
            if (Bonus.Attack < 1)
            {
                Bonus.Attack = 1;
            }

            Bonus.Until = Now + 24;
            Sheet.Rest = Bonus;
        }
    }

    public class HouseholdStations
    {
        public bool Kitchen = true;
        public bool Garden;
        public bool Fishing;
        public bool Forge;
        public bool Lab;
        public bool Rocks;
        public int Beds;
        public int Residents;
        public bool LarderLow = true;
    }

    public struct TaskPick
    {
        public bool Act;
        public LifeSkill Skill;
    }

    public static class Work
    {
        public static bool StartAway(LifeSheet Sheet, LifeSkill Skill, double Now)
        {
            if (Sheet == null || Sheet.Away.Busy || (Skill != LifeSkill.Hunting && Skill != LifeSkill.Foraging))
            {
                return false;
            }

            Sheet.Away.Busy = true;
            Sheet.Away.Skill = Skill;
            int ReturnsAtAdjustment;

            if (Skill == LifeSkill.Hunting)
            {
                ReturnsAtAdjustment = 4;
            }
            else
            {
                ReturnsAtAdjustment = 3;
            }

            Sheet.Away.ReturnsAt = Now + (ReturnsAtAdjustment);
            return true;
        }

        public static string FinishAway(LifeSheet Sheet, double Now, Dictionary<string, int> Pantry)
        {
            if (Sheet == null || !Sheet.Away.Busy || Now < Sheet.Away.ReturnsAt)
            {
                return null;
            }

            int Amount = 1 + Sheet.Rank(Sheet.Away.Skill) / 2 + Sheet.CraftNow(Now);
            string Item;
            if (Sheet.Away.Skill == LifeSkill.Hunting)
            {
                Item = "Meat";
            }
            else
            {
                Item = "Herb";
            }
            Add(Pantry, Item, Amount);
            Sheet.AddRank(Sheet.Away.Skill);
            Sheet.Away.Busy = false;
            return Item;
        }

        public static string Tend(LifeSheet Sheet, LifeSkill Skill, Dictionary<string, int> Pantry)
        {
            if (Sheet == null || (Skill != LifeSkill.Gardening && Skill != LifeSkill.Fishing))
            {
                return null;
            }

            string Item;
            if (Skill == LifeSkill.Gardening)
            {
                Item = "Herb";
            }
            else
            {
                Item = "Fish";
            }
            Add(Pantry, Item, 1 + Sheet.Rank(Skill) / 3);
            Sheet.AddRank(Skill);
            return Item;
        }

        public static string Craft(LifeSheet Sheet, Recipe Recipe, Dictionary<string, int> Pantry)
        {
            return Craft(Sheet, Recipe, Pantry, null);
        }

        public static string Craft(LifeSheet Sheet, Recipe Recipe, Dictionary<string, int> Pantry, Dictionary<string, int> Reserved)
        {
            if (Sheet == null || Recipe == null)
            {
                return null;
            }

            LifeSkill Skill;
            if (Recipe == Cookbook.Tonic)
            {
                Skill = LifeSkill.Alchemy;
            }
            else
            {
                Skill = LifeSkill.Blacksmithing;
            }
            if (Sheet.Rank(Skill) < Recipe.Level)
            {
                return null;
            }

            PreparedMeal Made = Kitchen.Cook(Sheet.Rank(Skill), Recipe, Pantry);
            if (Made == null)
            {
                return null;
            }

            Add(Pantry, Made.Name, 1);
            Stock.Spend(Reserved, Recipe);
            Sheet.AddRank(Skill);
            return Made.Name;
        }

        public static TaskPick Choose(LifeSheet Sheet, bool CriticalHunger, bool CriticalSleep, HouseholdStations Stations)
        {
            TaskPick Pick = new TaskPick();
            if (Sheet == null || CriticalHunger || CriticalSleep)
            {
                return Pick;
            }

            if (Sheet.HasOrder)
            {
                Pick.Act = Sheet.Order != LifeSkill.None;
                Pick.Skill = Sheet.Order;
                return Pick;
            }

            LifeSkill Best = LifeSkill.None;
            int Rank = -1;
            Consider(Sheet, LifeSkill.Cooking, Stations.Kitchen, ref Best, ref Rank);
            Consider(Sheet, LifeSkill.Gardening, Stations.Garden, ref Best, ref Rank);
            Consider(Sheet, LifeSkill.Fishing, Stations.Fishing, ref Best, ref Rank);
            Consider(Sheet, LifeSkill.Hunting, Stations.LarderLow, ref Best, ref Rank);
            Consider(Sheet, LifeSkill.Foraging, Stations.LarderLow, ref Best, ref Rank);
            Consider(Sheet, LifeSkill.Blacksmithing, Stations.Forge, ref Best, ref Rank);
            Consider(Sheet, LifeSkill.Alchemy, Stations.Lab, ref Best, ref Rank);
            Consider(Sheet, LifeSkill.Mining, Stations.Rocks, ref Best, ref Rank);
            Pick.Act = Best != LifeSkill.None;
            Pick.Skill = Best;
            return Pick;
        }

        static void Consider(LifeSheet Sheet, LifeSkill Skill, bool Open, ref LifeSkill Best, ref int Rank)
        {
            if (!Open)
            {
                return;
            }

            int Value = Sheet.Rank(Skill);
            if (Value > Rank)
            {
                Rank = Value;
                Best = Skill;
            }
        }

        public static void Add(Dictionary<string, int> Pantry, string Item, int Amount)
        {
            if (Pantry == null || string.IsNullOrEmpty(Item) || Amount <= 0)
            {
                return;
            }

            int Have;
            Pantry.TryGetValue(Item, out Have);
            Pantry[Item] = Have + Amount;
        }
    }

    [FirstUpdateMethods(nameof(Tick))]
    public class HouseholdState
    {
        public const string Id = "House";

        public int Funds = 20000;
        public readonly DungeonParty Party;
        public readonly Dictionary<string, int> Pantry;
        public readonly List<PreparedMeal> Meals;
        public readonly List<LifeSheet> Workers;
        public readonly HouseholdStations Stations;
        public readonly Dictionary<string, int> Reserved;
        public readonly List<GatherNode> Nodes;
        public readonly List<HouseholdRequest> Requests;
        public readonly List<SkillRecord> Skills;
        public readonly Dictionary<string, int> Pouch;
        public bool RoadOpen;
        public DungeonRun Dungeon;
        internal DungeonEntrances Entrances;

        public HouseholdState()
        {
            Entrances = new DungeonEntrances();
            Party = new DungeonParty();
            Pantry = new Dictionary<string, int>();
            Meals = new List<PreparedMeal>();
            Workers = new List<LifeSheet>();
            Stations = new HouseholdStations();
            Reserved = new Dictionary<string, int>();
            Nodes = new List<GatherNode>();
            Requests = new List<HouseholdRequest>();
            Skills = new List<SkillRecord>();
            Pouch = new Dictionary<string, int>();
        }


        public void Track(LifeSheet Sheet)
        {
            if (Sheet != null && !Workers.Contains(Sheet))
            {
                Workers.Add(Sheet);
            }
        }

        internal DungeonRun RunFor(PlaySession Session)
        {
            if (Session.EnteredDungeon != null)
            {
                return Session.EnteredDungeon;
            }
            foreach (DungeonRun ActiveRun in Entrances.DicOpen.Values)
            {
                if (ActiveRun.FloorOf.ContainsKey(Session.PartyId))
                {
                    return ActiveRun;
                }
            }
            return Run();
        }

        public DungeonRun Run()
        {
            if (Dungeon == null)
            {
                Dungeon = new DungeonRun();
                Dungeon.Party = Party;
            }

            return Dungeon;
        }

        public void Tick(double Now)
        {
            Kitchen.Tick(Meals, Now);
            for (int W = 0; W < Workers.Count; W++)
            {
                Work.FinishAway(Workers[W], Now, Pantry);
            }
        }
    }

    public static class PlotSale
    {
        public static bool TryBuy(BuildingZone Zone, string Buyer, ref int Funds)
        {
            if (Zone == null || Zone.Price <= 0 || !string.IsNullOrEmpty(Zone.OwnerId) || string.IsNullOrEmpty(Buyer) || Funds < Zone.Price)
            {
                return false;
            }

            Funds -= Zone.Price;
            Zone.OwnerId = Buyer;
            return true;
        }

        public static bool StandsAnywhere(string Item)
        {
            return Item == "Dungeon Gate";
        }

        public static string Offer(BuildingZone Zone, string Buyer, int Funds)
        {
            if (Zone == null)
            {
                return "No plot here. Mark one in the admin menu and set a price.";
            }

            if (!string.IsNullOrEmpty(Zone.OwnerId))
            {
                if (Zone.OwnerId == Buyer)
                {
                    return "Your land";
                }
                else
                {
                    return "This land is owned";
                }
            }

            if (Zone.Price <= 0)
            {
                return "This plot is not for sale";
            }

            if (Funds < Zone.Price)
            {
                return "This land costs " + Zone.Price + ". You have " + Funds + ".";
            }

            return "B buys this land for " + Zone.Price;
        }

        public static bool MayBuild(BuildingZone Zone, string Buyer, bool Admin)
        {
            if (Admin)
            {
                return Zone != null;
            }

            if (Zone == null || string.IsNullOrEmpty(Zone.OwnerId))
            {
                return false;
            }

            return Zone.OwnerId == Buyer;
        }
    }

    public static class HouseholdRooms
    {
        public static int Beds(BuildingZone Zone)
        {
            if (Zone == null)
            {
                return 0;
            }

            int Count = 0;
            if (Zone.Structure != null)
            {
                foreach (FurnitureItem ActiveFurniture in Zone.Structure.Furniture)
                {
                    if ((ActiveFurniture.Interaction == "Bed" || ActiveFurniture.Interaction == "Tent") && Zone.ContainsWorld(Zone.Structure.OriginX + ActiveFurniture.Position.X,
                        Zone.Structure.OriginY + ActiveFurniture.Position.Y))
                    {
                        Count++;
                    }
                }
            }

            return Count;
        }
    }

    public static class LifeSync
    {
        public static HouseholdState Home;
        public static DungeonRun Dungeon;

        public static byte[] Capture()
        {
            ByteWriter Writer = new ByteWriter();
            Write(Writer, Home, Dungeon);
            byte[] ArrayData = Writer.GetBytes();
            Writer.ClearWriteBuffer();
            return ArrayData;
        }

        public static void Restore(byte[] Data)
        {
            if (Data == null || Data.Length == 0)
            {
                return;
            }

            ByteReader Reader = new ByteReader(Data);
            HouseholdState HomeState;
            DungeonRun Run;
            Read(Reader, out HomeState, out Run);
            Home = HomeState;
            Dungeon = Run;
        }

        public static void Write(ByteWriter Writer, HouseholdState Home, DungeonRun Run)
        {
            if (Writer == null)
            {
                return;
            }

            Writer.AppendBoolean(Home != null);
            if (Home == null)
            {
                return;
            }

            Writer.AppendInt32(Home.Funds);
            Writer.AppendBoolean(Home.Party.Started);
            Writer.AppendInt32(Home.Party.Roster.Count);
            for (int R = 0; R < Home.Party.Roster.Count; R++)
            {
                PartyMember Who = Home.Party.Roster[R];
                string Id2 = Who.Id;

                string IdOrDefault;

                if (Id2 != null)
                {
                    IdOrDefault = Id2;
                }
                else
                {
                    IdOrDefault = "";
                }

                Writer.AppendString(IdOrDefault);
                string Name2 = Who.Name;

                string NameOrDefault;

                if (Name2 != null)
                {
                    NameOrDefault = Name2;
                }
                else
                {
                    NameOrDefault = "";
                }

                Writer.AppendString(NameOrDefault);
                Writer.AppendInt32(Who.Seat);
                Writer.AppendBoolean(Who.InParty);
                Writer.AppendBoolean(Who.Resident);
                Writer.AppendInt32((int)Who.Trade);
                string Tool2 = Who.Tool;

                string ToolOrDefault;

                if (Tool2 != null)
                {
                    ToolOrDefault = Tool2;
                }
                else
                {
                    ToolOrDefault = "";
                }

                Writer.AppendString(ToolOrDefault);
            }

            Writer.AppendInt32(Home.Pantry.Count);
            foreach (KeyValuePair<string, int> PantryStack in Home.Pantry)
            {
                string Key2 = PantryStack.Key;

                string KeyOrDefault;

                if (Key2 != null)
                {
                    KeyOrDefault = Key2;
                }
                else
                {
                    KeyOrDefault = "";
                }

                Writer.AppendString(KeyOrDefault);
                Writer.AppendInt32(PantryStack.Value);
            }

            Writer.AppendInt32(Home.Meals.Count);
            for (int M = 0; M < Home.Meals.Count; M++)
            {
                PreparedMeal Meal = Home.Meals[M];
                string Name3 = Meal.Name;

                string NameOrDefault2;

                if (Name3 != null)
                {
                    NameOrDefault2 = Name3;
                }
                else
                {
                    NameOrDefault2 = "";
                }

                Writer.AppendString(NameOrDefault2);
                Writer.AppendInt32(Meal.Quality);
                Writer.AppendBoolean(Meal.OnTable);
                Writer.AppendDouble(Meal.PlacedAt);
            }

            WorkBook.Write(Writer, Home);
            if (Home.Entrances.Count > 0)
            {
                Writer.AppendBoolean(true);
                Writer.AppendInt32(0);
                Writer.AppendInt32(0);
                Writer.AppendInt32(-3);
                using System.IO.MemoryStream Stream = new System.IO.MemoryStream();
                using System.IO.BinaryWriter Binary = new System.IO.BinaryWriter(Stream);
                Home.Entrances.Write(Binary, true);
                Writer.AppendByteArray(Stream.ToArray());
            }
            Writer.AppendBoolean(Run != null);
            if (Run == null)
            {
                return;
            }

            Writer.AppendInt32(Run.Seed);
            Writer.AppendInt32(Run.FloorCount);
            Writer.AppendInt32(-2); // Versioned, length-delimited dungeon snapshot.
            Writer.AppendByteArray(DungeonSnapshot.Write(Run));
        }

        public static void Read(ByteReader Reader, out HouseholdState Home, out DungeonRun Run)
        {
            Home = null;
            Run = null;
            if (Reader == null || !Reader.ReadBoolean())
            {
                return;
            }
        
        
            Home = new HouseholdState();
            Home.Funds = Reader.ReadInt32();
            Home.Party.Started = Reader.ReadBoolean();
            int People = Reader.ReadInt32();
            for (int I = 0; I < People; I++)
            {
                PartyMember Who = new PartyMember();
                Who.Id = Reader.ReadString();
                Who.Name = Reader.ReadString();
                Who.Seat = Reader.ReadInt32();
                Who.InParty = Reader.ReadBoolean();
                Who.Resident = Reader.ReadBoolean();
                Who.Trade = (LifeSkill)Reader.ReadInt32();
                Who.Tool = Reader.ReadString();
                Home.Party.Roster.Add(Who);
            }
        
        
            int Pantry = Reader.ReadInt32();
            for (int I = 0; I < Pantry; I++)
            {
                string Key = Reader.ReadString();
                Home.Pantry[Key] = Reader.ReadInt32();
            }
        
        
            int Meals = Reader.ReadInt32();
            for (int I = 0; I < Meals; I++)
            {
                PreparedMeal Meal = new PreparedMeal();
                Meal.Name = Reader.ReadString();
                Meal.Quality = Reader.ReadInt32();
                Meal.OnTable = Reader.ReadBoolean();
                Meal.PlacedAt = Reader.ReadDouble();
                Home.Meals.Add(Meal);
            }
        
        
            WorkBook.Read(Reader, Home);
            if (!Reader.ReadBoolean())
            {
                return;
            }
        
        
            Run = new DungeonRun();
            Run.Party = Home.Party;
            Run.Seed = Reader.ReadInt32();
            Run.FloorCount = Reader.ReadInt32();
            int Floors = Reader.ReadInt32();
            if (Floors == -3)
            {
                using System.IO.BinaryReader Binary = new System.IO.BinaryReader(new System.IO.MemoryStream(Reader.ReadByteArray(), false));
                Home.Entrances.Read(Binary, true);
                Home.Entrances.OpenSaved(Home);
                if (!Reader.ReadBoolean())
                {
                    Run = null;
                    return;
                }
                Run.Seed = Reader.ReadInt32();
                Run.FloorCount = Reader.ReadInt32();
                Floors = Reader.ReadInt32();
            }
            if (Floors == -2)
            {
                DungeonSnapshot.Read(Reader.ReadByteArray(), Run);
                Home.Dungeon = Run;
                return;
            }
        
            if (Floors < 0)
            {
                throw new System.IO.InvalidDataException("Unsupported dungeon snapshot marker.");
            }
        
            Run.GenerationVersion = 0; // Legacy saves regenerate with their original algorithm.
            Run.Theme = DungeonTheme.GetFormerTheme(Run.Seed);
            for (int I = 0; I < Floors; I++)
            {
                DungeonFloor Floor = new DungeonFloor();
                Floor.Index = Reader.ReadInt32();
                Floor.EntryX = Reader.ReadInt32();
                Floor.EntryY = Reader.ReadInt32();
                Floor.DownX = Reader.ReadInt32();
                Floor.DownY = Reader.ReadInt32();
                Floor.UpX = Reader.ReadInt32();
                Floor.UpY = Reader.ReadInt32();
                Run.Floors[Floor.Index] = Floor;
            }
        
        
            int Standing = Reader.ReadInt32();
            for (int I = 0; I < Standing; I++)
            {
                string Id = Reader.ReadString();
                Run.FloorOf[Id] = Reader.ReadInt32();
            }
        
        
            Run.Wing = Reader.ReadInt32();
            Home.Dungeon = Run;
        }
    }

    public static class HouseholdMind
    {
        // Brings the member's trade, skills and stock up to date, then gives the steps of the household work the member does now.
        // No step when no work is open to the member.
        public static List<AutomatedAction> PlanWorkAI(PlayerCharacter Who, HouseholdState Home, double Now)
        {
            Trades.Apply(Who, Home);
            SkillBook.ReadOnto(Home, Who);
            Dictionary<string, int> DicPile = TownLife.Pile(Who, Home.Pantry);
            Stock.Equip(Who.Life, DicPile);
            Home.Stations.LarderLow = Stock.Short(DicPile);
            Home.Stations.Rocks = Gather.Offers(Home, Who.Life);
            Requests.Consider(Home, Who.Life, Who.Name);
            TaskPick Pick = Work.Choose(Who.Life, Who.Hunger >= Who.AI.HungerBehaviorThreshold, Who.Sleep >= Who.AI.SleepBehaviorThreshold, Home.Stations);
            if (!Pick.Act)
            {
                return new List<AutomatedAction>();
            }

            List<AutomatedAction> ListStep = WorkJob.StepsFor(Who, Home, Pick.Skill, Now);
            if (ListStep.Count > 0 || Pick.Skill == LifeSkill.Mining)
            {
                return ListStep;
            }

            // No station to walk to: the member works where it stands.
            if (Pick.Skill == LifeSkill.Hunting || Pick.Skill == LifeSkill.Foraging)
            {
                ListStep.Add(new AwayWorkStep(Who, Home, Pick.Skill));
            }
            else
            {
                ListStep.Add(new StationStep(Who, Home, Pick.Skill));
            }

            return ListStep;
        }
    }
}
