using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the rooms of a dungeon are like: how they are dug, what they are built of, what lights and fills them, and which creatures live there. A generated dungeon has one
    // from its first floor to its last, and each room of a drawn one has its own.
    public sealed class DungeonTheme
    {
        static readonly DungeonTheme[] ArrayTheme = new DungeonTheme[] { CreateCrypt(), CreateCavern(), CreateTemple() };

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
        // Each room and its halls have one kind.
        public readonly List<DungeonLamp> ListLamp;
        public readonly List<DungeonOrnament> ListOrnament;
        readonly string[] ArrayCreatureTrait;

        DungeonTheme(string Name, Color SheetColor, DungeonArchitect Architect, DungeonMasonry Masonry, string StairsUpModel, string[] ArrayCreatureTrait)
        {
            this.Name = Name;
            this.SheetColor = SheetColor;
            this.Architect = Architect;
            this.Masonry = Masonry;
            this.StairsUpModel = StairsUpModel;
            this.ArrayCreatureTrait = ArrayCreatureTrait;
            ListLamp = new List<DungeonLamp>();
            ListOrnament = new List<DungeonOrnament>();
        }

        // Straight rooms and narrow halls of old stone, by candlelight, where the dead are laid.
        static DungeonTheme CreateCrypt()
        {
            DungeonTheme Crypt = new DungeonTheme("Crypt", new Color(98, 112, 142), new CryptArchitect(), new GothicMasonry(), ModelRoot + "Dungeon HD/Dungeon Stairs 1.glb", new string[]
            {
                "Undead", "Spirit",
            });
            Crypt.ListLamp.Add(new DungeonLamp("Hearthvale Wall Candle", new Vector3(1f, 0.80f, 0.56f), 1.5f, 7f, 5f, 2));
            Crypt.ListOrnament.Add(new DungeonOrnament("Crypt Tomb A", 2, true));
            Crypt.ListOrnament.Add(new DungeonOrnament("Crypt Tomb B", 2, true));
            Crypt.ListOrnament.Add(new DungeonOrnament("Crypt Angel", 1, true));
            Crypt.ListOrnament.Add(new DungeonOrnament("Crypt Urn", 1, true));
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
            Cavern.ListOrnament.Add(new DungeonOrnament("Cavern Stalagmites A", 1, false));
            Cavern.ListOrnament.Add(new DungeonOrnament("Cavern Stalagmites B", 1, false));
            Cavern.ListOrnament.Add(new DungeonOrnament("Cavern Boulders A", 1, false));
            Cavern.ListOrnament.Add(new DungeonOrnament("Cavern Boulders B", 1, false));
            Cavern.ListOrnament.Add(new DungeonOrnament("Cavern Mushrooms", 1, false));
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
            Temple.ListOrnament.Add(new DungeonOrnament("Temple Serpent", 1, true));
            Temple.ListOrnament.Add(new DungeonOrnament("Temple Mask", 1, true));
            Temple.ListOrnament.Add(new DungeonOrnament("Temple Jars", 1, false));
            return Temple;
        }

        // Every floor of a generated dungeon has the same theme, which the seed of its run gives.
        public static DungeonTheme GetTheme(int Seed)
        {
            return ArrayTheme[(Seed & int.MaxValue) % ArrayTheme.Length];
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

        // Whether the creature lives in dungeons of this theme.
        public bool Houses(BestiaryEntry Creature)
        {
            if (Creature.ListStrike.Count == 0 || Creature.SpeedFeet < SlowestSpeedFeet || Creature.Size > LargestSize)
            {
                return false;
            }

            List<string> ListTraitName = new List<string>();
            foreach (string TraitPath in Creature.GetAbilityPaths())
            {
                ListTraitName.Add(SaveEffect.GetTraitName(TraitPath));
            }

            return HoldsAny(ListTraitName, ArrayCreatureTrait) && !HoldsAny(ListTraitName, ArrayStrangerTrait);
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
