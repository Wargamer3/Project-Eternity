using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class HouseholdRequest
    {
        public string Item;
        public string Who;
        public string Why;
        public bool Open = true;
    }

    public class SkillRecord
    {
        public string Id;
        public int Mining;
        public int Cooking;
        public int Gardening;
        public int Fishing;
        public int Hunting;
        public int Foraging;
        public int Blacksmithing;
        public int Alchemy;
        public string Tool;
        public LifeSkill Trade;

        public int Rank(LifeSkill Skill)
        {
            if (Skill == LifeSkill.Mining)
            {
                return Mining;
            }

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

            return 0;
        }
    }

    public static class Trades
    {
        public static string Starter(LifeSkill Skill)
        {
            if (Skill == LifeSkill.Mining)
            {
                return "Bronze Pick";
            }

            return "";
        }

        public static int Tier(string Tool)
        {
            if (Tool == "Iron Pick")
            {
                return 2;
            }

            if (Tool == "Bronze Pick")
            {
                return 1;
            }

            return 0;
        }

        public static string Station(LifeSkill Skill)
        {
            if (Skill == LifeSkill.Blacksmithing)
            {
                return "Forge";
            }

            if (Skill == LifeSkill.Alchemy)
            {
                return "Alchemy Bench";
            }

            if (Skill == LifeSkill.Gardening)
            {
                return "Garden Plot";
            }

            if (Skill == LifeSkill.Fishing)
            {
                return "Fishing Spot";
            }

            return null;
        }

        public static LifeSkill StationSkill(string Name)
        {
            if (Name == "Forge")
            {
                return LifeSkill.Blacksmithing;
            }

            if (Name == "Alchemy Bench")
            {
                return LifeSkill.Alchemy;
            }

            if (Name == "Garden Plot")
            {
                return LifeSkill.Gardening;
            }

            if (Name == "Fishing Spot")
            {
                return LifeSkill.Fishing;
            }

            return LifeSkill.None;
        }

        public static bool Offered(string Name, HouseholdState Home)
        {
            LifeSkill Need = StationSkill(Name);
            if (Need == LifeSkill.None || Home == null)
            {
                return true;
            }

            return Lives(Home, Need);
        }

        public static bool Lives(HouseholdState Home, LifeSkill Skill)
        {
            if (Home == null || Skill == LifeSkill.None)
            {
                return false;
            }

            for (int R = 0; R < Home.Party.Roster.Count; R++)
            {
                PartyMember Who = Home.Party.Roster[R];
                if (Who != null && Who.Resident && Who.Trade == Skill)
                {
                    return true;
                }
            }

            for (int S = 0; S < Home.Skills.Count; S++)
            {
                SkillRecord Record = Home.Skills[S];
                if (Record != null && (Record.Trade == Skill || Record.Rank(Skill) > 0))
                {
                    return true;
                }
            }

            return false;
        }

        public static void Give(PlayerCharacter Who, LifeSkill Skill)
        {
            if (Who == null || Skill == LifeSkill.None)
            {
                return;
            }

            if (Who.Life.Rank(Skill) < 1)
            {
                Who.Life.Set(Skill, 1);
            }

            string Tool = Starter(Skill);
            if (string.IsNullOrEmpty(Tool))
            {
                return;
            }

            if (string.IsNullOrEmpty(Who.Life.Tool))
            {
                Who.Life.Tool = Tool;
            }

            if (!Who.Inventory.IsCarrying(Tool))
            {
                Item Gear = new Item();
                Gear.Name = Tool;
                Gear.ArrayTags = new string[] { Tool };
                Who.Inventory.AddItem(new ItemInfo(Gear, 1));
            }
        }

        public static void Apply(PlayerCharacter Who, HouseholdState Home)
        {
            if (Who == null || Home == null)
            {
                return;
            }

            PartyMember Member = Match(Home, Who);
            if (Member == null || Member.Trade == LifeSkill.None)
            {
                return;
            }

            Give(Who, Member.Trade);
            if (string.IsNullOrEmpty(Member.Tool))
            {
                Member.Tool = Who.Life.Tool;
            }
            else if (string.IsNullOrEmpty(Who.Life.Tool))
            {
                Who.Life.Tool = Member.Tool;
            }
        }

        public static PartyMember Match(HouseholdState Home, PlayerCharacter Who)
        {
            if (Home == null || Who == null)
            {
                return null;
            }

            PartyMember Found = Home.Party.Find(Who.PartyId);
            if (Found == null)
            {
                Found = Home.Party.Find(Who.Name);
            }

            return Found;
        }

        public static LifeSkill ByFloor(int Index, int n)
        {
            LifeSkill[] ArrayTradeset = new LifeSkill[]
            {
                LifeSkill.Mining,
                LifeSkill.Blacksmithing,
                LifeSkill.Alchemy,
                LifeSkill.Cooking,
                LifeSkill.Gardening,
                LifeSkill.Fishing,
                LifeSkill.Hunting,
                LifeSkill.Foraging,
            };

            int At = Index + n;
            if (At < 0)
            {
                At = 0;
            }

            return ArrayTradeset[At % ArrayTradeset.Length];
        }
    }

    public static class Prices
    {
        public static int Of(string Item)
        {
            if (Item == "Tin" || Item == "Ore" || Item == "Copper")
            {
                return 5;
            }

            if (Item == "Iron")
            {
                return 15;
            }

            if (Item == "Bronze Bar")
            {
                return 12;
            }

            if (Item == "Iron Bar")
            {
                return 30;
            }

            if (Item == "Blade")
            {
                return 20;
            }

            if (Item == "Iron Ingot")
            {
                return 25;
            }

            if (Item == "Meat")
            {
                return 4;
            }

            if (Item == "Herb")
            {
                return 2;
            }

            if (Item == "Fish")
            {
                return 4;
            }

            if (Item == "Tonic")
            {
                return 8;
            }

            return 0;
        }
    }

    public static class Ores
    {
        public static bool Metal(string Item)
        {
            return Item == "Tin" || Item == "Copper" || Item == "Ore" || Item == "Iron";
        }
    }

    public static class Stock
    {
        public static bool Short(Dictionary<string, int> Pantry)
        {
            if (Pantry == null)
            {
                return true;
            }

            int Meat;
            int Herb;
            Pantry.TryGetValue("Meat", out Meat);
            Pantry.TryGetValue("Herb", out Herb);
            return Meat < 4 || Herb < 4;
        }

        public static int Count(Dictionary<string, int> Pantry, string Item)
        {
            if (Pantry == null || string.IsNullOrEmpty(Item))
            {
                return 0;
            }

            int Have;
            Pantry.TryGetValue(Item, out Have);
            return Have;
        }

        public static bool Needs(HouseholdState Home, string Item)
        {
            if (Home == null || !Ores.Metal(Item))
            {
                return false;
            }

            return Trades.Lives(Home, LifeSkill.Blacksmithing);
        }

        public static void Receive(HouseholdState Home, string Item, int Amount)
        {
            if (Home == null || string.IsNullOrEmpty(Item) || Amount <= 0)
            {
                return;
            }

            if (Needs(Home, Item))
            {
                Work.Add(Home.Pantry, Item, Amount);
                Work.Add(Home.Reserved, Item, Amount);
                return;
            }

            int Price = Prices.Of(Item);
            if (Price > 0)
            {
                Home.Funds += Price * Amount;
                return;
            }

            Work.Add(Home.Pantry, Item, Amount);
        }

        public static void Spend(Dictionary<string, int> Reserved, Recipe Recipe)
        {
            if (Reserved == null || Recipe == null)
            {
                return;
            }

            for (int I = 0; I < Recipe.Ingredients.Length; I++)
            {
                string Item = Recipe.Ingredients[I];
                int Have;
                if (!Reserved.TryGetValue(Item, out Have) || Have <= 0)
                {
                    continue;
                }

                Reserved[Item] = Have - 1;
            }
        }

        public static void Equip(LifeSheet Sheet, Dictionary<string, int> Pantry)
        {
            if (Sheet == null)
            {
                return;
            }

            string Best = null;
            if (Sheet.Rank(LifeSkill.Mining) >= 4 && Count(Pantry, "Iron Pick") > 0)
            {
                Best = "Iron Pick";
            }
            else if (Count(Pantry, "Bronze Pick") > 0 && Trades.Tier(Sheet.Tool) < 1)
            {
                Best = "Bronze Pick";
            }

            if (Best == null || Sheet.Tool == Best)
            {
                return;
            }

            int Have = Count(Pantry, Best);
            Pantry[Best] = Have - 1;
            if (!string.IsNullOrEmpty(Sheet.Tool))
            {
                Work.Add(Pantry, Sheet.Tool, 1);
            }

            Sheet.Tool = Best;
        }
    }

    public static class Requests
    {
        public static HouseholdRequest Open(HouseholdState Home, string Item)
        {
            if (Home == null)
            {
                return null;
            }

            for (int R = 0; R < Home.Requests.Count; R++)
            {
                HouseholdRequest Note = Home.Requests[R];
                if (Note != null && Note.Open && Note.Item == Item)
                {
                    return Note;
                }
            }

            return null;
        }

        public static void Post(HouseholdState Home, string Item, string Who, string Why)
        {
            if (Home == null || string.IsNullOrEmpty(Item) || Open(Home, Item) != null)
            {
                return;
            }

            HouseholdRequest Note = new HouseholdRequest();
            Note.Item = Item;
            Note.Who = Who;
            Note.Why = Why;
            Home.Requests.Add(Note);
        }

        public static void Finish(HouseholdState Home, string Item)
        {
            HouseholdRequest Note = Open(Home, Item);
            if (Note == null)
            {
                return;
            }

            Note.Open = false;
            if (Item == Biomes.Road && Home != null)
            {
                Home.RoadOpen = true;
            }
        }

        public static void Consider(HouseholdState Home, LifeSheet Sheet, string Who)
        {
            if (Home == null || Sheet == null)
            {
                return;
            }

            OreField.Ensure(Home);
            string Name;
            if (string.IsNullOrEmpty(Who))
            {
                Name = "Smith";
            }
            else
            {
                Name = Who;
            }
            if (Sheet.Rank(LifeSkill.Blacksmithing) >= 1 && !Gather.Produces(Home, "Iron Ingot") && Stock.Count(Home.Pantry, "Iron Ingot") <= 0)
            {
                Post(Home, "Iron Ingot", Name, "The forge needs an ingot from the dungeon.");
            }

            if (Sheet.Rank(LifeSkill.Blacksmithing) >= Cookbook.IronBar.Level && !Gather.Produces(Home, "Iron"))
            {
                Post(Home, Biomes.Road, Name, "Iron is past the highland road.");
            }
        }

        public static void Deliver(HouseholdState Home)
        {
            if (Home == null)
            {
                return;
            }

            for (int R = 0; R < Home.Requests.Count; R++)
            {
                HouseholdRequest Note = Home.Requests[R];
                if (Note == null || !Note.Open)
                {
                    continue;
                }

                if (Note.Item == Biomes.Road && Home.RoadOpen)
                {
                    Note.Open = false;
                    continue;
                }

                if (Stock.Count(Home.Pantry, Note.Item) > 0)
                {
                    Note.Open = false;
                }
            }
        }
    }

    public static class SkillBook
    {
        public static SkillRecord Find(HouseholdState Home, string Id)
        {
            if (Home == null || string.IsNullOrEmpty(Id))
            {
                return null;
            }

            for (int S = 0; S < Home.Skills.Count; S++)
            {
                if (Home.Skills[S] != null && Home.Skills[S].Id == Id)
                {
                    return Home.Skills[S];
                }
            }

            return null;
        }

        public static void Store(HouseholdState Home, string Id, LifeSheet Sheet, LifeSkill Trade)
        {
            if (Home == null || Sheet == null || string.IsNullOrEmpty(Id))
            {
                return;
            }

            SkillRecord Record = Find(Home, Id);
            if (Record == null)
            {
                Record = new SkillRecord();
                Record.Id = Id;
                Home.Skills.Add(Record);
            }

            Record.Mining = Sheet.Mining;
            Record.Cooking = Sheet.Cooking;
            Record.Gardening = Sheet.Gardening;
            Record.Fishing = Sheet.Fishing;
            Record.Hunting = Sheet.Hunting;
            Record.Foraging = Sheet.Foraging;
            Record.Blacksmithing = Sheet.Blacksmithing;
            Record.Alchemy = Sheet.Alchemy;
            Record.Tool = Sheet.Tool;
            if (Trade != LifeSkill.None)
            {
                Record.Trade = Trade;
            }
        }

        public static void ReadOnto(HouseholdState Home, PlayerCharacter Who)
        {
            if (Who == null)
            {
                return;
            }

            string Id;
            if (!string.IsNullOrEmpty(Who.PartyId))
            {
                Id = Who.PartyId;
            }
            else
            {
                Id = Who.Name;
            }
            SkillRecord Record = Find(Home, Id);
            if (Record == null)
            {
                return;
            }

            CopyUp(Who.Life, Record);
            if (string.IsNullOrEmpty(Who.Life.Tool) && !string.IsNullOrEmpty(Record.Tool))
            {
                Who.Life.Tool = Record.Tool;
            }
        }

        static void CopyUp(LifeSheet Sheet, SkillRecord Record)
        {
            Raise(Sheet, LifeSkill.Mining, Record.Mining);
            Raise(Sheet, LifeSkill.Cooking, Record.Cooking);
            Raise(Sheet, LifeSkill.Gardening, Record.Gardening);
            Raise(Sheet, LifeSkill.Fishing, Record.Fishing);
            Raise(Sheet, LifeSkill.Hunting, Record.Hunting);
            Raise(Sheet, LifeSkill.Foraging, Record.Foraging);
            Raise(Sheet, LifeSkill.Blacksmithing, Record.Blacksmithing);
            Raise(Sheet, LifeSkill.Alchemy, Record.Alchemy);
        }

        static void Raise(LifeSheet Sheet, LifeSkill Skill, int Rank)
        {
            if (Sheet.Rank(Skill) < Rank)
            {
                Sheet.Set(Skill, Rank);
            }
        }
    }

    public static class WorkBook
    {
        public static void Write(ByteWriter Writer, HouseholdState Home)
        {
            if (Writer == null)
            {
                return;
            }

            int Reserved;
            if (Home == null || Home.Reserved == null)
            {
                Reserved = 0;
            }
            else
            {
                Reserved = Home.Reserved.Count;
            }
            Writer.AppendInt32(Reserved);
            if (Home != null)
            {
                foreach (KeyValuePair<string, int> ReservedStack in Home.Reserved)
                {
                    string Key2 = ReservedStack.Key;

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
                    Writer.AppendInt32(ReservedStack.Value);
                }
            }

            int Skills;
            if (Home == null)
            {
                Skills = 0;
            }
            else
            {
                Skills = Home.Skills.Count;
            }
            Writer.AppendInt32(Skills);
            if (Home != null)
            {
                for (int S = 0; S < Home.Skills.Count; S++)
                {
                    SkillRecord Record = Home.Skills[S];
                    string Id2 = Record.Id;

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
                    Writer.AppendInt32(Record.Mining);
                    Writer.AppendInt32(Record.Cooking);
                    Writer.AppendInt32(Record.Gardening);
                    Writer.AppendInt32(Record.Fishing);
                    Writer.AppendInt32(Record.Hunting);
                    Writer.AppendInt32(Record.Foraging);
                    Writer.AppendInt32(Record.Blacksmithing);
                    Writer.AppendInt32(Record.Alchemy);
                    string Tool2 = Record.Tool;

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
                    Writer.AppendInt32((int)Record.Trade);
                }
            }

            int Nodes;
            if (Home == null)
            {
                Nodes = 0;
            }
            else
            {
                Nodes = Home.Nodes.Count;
            }
            Writer.AppendInt32(Nodes);
            if (Home != null)
            {
                for (int N = 0; N < Home.Nodes.Count; N++)
                {
                    GatherNode Node = Home.Nodes[N];
                    string Id3 = Node.Id;

                    string IdOrDefault2;

                    if (Id3 != null)
                    {
                        IdOrDefault2 = Id3;
                    }
                    else
                    {
                        IdOrDefault2 = "";
                    }

                    Writer.AppendString(IdOrDefault2);
                    string Resource2 = Node.Resource;

                    string ResourceOrDefault;

                    if (Resource2 != null)
                    {
                        ResourceOrDefault = Resource2;
                    }
                    else
                    {
                        ResourceOrDefault = "";
                    }

                    Writer.AppendString(ResourceOrDefault);
                    Writer.AppendInt32((int)Node.Skill);
                    Writer.AppendInt32(Node.MinRank);
                    Writer.AppendInt32(Node.ToolTier);
                    Writer.AppendDouble(Node.ReadyAt);
                    Writer.AppendDouble(Node.Respawn);
                    Writer.AppendDouble(Node.Place.X);
                    Writer.AppendDouble(Node.Place.Y);
                    Writer.AppendDouble(Node.Place.Z);
                    string Biome2 = Node.Biome;

                    string BiomeOrDefault;

                    if (Biome2 != null)
                    {
                        BiomeOrDefault = Biome2;
                    }
                    else
                    {
                        BiomeOrDefault = "";
                    }

                    Writer.AppendString(BiomeOrDefault);
                }
            }

            int Notes;
            if (Home == null)
            {
                Notes = 0;
            }
            else
            {
                Notes = Home.Requests.Count;
            }
            Writer.AppendInt32(Notes);
            if (Home != null)
            {
                for (int R = 0; R < Home.Requests.Count; R++)
                {
                    HouseholdRequest Note = Home.Requests[R];
                    string Item2 = Note.Item;

                    string ItemOrDefault;

                    if (Item2 != null)
                    {
                        ItemOrDefault = Item2;
                    }
                    else
                    {
                        ItemOrDefault = "";
                    }

                    Writer.AppendString(ItemOrDefault);
                    string Who2 = Note.Who;

                    string WhoOrDefault;

                    if (Who2 != null)
                    {
                        WhoOrDefault = Who2;
                    }
                    else
                    {
                        WhoOrDefault = "";
                    }

                    Writer.AppendString(WhoOrDefault);
                    string Why2 = Note.Why;

                    string WhyOrDefault;

                    if (Why2 != null)
                    {
                        WhyOrDefault = Why2;
                    }
                    else
                    {
                        WhyOrDefault = "";
                    }

                    Writer.AppendString(WhyOrDefault);
                    Writer.AppendBoolean(Note.Open);
                }
            }

            Writer.AppendBoolean(Home != null && Home.RoadOpen);
            int Pouch;
            if (Home == null || Home.Pouch == null)
            {
                Pouch = 0;
            }
            else
            {
                Pouch = Home.Pouch.Count;
            }
            Writer.AppendInt32(Pouch);
            if (Home != null)
            {
                foreach (KeyValuePair<string, int> PouchStack in Home.Pouch)
                {
                    string Key3 = PouchStack.Key;

                    string KeyOrDefault2;

                    if (Key3 != null)
                    {
                        KeyOrDefault2 = Key3;
                    }
                    else
                    {
                        KeyOrDefault2 = "";
                    }

                    Writer.AppendString(KeyOrDefault2);
                    Writer.AppendInt32(PouchStack.Value);
                }
            }
        }

        public static void Read(ByteReader Reader, HouseholdState Home)
        {
            if (Reader == null || Home == null)
            {
                return;
            }

            int Reserved = Reader.ReadInt32();
            for (int I = 0; I < Reserved; I++)
            {
                string Key = Reader.ReadString();
                Home.Reserved[Key] = Reader.ReadInt32();
            }

            int Skills = Reader.ReadInt32();
            for (int I = 0; I < Skills; I++)
            {
                SkillRecord Record = new SkillRecord();
                Record.Id = Reader.ReadString();
                Record.Mining = Reader.ReadInt32();
                Record.Cooking = Reader.ReadInt32();
                Record.Gardening = Reader.ReadInt32();
                Record.Fishing = Reader.ReadInt32();
                Record.Hunting = Reader.ReadInt32();
                Record.Foraging = Reader.ReadInt32();
                Record.Blacksmithing = Reader.ReadInt32();
                Record.Alchemy = Reader.ReadInt32();
                Record.Tool = Reader.ReadString();
                Record.Trade = (LifeSkill)Reader.ReadInt32();
                Home.Skills.Add(Record);
            }

            int Nodes = Reader.ReadInt32();
            for (int I = 0; I < Nodes; I++)
            {
                GatherNode Node = new GatherNode();
                Node.Id = Reader.ReadString();
                Node.Resource = Reader.ReadString();
                Node.Skill = (LifeSkill)Reader.ReadInt32();
                Node.MinRank = Reader.ReadInt32();
                Node.ToolTier = Reader.ReadInt32();
                Node.ReadyAt = Reader.ReadDouble();
                Node.Respawn = Reader.ReadDouble();
                float X = (float)Reader.ReadDouble();
                float Y = (float)Reader.ReadDouble();
                float Z = (float)Reader.ReadDouble();
                Node.Place = new Vector3(X, Y, Z);
                Node.Biome = Reader.ReadString();
                Home.Nodes.Add(Node);
            }

            int Notes = Reader.ReadInt32();
            for (int I = 0; I < Notes; I++)
            {
                HouseholdRequest Note = new HouseholdRequest();
                Note.Item = Reader.ReadString();
                Note.Who = Reader.ReadString();
                Note.Why = Reader.ReadString();
                Note.Open = Reader.ReadBoolean();
                Home.Requests.Add(Note);
            }

            Home.RoadOpen = Reader.ReadBoolean();
            int Pouch = Reader.ReadInt32();
            for (int I = 0; I < Pouch; I++)
            {
                string Key = Reader.ReadString();
                Home.Pouch[Key] = Reader.ReadInt32();
            }
        }
    }

}
