using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the rooms of a dungeon are like: how they are dug, what they are built of, what lights and fills them, and which creatures live there. The style of a generated dungeon
    // says which ones its floors have, and each room of a drawn one has its own.
    public sealed class DungeonTheme
    {
        static readonly DungeonTheme[] ArrayTheme = new DungeonTheme[] { CreateCrypt(), CreateCavern(), CreateTemple(), CreateFortress() };
        // Those under the open sky.
        static readonly DungeonTheme[] ArrayOpenTheme = new DungeonTheme[] { CreatePlain(), CreateBeach(), CreateSky() };
        // The dungeons saved without their theme have one of the first.
        const int FormerThemeCount = 3;

        // Creatures with one of these don't walk the halls of a dungeon in small groups, or are one of a kind.
        static readonly string[] ArrayStrangerTrait = new string[] { "Aquatic", "Rare", "Swarm", "Troop", "Unique" };
        const string ModelRoot = "Content/Life Sim/Assets/Models/";
        const int SlowestSpeedFeet = 15;
        const CharacterAncestry.CharacterSizes LargestSize = CharacterAncestry.CharacterSizes.Large;

        public readonly string Name;
        // What its rooms are on a drawn floor.
        public readonly Color SheetColor;
        public readonly DungeonArchitect Architect;
        // Null under the open sky, where the land takes its place.
        public readonly DungeonMasonry Masonry;
        // Null for the themes closed by rock.
        public readonly LandShape Land;
        // The walls of the places nobody gets over, on an open floor. Null for the themes closed by rock.
        public readonly RuinPieces WholeWalls;
        // What is left of others, and what creatures put up around their camp.
        public readonly RuinPieces BrokenWalls;
        public readonly RuinPieces CampWalls;
        // What its walls do to the sounds.
        public readonly SoundSystem.EchoRooms Echo;
        // The model of the stairs to the floor above.
        public readonly string StairsUpModel;
        // The furniture people drink healing water from.
        public readonly string FountainName;
        // Each room and its halls have one kind.
        public readonly List<DungeonLamp> ListLamp;
        // The rooms used for something that has no kind of its own.
        public readonly DungeonRoomKind PlainRoom;
        // The files of its folder. AddRoomKind changes them.
        public List<DungeonRoomKind> ListRoomKind;
        readonly string[] ArrayCreatureTrait;

        DungeonTheme(string Name, Color SheetColor, DungeonArchitect Architect, DungeonMasonry Masonry, LandShape Land, RuinPieces WholeWalls, RuinPieces BrokenWalls, RuinPieces CampWalls,
            SoundSystem.EchoRooms Echo, string StairsUpModel, string[] ArrayCreatureTrait)
        {
            this.Name = Name;
            this.SheetColor = SheetColor;
            this.Architect = Architect;
            this.Masonry = Masonry;
            this.Land = Land;
            this.WholeWalls = WholeWalls;
            this.BrokenWalls = BrokenWalls;
            this.CampWalls = CampWalls;
            this.Echo = Echo;
            this.StairsUpModel = StairsUpModel;
            this.ArrayCreatureTrait = ArrayCreatureTrait;
            FountainName = Name + " Fountain";
            ListLamp = new List<DungeonLamp>();
            ListRoomKind = DungeonRoomKind.LoadAll(Name);
            PlainRoom = GetNamedRoomKind(Name + "/" + DungeonRoomKind.PlainName);
        }

        // Straight rooms and narrow halls of old stone, by candlelight, where the dead are laid.
        static DungeonTheme CreateCrypt()
        {
            DungeonTheme Crypt = new DungeonTheme("Crypt", new Color(98, 112, 142), new CryptArchitect(), new GothicMasonry(), null, null, null, null, SoundSystem.EchoRooms.Hall, ModelRoot + "Dungeon HD/Dungeon Stairs 1.glb", new string[]
            {
                "Undead", "Spirit",
            });
            Crypt.ListLamp.Add(new DungeonLamp("Hearthvale Wall Candle", new Vector3(1f, 0.80f, 0.56f), 1.5f, 7f, 5f, 2));
            return Crypt;
        }

        // Rock with no straight line in it, lit by what grows there.
        static DungeonTheme CreateCavern()
        {
            DungeonTheme Cavern = new DungeonTheme("Cavern", new Color(124, 94, 72), new CavernArchitect(), new CavernMasonry(), null, null, null, null, SoundSystem.EchoRooms.Cave, ModelRoot + "Dungeon Cavern/Cavern Stairs Up.glb", new string[]
            {
                "Aberration", "Beast", "Boggard", "Caligni", "Dero", "Elemental", "Fungus", "Goblin", "Kobold", "Ooze", "Orc", "Troll", "Xulgath",
            });
            Cavern.ListLamp.Add(new DungeonLamp("Cavern Teal Crystals", new Vector3(0.62f, 0.95f, 0.88f), 1.05f, 8f, 5f, 1));
            Cavern.ListLamp.Add(new DungeonLamp("Cavern Violet Crystals", new Vector3(0.80f, 0.72f, 1f), 1.1f, 8f, 5f, 1));
            return Cavern;
        }

        // Round halls, slanted ways and columns of carved sandstone, by the light of great fires.
        static DungeonTheme CreateTemple()
        {
            DungeonTheme Temple = new DungeonTheme("Temple", new Color(168, 144, 92), new TempleArchitect(), new TempleMasonry(), null, null, null, null, SoundSystem.EchoRooms.Vault, ModelRoot + "Dungeon Temple/Temple Stairs Up.glb", new string[]
            {
                "Celestial", "Construct", "Dragon", "Fiend", "Kholo", "Monitor", "Serpentfolk",
            });
            Temple.ListLamp.Add(new DungeonLamp("Temple Fire Bowl", new Vector3(1f, 0.84f, 0.64f), 1.05f, 9f, 5.5f, 2));
            return Temple;
        }

        // Great halls of rubble and oak, by torchlight, where a garrison eats, sleeps and forges.
        static DungeonTheme CreateFortress()
        {
            DungeonTheme Fortress = new DungeonTheme("Fortress", new Color(150, 106, 82), new FortressArchitect(), new FortressMasonry(), null, null, null, null, SoundSystem.EchoRooms.Hall, ModelRoot + "Dungeon Fortress/Fortress Stairs Up.glb", new string[]
            {
                "Construct", "Giant", "Goblin", "Hobgoblin", "Kobold", "Orc", "Troll",
            });
            Fortress.ListLamp.Add(new DungeonLamp("Fortress Torch", new Vector3(1f, 0.78f, 0.54f), 1.1f, 10f, 5.5f, 2));
            return Fortress;
        }

        // A meadow between banks of rock, with woods and mountains behind them.
        static DungeonTheme CreatePlain()
        {
            LandShape Meadow = new LandShape(4f, 1.9f, 4.2f, 10f, 150f, 0.6f, 0.035f);
            return new DungeonTheme("Plain", new Color(112, 138, 84), new PlainArchitect(), null, Meadow, RuinPieces.Keep, RuinPieces.Broken, RuinPieces.Palisade, SoundSystem.EchoRooms.None, ModelRoot + "Dungeon Entrance/Dungeon Entrance.glb", new string[]
            {
                "Beast", "Fey", "Giant", "Goblin", "Hobgoblin", "Orc", "Plant", "Troll",
            });
        }

        // A bay of sand between two headlands, with palms behind it, where pirates keep what they take and the sea keeps the rest.
        static DungeonTheme CreateBeach()
        {
            LandShape Bay = new LandShape(2.7f, 1.1f, 4.6f, 16f, 120f, 0.75f, 0.085f, 1.45f, 11f, 1.2f, 2.1f, 8f, true);
            return new DungeonTheme("Beach", new Color(196, 176, 122), new BeachArchitect(), null, Bay, RuinPieces.Stockade, RuinPieces.Broken, RuinPieces.Palisade, SoundSystem.EchoRooms.None, ModelRoot + "Dungeon Entrance/Dungeon Entrance.glb", new string[]
            {
                "Amphibious", "Boggard", "Ghoul", "Goblin", "Orc", "Skeleton", "Zombie",
            });
        }

        // Islands that hang in the open sky, far over the land, and the bridges between them.
        static DungeonTheme CreateSky()
        {
            LandShape Islands = new LandShape(320f, 0.9f, 0.09f);
            return new DungeonTheme("Sky", new Color(126, 164, 190), new SkyArchitect(), null, Islands, RuinPieces.Cloister, RuinPieces.Colonnade, RuinPieces.Colonnade, SoundSystem.EchoRooms.None, ModelRoot + "Dungeon Entrance/Dungeon Entrance.glb", new string[]
            {
                "Air", "Celestial", "Construct", "Dragon",
            });
        }

        // What a dungeon that was saved without its theme is like.
        public static DungeonTheme GetFormerTheme(int Seed)
        {
            return ArrayTheme[(Seed & int.MaxValue) % FormerThemeCount];
        }

        // The one a kind of room is for: the path of the kind starts with it.
        public static DungeonTheme GetThemeOf(string RoomKindPath)
        {
            return GetNamedTheme(RoomKindPath.Split('/')[0]);
        }

        // The one a drawn room was saved with.
        public static DungeonTheme GetNamedTheme(string Name)
        {
            foreach (DungeonTheme Theme in ArrayTheme)
            {
                if (Theme.Name == Name)
                {
                    return Theme;
                }
            }

            foreach (DungeonTheme OpenTheme in ArrayOpenTheme)
            {
                if (OpenTheme.Name == Name)
                {
                    return OpenTheme;
                }
            }

            return null;
        }

        // Those closed by rock, which go together on a floor.
        public static List<DungeonTheme> GetThemes()
        {
            return new List<DungeonTheme>(ArrayTheme);
        }

        public static List<DungeonTheme> GetOpenThemes()
        {
            return new List<DungeonTheme>(ArrayOpenTheme);
        }

        // Whether the furniture is a lamp of some dungeon.
        public static bool HasLamp(string FurnitureName)
        {
            foreach (DungeonTheme Theme in ArrayTheme)
            {
                foreach (DungeonLamp ThemeLamp in Theme.ListLamp)
                {
                    if (ThemeLamp.Name == FurnitureName)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The one with this path, or null.
        public DungeonRoomKind GetNamedRoomKind(string RelativePath)
        {
            foreach (DungeonRoomKind RoomKind in ListRoomKind)
            {
                if (RoomKind.RelativePath == RelativePath)
                {
                    return RoomKind;
                }
            }

            return null;
        }

        // The kind that says who goes such a round on a floor under the open sky. No room is of this kind.
        public DungeonRoomKind GetPatrolKind(PatrolRoute.Kinds Kind)
        {
            string KindName = "Trail Patrol";
            if (Kind == PatrolRoute.Kinds.Wilds)
            {
                KindName = "Wild Pack";
            }

            DungeonRoomKind PatrolKind = GetNamedRoomKind(Name + "/" + KindName);
            if (PatrolKind == null)
            {
                return PlainRoom;
            }

            return PatrolKind;
        }

        // Takes the place of the one with the same path. The floors being built go on with the list they have.
        public void AddRoomKind(DungeonRoomKind NewRoomKind)
        {
            List<DungeonRoomKind> ListNewRoomKind = new List<DungeonRoomKind>(ListRoomKind);
            ListNewRoomKind.Remove(GetNamedRoomKind(NewRoomKind.RelativePath));
            ListNewRoomKind.Add(NewRoomKind);
            ListNewRoomKind.Sort((First, Second) => string.CompareOrdinal(First.RelativePath, Second.RelativePath));
            ListRoomKind = ListNewRoomKind;
        }

        // What a room used for this is like on the floor, counted from 1. The hash chooses among several, drawn by hand or not.
        public DungeonRoomKind ChooseRoomKind(DungeonPurpose Purpose, int FloorNumber, int Hash)
        {
            return ChooseRoomKind(GetRoomKinds(Purpose, FloorNumber), Hash);
        }

        // The same for a room that already has its shape.
        public DungeonRoomKind ChooseShapelessRoomKind(DungeonPurpose Purpose, int FloorNumber, int Hash)
        {
            List<DungeonRoomKind> ListChoice = GetRoomKinds(Purpose, FloorNumber);
            ListChoice.RemoveAll(HasShape);
            return ChooseRoomKind(ListChoice, Hash);
        }

        static bool HasShape(DungeonRoomKind RoomKind)
        {
            return RoomKind.Drawing != null;
        }

        List<DungeonRoomKind> GetRoomKinds(DungeonPurpose Purpose, int FloorNumber)
        {
            List<DungeonRoomKind> ListChoice = new List<DungeonRoomKind>();
            foreach (DungeonRoomKind RoomKind in ListRoomKind)
            {
                if (RoomKind.Suits(Purpose) && RoomKind.ComesOnFloor(FloorNumber))
                {
                    ListChoice.Add(RoomKind);
                }
            }

            return ListChoice;
        }

        DungeonRoomKind ChooseRoomKind(List<DungeonRoomKind> ListChoice, int Hash)
        {
            int TotalChance = 0;
            foreach (DungeonRoomKind RoomKind in ListChoice)
            {
                TotalChance += RoomKind.Chance;
            }

            if (TotalChance == 0)
            {
                return PlainRoom;
            }

            int Rank = Hash % TotalChance;
            int R = 0;
            while (Rank >= ListChoice[R].Chance)
            {
                Rank -= ListChoice[R].Chance;
                R++;
            }

            return ListChoice[R];
        }

        // Whether the creature lives in dungeons of this theme.
        public bool Houses(BestiaryEntry Creature)
        {
            return SuitsHalls(Creature) && HoldsAny(GetTraitNames(Creature), ArrayCreatureTrait);
        }

        // Whether the two are of the same kind among those that live in dungeons of this theme, as two goblins.
        public bool AreAlike(BestiaryEntry First, BestiaryEntry Second)
        {
            List<string> ListFirstTraitName = GetTraitNames(First);
            List<string> ListSecondTraitName = GetTraitNames(Second);
            foreach (string HousedTraitName in ArrayCreatureTrait)
            {
                if (ListFirstTraitName.Contains(HousedTraitName) && ListSecondTraitName.Contains(HousedTraitName))
                {
                    return true;
                }
            }

            return false;
        }

        // Whether the creature can live in a dungeon at all, with the body it has.
        public static bool SuitsHalls(BestiaryEntry Creature)
        {
            if (Creature.ListStrike.Count == 0 || Creature.SpeedFeet < SlowestSpeedFeet || Creature.Size > LargestSize || Creature.ModelPath.Length == 0)
            {
                return false;
            }

            return !HoldsAny(GetTraitNames(Creature), ArrayStrangerTrait);
        }

        static List<string> GetTraitNames(BestiaryEntry Creature)
        {
            List<string> ListTraitName = new List<string>();
            foreach (string TraitPath in Creature.GetAbilityPaths())
            {
                ListTraitName.Add(SaveEffect.GetTraitName(TraitPath));
            }

            return ListTraitName;
        }

        static bool HoldsAny(List<string> ListTraitName, string[] ArraySoughtName)
        {
            foreach (string SoughtName in ArraySoughtName)
            {
                if (ListTraitName.Contains(SoughtName))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
