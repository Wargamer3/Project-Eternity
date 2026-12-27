using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the rooms of a dungeon are like: how they are dug, what they are built of, what lights and fills them, and which creatures live there. A generated dungeon has one
    // from its first floor to its last, and each room of a drawn one has its own.
    public sealed class DungeonTheme
    {
        static readonly DungeonTheme[] ArrayTheme = new DungeonTheme[] { CreateCrypt(), CreateCavern(), CreateTemple(), CreateFortress() };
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
        public readonly DungeonMasonry Masonry;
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

        DungeonTheme(string Name, Color SheetColor, DungeonArchitect Architect, DungeonMasonry Masonry, string StairsUpModel, string[] ArrayCreatureTrait)
        {
            this.Name = Name;
            this.SheetColor = SheetColor;
            this.Architect = Architect;
            this.Masonry = Masonry;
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
            DungeonTheme Crypt = new DungeonTheme("Crypt", new Color(98, 112, 142), new CryptArchitect(), new GothicMasonry(), ModelRoot + "Dungeon HD/Dungeon Stairs 1.glb", new string[]
            {
                "Undead", "Spirit",
            });
            Crypt.ListLamp.Add(new DungeonLamp("Hearthvale Wall Candle", new Vector3(1f, 0.80f, 0.56f), 1.5f, 7f, 5f, 2));
            return Crypt;
        }

        // Rock with no straight line in it, lit by what grows there.
        static DungeonTheme CreateCavern()
        {
            DungeonTheme Cavern = new DungeonTheme("Cavern", new Color(124, 94, 72), new CavernArchitect(), new CavernMasonry(), ModelRoot + "Dungeon Cavern/Cavern Stairs Up.glb", new string[]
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
            DungeonTheme Temple = new DungeonTheme("Temple", new Color(168, 144, 92), new TempleArchitect(), new TempleMasonry(), ModelRoot + "Dungeon Temple/Temple Stairs Up.glb", new string[]
            {
                "Celestial", "Construct", "Dragon", "Fiend", "Kholo", "Monitor", "Serpentfolk",
            });
            Temple.ListLamp.Add(new DungeonLamp("Temple Fire Bowl", new Vector3(1f, 0.84f, 0.64f), 1.05f, 9f, 5.5f, 2));
            return Temple;
        }

        // Great halls of rubble and oak, by torchlight, where a garrison eats, sleeps and forges.
        static DungeonTheme CreateFortress()
        {
            DungeonTheme Fortress = new DungeonTheme("Fortress", new Color(150, 106, 82), new FortressArchitect(), new FortressMasonry(), ModelRoot + "Dungeon Fortress/Fortress Stairs Up.glb", new string[]
            {
                "Construct", "Giant", "Goblin", "Hobgoblin", "Kobold", "Orc", "Troll",
            });
            Fortress.ListLamp.Add(new DungeonLamp("Fortress Torch", new Vector3(1f, 0.78f, 0.54f), 1.1f, 10f, 5.5f, 2));
            return Fortress;
        }

        // What a new dungeon with this seed is like, for whoever doesn't choose.
        public static DungeonTheme GetTheme(int Seed)
        {
            return ArrayTheme[(Seed & int.MaxValue) % ArrayTheme.Length];
        }

        // What a dungeon that was saved without its theme is like.
        public static DungeonTheme GetFormerTheme(int Seed)
        {
            return ArrayTheme[(Seed & int.MaxValue) % FormerThemeCount];
        }

        // The one a dungeon or a drawn room was saved with.
        public static DungeonTheme GetNamedTheme(string Name)
        {
            foreach (DungeonTheme Theme in ArrayTheme)
            {
                if (Theme.Name == Name)
                {
                    return Theme;
                }
            }

            return null;
        }

        public static List<DungeonTheme> GetThemes()
        {
            return new List<DungeonTheme>(ArrayTheme);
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
