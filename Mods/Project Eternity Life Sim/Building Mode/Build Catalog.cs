using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum CatalogPage { Comfort, Electronics, Surfaces, Plumbing, Decorative, Hobby, Miscellaneous, Cavern, }

    public enum PlaceRule { Floor, Surface, Wall, Ceiling, Ladder, BeamCorner, Hanging, Noticeboard, RockFace, RockHanging, RockPanel, }

    public enum ApproachSide { Front, Any, Back, }

    internal enum DrinkServiceSides { None, Shelf, Back }

    public class CatalogItem
    {
        public string Name;
        public CatalogPage Page;
        public string Description;
        public int Price;
        public int Comfort;
        public int Food;
        public int Fun;
        public int Hygiene;
        public int Room;
        public Vector3 Swatch;
        public string Model;
        // The editor's folders for this item: tags split by ", ", each a path of folders split by "/".
        public string Tags = "";
        public float ModelMeters;
        public float Span;
        public float Depth;
        public float Rise;
        public Vector3 ModelShift;
        // The size the piece gets in the world for one unit of its measured size.
        public float ModelFit;
        public PlaceRule Rule;
        internal BoxKind Kind;
        internal bool FlushWallMount;
        internal bool WallTrim;
        internal bool MountAtWallTop;
        internal float WallPegHeight;
        internal bool GroundedWallMount;
        internal string RecessProp;
        internal bool FitsRecessOnly;
        internal HangingMount Hanging;
        internal float WallMountDepth;
        internal Vector2 WallContactPoint;
        internal Vector2 WallFootPoint;
        internal float WallOverhangBottom = float.PositiveInfinity;
        internal bool MountsOnWindows;
        internal bool FlatTableProp;
        internal float NoticeContactDepth;
        internal bool RequireTabletopAtCenter;
        internal bool CounterSection;
        internal float CounterLeftJoin;
        internal float CounterRightJoin;
        internal float CounterJoinDepth;
        internal bool AlignWithFloor;
        internal bool IsFogCard;
        internal bool HasGlazing;
        internal DrinkServiceSides DrinkServiceSide;
        public bool CookingStation;
        public float Mount;
        public ApproachSide Approach;
        public int ReachTiles;
        public int SpreadTiles;
        public bool Seat;
        public int Seats = 1;
        public float SeatSurface = .44f;
        public float SeatForward; // Fraction of the furniture depth, forward from its center.
        public bool HasPointLight;
        public string FireAnimation;
    }

    internal sealed class FurnitureCollider
    {
        internal readonly BoundingBox[] ArrayBounds;
        internal readonly float[] ArrayYaw;

        internal FurnitureCollider(BoundingBox[] ArrayBounds, float[] ArrayYaw)
        {
            this.ArrayBounds = ArrayBounds;
            this.ArrayYaw = ArrayYaw;
        }
    }

    public static class BuildCatalog
    {
        // The modern furniture pack is authored several times larger than a person. Half of the measured size sits next to the older furniture.
        public const float FurniturePackFit = 0.5f;

        // Every page, as the world editor shows them.
        public static readonly CatalogPage[] Pages;
        // The pages a household buys from. A household does not dig, so the cavern dressing stays in the world editor.
        public static readonly CatalogPage[] HouseholdPages = new CatalogPage[]
        {
            CatalogPage.Comfort,
            CatalogPage.Electronics,
            CatalogPage.Surfaces,
            CatalogPage.Plumbing,
            CatalogPage.Decorative,
            CatalogPage.Hobby,
            CatalogPage.Miscellaneous,
        };

        const string TavernModels = "Content/Life Sim/Assets/Models/Build Mode/Medieval Tavern/";
        const string CaveModels = "Content/Life Sim/Assets/Models/Build Mode/Cave Of Hidden Tomb/";
        static readonly CatalogItem[] Items;
        static readonly Dictionary<string, CatalogItem> DicItemByName = new Dictionary<string, CatalogItem>();
        static readonly HashSet<string> SetFogModels;
        static readonly HashSet<string> SetGlazedFurnitureModels;
        static readonly Dictionary<string, int> DicCounterEndJoinSide;
        static readonly Dictionary<string, PieceTriangle[]> DicPlacementSurface;
        static readonly Dictionary<string, PieceTriangle[]> DicPlacementOcclusion;
        static readonly PieceTriangle[] ArrayNoticeboardDetails;
        static readonly Dictionary<string, FurnitureCollider> DicFurnitureCollision;
        static readonly Dictionary<string, BoundingBox[]> DicFurnitureOpenCollision;
        // Models whose collision is read on first use, so startup does not open every cave glb.
        static readonly HashSet<string> SetPendingCollisionModels = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

        static BuildCatalog()
        {
            Pages = new CatalogPage[]
            {
                CatalogPage.Comfort,
                CatalogPage.Electronics,
                CatalogPage.Surfaces,
                CatalogPage.Plumbing,
                CatalogPage.Decorative,
                CatalogPage.Hobby,
                CatalogPage.Miscellaneous,
                CatalogPage.Cavern,
            };
            Items = new CatalogItem[]
            {
                Item(CatalogPage.Electronics, "Computer", 800, "A desk machine. It sits on a table or counter.", 0, 0, 4, 0, 1, new Vector3(0.7f, 0.7f, 0.75f), "Content/Life Sim/Assets/Models/Build Mode/Electronics/Computer.glb", 0.601f, 0.4f, 0.4f, 0.43f, new Vector3(-0.046f, 0f, -0.017f),
                    PlaceRule.Surface),
                Item(CatalogPage.Electronics, "Wall Television", 350, "A screen for the wall. Tall furniture in front of it gets in the way.", 1, 0, 5, 0, 1, new Vector3(0.12f, 0.12f, 0.14f), "Content/Life Sim/Assets/Models/Build Mode/Electronics/Wall Television.glb", 0.908f, 1.32f, 0.08f, 0.65f,
                    new Vector3(0f, -0.44f, -0.022f), PlaceRule.Wall),
                Item(CatalogPage.Electronics, "Stereo", 200, "Music for the room.", 0, 0, 3, 0, 2, new Vector3(0.2f, 0.2f, 0.22f)),
                Item(CatalogPage.Surfaces, "Gearhead Table", 220, "A work table. Machines sit on it.", 1, 0, 1, 0, 1, new Vector3(0.35f, 0.38f, 0.42f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/Gearhead Table.glb", 0.5f, 0.53f, 0.52f, 0.36f),
                Item(CatalogPage.Hobby, "Easel", 220, "For painting, or meaning to.", 0, 0, 5, 0, 2, new Vector3(0.75f, 0.65f, 0.45f)),
                Item(CatalogPage.Hobby, "Bookshelf", 180, "Books, and a place to put them.", 0, 0, 4, 0, 3, new Vector3(0.4f, 0.26f, 0.16f)),
                Item(CatalogPage.Hobby, "Chess Table", 160, "A game that takes a while.", 1, 0, 4, 0, 1, new Vector3(0.3f, 0.32f, 0.28f)),
                Item(CatalogPage.Hobby, "Guitar", 250, "Loud, if someone plays it.", 0, 0, 6, 0, 1, new Vector3(0.6f, 0.35f, 0.18f)),
                Item(CatalogPage.Miscellaneous, "Trash Can", 30, "Where things go when they are done.", 0, 0, 0, 1, 0, new Vector3(0.35f, 0.38f, 0.4f)),
                Item(CatalogPage.Miscellaneous, "Mirror", 100, "A look at yourself.", 0, 0, 0, 2, 2, new Vector3(0.75f, 0.82f, 0.88f)),
                Item(CatalogPage.Miscellaneous, "Clock", 50, "It tells the time. That is all.", 0, 0, 0, 0, 1, new Vector3(0.85f, 0.8f, 0.7f)),
                Item(CatalogPage.Miscellaneous, "Laundry Basket", 40, "Clothes wait here.", 0, 0, 0, 1, 0, new Vector3(0.55f, 0.6f, 0.7f)),
                Item(CatalogPage.Miscellaneous, "Combat Dummy", 80, "A practice target. A character can strike it.", 0, 0, 0, 0, 0, new Vector3(0.72f, 0.2f, 0.18f), null, 0f, 0.5f, 0.5f, 0.9f),
                Item(CatalogPage.Miscellaneous, "Dungeon Gate", 0, "A doorway between two fires, over the steps down into the dungeon.", 0, 0, 0, 0, 1, new Vector3(0.42f, 0.4f, 0.37f),
                    "Content/Life Sim/Assets/Models/Dungeon Entrance/Dungeon Entrance.glb", 4.65f, 3.72f, 4.34f, 4.65f),
                Item(CatalogPage.Miscellaneous, DungeonStairs.ExitDoorwayName, 0, "A doorway between two fires, over the steps out of the dungeon.", 0, 0, 0, 0, 1, new Vector3(0.42f, 0.4f, 0.37f),
                    "Content/Life Sim/Assets/Models/Dungeon Entrance/Dungeon Entrance.glb", 4.65f, 3.72f, 4.34f, 4.65f),
                Item(CatalogPage.Miscellaneous, DungeonStairs.UpDoorwayName, 0, "A doorway between two fires, over the steps to the floor above.", 0, 0, 0, 0, 1, new Vector3(0.42f, 0.4f, 0.37f),
                    "Content/Life Sim/Assets/Models/Dungeon Entrance/Dungeon Entrance.glb", 4.65f, 3.72f, 4.34f, 4.65f),
                Item(CatalogPage.Miscellaneous, DungeonStairs.DownDoorwayName, 0, "A doorway between two fires, over the steps to the floor below.", 0, 0, 0, 0, 1, new Vector3(0.42f, 0.4f, 0.37f),
                    "Content/Life Sim/Assets/Models/Dungeon Entrance/Dungeon Entrance.glb", 4.65f, 3.72f, 4.34f, 4.65f),
                Item(CatalogPage.Miscellaneous, DungeonStairs.ExitName, 0, "The stair out of the dungeon.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.42f, 0.28f), "Content/Life Sim/Assets/Models/Dungeon HD/Dungeon Stairs 1.glb", 1f, 1.6f, 2.08f, 3.29f),
                Item(CatalogPage.Miscellaneous, DungeonStairs.UpName, 0, "The stairs to the floor above.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.42f, 0.28f), "Content/Life Sim/Assets/Models/Dungeon HD/Dungeon Stairs 1.glb", 1f, 1.6f, 2.08f, 3.29f),
                Item(CatalogPage.Miscellaneous, DungeonStairs.DownName, 0, "The stairs to the floor below, seen from the top.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.42f, 0.28f), "Content/Life Sim/Assets/Models/Dungeon HD/Dungeon Stairs Down 1.glb", .6f, 1.5f, 1.5f, .9f,
                    new Vector3(0f, -1f, 0f)),
                Item(CatalogPage.Miscellaneous, DungeonKit.ChestName, 0, "It may hold gold and more.", 0, 0, 0, 0, 1, new Vector3(0.45f, 0.32f, 0.2f), "Content/Life Sim/Assets/Models/Dungeon HD/Dungeon Chest Closed 1.glb", .573f, 1f, .61f, .573f),
                DungeonItem("Crypt Fountain", "Dungeon Fountains/Crypt Fountain", 420, "A skull spits healing water under a pointed arch.", 1.3f, 0.62f, 1.94f, PlaceRule.Wall),
                DungeonItem("Cavern Fountain", "Dungeon Fountains/Cavern Fountain", 420, "Healing water runs down the rock into a hollow.", 1.388f, 0.627f, 1.433f, PlaceRule.Wall),
                DungeonItem("Temple Fountain", "Dungeon Fountains/Temple Fountain", 420, "Healing water falls from the mouth of a carved face.", 1.3f, 0.62f, 1.78f, PlaceRule.Wall),
                DungeonItem("Fortress Fountain", "Dungeon Fountains/Fortress Fountain", 420, "Healing water falls from an iron pipe into a stone trough.", 1.3f, 0.62f, 1.674f, PlaceRule.Wall),
                DungeonItem("Iron Gate", "Dungeon Gates/Iron Gate 1", 240, "An iron gate that slides up into the rock.", 2.6f, 0.15f, 3.1f, PlaceRule.Floor),
                DungeonItem("Wide Iron Gate", "Dungeon Gates/Iron Gate 2", 380, "An iron gate that slides up into the rock.", 4.1f, 0.15f, 3.1f, PlaceRule.Floor),
                DungeonItem("Great Iron Gate", "Dungeon Gates/Iron Gate 3", 520, "An iron gate that slides up into the rock.", 5.6f, 0.15f, 3.1f, PlaceRule.Floor),
                DungeonItem("Crypt Tomb A", "Dungeon Crypt/Crypt Tomb 1", 220, "A stone tomb under a rounded lid.", 2.1f, 0.769f, 0.528f, PlaceRule.Floor),
                DungeonItem("Crypt Tomb B", "Dungeon Crypt/Crypt Tomb 2", 220, "A stone tomb under a flat lid.", 2.1f, 0.791f, 0.576f, PlaceRule.Floor),
                DungeonItem("Crypt Angel", "Dungeon Crypt/Crypt Angel", 380, "A stone angel that weeps over a grave.", 1.166f, 1.402f, 1.75f, PlaceRule.Floor),
                DungeonItem("Crypt Urn", "Dungeon Crypt/Crypt Urn", 90, "A stone urn on a tall foot.", 0.671f, 0.671f, 1.05f, PlaceRule.Floor),
                DungeonItem("Cavern Teal Crystals", "Dungeon Cavern/Cavern Teal Crystals", 160, "Crystals that shine out of a wall.", 0.95f, 0.6f, 0.88f, PlaceRule.Wall),
                DungeonItem("Cavern Violet Crystals", "Dungeon Cavern/Cavern Violet Crystals", 160, "Crystals that shine out of a wall.", 0.95f, 0.6f, 0.88f, PlaceRule.Wall),
                DungeonItem("Cavern Stalagmites A", "Dungeon Cavern/Cavern Stalagmites 1", 20, "Spires of dripstone.", 0.9f, 0.9f, 1.318f, PlaceRule.Floor),
                DungeonItem("Cavern Stalagmites B", "Dungeon Cavern/Cavern Stalagmites 2", 20, "Spires of dripstone.", 0.95f, 0.95f, 1.55f, PlaceRule.Floor),
                DungeonItem("Cavern Boulders A", "Dungeon Cavern/Cavern Boulders 1", 20, "Fallen rocks.", 1.3f, 0.9f, 0.7f, PlaceRule.Floor),
                DungeonItem("Cavern Boulders B", "Dungeon Cavern/Cavern Boulders 2", 20, "Fallen rocks.", 1.3f, 0.9f, 0.65f, PlaceRule.Floor),
                DungeonItem("Cavern Mushrooms", "Dungeon Cavern/Cavern Mushrooms", 40, "Tall mushrooms whose gills glow.", 0.906f, 0.744f, 0.938f, PlaceRule.Floor),
                DungeonItem("Temple Serpent", "Dungeon Temple/Temple Serpent", 420, "The feathered serpent, in carved sandstone.", 1.42f, 1.195f, 1.452f, PlaceRule.Floor),
                DungeonItem("Temple Mask", "Dungeon Temple/Temple Mask", 420, "The face of an old god, in carved sandstone.", 1.4f, 1.134f, 1.471f, PlaceRule.Floor),
                DungeonItem("Temple Jars", "Dungeon Temple/Temple Jars", 70, "Two clay jars with a band of glyphs.", 0.944f, 0.671f, 0.97f, PlaceRule.Floor),
                DungeonItem("Temple Fire Bowl", "Dungeon Temple/Temple Fire Bowl", 120, "A bronze bowl of embers on a stone bracket.", 0.57f, 0.54f, 0.42f, PlaceRule.Wall),
                DungeonItem("Crypt Ossuary", "Dungeon Crypt/Crypt Ossuary", 340, "Shelves of stone, filled with skulls.", 2.92f, 0.6f, 2.475f, PlaceRule.Floor),
                DungeonItem("Crypt Coffin A", "Dungeon Crypt/Crypt Coffin A", 180, "A closed coffin on a bier.", 0.92f, 2.1f, 0.814f, PlaceRule.Floor),
                DungeonItem("Crypt Coffin B", "Dungeon Crypt/Crypt Coffin B", 180, "An open coffin, with someone still in it.", 1.231f, 2.111f, 0.776f, PlaceRule.Floor),
                DungeonItem("Crypt Noble Tomb", "Dungeon Crypt/Crypt Noble Tomb", 520, "The tomb of someone who mattered, among four candles.", 1.96f, 2.92f, 1.41f, PlaceRule.Floor),
                DungeonItem("Crypt Bookcases", "Dungeon Crypt/Crypt Bookcases", 420, "Two tall cases of old books.", 2.78f, 0.55f, 2.8f, PlaceRule.Floor),
                DungeonItem("Crypt Bookcase", "Dungeon Crypt/Crypt Bookcase", 220, "A tall case of old books.", 1.38f, 0.55f, 2.8f, PlaceRule.Floor),
                DungeonItem("Crypt Reading Table", "Dungeon Crypt/Crypt Reading Table", 360, "A desk under books and scrolls, and a chair.", 2.84f, 1.44f, 1.563f, PlaceRule.Floor),
                DungeonItem("Crypt Lectern", "Dungeon Crypt/Crypt Lectern", 160, "A lectern with a heavy book on it.", 1.198f, 0.883f, 1.312f, PlaceRule.Floor),
                DungeonItem("Crypt Candles", "Dungeon Crypt/Crypt Candles", 80, "Candles on iron stands, and more on the floor.", 0.848f, 0.745f, 1.539f, PlaceRule.Floor),
                DungeonItem("Crypt Cell", "Dungeon Crypt/Crypt Cell", 300, "A cell behind rusty bars, its gate open.", 2.94f, 1.399f, 2.601f, PlaceRule.Floor),
                DungeonItem("Crypt Shackles", "Dungeon Crypt/Crypt Shackles", 60, "Chains on a wall, and whoever they held.", 1.36f, 0.959f, 1.809f, PlaceRule.Floor),
                DungeonItem("Cavern Nest", "Dungeon Cavern/Cavern Nest", 240, "A nest of branches around five large eggs.", 2.872f, 2.816f, 0.731f, PlaceRule.Floor),
                DungeonItem("Cavern Camp Fire", "Dungeon Cavern/Cavern Camp Fire", 120, "A pot over a fire in a ring of stones.", 1.195f, 1.225f, 1.618f, PlaceRule.Floor),
                DungeonItem("Cavern Tent", "Dungeon Cavern/Cavern Tent", 200, "A tent of hides.", 2.3f, 2.75f, 1.75f, PlaceRule.Floor),
                DungeonItem("Cavern Supplies", "Dungeon Cavern/Cavern Supplies", 90, "Crates, a barrel and arms, thrown together.", 1.469f, 1.128f, 1.827f, PlaceRule.Floor),
                DungeonItem("Cavern Great Teal Crystals", "Dungeon Cavern/Cavern Great Teal Crystals", 380, "Crystals as tall as a person.", 1.418f, 1.513f, 1.861f, PlaceRule.Floor),
                DungeonItem("Cavern Great Violet Crystals", "Dungeon Cavern/Cavern Great Violet Crystals", 380, "Crystals as tall as a person.", 1.453f, 1.374f, 1.563f, PlaceRule.Floor),
                DungeonItem("Cavern Giant Mushrooms", "Dungeon Cavern/Cavern Giant Mushrooms", 160, "Mushrooms taller than a person.", 1.751f, 1.597f, 2.478f, PlaceRule.Floor),
                DungeonItem("Dungeon Bones", "Dungeon Cavern/Cavern Gnawed Bones", 30, "A heap of old bones.", 1.309f, 1.282f, 0.561f, PlaceRule.Floor),
                DungeonItem("Dungeon Cage", "Dungeon Cavern/Cavern Cage", 180, "An iron cage large enough for a person.", 1.205f, 1.226f, 2.225f, PlaceRule.Floor),
                DungeonItem("Temple Arms Rack", "Dungeon Temple/Temple Arms Rack", 220, "Swords, spears and a shield on a wooden stand.", 1.258f, 0.844f, 2.006f, PlaceRule.Floor),
                DungeonItem("Temple Banner", "Dungeon Temple/Temple Banner", 140, "A griffin on a banner that hangs from a pole.", 1.23f, 0.48f, 3.02f, PlaceRule.Floor),
                DungeonItem("Temple Treasure Heap", "Dungeon Temple/Temple Treasure Heap", 900, "Coins and cups, with a sword stuck in them.", 1.315f, 1.237f, 1.144f, PlaceRule.Floor),
                DungeonItem("Temple Relic", "Dungeon Temple/Temple Relic", 640, "A golden skull on a pillar.", 0.84f, 0.84f, 1.37f, PlaceRule.Floor),
                DungeonItem("Temple Altar", "Dungeon Temple/Temple Altar", 480, "An altar set for an offering.", 2.88f, 1.44f, 1.338f, PlaceRule.Floor),
                DungeonItem("Temple Idol", "Dungeon Temple/Temple Idol", 760, "A god with a beard of tentacles.", 1.48f, 1.4f, 2.9f, PlaceRule.Floor),
                DungeonItem("Temple Pew", "Dungeon Temple/Temple Pew", 110, "A stone pew.", 2.7f, 0.62f, 0.98f, PlaceRule.Floor),
                DungeonItem("Temple Torture Rack", "Dungeon Temple/Temple Torture Rack", 260, "A rack with rollers and spikes.", 2.76f, 1.06f, 0.94f, PlaceRule.Floor),
                DungeonItem("Temple Iron Maiden", "Dungeon Temple/Temple Iron Maiden", 300, "An iron case with spikes inside.", 1.32f, 1.312f, 2.277f, PlaceRule.Floor),
                DungeonItem("Temple Stocks", "Dungeon Temple/Temple Stocks", 90, "Holes for a head and two hands.", 1.349f, 0.971f, 1.456f, PlaceRule.Floor),
                DungeonItem("Fortress Torch", "Dungeon Fortress/Fortress Torch", 60, "A torch in an iron basket.", 0.226f, 0.36f, 0.674f, PlaceRule.Wall),
                DungeonItem("Fortress Brazier", "Dungeon Fortress/Fortress Brazier", 180, "An iron brazier full of embers.", 0.613f, 0.613f, 1.175f, PlaceRule.Floor),
                DungeonItem("Fortress Table", "Dungeon Fortress/Fortress Table", 260, "A long table between two benches, with what was left of a meal.", 2.625f, 2.087f, 1.116f, PlaceRule.Floor),
                DungeonItem("Fortress Bunk", "Dungeon Fortress/Fortress Bunk", 240, "Two straw beds, one above the other.", 2.06f, 0.86f, 1.86f, PlaceRule.Floor),
                DungeonItem("Fortress Barrels", "Dungeon Fortress/Fortress Barrels", 90, "Three barrels and a bucket.", 1.286f, 0.965f, 1.401f, PlaceRule.Floor),
                DungeonItem("Fortress Stores", "Dungeon Fortress/Fortress Stores", 90, "Crates and sacks of grain.", 1.863f, 1.145f, 1.008f, PlaceRule.Floor),
                DungeonItem("Fortress Throne", "Dungeon Fortress/Fortress Throne", 900, "A tall oak throne on two steps.", 2.1f, 1.676f, 2.6f, PlaceRule.Floor),
                DungeonItem("Fortress Flag", "Dungeon Fortress/Fortress Flag", 120, "A griffin on a flag that hangs on the wall.", 1.24f, 0.125f, 1.792f, PlaceRule.Wall),
                DungeonItem("Fortress Hearth", "Dungeon Fortress/Fortress Hearth", 480, "A cauldron over a fire, under a stone hood.", 2.42f, 0.84f, 3.2f, PlaceRule.Floor),
                DungeonItem("Fortress Forge", "Dungeon Fortress/Fortress Forge", 620, "A smith's fire under a stone hood.", 2.14f, 1.182f, 3.2f, PlaceRule.Floor),
                DungeonItem("Fortress Anvil", "Dungeon Fortress/Fortress Anvil", 220, "An anvil on a log, and its hammer.", 0.828f, 0.612f, 0.831f, PlaceRule.Floor),
                DungeonItem("Fortress Shelves", "Dungeon Fortress/Fortress Shelves", 160, "Jugs, bowls and a sack on four shelves.", 1.84f, 0.4f, 2.003f, PlaceRule.Floor),
                DungeonItem("Fortress Arms", "Dungeon Fortress/Fortress Arms", 300, "Shields, swords and spears on two rails.", 2.4f, 0.3f, 2.121f, PlaceRule.Wall),
                DungeonItem("Camp Tent", "Dungeon Plain/Camp Tent", 220, "A tent of thick canvas, open in front.", 3.395f, 4.352f, 2.599f, PlaceRule.Floor),
                DungeonItem("Camp Pavilion", "Dungeon Plain/Camp Pavilion", 260, "A round roof of canvas on eight poles.", 3.863f, 3.504f, 3.245f, PlaceRule.Floor),
                DungeonItem("Camp Canopy", "Dungeon Plain/Camp Canopy", 120, "A sheet of canvas tied to four poles.", 3.987f, 3.568f, 2.766f, PlaceRule.Floor),
                DungeonItem("Camp Barricade", "Dungeon Plain/Camp Barricade", 60, "Sharpened stakes on a log.", 2.562f, 1.527f, 1.55f, PlaceRule.Floor),
                DungeonItem("Camp Arms", "Dungeon Plain/Camp Arms", 180, "Spears on a wooden rack.", 1.897f, 1.215f, 1.904f, PlaceRule.Floor),
                DungeonItem("Camp Crates", "Dungeon Plain/Camp Crates", 90, "Wooden chests, one of them open.", 2.205f, 1.396f, 1.62f, PlaceRule.Floor),
                DungeonItem("Camp Torch", "Dungeon Plain/Camp Torch", 40, "A torch on a pole stuck in the ground.", 0.248f, 0.252f, 1.763f, PlaceRule.Floor),
                DungeonItem("Camp Banner", "Dungeon Plain/Camp Banner", 90, "A red banner on a tall pole.", 0.623f, 0.095f, 3.642f, PlaceRule.Floor),
                DungeonItem("Camp Standard", "Dungeon Plain/Camp Standard", 110, "A red standard as tall as a tent.", 1.465f, 0.243f, 3.324f, PlaceRule.Floor),
                DungeonItem("Camp Dummy", "Dungeon Plain/Camp Dummy", 80, "Armor on a pole, for practice.", 0.761f, 0.654f, 2.067f, PlaceRule.Floor),
                DungeonItem("Camp Palisade", "Dungeon Plain/Camp Palisade", 140, "A wall of logs.", 3.427f, 0.401f, 4.049f, PlaceRule.Floor),
                DungeonItem("Camp Gateway", "Dungeon Plain/Camp Gateway", 120, "Two logs that carry two others.", 4.468f, 0.622f, 4.517f, PlaceRule.Floor),
                DungeonItem("Ruin Rubble", "Dungeon Plain/Ruin Rubble", 10, "Stones that fell from a wall.", 1.464f, 1.362f, 0.729f, PlaceRule.Floor),
                DungeonItem("Ruin Great Rubble", "Dungeon Plain/Ruin Great Rubble", 20, "A whole wall, fallen down.", 3.787f, 4.09f, 1.343f, PlaceRule.Floor),
                DungeonItem("Ruin Column", "Dungeon Plain/Ruin Column", 160, "A column that carries nothing any more.", 1.402f, 1.402f, 4.033f, PlaceRule.Floor),
                DungeonItem("Ruin Fallen Column", "Dungeon Plain/Ruin Fallen Column", 90, "A column on the ground, beside its foot.", 4.103f, 1.425f, 1.299f, PlaceRule.Floor),
                DungeonItem("Ruin Column Stub", "Dungeon Plain/Ruin Column Stub", 60, "The foot of a broken column.", 0.952f, 0.952f, 1.683f, PlaceRule.Floor),
                DungeonItem("Ruin Statue", "Dungeon Plain/Ruin Statue", 420, "A statue of a robed god without its head.", 1.157f, 1.683f, 3.492f, PlaceRule.Floor),
                DungeonItem("Pirate Shack", "Dungeon Beach/Pirate Shack", 360, "A hut of ship planks, open in front and behind.", 4.593f, 4.605f, 4.61f, PlaceRule.Floor),
                DungeonItem("Pirate Lean-To", "Dungeon Beach/Pirate Lean-To", 300, "A shed of ship planks with a counter behind it.", 4.536f, 5.064f, 3.43f, PlaceRule.Floor),
                DungeonItem("Pirate Awning", "Dungeon Beach/Pirate Awning", 180, "A sailcloth on a frame of beams.", 6.926f, 4.709f, 3.46f, PlaceRule.Floor),
                DungeonItem("Pirate Tower", "Dungeon Beach/Pirate Tower", 640, "A watchtower of beams and planks.", 4.349f, 4.626f, 10.8f, PlaceRule.Floor),
                DungeonItem("Pirate Cannon", "Dungeon Beach/Pirate Cannon", 700, "A ship cannon on its carriage, and its shot.", 2.132f, 2.623f, 1.11f, PlaceRule.Floor),
                DungeonItem("Pirate Crates", "Dungeon Beach/Pirate Crates", 90, "Two ship crates, with what did not fit in them.", 2.393f, 1.952f, 1.59f, PlaceRule.Floor),
                DungeonItem("Pirate Barrels", "Dungeon Beach/Pirate Barrels", 90, "Barrels of rum, two of them still full.", 1.871f, 1.732f, 1.34f, PlaceRule.Floor),
                DungeonItem("Pirate Gibbet", "Dungeon Beach/Pirate Gibbet", 160, "An iron cage that hangs from a post.", 2.037f, 0.592f, 4.59f, PlaceRule.Floor),
                DungeonItem("Pirate Table", "Dungeon Beach/Pirate Table", 260, "A table where a crew shared its wine and its gold.", 2.196f, 2.548f, 1.33f, PlaceRule.Floor),
                DungeonItem("Pirate Plunder", "Dungeon Beach/Pirate Plunder", 900, "A chest of coins beside the wheel of a ship.", 2.554f, 1.665f, 2.01f, PlaceRule.Floor),
                DungeonItem("Pirate Flag", "Dungeon Beach/Pirate Flag", 90, "A skull and two bones on black cloth.", 1.497f, 0.294f, 4.8f, PlaceRule.Floor),
                DungeonItem("Fishing Rack", "Dungeon Beach/Fishing Rack", 70, "Fish hung out to dry, and a basket of them.", 2.192f, 1.118f, 2.07f, PlaceRule.Floor),
                DungeonItem("Jolly Boat", "Dungeon Beach/Jolly Boat", 320, "A rowing boat, pulled up on the sand.", 2.29f, 7.103f, 1.16f, PlaceRule.Floor),
                DungeonItem("Boat Shelter", "Dungeon Beach/Boat Shelter", 200, "A rowing boat turned over on two logs: enough of a roof.", 7.102f, 2.659f, 1.79f, PlaceRule.Floor),
                DungeonItem("Shore Shells", "Dungeon Beach/Shore Shells", 20, "Large shells and a starfish.", 1.166f, 1.165f, 0.26f, PlaceRule.Floor),
                DungeonItem("Shore Driftwood", "Dungeon Beach/Shore Driftwood", 10, "A trunk the sea brought back.", 2.817f, 1.536f, 0.42f, PlaceRule.Floor),
                DungeonItem("Shore Flotsam", "Dungeon Beach/Shore Flotsam", 20, "What was left of a deck, with a barrel and a crate.", 2.953f, 2.203f, 0.33f, PlaceRule.Floor),
                DungeonItem("Shore Rocks", "Dungeon Beach/Shore Rocks", 20, "Rocks the waves break on.", 3.306f, 2.902f, 1.68f, PlaceRule.Floor),
                DungeonItem("Shore Boulders", "Dungeon Beach/Shore Boulders", 20, "Boulders worn smooth by the sea.", 1.879f, 1.676f, 0.84f, PlaceRule.Floor),
                DungeonItem("Sky Column", "Dungeon Sky/Sky Column", 260, "A column of pale stone that still stands.", 1.58f, 1.501f, 6.0f, PlaceRule.Floor),
                DungeonItem("Sky Broken Column", "Dungeon Sky/Sky Broken Column", 120, "A column of pale stone without its top.", 1.378f, 1.378f, 4.41f, PlaceRule.Floor),
                DungeonItem("Sky Fallen Column", "Dungeon Sky/Sky Fallen Column", 90, "A column of pale stone on the ground, beside its foot.", 5.622f, 1.604f, 1.45f, PlaceRule.Floor),
                DungeonItem("Sky Rubble", "Dungeon Sky/Sky Rubble", 20, "What fell from a wall of pale stone.", 2.451f, 1.331f, 0.82f, PlaceRule.Floor),
                DungeonItem("Sky Rail", "Dungeon Sky/Sky Rail", 140, "A balustrade, for the edge of a terrace.", 4.0f, 0.409f, 1.02f, PlaceRule.Floor),
                DungeonItem("Sky Broken Rail", "Dungeon Sky/Sky Broken Rail", 70, "A balustrade that lost some of its posts.", 4.0f, 0.408f, 1.02f, PlaceRule.Floor),
                DungeonItem("Sky Messenger", "Dungeon Sky/Sky Messenger", 460, "A statue of a messenger of the sky, on its steps.", 1.9f, 1.9f, 3.59f, PlaceRule.Floor),
                DungeonItem("Sky Hero", "Dungeon Sky/Sky Hero", 460, "A statue of a hero who points far away, on its steps.", 1.9f, 1.9f, 3.59f, PlaceRule.Floor),
                DungeonItem("Sky Urn", "Dungeon Sky/Sky Urn", 180, "An urn on the foot of a column.", 0.979f, 0.978f, 1.52f, PlaceRule.Floor),
                DungeonItem("Sky Bell", "Dungeon Sky/Sky Bell", 900, "A bell under a vault of pale stone.", 4.489f, 4.489f, 5.72f, PlaceRule.Floor),
                DungeonItem("Sky Shrine", "Dungeon Sky/Sky Shrine", 900, "A guardian under a vault of pale stone.", 4.489f, 4.489f, 5.72f, PlaceRule.Floor),
                DungeonItem("Harpy Nest", "Dungeon Sky/Harpy Nest", 80, "Branches woven by claws, and three eggs.", 3.847f, 3.805f, 1.26f, PlaceRule.Floor),
                DungeonItem("Drake Nest", "Dungeon Sky/Drake Nest", 160, "Whole branches woven into a nest, and one egg.", 4.267f, 4.081f, 1.41f, PlaceRule.Floor),
                DungeonItem("Rope Bridge Span A", "Dungeon Sky/Rope Bridge Span A", 60, "Planks between four ropes, to hang after another span.", 2.98f, 1.5f, 1.06f, PlaceRule.Floor),
                DungeonItem("Rope Bridge Span B", "Dungeon Sky/Rope Bridge Span B", 60, "Planks between four ropes, to hang after another span.", 2.98f, 1.5f, 1.06f, PlaceRule.Floor),
                DungeonItem("Rope Bridge Posts", "Dungeon Sky/Rope Bridge Posts", 80, "Two posts that hold the ropes of a bridge.", 3.56f, 1.7f, 1.5f, PlaceRule.Floor),
                Item(CatalogPage.Miscellaneous, "Tent", 120, "A camp bed. Sleep here and the rest still counts.", 4, 0, 0, 0, 0, new Vector3(0.45f, 0.42f, 0.28f)),
                Item(CatalogPage.Hobby, "Garden Plot", 60, "A patch of soil for herbs and vegetables.", 0, 2, 0, 0, 1, new Vector3(0.35f, 0.45f, 0.22f)),
                Item(CatalogPage.Hobby, "Fishing Spot", 80, "A place to sit and fish.", 0, 2, 1, 0, 0, new Vector3(0.3f, 0.45f, 0.62f)),
                Item(CatalogPage.Hobby, "Forge", 400, "A blacksmith's fire.", 0, 0, 0, 0, 1, new Vector3(0.4f, 0.28f, 0.22f)),
                Item(CatalogPage.Hobby, "Alchemy Bench", 350, "Bottles, burners, and a working surface.", 0, 0, 0, 0, 1, new Vector3(0.45f, 0.55f, 0.35f)),
                PackItem(CatalogPage.Electronics, "Kitchen Fridge", 500, "A tall fridge.", 0, 6, 0, 0, 1, new Vector3(0.7f, 0.72f, 0.75f), "Content/Life Sim/Assets/Models/Build Mode/Appliances/Kitchen_Fridge.glb", 3.308f, 0.927f, 0.930f, 2.364f, new Vector3(0.000f, -0.007f, -0.067f), PlaceRule.Floor),
                PackItem(CatalogPage.Electronics, "Oven", 350, "A kitchen oven.", 0, 4, 0, 0, 1, new Vector3(0.7f, 0.72f, 0.75f), "Content/Life Sim/Assets/Models/Build Mode/Appliances/Kitchen_Oven.glb", 1.617f, 0.722f, 0.801f, 1.156f, new Vector3(0.000f, 0.000f, -0.055f), PlaceRule.Floor),
                PackItem(CatalogPage.Electronics, "Large Oven", 480, "A wider oven.", 0, 5, 0, 0, 1, new Vector3(0.7f, 0.72f, 0.75f), "Content/Life Sim/Assets/Models/Build Mode/Appliances/Kitchen_Oven_Large.glb", 1.593f, 0.837f, 0.765f, 1.138f, new Vector3(0.000f, 0.000f, -0.022f), PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "Bunk Bed", 400, "Two bunks, one footprint.", 7, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Bed_Bunk.glb", 3.031f, 1.550f, 2.857f, 2.166f, new Vector3(-0.186f, 0.028f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "King Bed", 520, "A wide bed. Two can sleep.", 8, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Bed_King.glb", 1.215f, 2.190f, 2.825f, 0.868f, new Vector3(0.000f, 0.000f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "Single Bed", 320, "A bed for one.", 6, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Bed_Single.glb", 1.355f, 1.414f, 2.816f, 0.968f, new Vector3(-0.023f, 0.000f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "Chair 1", 80, "A seat for one.", 3, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Chair_1.glb", 1.768f, 0.544f, 0.590f, 1.263f, new Vector3(0.000f, 0.003f, 0.032f), PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "Chair 2", 80, "A seat for one.", 3, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Chair_2.glb", 1.689f, 0.544f, 0.590f, 1.207f, new Vector3(0.000f, 0.003f, 0.032f), PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "Chair 3", 80, "A seat for one.", 3, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Chair_3.glb", 1.694f, 0.544f, 0.599f, 1.211f, new Vector3(0.000f, 0.007f, 0.038f), PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "Chair 4", 80, "A seat for one.", 3, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Chair_4.glb", 1.768f, 0.544f, 0.590f, 1.263f, new Vector3(0.000f, 0.003f, 0.032f), PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "Corner Couch", 420, "An L-shaped couch.", 7, 0, 1, 0, 1, new Vector3(0.45f, 0.32f, 0.55f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Couch_L.glb", 2.261f, 4.012f, 3.092f, 1.616f, new Vector3(0.492f, 0.015f, -0.783f), PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "Large Couch 1", 360, "A long couch.", 6, 0, 1, 0, 1, new Vector3(0.45f, 0.32f, 0.55f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Couch_Large1.glb", 2.106f, 3.913f, 1.424f, 1.505f, new Vector3(0.000f, 0.000f, -0.321f), PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "Large Couch 2", 360, "A long couch.", 6, 0, 1, 0, 1, new Vector3(0.45f, 0.32f, 0.55f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Couch_Large2.glb", 2.108f, 3.710f, 1.424f, 1.506f, new Vector3(0.000f, 0.015f, -0.229f), PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "Large Couch 3", 380, "A long low couch.", 6, 0, 1, 0, 1, new Vector3(0.45f, 0.32f, 0.55f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Couch_Large3.glb", 1.088f, 5.063f, 2.159f, 0.778f, new Vector3(-0.020f, 0.015f, -0.179f), PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "Medium Couch 1", 280, "A couch for two or three.", 5, 0, 1, 0, 1, new Vector3(0.45f, 0.32f, 0.55f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Couch_Medium1.glb", 1.910f, 3.350f, 1.575f, 1.365f, new Vector3(0.000f, 0.013f, 0.082f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "Medium Couch 2", 280, "A couch for two or three.", 5, 0, 1, 0, 1, new Vector3(0.45f, 0.32f, 0.55f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Couch_Medium2.glb", 1.959f, 3.229f, 1.429f, 1.400f, new Vector3(0.000f, 0.000f, -0.054f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "Small Couch 1", 200, "A short couch.", 4, 0, 0, 0, 1, new Vector3(0.45f, 0.32f, 0.55f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Couch_Small1.glb", 1.910f, 2.062f, 1.575f, 1.365f, new Vector3(0.000f, 0.013f, 0.082f), PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "Small Couch 2", 200, "A short couch.", 4, 0, 0, 0, 1, new Vector3(0.45f, 0.32f, 0.55f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Couch_Small2.glb", 1.269f, 1.510f, 1.424f, 0.907f, new Vector3(0.000f, 0.000f, -0.321f), PlaceRule.Floor),
                PackItem(CatalogPage.Comfort, "Stool", 40, "A backless seat.", 2, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Comfort/Stool.glb", 1.372f, 0.483f, 0.507f, 0.981f, new Vector3(0.000f, 0.009f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Carpet 1", 90, "A rug. You can walk on it.", 1, 0, 0, 0, 2, new Vector3(0.45f, 0.32f, 0.55f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Carpet_1.glb", 0.037f, 1.523f, 2.210f, 0.026f, new Vector3(-0.007f, 0.001f, 0.009f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Carpet 2", 110, "A rug. You can walk on it.", 1, 0, 0, 0, 2, new Vector3(0.45f, 0.32f, 0.55f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Carpet_2.glb", 0.037f, 2.210f, 2.274f, 0.026f, new Vector3(-0.091f, 0.001f, -0.033f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Round Carpet", 80, "A round rug. You can walk on it.", 1, 0, 0, 0, 2, new Vector3(0.45f, 0.32f, 0.55f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Carpet_Round.glb", 0.016f, 1.781f, 1.809f, 0.011f, new Vector3(0.000f, 0.000f, 0.000f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Short Round Column", 80, "A short round column.", 0, 0, 0, 0, 2, new Vector3(0.5f, 0.48f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Column_Round1.glb", 1.773f, 1.001f, 1.052f, 1.267f, new Vector3(0.000f, 0.000f, 0.000f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Round Column", 120, "A round column.", 0, 0, 0, 0, 2, new Vector3(0.5f, 0.48f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Column_Round2.glb", 4.001f, 1.001f, 1.052f, 2.859f, new Vector3(0.000f, 0.000f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Tall Round Column", 160, "A tall round column.", 0, 0, 0, 0, 2, new Vector3(0.5f, 0.48f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Column_Round3.glb", 5.429f, 1.001f, 1.052f, 3.880f, new Vector3(0.000f, 0.000f, 0.000f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Square Column", 120, "A square column.", 0, 0, 0, 0, 2, new Vector3(0.5f, 0.48f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Column_SquareBig.glb", 4.159f, 0.648f, 0.648f, 2.972f, new Vector3(0.000f, 0.000f, 0.000f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Short Square Column", 80, "A short square column.", 0, 0, 0, 0, 2, new Vector3(0.5f, 0.48f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Column_SquareSmall.glb", 2.447f, 0.648f, 0.648f, 1.749f, new Vector3(0.000f, 0.000f, 0.000f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Double Curtains", 120, "Curtains for a wide window.", 0, 0, 0, 0, 2, new Vector3(0.45f, 0.32f, 0.55f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Curtains_Double.glb", 4.344f, 2.479f, 0.341f, 3.105f, new Vector3(-0.040f, 0.006f, 0.124f),
                    PlaceRule.Wall),
                PackItem(CatalogPage.Decorative, "Curtains", 70, "Curtains for one window.", 0, 0, 0, 0, 2, new Vector3(0.45f, 0.32f, 0.55f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Curtains_Single.glb", 4.344f, 1.166f, 0.341f, 3.105f, new Vector3(-0.040f, 0.000f, 0.183f),
                    PlaceRule.Wall),
                PackItem(CatalogPage.Decorative, "Houseplant 1", 40, "A pot of leaves.", 0, 0, 0, 0, 3, new Vector3(0.28f, 0.5f, 0.3f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Houseplant_1.glb", 0.717f, 0.550f, 0.496f, 0.513f, new Vector3(-0.093f, -0.002f, -0.024f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Houseplant 2", 25, "A small pot of leaves.", 0, 0, 0, 0, 2, new Vector3(0.28f, 0.5f, 0.3f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Houseplant_2.glb", 0.385f, 0.179f, 0.179f, 0.275f, new Vector3(0.000f, -0.001f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Houseplant 3", 35, "A pot of leaves.", 0, 0, 0, 0, 2, new Vector3(0.28f, 0.5f, 0.3f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Houseplant_3.glb", 0.845f, 0.245f, 0.242f, 0.604f, new Vector3(-0.002f, -0.001f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Houseplant 4", 35, "A pot of leaves.", 0, 0, 0, 0, 2, new Vector3(0.28f, 0.5f, 0.3f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Houseplant_4.glb", 0.928f, 0.242f, 0.242f, 0.663f, new Vector3(0.000f, -0.001f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Houseplant 5", 30, "A low pot of leaves.", 0, 0, 0, 0, 2, new Vector3(0.28f, 0.5f, 0.3f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Houseplant_5.glb", 0.424f, 0.366f, 0.378f, 0.303f, new Vector3(-0.020f, -0.001f, 0.025f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Houseplant 6", 55, "A wide pot of leaves.", 0, 0, 0, 0, 3, new Vector3(0.28f, 0.5f, 0.3f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Houseplant_6.glb", 0.959f, 0.743f, 0.750f, 0.685f, new Vector3(-0.045f, -0.001f, 0.046f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Houseplant 7", 55, "A wide pot of leaves.", 0, 0, 0, 0, 3, new Vector3(0.28f, 0.5f, 0.3f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Houseplant_7.glb", 0.882f, 0.833f, 0.872f, 0.630f, new Vector3(-0.045f, -0.002f, -0.024f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Houseplant 8", 50, "A tall pot of leaves.", 0, 0, 0, 0, 3, new Vector3(0.28f, 0.5f, 0.3f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Houseplant_8.glb", 1.557f, 0.370f, 0.370f, 1.112f, new Vector3(0.026f, -0.001f, 0.005f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Tall Shelf", 90, "A narrow shelf.", 0, 0, 0, 0, 2, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Shelf_1.glb", 3.167f, 0.505f, 0.466f, 2.263f, new Vector3(0.000f, 0.000f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Shelf", 120, "A tall shelf.", 0, 0, 0, 0, 3, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Shelf_2.glb", 4.438f, 0.800f, 0.540f, 3.172f, new Vector3(0.000f, 0.000f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Large Shelf", 180, "A wide tall shelf.", 0, 0, 0, 0, 3, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Shelf_Large.glb", 4.438f, 2.416f, 0.540f, 3.172f, new Vector3(0.531f, 0.024f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Small Shelf 1", 40, "A short shelf for the wall.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Shelf_Small1.glb", 0.577f, 1.389f, 0.393f, 0.413f, new Vector3(0.000f, 0.021f, 0.000f),
                    PlaceRule.Wall),
                PackItem(CatalogPage.Decorative, "Small Shelf 2", 30, "A short shelf for the wall.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Shelf_Small2.glb", 0.390f, 0.743f, 0.393f, 0.279f, new Vector3(0.000f, 0.021f, 0.000f),
                    PlaceRule.Wall),
                PackItem(CatalogPage.Decorative, "Small Shelf 3", 30, "A short shelf for the wall.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Decorative/Shelf_Small3.glb", 0.390f, 0.743f, 0.393f, 0.279f, new Vector3(0.000f, 0.021f, 0.000f),
                    PlaceRule.Wall),
                PackItem(CatalogPage.Hobby, "Bookcase", 180, "A case of books.", 0, 0, 4, 0, 3, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Hobbies/Bookshelf.glb", 4.438f, 1.657f, 0.540f, 3.172f, new Vector3(0.000f, 0.024f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Ceiling Light 1", 70, "A light for the ceiling.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Ceiling1.glb", 0.822f, 0.315f, 0.312f, 0.587f, new Vector3(0.000f, 0.823f, 0.005f),
                    PlaceRule.Ceiling),
                PackItem(CatalogPage.Decorative, "Ceiling Light 2", 70, "A light for the ceiling.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Ceiling2.glb", 1.012f, 0.258f, 0.255f, 0.723f, new Vector3(0.000f, 1.013f, 0.004f),
                    PlaceRule.Ceiling),
                PackItem(CatalogPage.Decorative, "Ceiling Light 3", 60, "A light for the ceiling.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Ceiling3.glb", 0.678f, 0.384f, 0.384f, 0.484f, new Vector3(0.000f, 0.678f, 0.000f),
                    PlaceRule.Ceiling),
                PackItem(CatalogPage.Decorative, "Ceiling Light 4", 90, "A light for the ceiling.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Ceiling4.glb", 1.297f, 0.554f, 0.554f, 0.927f, new Vector3(0.000f, 1.297f, 0.000f),
                    PlaceRule.Ceiling),
                PackItem(CatalogPage.Decorative, "Ceiling Light 5", 50, "A flat light for the ceiling.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Ceiling5.glb", 0.136f, 0.380f, 0.399f, 0.097f, new Vector3(0.000f, 0.134f, 0.000f),
                    PlaceRule.Ceiling),
                PackItem(CatalogPage.Decorative, "Ceiling Light 6", 50, "A flat light for the ceiling.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Ceiling6.glb", 0.129f, 0.380f, 0.399f, 0.092f, new Vector3(0.000f, 0.126f, 0.000f),
                    PlaceRule.Ceiling),
                PackItem(CatalogPage.Decorative, "Ceiling Light", 40, "A small ceiling light.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_CeilingSingle.glb", 0.478f, 0.189f, 0.199f, 0.342f, new Vector3(0.000f, 0.476f, 0.000f),
                    PlaceRule.Ceiling),
                PackItem(CatalogPage.Decorative, "Chandelier", 220, "A hanging chandelier.", 0, 0, 0, 0, 3, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Chandelier.glb", 0.519f, 0.581f, 0.581f, 0.371f, new Vector3(0.000f, 0.519f, 0.000f),
                    PlaceRule.Ceiling),
                PackItem(CatalogPage.Decorative, "Cube Light", 80, "A cube light for the ceiling.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Cube.glb", 1.035f, 0.403f, 0.403f, 0.740f, new Vector3(0.000f, 1.034f, 0.000f),
                    PlaceRule.Ceiling),
                PackItem(CatalogPage.Decorative, "Cube Light 2", 80, "A cube light for the ceiling.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Cube2.glb", 0.922f, 0.396f, 0.458f, 0.659f, new Vector3(0.000f, 0.921f, 0.000f),
                    PlaceRule.Ceiling),
                PackItem(CatalogPage.Decorative, "Desk Light", 40, "A lamp for a table.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Desk.glb", 0.573f, 0.180f, 0.324f, 0.410f, new Vector3(0.000f, 0.000f, -0.101f), PlaceRule.Surface),
                PackItem(CatalogPage.Decorative, "Floor Light 1", 60, "A lamp for the floor.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Floor1.glb", 1.603f, 0.201f, 0.211f, 1.146f, new Vector3(0.000f, -0.014f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Floor Light 2", 50, "A lamp for the floor.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Floor2.glb", 0.757f, 0.224f, 0.235f, 0.541f, new Vector3(0.000f, 0.000f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Floor Light 3", 55, "A lamp for the floor.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Floor3.glb", 0.894f, 0.286f, 0.301f, 0.639f, new Vector3(0.000f, 0.000f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Floor Light 4", 50, "A lamp for the floor.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Floor4.glb", 0.763f, 0.251f, 0.251f, 0.545f, new Vector3(0.000f, 0.000f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Facet Light", 90, "A faceted ceiling light.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Icosahedron.glb", 0.880f, 0.359f, 0.343f, 0.629f, new Vector3(0.000f, 0.878f, 0.000f),
                    PlaceRule.Ceiling),
                PackItem(CatalogPage.Decorative, "Facet Light 2", 110, "A longer faceted ceiling light.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Icosahedron2.glb", 0.880f, 1.162f, 0.359f, 0.629f, new Vector3(0.008f, 0.880f, 0.000f),
                    PlaceRule.Ceiling),
                PackItem(CatalogPage.Decorative, "Small Light", 25, "A tiny lamp for a table.", 0, 0, 0, 0, 1, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Small.glb", 0.106f, 0.111f, 0.117f, 0.076f, new Vector3(0.000f, 0.110f, 0.000f), PlaceRule.Surface),
                PackItem(CatalogPage.Decorative, "Stand Light 1", 90, "A tall floor lamp.", 0, 0, 0, 0, 2, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Stand1.glb", 2.994f, 0.553f, 0.581f, 2.139f, new Vector3(0.000f, 0.000f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Decorative, "Stand Light 2", 90, "A tall floor lamp.", 0, 0, 0, 0, 2, new Vector3(0.9f, 0.82f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Lighting/Light_Stand2.glb", 2.945f, 0.484f, 0.484f, 2.105f, new Vector3(0.000f, 0.000f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Miscellaneous, "Fireplace", 400, "A fireplace.", 2, 0, 0, 0, 3, new Vector3(0.5f, 0.48f, 0.45f), "Content/Life Sim/Assets/Models/Build Mode/Miscellaneous/Fireplace.glb", 2.561f, 2.322f, 0.827f, 1.830f, new Vector3(0.000f, 0.000f, -0.086f), PlaceRule.Floor),
                PackItem(CatalogPage.Miscellaneous, "Cylinder Bin", 30, "A round bin.", 0, 0, 0, 1, 1, new Vector3(0.7f, 0.72f, 0.75f), "Content/Life Sim/Assets/Models/Build Mode/Miscellaneous/Trashcan_Cylindric.glb", 1.074f, 0.539f, 0.539f, 0.768f, new Vector3(0.000f, 0.000f, 0.000f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Miscellaneous, "Green Bin", 40, "A large green bin.", 0, 0, 0, 1, 1, new Vector3(0.28f, 0.5f, 0.3f), "Content/Life Sim/Assets/Models/Build Mode/Miscellaneous/Trashcan_Green.glb", 2.211f, 0.870f, 1.137f, 1.580f, new Vector3(-0.002f, 0.000f, 0.075f), PlaceRule.Floor),
                PackItem(CatalogPage.Miscellaneous, "Large Bin", 35, "A large bin.", 0, 0, 0, 1, 1, new Vector3(0.7f, 0.72f, 0.75f), "Content/Life Sim/Assets/Models/Build Mode/Miscellaneous/Trashcan_Large.glb", 1.846f, 0.874f, 0.874f, 1.319f, new Vector3(0.000f, 0.005f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Miscellaneous, "Small Bin 1", 20, "A small bin.", 0, 0, 0, 1, 1, new Vector3(0.7f, 0.72f, 0.75f), "Content/Life Sim/Assets/Models/Build Mode/Miscellaneous/Trashcan_Small1.glb", 0.712f, 0.359f, 0.219f, 0.509f, new Vector3(0.000f, 0.007f, -0.011f), PlaceRule.Floor),
                PackItem(CatalogPage.Miscellaneous, "Small Bin 2", 20, "A small bin.", 0, 0, 0, 1, 1, new Vector3(0.7f, 0.72f, 0.75f), "Content/Life Sim/Assets/Models/Build Mode/Miscellaneous/Trashcan_Small2.glb", 0.560f, 0.332f, 0.306f, 0.400f, new Vector3(0.000f, 0.070f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Plumbing, "Bathroom Tub", 600, "A tub for a long soak.", 4, 0, 1, 7, 1, new Vector3(0.9f, 0.9f, 0.92f), "Content/Life Sim/Assets/Models/Build Mode/Plumbing/Bathroom_Bathtub.glb", 1.260f, 1.149f, 2.787f, 0.901f, new Vector3(0.000f, 0.008f, 0.174f), PlaceRule.Floor),
                PackItem(CatalogPage.Plumbing, "Bathroom Mirror 1", 80, "A mirror for the wall.", 0, 0, 0, 1, 2, new Vector3(0.9f, 0.9f, 0.92f), "Content/Life Sim/Assets/Models/Build Mode/Plumbing/Bathroom_Mirror1.glb", 0.930f, 0.463f, 0.073f, 0.664f, new Vector3(0.000f, 0.465f, -0.011f),
                    PlaceRule.Wall),
                PackItem(CatalogPage.Plumbing, "Bathroom Mirror 2", 60, "A smaller wall mirror.", 0, 0, 0, 1, 2, new Vector3(0.9f, 0.9f, 0.92f), "Content/Life Sim/Assets/Models/Build Mode/Plumbing/Bathroom_Mirror2.glb", 0.774f, 0.384f, 0.027f, 0.553f, new Vector3(0.000f, 0.387f, 0.011f),
                    PlaceRule.Wall),
                PackItem(CatalogPage.Plumbing, "Shower Stall", 450, "A closed shower.", 0, 0, 0, 8, 1, new Vector3(0.9f, 0.9f, 0.92f), "Content/Life Sim/Assets/Models/Build Mode/Plumbing/Bathroom_Shower1.glb", 3.548f, 1.355f, 1.353f, 2.536f, new Vector3(-0.124f, 0.095f, 0.078f), PlaceRule.Floor),
                PackItem(CatalogPage.Plumbing, "Bathroom Sink", 180, "A sink on a stand.", 0, 0, 0, 4, 1, new Vector3(0.9f, 0.9f, 0.92f), "Content/Life Sim/Assets/Models/Build Mode/Plumbing/Bathroom_Sink.glb", 1.447f, 0.993f, 0.583f, 1.034f, new Vector3(0.000f, -0.151f, -0.104f), PlaceRule.Floor),
                PackItem(CatalogPage.Plumbing, "Bathroom Toilet", 280, "A toilet.", 0, 0, 0, 6, 1, new Vector3(0.9f, 0.9f, 0.92f), "Content/Life Sim/Assets/Models/Build Mode/Plumbing/Bathroom_Toilet.glb", 1.901f, 0.855f, 1.209f, 1.358f, new Vector3(0.000f, 0.013f, 0.054f), PlaceRule.Floor),
                PackItem(CatalogPage.Plumbing, "Bathroom Toilet 2", 220, "A smaller toilet.", 0, 0, 0, 5, 1, new Vector3(0.9f, 0.9f, 0.92f), "Content/Life Sim/Assets/Models/Build Mode/Plumbing/Bathroom_Toilet2.glb", 1.008f, 0.794f, 1.100f, 0.720f, new Vector3(0.000f, 0.013f, -0.022f), PlaceRule.Floor),
                PackItem(CatalogPage.Plumbing, "Toilet Paper", 10, "A roll on the wall.", 0, 0, 0, 1, 1, new Vector3(0.9f, 0.9f, 0.92f), "Content/Life Sim/Assets/Models/Build Mode/Plumbing/Bathroom_ToiletPaper.glb", 0.344f, 0.214f, 0.125f, 0.246f, new Vector3(0.016f, 0.098f, 0.000f), PlaceRule.Wall),
                PackItem(CatalogPage.Plumbing, "Toilet Paper Pile", 15, "Spare rolls.", 0, 0, 0, 1, 1, new Vector3(0.9f, 0.9f, 0.92f), "Content/Life Sim/Assets/Models/Build Mode/Plumbing/Bathroom_ToiletPaperPile.glb", 0.375f, 0.239f, 0.250f, 0.268f, new Vector3(0.000f, -0.002f, 0.000f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Plumbing, "Towel", 20, "A towel on the wall.", 0, 0, 0, 1, 1, new Vector3(0.9f, 0.9f, 0.92f), "Content/Life Sim/Assets/Models/Build Mode/Plumbing/Bathroom_Towel.glb", 0.654f, 0.847f, 0.115f, 0.467f, new Vector3(-0.031f, 0.621f, 0.046f), PlaceRule.Wall),
                PackItem(CatalogPage.Plumbing, "Washing Machine", 320, "Washes clothes.", 0, 0, 0, 3, 1, new Vector3(0.7f, 0.72f, 0.75f), "Content/Life Sim/Assets/Models/Build Mode/Plumbing/Bathroom_WashingMachine.glb", 1.470f, 0.923f, 0.946f, 1.051f, new Vector3(0.000f, 0.000f, -0.044f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Plumbing, "Kitchen Sink", 200, "A sink for dishes.", 0, 1, 0, 4, 1, new Vector3(0.9f, 0.9f, 0.92f), "Content/Life Sim/Assets/Models/Build Mode/Plumbing/Kitchen_Sink.glb", 1.924f, 0.722f, 0.801f, 1.375f, new Vector3(0.000f, 0.000f, -0.055f), PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Dresser 1", 160, "A low dresser.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/Drawer_1.glb", 1.353f, 1.997f, 0.799f, 0.967f, new Vector3(0.000f, 0.009f, -0.001f), PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Dresser 2", 200, "A long dresser.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/Drawer_2.glb", 1.305f, 2.884f, 0.799f, 0.933f, new Vector3(0.000f, 0.009f, -0.001f), PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Dresser 3", 220, "A long dresser.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/Drawer_3.glb", 1.577f, 2.968f, 0.955f, 1.127f, new Vector3(0.000f, 0.000f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Dresser 4", 180, "A taller dresser.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/Drawer_4.glb", 2.070f, 1.997f, 0.799f, 1.479f, new Vector3(0.000f, 0.007f, 0.004f), PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Dresser 5", 160, "A low dresser.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/Drawer_5.glb", 1.332f, 1.997f, 0.824f, 0.952f, new Vector3(0.000f, -0.011f, -0.021f), PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Kitchen Drawers 1", 140, "One row of kitchen drawers.", 0, 1, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/Kitchen_1Drawers.glb", 1.614f, 0.722f, 0.801f, 1.153f, new Vector3(0.000f, -0.007f, -0.055f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Kitchen Drawers 2", 150, "Two rows of kitchen drawers.", 0, 1, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/Kitchen_2Drawers.glb", 1.625f, 0.722f, 0.801f, 1.161f, new Vector3(0.000f, 0.000f, -0.055f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Kitchen Drawers 3", 160, "Three rows of kitchen drawers.", 0, 1, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/Kitchen_3Drawers.glb", 1.625f, 0.722f, 0.801f, 1.161f, new Vector3(0.000f, 0.000f, -0.055f),
                    PlaceRule.Floor),
                Item(CatalogPage.Surfaces, "Kitchen Cabinet 1", 140, "A kitchen cabinet.", 0, 1, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/Kitchen_Cabinet1.glb", 1.567f, 0.722f, 0.766f, 1.120f, new Vector3(-0.000f, 0.030f, -0.007f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Kitchen Cabinet 2", 140, "A kitchen cabinet.", 0, 1, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/Kitchen_Cabinet2.glb", 1.567f, 0.722f, 0.766f, 1.120f, new Vector3(0.000f, -0.007f, -0.030f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Small Kitchen Cabinet", 90, "A short kitchen cabinet.", 0, 1, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/Kitchen_CabinetSmall.glb", 0.947f, 0.615f, 0.766f, 0.677f, new Vector3(0.000f, 0.000f, -0.030f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Nightstand 1", 60, "A table beside a bed.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/NightStand_1.glb", 0.825f, 0.680f, 0.680f, 0.590f, new Vector3(0.000f, -0.004f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Nightstand 2", 70, "A table beside a bed.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/NightStand_2.glb", 0.945f, 0.680f, 0.680f, 0.676f, new Vector3(0.000f, -0.004f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Nightstand 3", 60, "A table beside a bed.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/NightStand_3.glb", 0.827f, 0.680f, 0.680f, 0.591f, new Vector3(0.000f, -0.002f, 0.000f), PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Large Round Table", 220, "A round table for several people.", 1, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/Table_RoundLarge.glb", 1.121f, 2.654f, 1.387f, 0.801f, new Vector3(0.000f, -0.005f, 0.000f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Small Round Table", 90, "A small round table.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/Table_RoundSmall.glb", 1.147f, 1.387f, 1.387f, 0.820f, new Vector3(0.000f, 0.003f, 0.000f),
                    PlaceRule.Floor),
                PackItem(CatalogPage.Surfaces, "Small Round Table 2", 90, "A small round table.", 0, 0, 0, 0, 1, new Vector3(0.55f, 0.36f, 0.18f), "Content/Life Sim/Assets/Models/Build Mode/Surfaces/Table_RoundSmall2.glb", 1.208f, 1.387f, 1.387f, 0.863f, new Vector3(0.000f, 0.063f, 0.000f),
                    PlaceRule.Floor),
                TavernItem(CatalogPage.Decorative, "Tavern Barrel", 40, "An upright wooden barrel.", 0, 0.74608f, 0.33855f, 0.33934f, 0.41034f, PlaceRule.Floor),
                TavernItem(CatalogPage.Decorative, "Tavern Bar Shelf", 180, "A wooden back bar with shelves.", 0, 2.74059f, 2.73038f, 0.38577f, 1.50733f, PlaceRule.Floor),
                TavernItem(CatalogPage.Surfaces, "Tavern Bar Counter", 180, "A long counter for serving drinks.", 0, 1.27718f, 2.77744f, 0.64641f, 0.70245f, PlaceRule.Floor),
                TavernItem(CatalogPage.Comfort, "Tavern Bench", 90, "A wooden bench with room for two.", 3, 0.44648f, 1.19762f, 0.18508f, 0.26789f, PlaceRule.Floor),
                TavernItem(CatalogPage.Decorative, "Tavern Small Bowl", 8, "An empty small bowl.", 0, 0.09415f, 0.1303f, 0.12944f, 0.05178f, PlaceRule.Surface),
                TavernItem(CatalogPage.Decorative, "Tavern Small Bowl with Food", 12, "A small bowl with food.", 0, 0.09448f, 0.1303f, 0.12944f, 0.05196f, PlaceRule.Surface),
                TavernItem(CatalogPage.Decorative, "Tavern Serving Bowl", 12, "An empty serving bowl.", 0, 0.09845f, 0.22674f, 0.22674f, 0.05415f, PlaceRule.Surface),
                TavernItem(CatalogPage.Decorative, "Tavern Serving Bowl with Food", 18, "A serving bowl with food.", 0, 0.09845f, 0.22674f, 0.22674f, 0.05415f, PlaceRule.Surface),
                TavernItem(CatalogPage.Decorative, "Tavern Large Crate", 38, "A wide wooden crate.", 0, 0.83439f, 0.72998f, 0.4477f, 0.45891f, PlaceRule.Floor),
                TavernItem(CatalogPage.Decorative, "Tavern Small Crate", 28, "A square wooden crate.", 0, 0.83335f, 0.50481f, 0.45121f, 0.45834f, PlaceRule.Floor),
                TavernItem(CatalogPage.Decorative, "Tavern Bread", 8, "A loaf for the table.", 0, 0.13044f, 0.18571f, 0.1917f, 0.07174f, PlaceRule.Surface),
                TavernItem(CatalogPage.Decorative, "Tavern Candle", 10, "A small candle for the table.", 0, 0.22774f, 0.08211f, 0.08318f, 0.12526f, PlaceRule.Surface),
                TavernItem(CatalogPage.Decorative, "Tavern Wall Candle", 15, "A candle on an iron wall bracket.", 0, 0.53962f, 0.14587f, 0.10735f, 0.29679f, PlaceRule.Wall),
                TavernItem(CatalogPage.Comfort, "Tavern Chair", 70, "A wooden chair for one.", 3, 1.0312f, 0.2285f, 0.23294f, 0.5156f, PlaceRule.Floor),
                TavernItem(CatalogPage.Decorative, "Tavern Chandelier", 100, "A hanging ring of candles.", 0, 1.90771f, 1.16734f, 1.17038f, 1.27817f, PlaceRule.Ceiling),
                TavernItem(CatalogPage.Decorative, "Tavern Hanging Cooking Pot", 120, "A hanging cauldron and hearth.", 0, 6.45955f, 1.36442f, 1.15139f, 2.77761f, PlaceRule.Floor),
                TavernItem(CatalogPage.Decorative, "Tavern Cup", 8, "An empty cup.", 0, 0.18213f, 0.06864f, 0.06864f, 0.10017f, PlaceRule.Surface),
                TavernItem(CatalogPage.Decorative, "Tavern Cup with Ale", 10, "A cup filled with ale.", 0, 0.18213f, 0.06864f, 0.06864f, 0.10017f, PlaceRule.Surface),
                TavernItem(CatalogPage.Decorative, "Tavern Deer Mount", 65, "A deer mount for the wall.", 0, 1.15008f, 0.3934f, 0.43235f, 0.63255f, PlaceRule.Wall),
                TavernItem(CatalogPage.Decorative, "Tavern Fire Pit", 90, "A hearth with logs and embers.", 0, 1.44808f, 0.99443f, 0.64731f, 0.79644f, PlaceRule.Floor),
                TavernItem(CatalogPage.Decorative, "Tavern Fork", 4, "A fork for a place setting.", 0, 0.01102f, 0.02577f, 0.12725f, 0.00606f, PlaceRule.Surface),
                TavernItem(CatalogPage.Decorative, "Tavern Glass Bottle", 12, "A glass bottle for the bar.", 0, 0.46755f, 0.07775f, 0.07775f, 0.25715f, PlaceRule.Surface),
                TavernItem(CatalogPage.Decorative, "Tavern Wall Hook", 8, "A small metal hook.", 0, 0.07938f, 0.06965f, 0.01818f, 0.04366f, PlaceRule.Wall),
                TavernItem(CatalogPage.Decorative, "Tavern Jug", 16, "A handled jug for the table.", 0, 0.33342f, 0.12558f, 0.16135f, 0.18338f, PlaceRule.Surface),
                TavernItem(CatalogPage.Decorative, "Tavern Table Knife", 4, "A knife for a place setting.", 0, 0.02288f, 0.0147f, 0.12179f, 0.01258f, PlaceRule.Surface),
                TavernItem(CatalogPage.Decorative, "Tavern Lantern", 24, "A small lantern.", 0, 0.44137f, 0.0945f, 0.09452f, 0.24275f, PlaceRule.Surface),
                TavernItem(CatalogPage.Decorative, "Tavern Mug", 8, "An empty handled mug.", 0, 0.22273f, 0.10466f, 0.14689f, 0.1225f, PlaceRule.Surface),
                TavernItem(CatalogPage.Decorative, "Tavern Mug with Ale", 10, "A handled mug filled with ale.", 0, 0.24005f, 0.10466f, 0.14689f, 0.13203f, PlaceRule.Surface),
                TavernItem(CatalogPage.Decorative, "Tavern Notice Board", 45, "A wood-framed notice board.", 0, 1.09799f, 1.03912f, 0.06721f, 0.6039f, PlaceRule.Wall),
                TavernItem(CatalogPage.Decorative, "Tavern Wall Notices", 12, "Paper notices for the wall.", 0, 0.76869f, 0.86166f, 0.02443f, 0.42278f, PlaceRule.Wall),
                TavernItem(CatalogPage.Decorative, "Tavern Short Rope", 12, "A short length of hanging rope.", 0, 0.67332f, 1.56415f, 0.18757f, 0.37032f, PlaceRule.Wall),
                TavernItem(CatalogPage.Decorative, "Tavern Long Rope", 18, "A long length of hanging rope.", 0, 1.77124f, 2.61854f, 0.30156f, 0.97418f, PlaceRule.Wall),
                TavernItem(CatalogPage.Decorative, "Tavern Sack", 18, "A sack for storing supplies.", 0, 0.79918f, 0.27036f, 0.35748f, 0.43955f, PlaceRule.Floor),
                TavernDressing("Tavern Stone Path", 20, "A worn track with scattered stones.", 2.461501598f, 0.136043087f, 4.892132282f, PlaceRule.Floor),
                TavernDressing("Tavern Wall Ivy 1", 12, "A patch of climbing ivy that mounts to a wall.", 1.186853647f, 1.080691457f, 0.213232443f, PlaceRule.Wall),
                TavernDressing("Tavern Wall Ivy 2", 12, "A patch of climbing ivy that mounts to a wall.", 1.144294262f, 0.877810478f, 0.104476944f, PlaceRule.Wall),
                TavernDressing("Tavern Wall Ivy 3", 12, "A patch of climbing ivy that mounts to a wall.", 1.511712551f, 1.485695124f, 0.145828113f, PlaceRule.Wall),
                TavernDressing("Tavern Wall Ivy 4", 12, "A patch of climbing ivy that mounts to a wall.", 1.845788360f, 1.004086733f, 0.224112302f, PlaceRule.Wall),
                TavernDressing("Tavern Wall Ivy 5", 12, "A patch of climbing ivy that mounts to a wall.", 1.726427794f, 0.778892636f, 0.099658340f, PlaceRule.Wall),
                TavernDressing("Tavern Edge Ivy", 12, "A patch of climbing ivy that mounts to a wall.", 1.504187107f, 1.414635897f, 0.406674147f, PlaceRule.Wall),
                TavernDressing("Tavern Ground Debris 1", 4, "A patch of leaves and ground debris.", 0.822317362f, 0.128267109f, 0.762695551f, PlaceRule.Floor),
                TavernDressing("Tavern Ground Debris 2", 4, "A patch of leaves and ground debris.", 0.989359856f, 0.066055544f, 0.949368536f, PlaceRule.Floor),
                TavernDressing("Tavern Ground Debris 3", 4, "A patch of leaves and ground debris.", 0.989400029f, 0.070754707f, 0.988324165f, PlaceRule.Floor),
                TavernDressing("Tavern Ground Debris 4", 4, "A patch of leaves and ground debris.", 0.658953011f, 0.100478023f, 0.631272435f, PlaceRule.Floor),
                TavernDressing("Tavern Bush", 18, "A leafy shrub.", 2.170686483f, 1.563987374f, 1.569862604f, PlaceRule.Floor),
                TavernDressing("Tavern Grass Patch", 5, "A patch of tall grass.", 0.984587550f, 0.903010309f, 1.095965743f, PlaceRule.Floor),
                TavernDressing("Tavern Short Grass 1", 4, "A low patch of grass.", 0.764016986f, 0.377843410f, 0.756400466f, PlaceRule.Floor),
                TavernDressing("Tavern Short Grass 2", 4, "A broad patch of short grass.", 0.976097167f, 0.555338085f, 1.112773418f, PlaceRule.Floor),
                TavernDressing("Tavern Wildflowers", 7, "Wildflowers growing among the grass.", 1.008547425f, 0.968401372f, 1.112773538f, PlaceRule.Floor),
                TavernWindowTrim("Tavern Window Awning", 30, "A wooden awning for a wall or window.", 1.089652061f, 0.741323769f, 1.312231302f),
                TavernWindowTrim("Tavern Window Shutter", 15, "A wooden shutter that mounts to a wall or window.", 0.570627868f, 1.313693047f, 0.099580109f),
                TavernDressing("Tavern Ground Stone", 4, "A small stone for paths and yards.", 0.155995876f, 0.110455669f, 0.141180515f, PlaceRule.Floor),
                TavernMountainBackdrop(),
                TavernFog("Tavern Fog", 9.082216f),
                TavernFog("Tavern Fog Bank", 40.249306f),
                TavernItem(CatalogPage.Decorative, "Tavern Sign", 50, "A hanging tavern sign.", 0, 1.32022f, 0.49417f, 0.07305f, 0.72612f, PlaceRule.Wall),
                TavernItem(CatalogPage.Decorative, "Tavern Spoon", 4, "A spoon for a place setting.", 0, 0.01695f, 0.02651f, 0.12952f, 0.00932f, PlaceRule.Surface),
                TavernItem(CatalogPage.Surfaces, "Tavern Table", 110, "A wooden table for serving food.", 0, 0.88269f, 1.53026f, 0.47475f, 0.48548f, PlaceRule.Floor),
                TavernItem(CatalogPage.Surfaces, "Tavern Long Table with Cloth", 170, "A long table with a cloth.", 0, 0.96702f, 2.56478f, 0.88839f, 0.53186f, PlaceRule.Floor),
                TavernItem(CatalogPage.Surfaces, "Tavern Table with Cloth", 135, "A wooden table with a cloth.", 0, 0.88569f, 1.53026f, 0.51899f, 0.48713f, PlaceRule.Floor),
                TavernItem(CatalogPage.Surfaces, "Tavern Long Table", 145, "A long table for serving food.", 0, 0.96402f, 2.56478f, 0.79447f, 0.53021f, PlaceRule.Floor),
                TavernItem(CatalogPage.Surfaces, "Tavern Cask Stand", 45, "A wooden stand for a cask.", 0, 0.66407f, 0.78806f, 1.02401f, 0.36524f, PlaceRule.Floor),
                TavernItem(CatalogPage.Decorative, "Tavern Tap Cask", 55, "A wooden cask with a tap.", 0, 1.3799f, 0.75756f, 0.94663f, 0.75894f, PlaceRule.Floor),
                HearthvaleFloorDecoration("Rectangular Rug", 34, "A woven Hearthvale rug for a plank or stone floor.", 1.29999954f, 0.03086443f, 1.99999976f),
                HearthvaleFloorDecoration("Round Rug", 38, "A round woven Hearthvale rug for a plank or stone floor.", 2.02288413f, 0.01702941f, 1.97007549f),
                HearthvaleItem(CatalogPage.Surfaces, "Stove", 140, "A Hearthvale stove for cooking meals.", 0, 0.69738046f, 0.79928546f, 0.76942444f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Decorative, "Large Pot", 26, "A Hearthvale pot for the stove or a countertop.", 0, 0.53731593f, 0.52616307f, 0.53731593f, PlaceRule.Surface),
                HearthvaleItem(CatalogPage.Decorative, "Ladle", 8, "A Hearthvale ladle that rests on a work surface.", 0, 0.44395834f, 0.23030326f, 0.09781336f, PlaceRule.Surface),
                HearthvaleItem(CatalogPage.Surfaces, "Bar Counter", 225, "A Hearthvale counter for serving drinks.", 0, 5.60244934f, 1.21177766f, 1.65411243f, PlaceRule.Floor),
                HearthvaleBeamCorner("Bar Metal Corner A", 0.114476841f, 0.139081202f, 0.125339799f),
                HearthvaleBeamCorner("Bar Metal Corner B", 0.139179602f, 0.114304855f, 0.075074345f),
                HearthvaleDiningTable("Bar Top on Barrel", 75, "A round Hearthvale tabletop on its original barrel base.", 1.707989395f, 0.885148463f, 1.707723975f, true),
                HearthvaleCounterSection("Bar Counter Left 1.5m", 80, "The left section of a modular Hearthvale bar.", 1.601456225f, 1.207996011f, 1.650466377f, float.NaN, 0.500496477f, 0.827915582f),
                HearthvaleCounterSection("Bar Counter Left 2m", 80, "The left section of a modular Hearthvale bar.", 2.029600322f, 1.207995296f, 1.906644041f, float.NaN, 0.714568526f, 0.956004414f),
                HearthvaleCounterSection("Bar Counter Middle 3m", 80, "The middle section of a modular Hearthvale bar.", 2.994263237f, 1.208065629f, 1.050970369f, -1.498284546f, 1.501715454f, 0.524521563f),
                HearthvaleCounterSection("Bar Counter Middle 4m", 80, "The middle section of a modular Hearthvale bar.", 3.999118073f, 1.208042502f, 1.050018568f, -1.999917158f, 2.000082842f, 0.525009265f),
                HearthvaleCounterSection("Bar Counter Right 1.5m", 80, "The right section of a modular Hearthvale bar.", 1.601456195f, 1.207996011f, 1.650466377f, -0.500496492f, float.NaN, 0.827915582f),
                HearthvaleCounterSection("Bar Counter Right 2m", 80, "The right section of a modular Hearthvale bar.", 2.028531641f, 1.207995296f, 1.905578153f, -0.714036658f, float.NaN, 0.956537715f),
                HearthvaleItem(CatalogPage.Comfort, "Chair", 70, "A Hearthvale dining chair.", 3, 0.4813804f, 1.1546589f, 0.5879003f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Comfort, "Curved Bench", 100, "A curved hearth bench with two sitting places.", 3, 3.8423186f, 1.1751926f, 1.5825607f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Comfort, "Bench", 85, "A Hearthvale bench with room for two.", 3, 1.6669742f, 0.4691172f, 0.3636850f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Comfort, "Bench with Cover A", 101, "A two-seat Hearthvale bench with a side-draped cover.", 3, 1.66697425f, 0.46911719f, 0.36368497f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Comfort, "Bench with Cover B", 101, "A two-seat Hearthvale bench with a fitted cover.", 3, 1.66697425f, 0.46911719f, 0.36368497f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Comfort, "Curved Bench with Pillow", 115, "A curved Hearthvale bench with a pillow between two seats.", 3, 3.84231854f, 1.17519255f, 1.58256072f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Comfort, "Step Stool", 45, "A wooden step stool with a seat on top.", 3, 0.3500000f, 0.3500000f, 0.6862746f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Surfaces, "Table", 115, "A Hearthvale dining table.", 0, 1.6933307f, 0.8000000f, 0.9394229f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Surfaces, "Table with Tablecloth A", 135, "A Hearthvale dining table with a full cloth.", 0, 1.69333065f, 0.80000000f, 0.93942288f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Surfaces, "Table with Tablecloth B", 130, "A Hearthvale dining table with a corner drape.", 0, 1.69333065f, 0.80000000f, 0.93942288f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Surfaces, "Long Table with Tablecloth C", 165, "A long Hearthvale dining table with a cloth at the center.", 0, 3.13188255f, 0.82479711f, 1.75791973f, PlaceRule.Floor),
                HearthvaleDiningTable("Long Table", 145, "A long Hearthvale table with a bare wooden top.", 3.131882548f, 0.824797107f, 1.757919729f),
                HearthvaleDiningTable("Cut Long Table", 130, "A long Hearthvale table with a straight back edge.", 3.116945982f, 0.824797107f, 0.878959863f),
                HearthvaleDiningTable("Table E", 125, "A round Hearthvale pedestal table.", 1.585942924f, 0.949272970f, 1.585939407f, true),
                HearthvaleDiningTable("Table F", 150, "A broad Hearthvale table with a metal frame.", 3.045967579f, 0.998135704f, 1.500000894f),
                HearthvaleItem(CatalogPage.Surfaces, "Secretary Desk", 180, "A Hearthvale writing cabinet with hinged doors and sliding drawers.", 0, 1.03996897f, 1.07391131f, 0.53176606f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Decorative, "Floor Pot", 28, "A large Hearthvale earthenware pot for the floor.", 0, 0.740112633f, 0.818779755f, 0.738960236f, PlaceRule.Floor),
                HearthvaleTableProp("Pot B", 18, "A Hearthvale pot for a tabletop.", 0.188230805f, 0.499697999f, 0.186943531f),
                HearthvaleTableProp("Pot C", 18, "A Hearthvale pot for a tabletop.", 0.261109293f, 0.383925567f, 0.265228182f),
                HearthvaleTableProp("Pot D", 18, "A Hearthvale pot for a tabletop.", 0.317038491f, 0.301888595f, 0.312559128f),
                HearthvaleFloorDecoration("Ground Pottery", 8, "A low Hearthvale pottery piece for the floor.", 0.468566880f, 0.042357719f, 0.469272450f),
                HearthvaleTableProp("Vase A", 18, "A Hearthvale vase for a tabletop.", 0.181982376f, 0.403085888f, 0.185208231f),
                HearthvaleTableProp("Vase B", 18, "A Hearthvale vase for a tabletop.", 0.167254083f, 0.300809375f, 0.134418547f),
                HearthvaleTableProp("Vase C", 18, "A Hearthvale vase for a tabletop.", 0.166045725f, 0.450327933f, 0.168012634f),
                HearthvaleTableProp("Ropebound Gourd A", 14, "A Hearthvale ropebound gourd for a tabletop.", 0.035689469f, 0.399999969f, 0.037532837f),
                HearthvaleTableProp("Ropebound Gourd B", 14, "A Hearthvale ropebound gourd for a tabletop.", 0.140594125f, 0.352445363f, 0.144799203f),
                HearthvaleTableProp("Ropebound Gourd C", 14, "A Hearthvale ropebound gourd for a tabletop.", 0.126435023f, 0.549999962f, 0.141905904f),
                HearthvaleTableProp("Ropebound Gourd C1", 14, "A Hearthvale ropebound gourd for a tabletop.", 0.126435023f, 0.549999962f, 0.141905904f),
                HearthvaleTableProp("Ropebound Gourd D", 14, "A Hearthvale ropebound gourd for a tabletop.", 0.066275697f, 0.500000017f, 0.069790477f),
                HearthvaleTableProp("Ropebound Gourd E", 14, "A Hearthvale ropebound gourd for a tabletop.", 0.345975861f, 0.599999997f, 0.265160851f),
                HearthvaleTableProp("Ropebound Gourd F", 14, "A Hearthvale ropebound gourd for a tabletop.", 0.130140051f, 0.599999979f, 0.148717351f),
                HearthvaleTableProp("Figurine A", 18, "A carved Hearthvale figurine for a tabletop.", 0.255742796f, 0.395026224f, 0.155508906f),
                HearthvaleTableProp("Figurine B", 18, "A carved Hearthvale figurine for a tabletop.", 0.119610503f, 0.301115387f, 0.143167771f),
                HearthvaleTableProp("Figurine C", 18, "A carved Hearthvale figurine for a tabletop.", 0.288379252f, 0.371498765f, 0.137014080f),
                HearthvaleTableProp("Figurine D", 18, "A carved Hearthvale figurine for a tabletop.", 0.120736282f, 0.347070426f, 0.159196623f),
                HearthvaleTableProp("Card 00", 1, "An individual Hearthvale card.", 0.119999972f, 0.001000000f, 0.081257458f),
                HearthvaleTableProp("Card 01", 1, "An individual Hearthvale card.", 0.120000010f, 0.001000000f, 0.081461430f),
                HearthvaleTableProp("Card 02", 1, "An individual Hearthvale card.", 0.120000009f, 0.001000000f, 0.083255382f),
                HearthvaleTableProp("Card 03", 1, "An individual Hearthvale card.", 0.120000010f, 0.001000000f, 0.083130164f),
                HearthvaleTableProp("Card 04", 1, "An individual Hearthvale card.", 0.120000009f, 0.001000000f, 0.086141272f),
                HearthvaleTableProp("Card 05", 1, "An individual Hearthvale card.", 0.119999990f, 0.001000000f, 0.083725567f),
                HearthvaleTableProp("Card 06", 1, "An individual Hearthvale card.", 0.119999990f, 0.001000000f, 0.085500183f),
                HearthvaleTableProp("Card 07", 1, "An individual Hearthvale card.", 0.120000009f, 0.001000000f, 0.086064634f),
                HearthvaleTableProp("Card 08", 1, "An individual Hearthvale card.", 0.120000010f, 0.001000000f, 0.084380627f),
                HearthvaleTableProp("Card 09", 1, "An individual Hearthvale card.", 0.119999990f, 0.001000000f, 0.085303469f),
                HearthvaleTableProp("Card 10", 1, "An individual Hearthvale card.", 0.120000010f, 0.001000000f, 0.087751317f),
                HearthvaleTableProp("Card 11", 1, "An individual Hearthvale card.", 0.119999990f, 0.001000000f, 0.086648226f),
                HearthvaleTableProp("Card 12", 1, "An individual Hearthvale card.", 0.120000010f, 0.001000000f, 0.083681149f),
                HearthvaleTableProp("Card 13", 1, "An individual Hearthvale card.", 0.120000010f, 0.001000000f, 0.085044956f),
                HearthvaleTableProp("Card 14", 1, "An individual Hearthvale card.", 0.120000009f, 0.001000000f, 0.084740343f),
                HearthvaleTableProp("Card 15", 1, "An individual Hearthvale card.", 0.120000010f, 0.001000000f, 0.084764242f),
                HearthvaleTableProp("Card 16", 1, "An individual Hearthvale card.", 0.119999990f, 0.001000000f, 0.084524779f),
                HearthvaleTableProp("Card 17", 1, "An individual Hearthvale card.", 0.120000009f, 0.001000000f, 0.084340363f),
                HearthvaleTableProp("Card 18", 1, "An individual Hearthvale card.", 0.120000010f, 0.001000000f, 0.083549304f),
                HearthvaleTableProp("Card 19", 1, "An individual Hearthvale card.", 0.119999943f, 0.001000000f, 0.086180925f),
                HearthvaleTableProp("Card 20", 1, "An individual Hearthvale card.", 0.120000009f, 0.001000000f, 0.083035259f),
                HearthvaleTableProp("Card 21", 1, "An individual Hearthvale card.", 0.120000009f, 0.001000000f, 0.085300322f),
                HearthvaleTableProp("Card Stack A", 4, "A stack of Hearthvale cards.", 0.129295292f, 0.015000003f, 0.099379559f),
                HearthvaleTableProp("Card Stack B", 4, "A stack of Hearthvale cards.", 0.129295292f, 0.015000003f, 0.099379559f),
                HearthvaleTableProp("Card Stack C", 4, "A stack of Hearthvale cards.", 0.129295292f, 0.015000003f, 0.099379559f),
                HearthvaleTableProp("Loose Coin", 5, "Hearthvale coins for a tabletop.", 0.037041779f, 0.004238629f, 0.037067871f),
                HearthvaleTableProp("Coin Stack A", 5, "Hearthvale coins for a tabletop.", 0.044513626f, 0.029640362f, 0.040056152f),
                HearthvaleTableProp("Coin Stack B", 5, "Hearthvale coins for a tabletop.", 0.047323251f, 0.060517035f, 0.040541601f),
                HearthvaleTableProp("Coin Stack C", 5, "Hearthvale coins for a tabletop.", 0.047377701f, 0.047730800f, 0.040536664f),
                HearthvaleTableProp("Scattered Coins", 5, "Hearthvale coins for a tabletop.", 0.152782354f, 0.010675047f, 0.123676758f),
                HearthvaleTableProp("Paper Sheet A", 6, "A loose Hearthvale paper sheet for a work surface.", 0.224668384f, 0.019939663f, 0.183200575f),
                HearthvaleNotice("Pinned Sheet A", 8, 0.183200575f, 0.224668384f, 0.049707900f, 0.004914287f),
                HearthvaleTableProp("Paper Sheet A Alternate", 6, "A loose Hearthvale paper sheet for a work surface.", 0.224668384f, 0.019939663f, 0.183200575f),
                HearthvaleNotice("Pinned Sheet A Alternate", 8, 0.183200575f, 0.224668384f, 0.049480852f, 0.004800763f),
                HearthvaleTableProp("Paper Sheet B", 6, "A loose Hearthvale paper sheet for a work surface.", 0.225603834f, 0.022995121f, 0.182048559f),
                HearthvaleNotice("Pinned Sheet B", 8, 0.182048559f, 0.225603834f, 0.049334323f, -0.004431046f),
                HearthvaleTableProp("Paper Sheet B Alternate", 6, "A loose Hearthvale paper sheet for a work surface.", 0.225603834f, 0.022995121f, 0.182048559f),
                HearthvaleNotice("Pinned Sheet B Alternate", 8, 0.182048559f, 0.225603834f, 0.050846789f, 0.002428274f),
                HearthvaleNotice("Paper Pin", 2, 0.011329502f, 0.011329507f, 0.049334323f, 0.007226099f),
                HearthvaleTableProp("Leather Satchel", 20, "A leather satchel for a desk or shelf.", 0.450094536f, 0.450063876f, 0.306651115f),
                HearthvaleItem(CatalogPage.Decorative, "Scroll A", 8, "A Hearthvale scroll for a desk or work surface.", 0, 0.29551035f, 0.07753590f, 0.11132751f, PlaceRule.Surface),
                HearthvaleItem(CatalogPage.Decorative, "Scroll B", 8, "A tightly rolled Hearthvale scroll.", 0, 0.29976016f, 0.05188815f, 0.06921197f, PlaceRule.Surface),
                HearthvaleItem(CatalogPage.Surfaces, "Hex Table", 120, "A six-sided Hearthvale table.", 0, 1.9917764f, 0.8247971f, 1.7579197f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Surfaces, "Dresser", 145, "A Hearthvale wooden dresser.", 0, 1.6313368f, 0.9012035f, 0.7507374f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Decorative, "Rack", 115, "An open storage rack for a Hearthvale room.", 0, 3.2085717f, 2.9063647f, 0.7390436f, PlaceRule.Floor),
                HearthvaleTableProp("Mortar", 24, "A stone mortar with room for its pestle.", 0.340818897f, 0.199912280f, 0.344326809f),
                HearthvaleItem(CatalogPage.Decorative, "Pestle", 10, "A pestle that rests in the mortar or on a work surface.", 0, 0.086049344f, 0.250675695f, 0.086049344f, PlaceRule.Surface),
                HearthvaleItem(CatalogPage.Surfaces, "Wall Shelf B", 115, "A floor-standing rack with four usable shelves. Set it against a wall.", 0, 2.068222046f, 2.426447872f, 0.755853236f, PlaceRule.Wall),
                HearthvalePlankShelf("Plank A 1m Shelf", 28, 1.000404858f, 0.040952552f, 0.200832337f),
                HearthvalePlankShelf("Plank A 1.6m Shelf", 36, 1.601093573f, 0.040796053f, 0.201428004f),
                HearthvalePlankShelf("Plank A 2m Shelf", 45, 2.0053198f, 0.06794848f, 0.21257886f),
                HearthvaleItem(CatalogPage.Surfaces, "Wall Shelf", 65, "A wall-mounted wooden shelf.", 0, 1.3771839f, 0.3364164f, 0.3499531f, PlaceRule.Wall),
                HearthvaleItem(CatalogPage.Decorative, "Barrel", 40, "An upright Hearthvale barrel.", 0, 0.8086841f, 1.0401971f, 0.8086843f, PlaceRule.Floor),
                HearthvaleTableProp("Barrel Cap", 12, "A wooden lid for a full-size upright Hearthvale barrel.", 0.675208420f, 0.045958054f, 0.675208509f),
                HearthvaleFloorProp("Loose Barrel Planks", 15, "A pile of loose wooden barrel staves.", 0.800785691f, 0.313053287f, 1.150596440f),
                HearthvaleFloorProp("Low Log Platform", 45, "A raised log deck with rails for barrel storage.", 1.609950125f, 0.972616581f, 2.334642529f),
                HearthvaleItem(CatalogPage.Decorative, "Barrel Rack", 75, "An empty two-tier Hearthvale barrel rack.", 0, 1.98855793f, 2.08705736f, 0.87458801f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Decorative, "Stocked Barrel Rack", 160, "A two-tier Hearthvale rack stocked with four casks.", 0, 1.98855793f, 2.08705736f, 1.03743284f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Decorative, "Small Cask", 30, "A small Hearthvale cask stored upright.", 0, 0.65797156f, 0.84438496f, 0.65644163f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Decorative, "Studded Cask", 50, "A Hearthvale cask with studded bands.", 0, 0.85682011f, 1.04016987f, 0.84174874f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Decorative, "Heavy Cask", 45, "A large iron-bound Hearthvale cask.", 0, 0.87265337f, 1.03106311f, 0.84695417f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Decorative, "Tapped Cask", 55, "A horizontal Hearthvale cask with its wine tap installed.", 0, 0.54325113f, 0.54198796f, 0.95160256f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Decorative, "Wooden Ladder", 75, "A wooden ladder fitted to the edge of a landing.", 0, 0.442749381f, 2.298330784f, 0.066974267f, PlaceRule.Ladder),
                HearthvaleItem(CatalogPage.Decorative, "Crate", 30, "A Hearthvale storage crate.", 0, 1.0056141f, 1.0051745f, 1.0051432f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Decorative, "Bucket", 20, "A wooden bucket with a handle.", 0, 0.3649657f, 0.2065916f, 0.3649657f, PlaceRule.Floor),
                HearthvaleItem(CatalogPage.Decorative, "Basket", 18, "A small woven basket.", 0, 0.2465337f, 0.2370645f, 0.2335827f, PlaceRule.Surface),
                HearthvaleFloorProp("Plank Sample", 12, "A narrow wooden plank laid flat on the floor.", 0.207126155f, 0.058093106f, 2.440633774f),
                HearthvaleFloorProp("Plank B 1.5m", 10, "A loose wooden board laid flat on the floor.", 0.200886890f, 0.041355506f, 1.500537827f),
                HearthvaleFloorProp("Wooden Lath A 1m", 6, "A narrow wooden lath laid flat on the floor.", 0.050137598f, 0.050168635f, 0.997283280f),
                HearthvaleFloorProp("Wooden Lath A 2m", 8, "A narrow wooden lath laid flat on the floor.", 0.050396688f, 0.050429603f, 1.998365995f),
                HearthvaleFloorProp("Wooden Lath A 3m", 10, "A narrow wooden lath laid flat on the floor.", 0.051075043f, 0.050924171f, 3.000136381f),
                HearthvaleFloorProp("Wooden Lath B 1m", 6, "A narrow wooden lath laid flat on the floor.", 0.050137598f, 0.050168635f, 0.997283280f),
                HearthvaleFloorProp("Wooden Lath B 2m", 8, "A narrow wooden lath laid flat on the floor.", 0.050396847f, 0.050409127f, 1.998365995f),
                HearthvaleFloorProp("Wooden Lath B 3m", 10, "A narrow wooden lath laid flat on the floor.", 0.051075052f, 0.050924171f, 3.000136381f),
                HearthvaleFloorProp("Wooden Lath Stack", 24, "A compact stack of wooden laths.", 0.136482138f, 0.168902166f, 2.031435460f),
                HearthvaleFloorProp("Bamboo A", 12, "A bamboo pole laid flat on the floor.", 0.083592568f, 0.079711560f, 1.999815883f),
                HearthvaleFloorProp("Bamboo B", 12, "A bamboo pole laid flat on the floor.", 0.057907127f, 0.058543703f, 1.999130365f),
                HearthvaleLeaningBamboo("Bamboo C", 26, 0.077258358f, 1.854307597f, 1.137784933f, new Vector2(0.000792731f, 1.834481550f), new Vector2(0.002098571f, 0.535453893f)),
                HearthvaleFloorProp("Bamboo D", 8, "A bamboo pole laid flat on the floor.", 0.078783620f, 0.075293669f, 1.004718510f),
                HearthvaleLeaningBamboo("Bamboo E", 12, 0.089000341f, 1.059227825f, 0.147911777f, new Vector2(-0.012857975f, 1.041377442f), new Vector2(0.006498097f, 0.010802081f)),
                HearthvaleFloorProp("Loose Stone Brick", 8, "A loose Hearthvale stone brick.", 0.399999678f, 0.373772266f, 0.750750422f),
                HearthvaleFloorProp("Damaged Brick A", 6, "A broken stone brick for rubble around ruins.", 0.405743554f, 0.373772266f, 0.750750721f),
                HearthvaleFloorProp("Damaged Brick B", 6, "A broken stone brick for rubble around ruins.", 0.399999678f, 0.373772266f, 0.750750721f),
                HearthvaleFloorProp("Damaged Brick C", 6, "A broken stone brick for rubble around ruins.", 0.399999693f, 0.373772266f, 0.617611676f),
                HearthvaleFloorProp("Tied Plank A", 38, "An open frame of wooden boards tied together with rope.", 3.034445763f, 0.164422982f, 2.152017832f),
                HearthvaleFloorProp("Crate B", 36, "A large Hearthvale wooden storage crate.", 1.256806374f, 1.244063743f, 1.255319774f),
                HearthvaleFloorProp("Crate C", 36, "A large Hearthvale wooden storage crate.", 1.256806374f, 1.244063743f, 1.255319774f),
                HearthvaleFloorProp("Metal Cage Crate A", 45, "A Hearthvale wooden crate with a metal cage.", 1.250000000f, 1.250000008f, 1.250000000f),
                HearthvaleFloorProp("Metal Cage Crate B", 45, "A Hearthvale wooden crate with a metal cage.", 1.250000000f, 1.250000008f, 1.250000000f),
                HearthvaleTableProp("Basket B", 22, "A woven Hearthvale basket for a table.", 0.263228849f, 0.499724943f, 0.243857689f),
                HearthvaleFloorProp("Large Basket A", 32, "A large woven Hearthvale floor basket.", 0.674184561f, 1.115925753f, 0.784260124f),
                HearthvaleFloorProp("Large Basket B", 32, "A large woven Hearthvale floor basket.", 0.674184561f, 0.734273994f, 0.784260124f),
                HearthvaleItem(CatalogPage.Decorative, "Sack", 16, "A sack for provisions.", 0, 0.1226093f, 0.2006647f, 0.1984874f, PlaceRule.Floor),
                HearthvaleTableProp("Cup", 8, "A Hearthvale drinking cup.", 0.1215452f, 0.1200000f, 0.1564367f),
                HearthvaleTableProp("Cup B", 8, "A Hearthvale drinking cup.", 0.110519145f, 0.128474221f, 0.107215524f),
                HearthvaleTableProp("Plate", 7, "A Hearthvale plate for a place setting.", 0.1998104f, 0.0156207f, 0.1998104f),
                HearthvaleTableProp("Plate B", 7, "A Hearthvale table plate.", 0.182592340f, 0.020517271f, 0.183318041f),
                HearthvaleTableProp("Plate C", 7, "A Hearthvale table plate.", 0.200046919f, 0.015620721f, 0.200197622f),
                HearthvaleTableProp("Plate D", 7, "A Hearthvale table plate.", 0.182592340f, 0.020517271f, 0.183318034f),
                HearthvaleTableProp("Deep Plate A", 7, "A deep Hearthvale plate.", 0.249807321f, 0.039515914f, 0.241894647f),
                HearthvaleTableProp("Deep Plate B", 7, "A deep Hearthvale plate.", 0.249807328f, 0.039515914f, 0.241894647f),
                HearthvaleItem(CatalogPage.Decorative, "Bottle", 12, "A Hearthvale bottle.", 0, 0.1749646f, 0.2609791f, 0.1749646f, PlaceRule.Surface),
                HearthvaleGlassBottle("Bottle B", 12, "A glass Hearthvale bottle.", 0.174532302f, 0.362525697f, 0.174964555f),
                HearthvaleTableProp("Bottle C", 12, "A Hearthvale bottle for a tabletop.", 0.166214861f, 0.415855491f, 0.165162697f),
                HearthvaleTableProp("Bottle D", 12, "A Hearthvale bottle for a tabletop.", 0.134480961f, 0.407777844f, 0.134422980f),
                HearthvaleGlassBottle("Filled Bottle A", 12, "A Hearthvale glass bottle filled with blue liquid.", 0.176845834f, 0.260968000f, 0.176252030f),
                HearthvaleGlassBottle("Filled Bottle B", 12, "A Hearthvale glass bottle filled with blue liquid.", 0.174532302f, 0.362516104f, 0.174326904f),
                HearthvaleGlassBottle("Blue Filled Bottle C", 12, "A Hearthvale glass bottle filled with blue liquid.", 0.166213043f, 0.415322357f, 0.165162340f),
                HearthvaleGlassBottle("Red Filled Bottle C", 12, "A Hearthvale glass bottle filled with red liquid.", 0.166213043f, 0.415322357f, 0.165162340f),
                HearthvaleGlassBottle("Filled Bottle D", 12, "A Hearthvale glass bottle filled with blue liquid.", 0.136127993f, 0.407760013f, 0.134422980f),
                HearthvaleGlassBottle("Rattan Bottle", 12, "A filled Hearthvale glass bottle in a woven rattan sleeve.", 0.136127993f, 0.407760013f, 0.134422980f),
                HearthvaleTableProp("Cork", 3, "A loose Hearthvale bottle cork.", 0.049765304f, 0.059830971f, 0.049765304f),
                HearthvaleItem(CatalogPage.Decorative, "Book", 12, "A closed Hearthvale book.", 0, 0.2242298f, 0.2881336f, 0.0527065f, PlaceRule.Surface),
                HearthvaleTableProp("Book B", 12, "A Hearthvale book for a desk or table.", 0.217396095f, 0.073295079f, 0.317412596f),
                HearthvaleTableProp("Book C", 12, "A Hearthvale book for a desk or table.", 0.251574785f, 0.073039189f, 0.301187055f),
                HearthvaleTableProp("Book D", 12, "A Hearthvale book for a desk or table.", 0.265879035f, 0.082799878f, 0.345620723f),
                HearthvaleTableProp("Book E", 12, "A Hearthvale book for a desk or table.", 0.246548064f, 0.082609888f, 0.304951843f),
                HearthvaleTableProp("Book F", 12, "A Hearthvale book for a desk or table.", 0.242033496f, 0.086703852f, 0.329894464f),
                HearthvaleItem(CatalogPage.Decorative, "Wooden Spoon", 4, "A wooden spoon for a place setting.", 0, 0.0506776f, 0.0189304f, 0.1999870f, PlaceRule.Surface),
                HearthvaleTableProp("Wooden Tankard A", 10, "A Hearthvale wooden tankard for a tabletop.", 0.129632309f, 0.139877979f, 0.102487646f),
                HearthvaleTableProp("Wooden Cup B", 10, "A Hearthvale wooden cup for a tabletop.", 0.086587984f, 0.099999994f, 0.084917560f),
                HearthvaleTableProp("Wooden Tankard C", 10, "A Hearthvale wooden tankard for a tabletop.", 0.100653883f, 0.140027105f, 0.128594726f),
                HearthvaleTableProp("Wooden Tankard D", 10, "A Hearthvale wooden tankard for a tabletop.", 0.131413184f, 0.149967502f, 0.127321534f),
                HearthvaleTableProp("Wooden Tankard E", 10, "A Hearthvale wooden tankard for a tabletop.", 0.128088243f, 0.149999991f, 0.123456776f),
                HearthvaleTableProp("Wooden Cup F", 10, "A Hearthvale wooden cup for a tabletop.", 0.072808675f, 0.089999996f, 0.072245307f),
                HearthvaleTableProp("Throwing Knife A", 12, "A Hearthvale throwing knife that lies flat on a tabletop.", 0.492956460f, 0.046922110f, 0.056925487f),
                HearthvaleTableProp("Throwing Knife B", 12, "A Hearthvale throwing knife that lies flat on a tabletop.", 0.416795731f, 0.016627353f, 0.049477339f),
                HearthvaleTableProp("Metal Spoon A", 4, "A Hearthvale metal spoon for a place setting.", 0.201735415f, 0.032070074f, 0.078732144f),
                HearthvaleTableProp("Metal Spoon B", 4, "A Hearthvale metal spoon for a place setting.", 0.223335929f, 0.032070074f, 0.059145747f),
                HearthvaleTableProp("Metal Spoon C", 4, "A Hearthvale metal spoon for a place setting.", 0.252749488f, 0.032070073f, 0.060286809f),
                HearthvaleItem(CatalogPage.Decorative, "Stub Candle", 8, "A low Hearthvale candle for a table.", 0, 0.1026201f, 0.0685410f, 0.1137596f, PlaceRule.Surface),
                HearthvaleItem(CatalogPage.Decorative, "Candle", 10, "A Hearthvale candle for a table.", 0, 0.0639874f, 0.1123947f, 0.0643832f, PlaceRule.Surface),
                HearthvaleItem(CatalogPage.Decorative, "Tall Candle", 12, "A tall Hearthvale candle for a table.", 0, 0.0687785f, 0.1684231f, 0.0689618f, PlaceRule.Surface),
                HearthvaleItem(CatalogPage.Decorative, "Candle Stand", 18, "A lit Hearthvale candle in its original holder.", 0, 0.1360260f, 0.0999410f, 0.1810241f, PlaceRule.Surface),
                HearthvaleItem(CatalogPage.Decorative, "Tavern Sign", 55, "A Hearthvale tavern sign on a projecting bracket.", 0, 0.11894862f, 0.62884391f, 1.62347057f, PlaceRule.Wall),
                HearthvaleWallDressing("Noticeboard", 65, "A timber-framed Hearthvale noticeboard.", 3.00041487f, 1.79645599f, 0.68735106f),
                HearthvaleWindowCurtain("Short Curtain A", 30, 1.20029044f, 0.69992909f, 0.02676880f),
                HearthvaleWindowCurtain("Short Curtain B", 24, 0.46296389f, 0.82528925f, 0.06536742f),
                HearthvaleWindowCurtain("Short Curtain C", 22, 0.56291258f, 0.69789451f, 0.01935547f),
                HearthvaleWallDressing("Banner A", 24, "A Hearthvale cloth banner for the wall.", 0.72909179f, 2.05701713f, 0.00200000f),
                HearthvaleWallDressing("Banner B", 24, "A Hearthvale cloth banner for the wall.", 0.75927731f, 1.74290571f, 0.00200000f),
                HearthvaleWallDressing("Banner C", 24, "A Hearthvale cloth banner for the wall.", 0.76608413f, 2.06751224f, 0.00200000f),
                HearthvaleWallDressing("Banner D", 24, "A Hearthvale cloth banner for the wall.", 0.77975106f, 2.14048226f, 0.00200000f),
                HearthvaleWallDressing("Banner E", 24, "A Hearthvale cloth banner for the wall.", 0.76369148f, 2.06229179f, 0.00200000f),
                HearthvaleWallDressing("Banner F", 24, "A Hearthvale cloth banner for the wall.", 0.73486832f, 1.95587359f, 0.01255122f),
                HearthvaleWallDressing("Banner G", 24, "A Hearthvale cloth banner for the wall.", 0.76799312f, 2.08381452f, 0.00200000f),
                HearthvaleWallDressing("Banner H", 24, "A Hearthvale cloth banner for the wall.", 0.78064451f, 2.17798229f, 0.00200000f),
                HearthvaleWallDressing("Banner I", 24, "A Hearthvale cloth banner for the wall.", 0.73064458f, 1.60914056f, 0.08711782f),
                HearthvaleHighWallDressing("Banner J", 32, "A long Hearthvale banner for a tall wall.", 0.82641622f, 3.04997296f, 0.00200000f),
                HearthvaleHighWallDressing("Banner K", 32, "A long Hearthvale banner for a tall wall.", 0.86128896f, 3.04232095f, 0.00200000f),
                HearthvaleHighWallDressing("Banner L", 32, "A long Hearthvale banner for a tall wall.", 0.86244664f, 3.05421423f, 0.00200000f),
                HearthvaleHighWallDressing("Banner M", 32, "A long Hearthvale banner for a tall wall.", 0.82655269f, 3.03997018f, 0.00200000f),
                HearthvaleWallDressing("Banner N", 32, "A Hearthvale cloth banner for the wall.", 1.58627075f, 1.72945038f, 0.00200000f),
                HearthvaleWallDressing("Banner O", 32, "A Hearthvale cloth banner for the wall.", 1.58627075f, 1.72945038f, 0.00200000f),
                HearthvaleWallDressing("Banner P", 32, "A Hearthvale cloth banner for the wall.", 3.61779773f, 1.25710583f, 0.09010011f),
                HearthvaleWallDressing("Banner Q", 32, "A Hearthvale cloth banner for the wall.", 3.59508288f, 1.14491981f, 0.00200000f),
                HearthvaleWallDressing("Banner R", 32, "A Hearthvale cloth banner for the wall.", 3.60476089f, 1.21174182f, 0.00200000f),
                HearthvaleHighWallDressing("Banner Rod A", 44, "A projecting Hearthvale banner with a wooden arm.", 0.07045502f, 2.00427914f, 1.21626182f, 0.07045502f),
                HearthvaleHighWallDressing("Banner Rod B", 44, "A projecting Hearthvale banner with a wooden arm.", 0.12297287f, 1.64811222f, 1.21625909f, 0.07045502f),
                HearthvaleHighWallDressing("Banner Rod C", 44, "A tall Hearthvale banner on its original wooden rod.", 1.18360734f, 3.69491655f, 0.10605994f),
                HearthvaleHighWallDressing("Banner Rod D", 44, "A tall Hearthvale banner on its original wooden rod.", 1.18360734f, 3.69491655f, 0.10605994f),
                HearthvaleHighWallDressing("Banner Rod E", 44, "A tall Hearthvale banner on its original wooden rod.", 1.18360734f, 3.19039610f, 0.10660715f),
                HearthvaleHighWallDressing("Banner Rod F", 44, "A tall Hearthvale banner on its original wooden rod.", 1.18360734f, 3.19039610f, 0.10660837f),
                HearthvaleWallTrim("Plank Sample Wall Trim", 18, "A sample plank mounted horizontally against the wall.", 2.440633774f, 0.207126155f, 0.058093106f),
                HearthvaleWallTrim("Plank Sample Angled Trim", 18, "A sample plank mounted diagonally against the wall.", 2.054962934f, 1.660172124f, 0.058093106f),
                HearthvaleWallTrim("Plank A 3m Bar Trim", 38, "A full-width wooden trim board for the wall by the bar.", 3.000125993f, 0.200383395f, 0.040823018f),
                HearthvaleWallTrim("Plank B 2m Banner Trim", 32, "A horizontal wooden trim board for banner displays.", 2.000770415f, 0.200524047f, 0.042474978f),
                HearthvaleWallTrophy("Plank A 1.2m Angled Trim", 24, "A diagonal wooden plank that mounts against the wall.", 0.572633259f, 1.192819410f, 0.040553326f, -0.020276663f),
                HearthvaleWallTrophy("Dartboard", 58, "A broad wooden Hearthvale dartboard.", 2.049698353f, 1.988678575f, 0.126872659f, -0.063436329f),
                HearthvaleWallTrophy("Shield A", 45, "A Hearthvale shield displayed on the wall.", 0.72136560f, 0.73211527f, 0.14285392f, -0.06863000f),
                HearthvaleWallTrophy("Shield B", 45, "A Hearthvale shield displayed on the wall.", 0.71194649f, 0.72683927f, 0.11203372f, -0.05267678f),
                HearthvaleWallTrophy("Shield C", 45, "A Hearthvale shield displayed on the wall.", 0.73040357f, 0.71854985f, 0.11368239f, -0.05156079f),
                HearthvaleWallTrophy("Shield D", 45, "A Hearthvale shield displayed on the wall.", 0.76203451f, 0.75715676f, 0.19187108f, -0.06737618f),
                HearthvaleWallTrophy("Shield E", 45, "A Hearthvale shield displayed on the wall.", 0.73658943f, 0.74008495f, 0.20791809f, -0.09083531f),
                HearthvaleWallTrophy("Shield F", 45, "A Hearthvale shield displayed on the wall.", 0.74888968f, 0.76583838f, 0.12958643f, -0.06448198f),
                HearthvaleWallTrophy("Boar Bust", 92, "A Hearthvale wall trophy with a boar bust.", 0.96820486f, 1.20490527f, 0.93995726f, -0.45380158f, 0.20599291f),
                HearthvaleWallTrophy("Fox Bust", 92, "A Hearthvale wall trophy with a fox bust.", 0.81634033f, 1.52465612f, 0.97209636f, -0.48477105f, 0.32335015f),
                HearthvaleWallTrophy("Emerald Dragon Bust", 165, "A large Hearthvale wall trophy that requires a tall wall for headroom.", 0.89206681f, 1.61667103f, 1.37514950f, -0.52503206f, 0.03030014f),
                HearthvaleTableProp("Lantern A", 24, "A Hearthvale tabletop lantern with glowing panels.", 0.295779958f, 0.463217832f, 0.284739107f),
                HearthvaleTableProp("Lantern B", 24, "A Hearthvale tabletop lantern with glowing panels.", 0.276774406f, 0.428157070f, 0.299270973f),
                HearthvaleTableProp("Lantern C", 24, "A Hearthvale tabletop lantern with glowing panels.", 0.292622536f, 0.436288358f, 0.284921974f),
                HearthvaleTableProp("Lantern D", 24, "A Hearthvale tabletop lantern with glowing panels.", 0.282483727f, 0.458863512f, 0.302336320f),
                HearthvaleTableProp("Lantern E", 32, "A Hearthvale lantern that lights nearby surfaces.", 0.292629734f, 0.460617900f, 0.326381803f),
                HearthvaleItem(CatalogPage.Decorative, "Wall Lantern", 32, "A Hearthvale lantern that mounts on a wall.", 0, 0.26805803f, 0.32670763f, 0.34482679f, PlaceRule.Wall),
                HearthvaleHanger("Chain Link", "Chain Link", 6, "An iron chain that snaps beneath a beam or extends another chain.", 0.038961951f, 0.173316068f, 0.120442156f,
                    new HangingMount(HangingKinds.Chain, new Vector3(-0.000000019f, 0.138316068f, -0.000000035f), new Vector3(-0.000000019f, 0.035000000f, -0.000000035f), MathHelper.PiOver2, MathHelper.PiOver2)),
                HearthvaleHanger("Chain Run A", "Chain Run A", 10, "An iron chain that snaps beneath a beam or extends another chain.", 0.122914042f, 0.661463544f, 0.122945156f,
                    new HangingMount(HangingKinds.Chain, new Vector3(0.000931127f, 0.626463544f, 0.000636337f), new Vector3(0.000931127f, 0.035000000f, 0.000636337f), 0f, MathHelper.PiOver2)),
                HearthvaleHanger("Chain Run B", "Chain Run B", 10, "An iron chain that snaps beneath a beam or extends another chain.", 0.127770234f, 1.239579066f, 0.120143641f,
                    new HangingMount(HangingKinds.Chain, new Vector3(0.001851549f, 1.204579066f, 0.002766175f), new Vector3(0.001851549f, 0.035000000f, 0.002766175f), 0f, MathHelper.PiOver2)),
                HearthvaleHanger("Chain Run C", "Chain Run C", 10, "An iron chain that snaps beneath a beam or extends another chain.", 0.127770234f, 1.817694771f, 0.120155644f,
                    new HangingMount(HangingKinds.Chain, new Vector3(0.001851549f, 1.782694771f, 0.002772177f), new Vector3(0.001851549f, 0.035000000f, 0.002772177f), 0f, MathHelper.PiOver2)),
                HearthvaleHanger("Chain Run D", "Chain Run D", 10, "An iron chain that snaps beneath a beam or extends another chain.", 0.127770234f, 1.151794179f, 0.119414560f,
                    new HangingMount(HangingKinds.Chain, new Vector3(0.001851549f, 1.116794179f, 0.002401635f), new Vector3(0.001851549f, 0.035000000f, 0.002401635f), 0f, 0f)),
                HearthvaleHanger("Chain End A", "Chain End A", 6, "An iron chain that snaps beneath a beam or extends another chain.", 0.093368359f, 0.751010388f, 0.399040401f,
                    new HangingMount(HangingKinds.Chain, new Vector3(0.001417074f, 0.716010388f, 0.002984658f), new Vector3(0.001417074f, 0.050000000f, 0.002984658f), MathHelper.PiOver2, MathHelper.PiOver2)),
                HearthvaleHanger("Chain End B", "Chain End B", 6, "A beam fitting with an iron eye for a chain.", 0.172602914f, 0.276859581f, 0.243004754f,
                    new HangingMount(HangingKinds.Fitting, new Vector3(0.065959616f, 0.276859581f, -0.000000000f), new Vector3(-0.033940384f, 0.035000000f, -0.000000000f), 0f, MathHelper.PiOver2)),
                HearthvaleHanger("Chain End B Alternate", "Chain End B Alternate", 6, "A beam fitting with an iron eye for a chain.", 0.112191894f, 0.179958728f, 0.157953090f,
                    new HangingMount(HangingKinds.Fitting, new Vector3(0.042873751f, 0.179958728f, -0.000000000f), new Vector3(-0.022061249f, 0.022750000f, -0.000000000f), 0f, MathHelper.PiOver2)),
                HearthvaleHanger("Chain-Hung Lantern", "Hanging Lantern", 40, "Mounts beneath the free end of a chain.", 0.24982727f, 0.70503094f, 0.21646289f,
                    new HangingMount(HangingKinds.Lantern, new Vector3(0f, 0.70503094f, -.0039f), Vector3.Zero)),
                HearthvaleHanger("Chain-Hung Tavern Sign", "Tavern Sign", 55, "Hangs from two level chain ends.", 0.11894862f, 0.62884391f, 1.62347057f,
                    new HangingMount(HangingKinds.Sign, new Vector3(0f, 0.41844832f, .069235f), new Vector3(0f, 0.41844832f, 1.55253f))),
                HearthvaleItem(CatalogPage.Decorative, "Hanging Lantern", 40, "A Hearthvale lantern that hangs from the ceiling.", 0, 0.24982727f, 0.70503094f, 0.21646289f, PlaceRule.Ceiling),
                HearthvaleFloorProp("Wall Brazier", 90, "A footed fire bowl for lighting a nearby wall.", 1.083764739f, 0.659233613f, 1.083764739f),
                HearthvaleFloorProp("Campfire", 80, "A wood fire in a broad bed of stones.", 3.720960128f, 0.911639416f, 3.442355492f),
                HearthvaleItem(CatalogPage.Decorative, "Wall Torch", 24, "A Hearthvale wall torch with a live flame.", 0, 0.16135594f, 0.50148331f, 0.34545473f, PlaceRule.Wall),
                HearthvaleItem(CatalogPage.Decorative, "Wall Candle", 25, "A wrought-metal wall candlestick with a flame.", 0, 0.1963593f, 0.5750761f, 0.3646108f, PlaceRule.Wall),
                HearthvaleTableProp("Fireplace Surround", 75, "A timber surround that fits onto a Hearthvale fireplace.", 2.500000000f, 1.505361557f, 1.500000000f),
                HearthvaleItem(CatalogPage.Decorative, "Fireplace", 200, "A Hearthvale masonry fireplace with a lit firebox.", 0, 2.6266721f, 3.4987900f, 1.7925032f, PlaceRule.Floor),
                CaveItem("Cave Boulder A", 30, "A large boulder.", 3.2965f, 6.0896f, 5.8266f, 3.2965f, PlaceRule.RockFace, true),
                CaveItem("Cave Boulder B", 30, "A large boulder.", 20.7400f, 5.5194f, 6.0000f, 3.8116f, PlaceRule.RockFace, true),
                CaveItem("Cave Boulder C", 30, "A large boulder.", 5.6965f, 4.8495f, 5.0000f, 2.1546f, PlaceRule.RockFace, true),
                CaveItem("Cave Boulder D", 30, "A large boulder.", 2.6130f, 3.9789f, 4.0000f, 0.9988f, PlaceRule.RockFace, true),
                CaveItem("Cave Fire Pit A", 45, "A stone ring for a fire.", 1.0163f, 3.6964f, 2.0181f, 1.0163f, PlaceRule.Floor, true),
                CaveItem("Cave Fire Pit B", 45, "A stone ring for a fire.", 1.0013f, 1.4504f, 1.4504f, 1.0013f, PlaceRule.Floor, true),
                CaveItem("Cave Firewood", 3, "A split log for a fire.", 0.0963f, 0.0849f, 0.2867f, 0.0963f, PlaceRule.RockFace, false),
                CaveItem("Cave Ground A", 15, "A patch of rough cave ground.", 1.7135f, 10.0772f, 9.8137f, 1.7135f, PlaceRule.RockFace, false),
                CaveItem("Cave Ground B", 15, "A patch of rough cave ground.", 1.5036f, 10.1257f, 9.8831f, 1.5036f, PlaceRule.RockFace, false),
                CaveItem("Cave Ivy A", 8, "A clump of ivy.", 4.8971f, 1.0565f, 1.3450f, 4.8971f, PlaceRule.RockFace, false),
                CaveItem("Cave Ivy C", 8, "A clump of ivy.", 2.3315f, 1.0172f, 1.0035f, 2.3315f, PlaceRule.RockFace, false),
                CaveItem("Cave Long Vine", 10, "A vine that hangs from a cave ceiling.", 13.3366f, 0.3456f, 0.4335f, 6.0000f, PlaceRule.RockHanging, false),
                CaveItem("Cave Middle Vine", 10, "A vine that hangs from a cave ceiling.", 8.9549f, 0.5333f, 0.6341f, 6.0000f, PlaceRule.RockHanging, false),
                CaveItem("Cave Rock A", 40, "A rock formation for a cave floor or wall.", 25.8239f, 4.1602f, 6.0000f, 4.0116f, PlaceRule.RockFace, true),
                CaveItem("Cave Rock B", 40, "A rock formation for a cave floor or wall.", 35.3089f, 1.9585f, 2.4767f, 6.0000f, PlaceRule.RockFace, true),
                CaveItem("Cave Rock C", 40, "A rock formation for a cave floor or wall.", 35.0695f, 4.9804f, 6.0000f, 4.4930f, PlaceRule.RockFace, true),
                CaveItem("Cave Rock D", 40, "A rock formation for a cave floor or wall.", 60.4887f, 2.7157f, 6.0000f, 2.4179f, PlaceRule.RockFace, true),
                CaveItem("Cave Rock E", 40, "A rock formation for a cave floor or wall.", 61.7336f, 5.4636f, 4.5374f, 6.0000f, PlaceRule.RockFace, true),
                CaveItem("Cave Rock F", 40, "A rock formation for a cave floor or wall.", 58.0851f, 6.0000f, 5.3859f, 3.2313f, PlaceRule.RockFace, true),
                CaveItem("Cave Rock G", 40, "A rock formation for a cave floor or wall.", 61.0927f, 5.8288f, 6.0000f, 4.8423f, PlaceRule.RockFace, true),
                CaveItem("Cave Rock Wall A", 60, "A tall face of rock to line a cave wall.", 25.1508f, 2.9928f, 4.0031f, 6.0000f, PlaceRule.Floor, true),
                CaveItem("Cave Rock Wall B", 60, "A tall face of rock to line a cave wall.", 40.2576f, 2.1159f, 1.8494f, 6.0000f, PlaceRule.Floor, true),
                CaveItem("Cave Rock Wall C", 60, "A tall face of rock to line a cave wall.", 14.2840f, 4.3420f, 4.6480f, 6.0000f, PlaceRule.Floor, true),
                CaveItem("Cave Rock Wall D", 60, "A tall face of rock to line a cave wall.", 35.2673f, 1.8382f, 2.2118f, 6.0000f, PlaceRule.Floor, true),
                CaveItem("Cave Rock Wall E", 60, "A tall face of rock to line a cave wall.", 13.0063f, 7.1514f, 6.3285f, 6.0000f, PlaceRule.Floor, true),
                CaveItem("Cave Stalactite A", 20, "A spire of dripstone. It hangs from a cave ceiling or rises from the floor.", 6.1162f, 0.3702f, 0.5562f, 1.5000f, PlaceRule.RockFace, true),
                CaveItem("Cave Stalactite B", 20, "A spire of dripstone. It hangs from a cave ceiling or rises from the floor.", 7.9606f, 1.0868f, 0.9563f, 2.0000f, PlaceRule.RockFace, true),
                CaveItem("Cave Stalactite C", 20, "A spire of dripstone. It hangs from a cave ceiling or rises from the floor.", 7.1357f, 0.7488f, 0.7852f, 2.0000f, PlaceRule.RockFace, true),
                CaveItem("Cave Stalactite D", 20, "A spire of dripstone. It hangs from a cave ceiling or rises from the floor.", 10.9851f, 0.7474f, 0.7403f, 3.0000f, PlaceRule.RockFace, true),
                CaveItem("Cave Stalactite E", 20, "A spire of dripstone. It hangs from a cave ceiling or rises from the floor.", 25.5170f, 1.1721f, 1.1311f, 4.0000f, PlaceRule.RockFace, true),
                CaveItem("Cave Stalactite F", 20, "A spire of dripstone. It hangs from a cave ceiling or rises from the floor.", 25.6060f, 1.5108f, 1.3910f, 4.0000f, PlaceRule.RockFace, true),
                CaveItem("Cave Stone A", 6, "A loose stone.", 1.4700f, 1.0647f, 1.9842f, 1.4700f, PlaceRule.RockFace, true),
                CaveItem("Cave Stone B", 6, "A loose stone.", 1.5143f, 1.1198f, 2.0018f, 1.5143f, PlaceRule.RockFace, true),
                CaveItem("Cave Stone C", 6, "A loose stone.", 1.6996f, 1.1154f, 1.8231f, 1.6996f, PlaceRule.RockFace, true),
                CaveItem("Cave Stone D", 6, "A loose stone.", 1.0527f, 1.7267f, 2.4399f, 1.0527f, PlaceRule.RockFace, true),
                CaveItem("Cave Vine A", 10, "A vine that hangs from a cave ceiling.", 10.4825f, 0.3990f, 0.4239f, 6.0000f, PlaceRule.RockHanging, false),
                CaveItem("Cave Vine Arch", 10, "A vine that hangs from a cave ceiling.", 3.7574f, 0.7604f, 6.2037f, 3.7574f, PlaceRule.RockHanging, false),
                CaveItem("Cave Vine B", 10, "A vine that hangs from a cave ceiling.", 10.4398f, 0.4444f, 0.4107f, 6.0000f, PlaceRule.RockHanging, false),
                CaveItem("Cave Vine C", 10, "A vine that hangs from a cave ceiling.", 6.5553f, 0.6759f, 0.6986f, 6.0000f, PlaceRule.RockHanging, false),
                CaveItem("Cave Vine D", 10, "A vine that hangs from a cave ceiling.", 8.3014f, 0.4686f, 0.5152f, 6.0000f, PlaceRule.RockHanging, false),
                CaveItem("Cave Vine E", 10, "A vine that hangs from a cave ceiling.", 5.2186f, 0.6934f, 0.8680f, 5.2186f, PlaceRule.RockHanging, false),
                CaveItem("Cave Vine F", 10, "A vine that hangs from a cave ceiling.", 4.6847f, 0.5335f, 0.6694f, 4.6847f, PlaceRule.RockHanging, false),
                CaveItem("Cave Vine Long Arch", 10, "A vine that hangs from a cave ceiling.", 18.8975f, 0.2830f, 3.2492f, 6.0000f, PlaceRule.RockHanging, false),
                CaveItem("Cave Wall Ivy A", 12, "Ivy that trails down a wall or from a ceiling.", 8.7346f, 2.4533f, 3.4677f, 6.0000f, PlaceRule.RockHanging, false),
                CaveItem("Cave Wall Ivy B", 12, "Ivy that trails down a wall or from a ceiling.", 8.6568f, 3.5341f, 4.6213f, 6.0000f, PlaceRule.RockHanging, false),
                CaveItem("Cave Wall Ivy C", 12, "Ivy that trails down a wall or from a ceiling.", 10.6706f, 1.9268f, 3.5012f, 6.0000f, PlaceRule.RockHanging, false),
                CaveItem("Cave Wall Ivy D", 12, "Ivy that trails down a wall or from a ceiling.", 10.5791f, 2.4452f, 2.9952f, 6.0000f, PlaceRule.RockHanging, false),
                CaveItem("Tomb Arch A", 180, "A carved stone arch.", 6.1871f, 1.0343f, 6.1336f, 6.1871f, PlaceRule.Floor, true),
                CaveItem("Tomb Arch B", 180, "A carved stone arch.", 6.4191f, 11.5664f, 12.9702f, 6.4191f, PlaceRule.Floor, true),
                CaveItem("Tomb Arch C", 180, "A carved stone arch.", 5.7860f, 0.7580f, 11.4982f, 5.7860f, PlaceRule.Floor, true),
                CaveItem("Tomb Floor Pattern A", 45, "A carved stone pattern set in the floor.", 0.2117f, 2.3009f, 2.3029f, 0.2117f, PlaceRule.RockFace, false),
                CaveItem("Tomb Floor Pattern B", 45, "A carved stone pattern set in the floor.", 0.2112f, 3.1130f, 3.1064f, 0.2112f, PlaceRule.RockFace, false),
                CaveItem("Tomb Floor Pattern C", 45, "A carved stone pattern set in the floor.", 0.2102f, 2.7124f, 2.7182f, 0.2102f, PlaceRule.RockFace, false),
                CaveItem("Tomb Floor Pattern D", 45, "A carved stone pattern set in the floor.", 0.2118f, 3.5155f, 3.5180f, 0.2118f, PlaceRule.RockFace, false),
                CaveItem("Tomb Floor Pattern E", 45, "A carved stone pattern set in the floor.", 0.2142f, 3.9217f, 3.9185f, 0.2142f, PlaceRule.RockFace, false),
                CaveItem("Tomb Floor Pattern F", 45, "A carved stone pattern set in the floor.", 0.1084f, 3.6822f, 3.6821f, 0.1084f, PlaceRule.RockFace, false),
                CaveItem("Tomb Floor Pattern G", 45, "A carved stone pattern set in the floor.", 0.1736f, 2.0820f, 2.0826f, 0.1736f, PlaceRule.RockFace, false),
                CaveItem("Tomb Floor Pattern H", 45, "A carved stone pattern set in the floor.", 1.8127f, 0.8780f, 16.0000f, 1.6757f, PlaceRule.RockFace, false),
                CaveItem("Tomb Floor Pattern Ring", 45, "A carved stone pattern set in the floor.", 0.4141f, 4.0777f, 3.9958f, 0.4141f, PlaceRule.RockFace, false),
                CaveItem("Tomb Floor", 160, "A paved floor of temple stones.", 1.3205f, 11.1628f, 16.0000f, 0.4914f, PlaceRule.RockFace, false),
                CaveItem("Tomb Mural Fragment B", 25, "A broken piece of a carved mural.", 0.0698f, 0.6001f, 0.5176f, 0.0698f, PlaceRule.RockFace, false),
                CaveItem("Tomb Mural Fragment C", 25, "A broken piece of a carved mural.", 0.0437f, 0.5852f, 0.3544f, 0.0437f, PlaceRule.RockFace, false),
                CaveItem("Tomb Mural Fragment D", 25, "A broken piece of a carved mural.", 0.0412f, 0.5919f, 0.4360f, 0.0412f, PlaceRule.RockFace, false),
                CaveItem("Tomb Mural Fragment E", 25, "A broken piece of a carved mural.", 0.0435f, 0.6002f, 0.4854f, 0.0435f, PlaceRule.RockFace, false),
                CaveItem("Tomb Mural Fragment F", 25, "A broken piece of a carved mural.", 0.0418f, 0.8857f, 0.5945f, 0.0418f, PlaceRule.RockFace, false),
                CaveItem("Tomb Mural Wall", 90, "A carved panel that stands on a floor or lies flat against a rock wall.", 3.0008f, 0.0500f, 2.0007f, 3.0008f, PlaceRule.RockPanel, false),
                CaveItem("Tomb Pillar A", 120, "A carved stone pillar.", 8.5562f, 1.6490f, 1.6444f, 7.0000f, PlaceRule.Floor, true),
                CaveItem("Tomb Pillar B", 120, "A carved stone pillar.", 7.2798f, 1.8538f, 1.8155f, 7.0000f, PlaceRule.Floor, true),
                CaveItem("Tomb Pillar C", 120, "A carved stone pillar.", 9.2400f, 0.8060f, 0.8158f, 7.0000f, PlaceRule.Floor, true),
                CaveItem("Tomb Pillar D", 120, "A carved stone pillar.", 7.4509f, 1.7567f, 1.6932f, 7.0000f, PlaceRule.Floor, true),
                CaveItem("Tomb Sculpture A", 220, "A carved stone figure.", 6.1733f, 5.0625f, 6.0105f, 6.1733f, PlaceRule.Floor, true),
                CaveItem("Tomb Sculpture B", 220, "A carved stone figure.", 4.4553f, 3.4350f, 4.2457f, 4.4553f, PlaceRule.Floor, true),
                CaveItem("Tomb Stone Slab A", 50, "A heavy slab of cut stone.", 1.3773f, 3.5162f, 5.9543f, 1.3773f, PlaceRule.Floor, true),
                CaveItem("Tomb Stone Slab B", 50, "A heavy slab of cut stone.", 1.0519f, 3.8530f, 8.7961f, 1.0519f, PlaceRule.Floor, true),
                CaveItem("Tomb Stone Slab C", 50, "A heavy slab of cut stone.", 1.5540f, 3.9659f, 5.8941f, 1.5540f, PlaceRule.Floor, true),
                CaveItem("Tomb Stone Slab D", 50, "A heavy slab of cut stone.", 1.6760f, 3.7748f, 6.2338f, 1.6760f, PlaceRule.Floor, true),
                CaveItem("Tomb Stone Slab E", 50, "A heavy slab of cut stone.", 3.0015f, 5.0819f, 16.0000f, 2.6797f, PlaceRule.Floor, true),
                CaveItem("Tomb Stone Slab F", 50, "A heavy slab of cut stone.", 6.6565f, 1.9583f, 4.6380f, 6.6565f, PlaceRule.Floor, true),
                CaveItem("Tomb Stone Slab G", 50, "A heavy slab of cut stone.", 1.1262f, 4.6813f, 1.3359f, 1.1262f, PlaceRule.Floor, true),
                CaveItem("Tomb Stone Slab H", 50, "A heavy slab of cut stone.", 0.3722f, 1.6500f, 4.5585f, 0.3722f, PlaceRule.Floor, true),
            };
            foreach (CatalogItem NamedItem in Items)
            {
                DicItemByName.TryAdd(NamedItem.Name, NamedItem);
            }

            SetFogModels = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            SetGlazedFurnitureModels = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (CatalogItem CatalogEntry in Items)
            {
                if (CatalogEntry.IsFogCard)
                {
                    SetFogModels.Add(CatalogEntry.Model);
                }

                if (CatalogEntry.HasGlazing)
                {
                    SetGlazedFurnitureModels.Add(CatalogEntry.Model);
                }
            }

            DicPlacementSurface = new Dictionary<string, PieceTriangle[]>(System.StringComparer.OrdinalIgnoreCase);
            DicPlacementOcclusion = new Dictionary<string, PieceTriangle[]>(System.StringComparer.OrdinalIgnoreCase);
            CatalogItem Noticeboard = Find(NoticeboardNotes.BoardName);
            DicPlacementOcclusion.Add(Noticeboard.Model, NoticeboardNotes.PickSurface());
            ArrayNoticeboardDetails = NoticeboardNotes.ReadDetails(Noticeboard.Model);
            CatalogItem Secretary = Find(SecretaryDeskInteraction.DeskName);
            CatalogItem Mortar = Find("Hearthvale Mortar");
            Mortar.RecessProp = "Hearthvale Pestle";
            RegisterPlacementSurface(Mortar);
            CatalogItem Fireplace = Find("Hearthvale Fireplace");
            Fireplace.RecessProp = "Hearthvale Fireplace Surround";
            Find(Fireplace.RecessProp).FitsRecessOnly = true;
            RegisterPlacementSurface(Fireplace);
            foreach (string BarrelName in new string[] { "Hearthvale Barrel", "Hearthvale Heavy Cask", "Hearthvale Studded Cask" })
            {
                CatalogItem Barrel = Find(BarrelName);
                Barrel.RecessProp = "Hearthvale Barrel Cap";
                RegisterPlacementSurface(Barrel);
            }
            CatalogItem Shelf = Find("Hearthvale Wall Shelf B");
            Shelf.GroundedWallMount = true;
            Shelf.FlushWallMount = true;
            Shelf.WallMountDepth = -Shelf.Depth * .5f;
            RegisterPlacementSurface(Shelf, true);
            RegisterPlacementSurface(Find("Hearthvale Wall Shelf"));
            RegisterPlacementSurface(Find("Hearthvale Plank A 1m Shelf"));
            RegisterPlacementSurface(Find("Hearthvale Plank A 1.6m Shelf"));
            RegisterPlacementSurface(Find("Hearthvale Plank A 2m Shelf"));
            RegisterPlacementSurface(Find("Tavern Table"));
            RegisterPlacementSurface(Find("Tavern Table with Cloth"));
            RegisterPlacementSurface(Find("Tavern Long Table"));
            RegisterPlacementSurface(Find("Tavern Long Table with Cloth"));
            RegisterPlacementSurface(Find("Hearthvale Table"));
            RegisterPlacementSurface(Find("Hearthvale Hex Table"));
            RegisterPlacementSurface(Secretary);
            RegisterPlacementSurface(Find("Hearthvale Table with Tablecloth A"));
            RegisterPlacementSurface(Find("Hearthvale Table with Tablecloth B"));
            RegisterPlacementSurface(Find("Hearthvale Long Table with Tablecloth C"));
            RegisterPlacementSurface(Find("Hearthvale Long Table"));
            RegisterPlacementSurface(Find("Hearthvale Cut Long Table"));
            RegisterPlacementSurface(Find("Hearthvale Table E"));
            RegisterPlacementSurface(Find("Hearthvale Table F"));
            DicFurnitureCollision = new Dictionary<string, FurnitureCollider>(System.StringComparer.OrdinalIgnoreCase);
            DicFurnitureOpenCollision = new Dictionary<string, BoundingBox[]>(System.StringComparer.OrdinalIgnoreCase);
            RegisterFurnitureCollision(Secretary, true);
            RegisterFurnitureCollision(Shelf);
            RegisterFurnitureCollision(Find("Hearthvale Tied Plank A"), false, true);
            RegisterFurnitureCollision(Find("Hearthvale Barrel Cap"), false, true);
            RegisterFurnitureCollision(Find("Hearthvale Throwing Knife A"));
            RegisterFurnitureCollision(Find("Hearthvale Throwing Knife B"));
            RegisterFurnitureCollision(Find("Hearthvale Wooden Tankard A"));
            RegisterFurnitureCollision(Find("Hearthvale Wooden Cup B"));
            RegisterFurnitureCollision(Find("Hearthvale Wooden Tankard C"));
            RegisterFurnitureCollision(Find("Hearthvale Wooden Tankard D"));
            RegisterFurnitureCollision(Find("Hearthvale Wooden Tankard E"));
            RegisterFurnitureCollision(Find("Hearthvale Wooden Cup F"));
            RegisterFurnitureCollision(Find("Hearthvale Loose Barrel Planks"));
            RegisterFurnitureCollision(Find("Hearthvale Low Log Platform"));
            RegisterFurnitureCollision(Find("Hearthvale Fireplace Surround"));
            RegisterFurnitureCollision(Find("Hearthvale Loose Stone Brick"));
            RegisterFurnitureCollision(Find("Hearthvale Damaged Brick A"));
            RegisterFurnitureCollision(Find("Hearthvale Damaged Brick B"));
            RegisterFurnitureCollision(Find("Hearthvale Damaged Brick C"));
            RegisterFurnitureCollision(Find("Hearthvale Wall Brazier"));
            RegisterFurnitureCollision(Find("Hearthvale Campfire"));
            RegisterFurnitureCollision(Find("Hearthvale Lantern A"));
            RegisterFurnitureCollision(Find("Hearthvale Lantern B"));
            RegisterFurnitureCollision(Find("Hearthvale Lantern C"));
            RegisterFurnitureCollision(Find("Hearthvale Lantern D"));
            RegisterFurnitureCollision(Find("Hearthvale Lantern E"));
            RegisterFurnitureCollision(Find("Hearthvale Long Table"));
            RegisterFurnitureCollision(Find("Hearthvale Cut Long Table"));
            RegisterFurnitureCollision(Find("Hearthvale Table E"));
            RegisterFurnitureCollision(Find("Hearthvale Table F"));
            Find(TavernLife.BarCounter).DrinkServiceSide = DrinkServiceSides.Shelf;
            CatalogItem HearthvaleBar = Find("Hearthvale Bar Counter");
            HearthvaleBar.DrinkServiceSide = DrinkServiceSides.Back;
            RegisterFurnitureCollision(HearthvaleBar);
            RegisterPlacementSurface(Find("Hearthvale Bar Top on Barrel"));
            RegisterFurnitureCollision(Find("Hearthvale Bar Top on Barrel"));
            foreach (CatalogItem CaveCard in Items)
            {
                if (CaveCard.Page == CatalogPage.Cavern && CaveCard.Kind != BoxKind.Passable)
                {
                    SetPendingCollisionModels.Add(CaveCard.Model);
                }
            }

            // People walk into these: only their posts and their walls stop them.
            SetPendingCollisionModels.Add(Find("Pirate Shack").Model);
            SetPendingCollisionModels.Add(Find("Pirate Lean-To").Model);
            SetPendingCollisionModels.Add(Find("Pirate Awning").Model);
            SetPendingCollisionModels.Add(Find("Pirate Tower").Model);
            SetPendingCollisionModels.Add(Find("Rope Bridge Span A").Model);
            SetPendingCollisionModels.Add(Find("Rope Bridge Span B").Model);
            SetPendingCollisionModels.Add(Find("Rope Bridge Posts").Model);
            SetPendingCollisionModels.Add(Find("Camp Canopy").Model);
            SetPendingCollisionModels.Add(Find("Camp Pavilion").Model);
            SetPendingCollisionModels.Add(Find("Sky Bell").Model);
            SetPendingCollisionModels.Add(Find("Sky Shrine").Model);
            Find("Shore Shells").Kind = BoxKind.Passable;

            DicCounterEndJoinSide = new Dictionary<string, int>(System.StringComparer.OrdinalIgnoreCase);
            foreach (CatalogItem CatalogEntry in Items)
            {
                if (CatalogEntry.CounterSection)
                {
                    RegisterPlacementSurface(CatalogEntry);
                    RegisterFurnitureCollision(CatalogEntry);
                    if (float.IsNaN(CatalogEntry.CounterLeftJoin))
                    {
                        DicCounterEndJoinSide.Add(CatalogEntry.Model, 1);
                    }
                    else if (float.IsNaN(CatalogEntry.CounterRightJoin))
                    {
                        DicCounterEndJoinSide.Add(CatalogEntry.Model, -1);
                    }
                }
            }
            CatalogItem Stove = Find("Hearthvale Stove");
            Stove.CookingStation = true;
            RegisterFurnitureCollision(Stove);
            Find("Hearthvale Floor Pot").AlignWithFloor = true;

            Use("Bed", ApproachSide.Any, 1, 1, false);
            Use("Chair", ApproachSide.Front, 1, 0, true);
            Use("Sofa", ApproachSide.Front, 1, 1, true, 2);
            Use("Diner Seat", ApproachSide.Front, 1, 0, true);
            Use("Fridge", ApproachSide.Front, 1, 0, false);
            Use("Television", ApproachSide.Front, 4, 2, false);
            Use("Computer", ApproachSide.Front, 1, 0, false);
            Use("Wall Television", ApproachSide.Front, 4, 2, false);
            Use("Stereo", ApproachSide.Any, 2, 0, false);
            Use("Table", ApproachSide.Any, 1, 0, false);
            Use("Gearhead Table", ApproachSide.Any, 1, 0, false);
            Use("Counter", ApproachSide.Any, 1, 0, false);
            Use("Desk", ApproachSide.Front, 1, 0, false);
            Use("End Table", ApproachSide.Any, 1, 0, false);
            Use("Cheap Toilet", ApproachSide.Front, 1, 0, false);
            Use("Toilet", ApproachSide.Front, 1, 0, false);
            Use("Sink", ApproachSide.Front, 1, 0, false);
            Use("Shower", ApproachSide.Front, 1, 0, false);
            Use("Bathtub", ApproachSide.Front, 1, 1, false);
            Use("College Fountain", ApproachSide.Any, 2, 0, false);
            Use("Painting", ApproachSide.Front, 2, 1, false);
            Use("Mirror", ApproachSide.Front, 1, 0, false);
            Use("Easel", ApproachSide.Front, 1, 0, false);
            Use("Bookshelf", ApproachSide.Front, 1, 1, false);
            Use("Chess Table", ApproachSide.Any, 1, 0, false);
            Use("Combat Dummy", ApproachSide.Any, 1, 0, false);
            Use("Dungeon Gate", ApproachSide.Front, 1, 0, false);
            Use(DungeonStairs.ExitDoorwayName, ApproachSide.Front, 1, 0, false);
            Use(DungeonStairs.UpDoorwayName, ApproachSide.Front, 1, 0, false);
            Use(DungeonStairs.DownDoorwayName, ApproachSide.Front, 1, 0, false);
            Use(DungeonStairs.ExitName, ApproachSide.Front, 1, 0, false);
            Use(DungeonStairs.UpName, ApproachSide.Front, 1, 0, false);
            Use(DungeonStairs.DownName, ApproachSide.Back, 1, 0, false);
            Use("Crypt Fountain", ApproachSide.Front, 1, 0, false);
            AnimatedLight("Crypt Fountain", "Crypt Fountain Water");
            Use("Cavern Fountain", ApproachSide.Front, 1, 0, false);
            AnimatedLight("Cavern Fountain", "Cavern Fountain Water");
            Use("Temple Fountain", ApproachSide.Front, 1, 0, false);
            AnimatedLight("Temple Fountain", "Temple Fountain Water");
            Use("Fortress Fountain", ApproachSide.Front, 1, 0, false);
            AnimatedLight("Fortress Fountain", "Fortress Fountain Water");
            Use("Iron Gate", ApproachSide.Front, 1, 0, false);
            Use("Wide Iron Gate", ApproachSide.Front, 1, 0, false);
            Use("Great Iron Gate", ApproachSide.Front, 1, 0, false);
            Use(DungeonKit.ChestName, ApproachSide.Front, 1, 0, false);
            Use("Tent", ApproachSide.Front, 1, 0, false);
            Use("Garden Plot", ApproachSide.Front, 1, 0, false);
            Use("Fishing Spot", ApproachSide.Front, 1, 0, false);
            Use("Forge", ApproachSide.Front, 1, 0, false);
            Use("Alchemy Bench", ApproachSide.Front, 1, 0, false);
            Use("King Bed", ApproachSide.Any, 1, 1, false);
            Use("Single Bed", ApproachSide.Any, 1, 0, false);
            Use("Bunk Bed", ApproachSide.Any, 1, 0, false);
            Use("Chair 1", ApproachSide.Front, 1, 0, true);
            Use("Chair 2", ApproachSide.Front, 1, 0, true, 1, .51f);
            Use("Chair 3", ApproachSide.Front, 1, 0, true, 1, .51f);
            Use("Chair 4", ApproachSide.Front, 1, 0, true);
            Use("Stool", ApproachSide.Front, 1, 0, true, 1, 1f);
            Use("Tavern Chair", ApproachSide.Front, 1, 0, true, 1, 0.50576f);
            Use("Tavern Bench", ApproachSide.Front, 1, 0, true, 2, 0.99447f);
            Use(SecretaryDeskInteraction.DeskName, ApproachSide.Any, 1, 0, false);
            Use("Hearthvale Chair", ApproachSide.Front, 1, 0, true, 1, 0.389248f);
            Use("Hearthvale Curved Bench", ApproachSide.Front, 1, 0, true, 2, 0.395740f, .27f);
            Use("Hearthvale Bench", ApproachSide.Front, 1, 0, true, 2, 0.994058f);
            Use("Hearthvale Bench with Cover A", ApproachSide.Front, 1, 0, true, 2, 1.001015f);
            Use("Hearthvale Bench with Cover B", ApproachSide.Front, 1, 0, true, 2, 1.020703f);
            Use("Hearthvale Curved Bench with Pillow", ApproachSide.Front, 1, 0, true, 2, 0.395740f, .27f);
            Use("Hearthvale Step Stool", ApproachSide.Front, 1, 0, true, 1, 1.000000f);
            Use("Corner Couch", ApproachSide.Front, 1, 1, true, 3);
            Use("Large Couch 1", ApproachSide.Front, 1, 1, true, 3);
            Use("Large Couch 2", ApproachSide.Front, 1, 1, true, 3);
            Use("Large Couch 3", ApproachSide.Front, 1, 1, true, 3);
            Use("Medium Couch 1", ApproachSide.Front, 1, 1, true, 2);
            Use("Medium Couch 2", ApproachSide.Front, 1, 1, true, 2);
            Use("Small Couch 1", ApproachSide.Front, 1, 0, true);
            Use("Small Couch 2", ApproachSide.Front, 1, 0, true);
            Use("Kitchen Fridge", ApproachSide.Front, 1, 0, false);
            Use("Oven", ApproachSide.Front, 1, 0, false);
            Use("Large Oven", ApproachSide.Front, 1, 0, false);
            Use("Hearthvale Stove", ApproachSide.Front, 1, 0, false);
            Use("Bathroom Tub", ApproachSide.Front, 1, 1, false);
            Use("Shower Stall", ApproachSide.Front, 1, 0, false);
            Use("Bathroom Sink", ApproachSide.Front, 1, 0, false);
            Use("Bathroom Toilet", ApproachSide.Front, 1, 0, false);
            Use("Bathroom Toilet 2", ApproachSide.Front, 1, 0, false);
            Use("Kitchen Sink", ApproachSide.Front, 1, 0, false);
            Use("Washing Machine", ApproachSide.Front, 1, 0, false);
            Use("Bookcase", ApproachSide.Front, 1, 1, false);
            Use("Fireplace", ApproachSide.Front, 1, 0, false);
            Use("Large Round Table", ApproachSide.Any, 1, 0, false);
            Use("Small Round Table", ApproachSide.Any, 1, 0, false);
            Use("Small Round Table 2", ApproachSide.Any, 1, 0, false);
            Find("Tavern Candle").HasPointLight = true;
            Find("Tavern Wall Candle").HasPointLight = true;
            Find("Tavern Chandelier").HasPointLight = true;
            Find("Tavern Lantern").HasPointLight = true;
            CatalogItem Hearth = Find("Tavern Fire Pit");
            Hearth.HasPointLight = true;
            Hearth.FireAnimation = "Tavern Fire";
            CatalogItem Cauldron = Find("Tavern Hanging Cooking Pot");
            Cauldron.HasPointLight = true;
            Cauldron.FireAnimation = "Tavern Fire";
            AnimatedLight("Hearthvale Stub Candle", "Hearthvale Candle Flame");
            AnimatedLight("Hearthvale Candle", "Hearthvale Candle Flame");
            AnimatedLight("Hearthvale Tall Candle", "Hearthvale Candle Flame");
            AnimatedLight("Hearthvale Candle Stand", "Hearthvale Candle Flame");
            AnimatedLight("Hearthvale Wall Candle", "Hearthvale Candle Flame");
            AnimatedLight("Hearthvale Fireplace", "Hearthvale Hearth Fire");
            Find("Hearthvale Lantern E").HasPointLight = true;
            Find("Hearthvale Wall Lantern").HasPointLight = true;
            Find("Hearthvale Hanging Lantern").HasPointLight = true;
            AnimatedLight("Hearthvale Wall Torch", "Hearthvale Torch Flame");
            AnimatedLight("Hearthvale Wall Brazier", "Hearthvale Brazier Fire");
            AnimatedLight("Hearthvale Campfire", "Hearthvale Campfire Fire");
            AnimatedLight("Temple Fire Bowl", "Hearthvale Brazier Fire");
            AnimatedLight("Dungeon Gate", "Hearthvale Brazier Fire");
            AnimatedLight(DungeonStairs.ExitDoorwayName, "Hearthvale Brazier Fire");
            AnimatedLight(DungeonStairs.UpDoorwayName, "Hearthvale Brazier Fire");
            AnimatedLight(DungeonStairs.DownDoorwayName, "Hearthvale Brazier Fire");
            AnimatedLight("Cavern Camp Fire", "Hearthvale Campfire Fire");
            AnimatedLight("Fortress Torch", "Hearthvale Brazier Fire");
            AnimatedLight("Camp Torch", "Hearthvale Torch Flame");
            AnimatedLight("Fortress Brazier", "Hearthvale Brazier Fire");
            AnimatedLight("Fortress Hearth", "Hearthvale Campfire Fire");
            AnimatedLight("Fortress Forge", "Hearthvale Brazier Fire");
            Find("Cavern Teal Crystals").HasPointLight = true;
            Find("Cavern Violet Crystals").HasPointLight = true;
            MountAt("Tavern Deer Mount", 1.0f);
            MountAt("Tavern Notice Board", .6f);
            MountAt("Tavern Wall Notices", .7f);
            MountAt("Tavern Wall Hook", .85f);
            MountAt("Tavern Wall Candle", .7f);
            MountAt("Tavern Short Rope", .7f);
            MountAt("Tavern Long Rope", .58f);
            MountAt("Tavern Sign", 1.2f);
            MountAt("Hearthvale Tavern Sign", 2.13f);
            MountAt("Hearthvale Wall Shelf", 1.2f);
            MountAt("Hearthvale Wall Candle", 1.2f);
            MountAt("Hearthvale Wall Lantern", 1.35f);
            MountAt("Hearthvale Wall Torch", 1.35f);
            MountAt("Temple Fire Bowl", 1.35f);
            MountAt("Fortress Torch", 1.35f);
            MountAt("Fortress Flag", 0.55f);
            MountAt("Fortress Arms", 0.2f);
            MountAt("Cavern Teal Crystals", 0.9f);
            MountAt("Cavern Violet Crystals", 0.9f);
            MountAt("Curtains", 0f);
            MountAt("Double Curtains", 0f);
            MountAt("Small Shelf 1", 1.2f);
            MountAt("Small Shelf 2", 1.2f);
            MountAt("Small Shelf 3", 1.2f);
            MountAt("Bathroom Mirror 1", 1.35f);
            MountAt("Bathroom Mirror 2", 1.4f);
            MountAt("Towel", 1.15f);
            MountAt("Toilet Paper", 0.85f);
            TagItems();
            CatalogItem Sofa = Find("Sofa");
            if (Sofa != null)
            {
                Sofa.Span = 2f;
            }
        }

        public static float FitOf(CatalogItem Card)
        {
            if (Card == null || string.IsNullOrEmpty(Card.Model))
            {
                return 1f;
            }

            // These files were exported smaller than the rest of the pack, so they are enlarged to keep real sizes:
            // a chair stands about 0.84 m tall, a single bed is about 0.94 by 1.88 m and a tub about 0.86 by 2.09 m.
            switch (Card.Name)
            {
                case "Bathroom Tub":
                    return FurniturePackFit / (2f / 3f);

                case "Chair 1":
                case "Chair 2":
                case "Chair 3":
                case "Chair 4":
                case "Single Bed":
                case "King Bed":
                case "Bunk Bed":
                    return FurniturePackFit / .75f;

                default:
                    return Card.ModelFit;
            }
        }

        // The folders each item is listed in on the editor's Assets page.
        static void TagItems()
        {
            Tag("Bathroom, Sets/Modern", "Bathroom Tub", "Bathroom Mirror 1", "Bathroom Mirror 2", "Shower Stall", "Bathroom Sink", "Bathroom Toilet", "Bathroom Toilet 2", "Toilet Paper");
            Tag("Bathroom, Sets/Modern", "Toilet Paper Pile", "Towel", "Washing Machine");
            Tag("Cavern/Ground, Sets/Hidden Tomb", "Cave Ground A", "Cave Ground B");
            Tag("Cavern/Rocks, Sets/Hidden Tomb", "Cave Boulder A", "Cave Boulder B", "Cave Boulder C", "Cave Boulder D", "Cave Rock A", "Cave Rock B", "Cave Rock C", "Cave Rock D");
            Tag("Cavern/Rocks, Sets/Hidden Tomb", "Cave Rock E", "Cave Rock F", "Cave Rock G", "Cave Rock Wall A", "Cave Rock Wall B", "Cave Rock Wall C", "Cave Rock Wall D", "Cave Rock Wall E");
            Tag("Cavern/Rocks, Sets/Hidden Tomb", "Cave Stone A", "Cave Stone B", "Cave Stone C", "Cave Stone D");
            Tag("Cavern/Stalactites, Sets/Hidden Tomb", "Cave Stalactite A", "Cave Stalactite B", "Cave Stalactite C", "Cave Stalactite D", "Cave Stalactite E", "Cave Stalactite F");
            Tag("Cavern/Tomb, Sets/Hidden Tomb", "Tomb Arch A", "Tomb Arch B", "Tomb Arch C", "Tomb Floor Pattern A", "Tomb Floor Pattern B", "Tomb Floor Pattern C", "Tomb Floor Pattern D");
            Tag("Cavern/Tomb, Sets/Hidden Tomb", "Tomb Floor Pattern E", "Tomb Floor Pattern F", "Tomb Floor Pattern G", "Tomb Floor Pattern H", "Tomb Floor Pattern Ring", "Tomb Floor");
            Tag("Cavern/Tomb, Sets/Hidden Tomb", "Tomb Mural Fragment B", "Tomb Mural Fragment C", "Tomb Mural Fragment D", "Tomb Mural Fragment E", "Tomb Mural Fragment F", "Tomb Mural Wall");
            Tag("Cavern/Tomb, Sets/Hidden Tomb", "Tomb Pillar A", "Tomb Pillar B", "Tomb Pillar C", "Tomb Pillar D", "Tomb Sculpture A", "Tomb Sculpture B", "Tomb Stone Slab A");
            Tag("Cavern/Tomb, Sets/Hidden Tomb", "Tomb Stone Slab B", "Tomb Stone Slab C", "Tomb Stone Slab D", "Tomb Stone Slab E", "Tomb Stone Slab F", "Tomb Stone Slab G");
            Tag("Cavern/Tomb, Sets/Hidden Tomb", "Tomb Stone Slab H");
            Tag("Cavern/Vines, Sets/Hidden Tomb", "Cave Ivy A", "Cave Ivy C", "Cave Long Vine", "Cave Middle Vine", "Cave Vine A", "Cave Vine Arch", "Cave Vine B", "Cave Vine C", "Cave Vine D");
            Tag("Cavern/Vines, Sets/Hidden Tomb", "Cave Vine E", "Cave Vine F", "Cave Vine Long Arch", "Cave Wall Ivy A", "Cave Wall Ivy B", "Cave Wall Ivy C", "Cave Wall Ivy D");
            Tag("Containers, Sets/Hearthvale", "Hearthvale Leather Satchel", "Hearthvale Barrel", "Hearthvale Barrel Cap", "Hearthvale Loose Barrel Planks", "Hearthvale Small Cask");
            Tag("Containers, Sets/Hearthvale", "Hearthvale Studded Cask", "Hearthvale Heavy Cask", "Hearthvale Tapped Cask", "Hearthvale Crate", "Hearthvale Bucket", "Hearthvale Basket");
            Tag("Containers, Sets/Hearthvale", "Hearthvale Crate B", "Hearthvale Crate C", "Hearthvale Metal Cage Crate A", "Hearthvale Metal Cage Crate B", "Hearthvale Basket B");
            Tag("Containers, Sets/Hearthvale", "Hearthvale Large Basket A", "Hearthvale Large Basket B", "Hearthvale Sack");
            Tag("Containers, Sets/Medieval Tavern", "Tavern Barrel", "Tavern Large Crate", "Tavern Small Crate", "Tavern Sack", "Tavern Tap Cask");
            Tag("Containers, Sets/Modern", "Trash Can", "Laundry Basket", "Cylinder Bin", "Green Bin", "Large Bin", "Small Bin 1", "Small Bin 2");
            Tag("Decor/Banners, Sets/Hearthvale", "Hearthvale Banner A", "Hearthvale Banner B", "Hearthvale Banner C", "Hearthvale Banner D", "Hearthvale Banner E", "Hearthvale Banner F");
            Tag("Decor/Banners, Sets/Hearthvale", "Hearthvale Banner G", "Hearthvale Banner H", "Hearthvale Banner I", "Hearthvale Banner J", "Hearthvale Banner K", "Hearthvale Banner L");
            Tag("Decor/Banners, Sets/Hearthvale", "Hearthvale Banner M", "Hearthvale Banner N", "Hearthvale Banner O", "Hearthvale Banner P", "Hearthvale Banner Q", "Hearthvale Banner R");
            Tag("Decor/Banners, Sets/Hearthvale", "Hearthvale Banner Rod A", "Hearthvale Banner Rod B", "Hearthvale Banner Rod C", "Hearthvale Banner Rod D", "Hearthvale Banner Rod E");
            Tag("Decor/Banners, Sets/Hearthvale", "Hearthvale Banner Rod F", "Hearthvale Plank B 2m Banner Trim");
            Tag("Decor/Books, Sets/Hearthvale", "Hearthvale Book", "Hearthvale Book B", "Hearthvale Book C", "Hearthvale Book D", "Hearthvale Book E", "Hearthvale Book F");
            Tag("Decor/Chains and ropes, Sets/Hearthvale", "Hearthvale Chain Link", "Hearthvale Chain Run A", "Hearthvale Chain Run B", "Hearthvale Chain Run C", "Hearthvale Chain Run D");
            Tag("Decor/Chains and ropes, Sets/Hearthvale", "Hearthvale Chain End A", "Hearthvale Chain End B", "Hearthvale Chain End B Alternate");
            Tag("Decor/Chains and ropes, Sets/Medieval Tavern", "Tavern Short Rope", "Tavern Long Rope");
            Tag("Decor/Columns, Sets/Modern", "Short Round Column", "Round Column", "Tall Round Column", "Square Column", "Short Square Column");
            Tag("Decor/Curtains, Sets/Hearthvale", "Hearthvale Short Curtain A", "Hearthvale Short Curtain B", "Hearthvale Short Curtain C");
            Tag("Decor/Curtains, Sets/Medieval Tavern", "Tavern Window Awning", "Tavern Window Shutter");
            Tag("Decor/Curtains, Sets/Modern", "Double Curtains", "Curtains");
            Tag("Decor/Papers and signs, Sets/Hearthvale", "Hearthvale Paper Sheet A", "Hearthvale Pinned Sheet A", "Hearthvale Paper Sheet A Alternate", "Hearthvale Pinned Sheet A Alternate");
            Tag("Decor/Papers and signs, Sets/Hearthvale", "Hearthvale Paper Sheet B", "Hearthvale Pinned Sheet B", "Hearthvale Paper Sheet B Alternate", "Hearthvale Pinned Sheet B Alternate");
            Tag("Decor/Papers and signs, Sets/Hearthvale", "Hearthvale Paper Pin", "Hearthvale Scroll A", "Hearthvale Scroll B", "Hearthvale Tavern Sign", "Hearthvale Noticeboard");
            Tag("Decor/Papers and signs, Sets/Hearthvale", "Hearthvale Chain-Hung Tavern Sign");
            Tag("Decor/Papers and signs, Sets/Medieval Tavern", "Tavern Notice Board", "Tavern Wall Notices", "Tavern Sign");
            Tag("Decor/Plants, Sets/Modern", "Houseplant 1", "Houseplant 2", "Houseplant 3", "Houseplant 4", "Houseplant 5", "Houseplant 6", "Houseplant 7", "Houseplant 8");
            Tag("Decor/Pottery, Sets/Hearthvale", "Hearthvale Large Pot", "Hearthvale Floor Pot", "Hearthvale Pot B", "Hearthvale Pot C", "Hearthvale Pot D", "Hearthvale Ground Pottery");
            Tag("Decor/Pottery, Sets/Hearthvale", "Hearthvale Vase A", "Hearthvale Vase B", "Hearthvale Vase C", "Hearthvale Ropebound Gourd A", "Hearthvale Ropebound Gourd B");
            Tag("Decor/Pottery, Sets/Hearthvale", "Hearthvale Ropebound Gourd C", "Hearthvale Ropebound Gourd C1", "Hearthvale Ropebound Gourd D", "Hearthvale Ropebound Gourd E");
            Tag("Decor/Pottery, Sets/Hearthvale", "Hearthvale Ropebound Gourd F", "Hearthvale Figurine A", "Hearthvale Figurine B", "Hearthvale Figurine C", "Hearthvale Figurine D");
            Tag("Decor/Rugs, Sets/Hearthvale", "Hearthvale Rectangular Rug", "Hearthvale Round Rug");
            Tag("Decor/Rugs, Sets/Modern", "Carpet 1", "Carpet 2", "Round Carpet");
            Tag("Decor/Wall pieces, Sets/Hearthvale", "Hearthvale Dartboard", "Hearthvale Shield A", "Hearthvale Shield B", "Hearthvale Shield C", "Hearthvale Shield D", "Hearthvale Shield E");
            Tag("Decor/Wall pieces, Sets/Hearthvale", "Hearthvale Shield F", "Hearthvale Boar Bust", "Hearthvale Fox Bust", "Hearthvale Emerald Dragon Bust");
            Tag("Decor/Wall pieces, Sets/Medieval Tavern", "Tavern Deer Mount", "Tavern Wall Hook");
            Tag("Decor/Wall pieces, Sets/Modern", "Mirror", "Clock");
            Tag("Electronics, Sets/Modern", "Computer", "Wall Television", "Stereo");
            Tag("Furniture/Beds, Sets/Modern", "Bunk Bed", "King Bed", "Single Bed");
            Tag("Furniture/Counters, Sets/Hearthvale", "Hearthvale Bar Counter", "Hearthvale Bar Top on Barrel", "Hearthvale Bar Counter Left 1.5m", "Hearthvale Bar Counter Left 2m");
            Tag("Furniture/Counters, Sets/Hearthvale", "Hearthvale Bar Counter Middle 3m", "Hearthvale Bar Counter Middle 4m", "Hearthvale Bar Counter Right 1.5m");
            Tag("Furniture/Counters, Sets/Hearthvale", "Hearthvale Bar Counter Right 2m");
            Tag("Furniture/Counters, Sets/Medieval Tavern", "Tavern Bar Counter", "Tavern Cask Stand");
            Tag("Furniture/Seating, Sets/Hearthvale", "Hearthvale Chair", "Hearthvale Curved Bench", "Hearthvale Bench", "Hearthvale Bench with Cover A", "Hearthvale Bench with Cover B");
            Tag("Furniture/Seating, Sets/Hearthvale", "Hearthvale Curved Bench with Pillow", "Hearthvale Step Stool");
            Tag("Furniture/Seating, Sets/Medieval Tavern", "Tavern Bench", "Tavern Chair");
            Tag("Furniture/Seating, Sets/Modern", "Chair 1", "Chair 2", "Chair 3", "Chair 4", "Corner Couch", "Large Couch 1", "Large Couch 2", "Large Couch 3", "Medium Couch 1");
            Tag("Furniture/Seating, Sets/Modern", "Medium Couch 2", "Small Couch 1", "Small Couch 2", "Stool");
            Tag("Furniture/Storage, Sets/Hearthvale", "Hearthvale Dresser", "Hearthvale Wall Shelf B", "Hearthvale Plank A 1m Shelf", "Hearthvale Plank A 1.6m Shelf");
            Tag("Furniture/Storage, Sets/Hearthvale", "Hearthvale Plank A 2m Shelf", "Hearthvale Wall Shelf", "Hearthvale Rack", "Hearthvale Barrel Rack", "Hearthvale Stocked Barrel Rack");
            Tag("Furniture/Storage, Sets/Medieval Tavern", "Tavern Bar Shelf");
            Tag("Furniture/Storage, Sets/Modern", "Dresser 1", "Dresser 2", "Dresser 3", "Dresser 4", "Dresser 5", "Kitchen Drawers 1", "Kitchen Drawers 2", "Kitchen Drawers 3");
            Tag("Furniture/Storage, Sets/Modern", "Kitchen Cabinet 1", "Kitchen Cabinet 2", "Small Kitchen Cabinet", "Nightstand 1", "Nightstand 2", "Nightstand 3", "Tall Shelf", "Shelf");
            Tag("Furniture/Storage, Sets/Modern", "Large Shelf", "Small Shelf 1", "Small Shelf 2", "Small Shelf 3", "Bookshelf", "Bookcase");
            Tag("Furniture/Tables, Sets/Hearthvale", "Hearthvale Table", "Hearthvale Table with Tablecloth A", "Hearthvale Table with Tablecloth B", "Hearthvale Long Table with Tablecloth C");
            Tag("Furniture/Tables, Sets/Hearthvale", "Hearthvale Long Table", "Hearthvale Cut Long Table", "Hearthvale Table E", "Hearthvale Table F", "Hearthvale Secretary Desk");
            Tag("Furniture/Tables, Sets/Hearthvale", "Hearthvale Hex Table");
            Tag("Furniture/Tables, Sets/Medieval Tavern", "Tavern Table", "Tavern Long Table with Cloth", "Tavern Table with Cloth", "Tavern Long Table");
            Tag("Furniture/Tables, Sets/Modern", "Gearhead Table", "Large Round Table", "Small Round Table", "Small Round Table 2");
            Tag("Games, Sets/Hearthvale", "Hearthvale Card 00", "Hearthvale Card 01", "Hearthvale Card 02", "Hearthvale Card 03", "Hearthvale Card 04", "Hearthvale Card 05");
            Tag("Games, Sets/Hearthvale", "Hearthvale Card 06", "Hearthvale Card 07", "Hearthvale Card 08", "Hearthvale Card 09", "Hearthvale Card 10", "Hearthvale Card 11");
            Tag("Games, Sets/Hearthvale", "Hearthvale Card 12", "Hearthvale Card 13", "Hearthvale Card 14", "Hearthvale Card 15", "Hearthvale Card 16", "Hearthvale Card 17");
            Tag("Games, Sets/Hearthvale", "Hearthvale Card 18", "Hearthvale Card 19", "Hearthvale Card 20", "Hearthvale Card 21", "Hearthvale Card Stack A", "Hearthvale Card Stack B");
            Tag("Games, Sets/Hearthvale", "Hearthvale Card Stack C", "Hearthvale Loose Coin", "Hearthvale Coin Stack A", "Hearthvale Coin Stack B", "Hearthvale Coin Stack C");
            Tag("Games, Sets/Hearthvale", "Hearthvale Scattered Coins");
            Tag("Games, Sets/Modern", "Chess Table");
            Tag("Hobbies, Sets/Hearthvale", "Hearthvale Mortar", "Hearthvale Pestle");
            Tag("Hobbies, Sets/Modern", "Easel", "Guitar", "Garden Plot", "Fishing Spot", "Forge", "Alchemy Bench", "Combat Dummy");
            Tag("Kitchen, Sets/Hearthvale", "Hearthvale Stove");
            Tag("Kitchen, Sets/Medieval Tavern", "Tavern Hanging Cooking Pot");
            Tag("Kitchen, Sets/Modern", "Kitchen Fridge", "Oven", "Large Oven", "Kitchen Sink");
            Tag("Lighting/Candles, Sets/Hearthvale", "Hearthvale Stub Candle", "Hearthvale Candle", "Hearthvale Tall Candle");
            Tag("Lighting/Candles, Sets/Medieval Tavern", "Tavern Candle");
            Tag("Lighting/Ceiling, Sets/Hearthvale", "Hearthvale Chain-Hung Lantern", "Hearthvale Hanging Lantern");
            Tag("Lighting/Ceiling, Sets/Medieval Tavern", "Tavern Chandelier");
            Tag("Lighting/Ceiling, Sets/Modern", "Ceiling Light 1", "Ceiling Light 2", "Ceiling Light 3", "Ceiling Light 4", "Ceiling Light 5", "Ceiling Light 6", "Ceiling Light", "Chandelier");
            Tag("Lighting/Ceiling, Sets/Modern", "Cube Light", "Cube Light 2", "Facet Light", "Facet Light 2");
            Tag("Lighting/Fire, Cavern/Ground, Sets/Hidden Tomb", "Cave Firewood");
            Tag("Lighting/Fire, Sets/Hearthvale", "Hearthvale Campfire", "Hearthvale Fireplace Surround", "Hearthvale Fireplace");
            Tag("Lighting/Fire, Sets/Hidden Tomb", "Cave Fire Pit A", "Cave Fire Pit B");
            Tag("Lighting/Fire, Sets/Medieval Tavern", "Tavern Fire Pit");
            Tag("Lighting/Fire, Sets/Modern", "Fireplace");
            Tag("Lighting/Floor, Sets/Modern", "Floor Light 1", "Floor Light 2", "Floor Light 3", "Floor Light 4", "Stand Light 1", "Stand Light 2");
            Tag("Lighting/Table, Sets/Hearthvale", "Hearthvale Candle Stand", "Hearthvale Lantern A", "Hearthvale Lantern B", "Hearthvale Lantern C", "Hearthvale Lantern D");
            Tag("Lighting/Table, Sets/Hearthvale", "Hearthvale Lantern E");
            Tag("Lighting/Table, Sets/Medieval Tavern", "Tavern Lantern");
            Tag("Lighting/Table, Sets/Modern", "Desk Light", "Small Light");
            Tag("Lighting/Wall, Sets/Hearthvale", "Hearthvale Wall Lantern", "Hearthvale Wall Brazier", "Hearthvale Wall Torch", "Hearthvale Wall Candle");
            Tag("Lighting/Wall, Sets/Medieval Tavern", "Tavern Wall Candle");
            Tag("Materials, Sets/Hearthvale", "Hearthvale Bar Metal Corner A", "Hearthvale Bar Metal Corner B", "Hearthvale Low Log Platform", "Hearthvale Wooden Ladder");
            Tag("Materials, Sets/Hearthvale", "Hearthvale Plank Sample", "Hearthvale Plank B 1.5m", "Hearthvale Wooden Lath A 1m", "Hearthvale Wooden Lath A 2m", "Hearthvale Wooden Lath A 3m");
            Tag("Materials, Sets/Hearthvale", "Hearthvale Wooden Lath B 1m", "Hearthvale Wooden Lath B 2m", "Hearthvale Wooden Lath B 3m", "Hearthvale Wooden Lath Stack", "Hearthvale Bamboo A");
            Tag("Materials, Sets/Hearthvale", "Hearthvale Bamboo B", "Hearthvale Bamboo C", "Hearthvale Bamboo D", "Hearthvale Bamboo E", "Hearthvale Loose Stone Brick");
            Tag("Materials, Sets/Hearthvale", "Hearthvale Damaged Brick A", "Hearthvale Damaged Brick B", "Hearthvale Damaged Brick C", "Hearthvale Tied Plank A");
            Tag("Materials, Sets/Hearthvale", "Hearthvale Plank Sample Wall Trim", "Hearthvale Plank Sample Angled Trim", "Hearthvale Plank A 3m Bar Trim", "Hearthvale Plank A 1.2m Angled Trim");
            Tag("Outdoor/Backdrop, Sets/Medieval Tavern", "Tavern Mountain Backdrop", "Tavern Fog", "Tavern Fog Bank");
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", DungeonStairs.ExitDoorwayName, DungeonStairs.UpDoorwayName, DungeonStairs.DownDoorwayName);
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", "Dungeon Gate", DungeonStairs.ExitName, DungeonStairs.UpName, DungeonStairs.DownName, DungeonKit.ChestName);
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", "Iron Gate", "Wide Iron Gate", "Great Iron Gate");
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", "Crypt Fountain", "Cavern Fountain", "Temple Fountain", "Fortress Fountain");
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", "Crypt Tomb A", "Crypt Tomb B", "Crypt Angel", "Crypt Urn", "Temple Serpent", "Temple Mask", "Temple Jars");
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", "Cavern Stalagmites A", "Cavern Stalagmites B", "Cavern Boulders A", "Cavern Boulders B", "Cavern Mushrooms");
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", "Crypt Ossuary", "Crypt Coffin A", "Crypt Coffin B", "Crypt Noble Tomb", "Crypt Bookcases", "Crypt Bookcase", "Crypt Reading Table", "Crypt Lectern");
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", "Crypt Candles", "Crypt Cell", "Crypt Shackles", "Cavern Nest", "Cavern Camp Fire", "Cavern Tent", "Cavern Supplies");
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", "Cavern Great Teal Crystals", "Cavern Great Violet Crystals", "Cavern Giant Mushrooms", "Dungeon Bones", "Dungeon Cage", "Temple Arms Rack", "Temple Banner");
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", "Temple Treasure Heap", "Temple Relic", "Temple Altar", "Temple Idol", "Temple Pew", "Temple Torture Rack", "Temple Iron Maiden", "Temple Stocks");
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", "Fortress Table", "Fortress Bunk", "Fortress Barrels", "Fortress Stores", "Fortress Throne", "Fortress Hearth", "Fortress Forge", "Fortress Anvil");
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", "Fortress Shelves", "Fortress Arms", "Fortress Flag", "Fortress Brazier");
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", "Camp Tent", "Camp Pavilion", "Camp Canopy", "Camp Barricade", "Camp Arms", "Camp Crates", "Camp Torch", "Camp Banner", "Camp Standard", "Camp Dummy");
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", "Camp Palisade", "Camp Gateway", "Ruin Rubble", "Ruin Great Rubble", "Ruin Column", "Ruin Fallen Column", "Ruin Column Stub", "Ruin Statue");
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", "Sky Column", "Sky Broken Column", "Sky Fallen Column", "Sky Rubble", "Sky Rail", "Sky Broken Rail", "Sky Messenger", "Sky Hero", "Sky Urn");
            Tag("Outdoor/Camp and dungeon, Sets/Dungeon", "Sky Bell", "Sky Shrine", "Harpy Nest", "Drake Nest");
            Tag("Lighting/Wall, Sets/Dungeon", "Cavern Teal Crystals", "Cavern Violet Crystals", "Temple Fire Bowl", "Fortress Torch");
            Tag("Outdoor/Camp and dungeon, Sets/Modern", "Tent");
            Tag("Outdoor/Ground, Sets/Medieval Tavern", "Tavern Stone Path", "Tavern Ground Debris 1", "Tavern Ground Debris 2", "Tavern Ground Debris 3", "Tavern Ground Debris 4");
            Tag("Outdoor/Ground, Sets/Medieval Tavern", "Tavern Ground Stone");
            Tag("Outdoor/Plants, Sets/Medieval Tavern", "Tavern Wall Ivy 1", "Tavern Wall Ivy 2", "Tavern Wall Ivy 3", "Tavern Wall Ivy 4", "Tavern Wall Ivy 5", "Tavern Edge Ivy", "Tavern Bush");
            Tag("Outdoor/Plants, Sets/Medieval Tavern", "Tavern Grass Patch", "Tavern Short Grass 1", "Tavern Short Grass 2", "Tavern Wildflowers");
            Tag("Tableware, Sets/Hearthvale", "Hearthvale Ladle", "Hearthvale Cup", "Hearthvale Cup B", "Hearthvale Plate", "Hearthvale Plate B", "Hearthvale Plate C", "Hearthvale Plate D");
            Tag("Tableware, Sets/Hearthvale", "Hearthvale Deep Plate A", "Hearthvale Deep Plate B", "Hearthvale Bottle", "Hearthvale Bottle B", "Hearthvale Bottle C", "Hearthvale Bottle D");
            Tag("Tableware, Sets/Hearthvale", "Hearthvale Filled Bottle A", "Hearthvale Filled Bottle B", "Hearthvale Blue Filled Bottle C", "Hearthvale Red Filled Bottle C");
            Tag("Tableware, Sets/Hearthvale", "Hearthvale Filled Bottle D", "Hearthvale Rattan Bottle", "Hearthvale Cork", "Hearthvale Wooden Spoon", "Hearthvale Wooden Tankard A");
            Tag("Tableware, Sets/Hearthvale", "Hearthvale Wooden Cup B", "Hearthvale Wooden Tankard C", "Hearthvale Wooden Tankard D", "Hearthvale Wooden Tankard E", "Hearthvale Wooden Cup F");
            Tag("Tableware, Sets/Hearthvale", "Hearthvale Throwing Knife A", "Hearthvale Throwing Knife B", "Hearthvale Metal Spoon A", "Hearthvale Metal Spoon B", "Hearthvale Metal Spoon C");
            Tag("Tableware, Sets/Medieval Tavern", "Tavern Small Bowl", "Tavern Small Bowl with Food", "Tavern Serving Bowl", "Tavern Serving Bowl with Food", "Tavern Bread", "Tavern Cup");
            Tag("Tableware, Sets/Medieval Tavern", "Tavern Cup with Ale", "Tavern Fork", "Tavern Glass Bottle", "Tavern Jug", "Tavern Table Knife", "Tavern Mug", "Tavern Mug with Ale");
            Tag("Tableware, Sets/Medieval Tavern", "Tavern Spoon");
        }

        static void Tag(string Tags, params string[] ArrayName)
        {
            foreach (string ItemName in ArrayName)
            {
                Find(ItemName).Tags = Tags;
            }
        }

        static void Use(string Name, ApproachSide Approach, int Reach, int Spread, bool Seat, int Seats = 1, float SeatSurface = .44f, float SeatForward = 0f)
        {
            CatalogItem Card = Find(Name);
            if (Card == null)
            {
                return;
            }

            Card.Approach = Approach;
            Card.ReachTiles = Reach;
            Card.SpreadTiles = Spread;
            Card.Seat = Seat;
            Card.Seats = Seats;
            Card.SeatSurface = SeatSurface;
            Card.SeatForward = SeatForward;
        }

        static void AnimatedLight(string Name, string Animation)
        {
            CatalogItem Card = Find(Name);
            Card.HasPointLight = true;
            Card.FireAnimation = Animation;
        }

        static void MountAt(string Name, float Mount)
        {
            CatalogItem Card = Find(Name);
            if (Card == null)
            {
                return;
            }

            Card.Mount = Mount;
        }

        public static string Title(CatalogPage Page)
        {
            if (Page == CatalogPage.Comfort)
            {
                return "Seating & Beds";
            }

            if (Page == CatalogPage.Electronics)
            {
                return "Electronics";
            }

            if (Page == CatalogPage.Surfaces)
            {
                return "Surfaces";
            }

            if (Page == CatalogPage.Plumbing)
            {
                return "Plumbing";
            }

            if (Page == CatalogPage.Decorative)
            {
                return "Decorative";
            }

            if (Page == CatalogPage.Hobby)
            {
                return "Hobby";
            }

            if (Page == CatalogPage.Cavern)
            {
                return "Cavern & Tomb";
            }

            return "Miscellaneous";
        }

        // The items whose model holds a point light, such as lamps and fires.
        public static List<CatalogItem> GetPointLights()
        {
            List<CatalogItem> ListPointLight = new List<CatalogItem>();
            foreach (CatalogItem Lamp in Items)
            {
                if (Lamp.HasPointLight && !string.IsNullOrEmpty(Lamp.Model))
                {
                    ListPointLight.Add(Lamp);
                }
            }

            return ListPointLight;
        }

        public static List<CatalogItem> In(CatalogPage Page)
        {
            List<CatalogItem> ListFound = new List<CatalogItem>();
            for (int I = 0; I < Items.Length; I++)
            {
                if (Items[I].Page == Page)
                {
                    ListFound.Add(Items[I]);
                }
            }

            return ListFound;
        }

        public static List<CatalogItem> In(CatalogPage Page, HouseholdState Home)
        {
            List<CatalogItem> ListFound = In(Page);
            if (Home == null)
            {
                return ListFound;
            }

            List<CatalogItem> ListOpen = new List<CatalogItem>();
            for (int F = 0; F < ListFound.Count; F++)
            {
                if (Trades.Offered(ListFound[F].Name, Home))
                {
                    ListOpen.Add(ListFound[F]);
                }
            }

            return ListOpen;
        }

        internal static bool IsFogModel(string Model)
        {
            return SetFogModels.Contains(Model);
        }

        internal static bool HasGlazedFurniture(string Model)
        {
            return SetGlazedFurnitureModels.Contains(Model);
        }

        internal static int CounterEndJoinSide(string Model)
        {
            if (Model != null && DicCounterEndJoinSide.TryGetValue(Model, out int Side))
            {
                return Side;
            }
            return 0;
        }

        static void RegisterPlacementSurface(CatalogItem Card, bool PickMesh = false)
        {
            string PathToModel = Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, Card.Model);
            if (File.Exists(PathToModel))
            {
                ModelRoot Root = ModelShapeReader.Read(PathToModel);
                DicPlacementSurface.Add(Card.Model, WallCatalog.ReadTriangleScene(Root, "Placement Surface"));
                if (PickMesh)
                {
                    DicPlacementOcclusion.Add(Card.Model, WallCatalog.ReadTriangleScene(Root, "Placement Occlusion"));
                }
            }
        }

        internal static PieceTriangle[] NoticeboardDetails()
        {
            return ArrayNoticeboardDetails;
        }

        internal static PieceTriangle[] PlacementOcclusion(string Model)
        {
            if (!string.IsNullOrEmpty(Model) && DicPlacementOcclusion.TryGetValue(Model, out PieceTriangle[] ArrayMesh))
            {
                return ArrayMesh;
            }
            return null;
        }

        internal static PieceTriangle[] PlacementSurface(string Model)
        {
            if (!string.IsNullOrEmpty(Model) && DicPlacementSurface.TryGetValue(Model, out PieceTriangle[] ArraySurface))
            {
                return ArraySurface;
            }
            return null;
        }

        static void RegisterFurnitureCollision(CatalogItem Card, bool Opens = false, bool UseNodeRotation = false)
        {
            LoadFurnitureCollision(Card.Model, Opens, UseNodeRotation);
        }

        static void LoadFurnitureCollision(string Model, bool Opens, bool UseNodeRotation)
        {
            string PathToModel = Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, Model);
            if (File.Exists(PathToModel))
            {
                ModelRoot Root = ModelShapeReader.Read(PathToModel);
                List<float> ListYaw = null;
                if (UseNodeRotation)
                {
                    ListYaw = new List<float>();
                }
                BoundingBox[] ArrayBounds = WallCatalog.ReadCollisionBounds(Root, "Collision", ListYaw);
                float[] ArrayYaw = null;
                if (ListYaw != null)
                {
                    ArrayYaw = ListYaw.ToArray();
                }
                DicFurnitureCollision.Add(Model, new FurnitureCollider(ArrayBounds, ArrayYaw));
                if (Opens)
                {
                    DicFurnitureOpenCollision.Add(Model, WallCatalog.ReadCollisionBounds(Root, "Open Collision"));
                }
            }
        }

        internal static BoundingBox[] FurnitureOpenCollision(string Model)
        {
            if (!string.IsNullOrEmpty(Model) && DicFurnitureOpenCollision.TryGetValue(Model, out BoundingBox[] ArrayBounds))
            {
                return ArrayBounds;
            }
            return null;
        }

        internal static FurnitureCollider FurnitureCollision(string Model)
        {
            if (string.IsNullOrEmpty(Model))
            {
                return null;
            }

            // Physics and route checks can ask from worker threads while a pending model loads.
            lock (SetPendingCollisionModels)
            {
                if (SetPendingCollisionModels.Remove(Model))
                {
                    LoadFurnitureCollision(Model, false, false);
                }

                if (DicFurnitureCollision.TryGetValue(Model, out FurnitureCollider Collider))
                {
                    return Collider;
                }
            }
            return null;
        }

        public static CatalogItem Find(string Name)
        {
            if (string.IsNullOrEmpty(Name))
            {
                return null;
            }

            CatalogItem Found;
            DicItemByName.TryGetValue(Name, out Found);
            return Found;
        }

        public static void Draw(CustomSpriteBatch g, CatalogPage Page, int Index, bool OnGrab, int Funds, bool OuterFocused)
        {
            Texture2D Pixel = GameScreen.sprPixel;
            if (Pixel == null)
            {
                return;
            }

            int X = 70;
            int Y = 64;
            int W = Constants.Width - 70 * 2;
            int H = 430;
            g.Draw(Pixel, new Rectangle(X, Y, W, H), new Color(48, 78, 130, 230));
            g.Draw(Pixel, new Rectangle(X, Y, W, 36), new Color(30, 52, 96, 255));

            int TabX = X + 12;
            // The tabs share the panel width so they stay inside it at 800 by 600.
            int TabWidth = System.Math.Min(100, (W - 24) / HouseholdPages.Length - 6);
            for (int P = 0; P < HouseholdPages.Length; P++)
            {
                bool Here = HouseholdPages[P] == Page && !OuterFocused;
                Rectangle SelectedRectangleBeforeSelection = new Rectangle(TabX, Y + 6, TabWidth, 24);

                Color Selectedcolor;

                if (Here)
                {
                    Selectedcolor = new Color(230, 190, 70, 255);
                }
                else
                {
                    Selectedcolor = new Color(20, 36, 70, 255);
                }

                g.Draw(Pixel, SelectedRectangleBeforeSelection, Selectedcolor);
                Color SelectedTextColor;

                if (Here)
                {
                    SelectedTextColor = Color.Gray;
                }
                else
                {
                    SelectedTextColor = Color.White;
                }

                TextHelper.DrawText(g, Short(HouseholdPages[P]), new Vector2(TabX + 6, Y + 8), SelectedTextColor);
                TabX += TabWidth + 6;
            }

            TextHelper.DrawText(g, Title(Page), new Vector2(X + 16, Y + 48), Color.White);
            Rectangle SelectedRectangleBeforeSelection3 = new Rectangle(X + W - 150, Y + 44, 130, 26);

            Color Selectedcolor3;

            if (OnGrab)
            {
                Selectedcolor3 = new Color(230, 190, 70, 255);
            }
            else
            {
                Selectedcolor3 = new Color(20, 90, 50, 255);
            }

            g.Draw(Pixel, SelectedRectangleBeforeSelection3, Selectedcolor3);
            Color SelectedTextColor3;

            if (OnGrab)
            {
                SelectedTextColor3 = Color.Gray;
            }
            else
            {
                SelectedTextColor3 = Color.White;
            }

            TextHelper.DrawTextRightAligned(g, "[G] Grab Mode", new Vector2(X + W - 30, Y + 48), SelectedTextColor3);

            List<CatalogItem> ListStock = In(Page);
            int RowH = 32;
            int Visible = System.Math.Max(1, (H - 124) / RowH);
            int First = 0;
            if (Index >= Visible)
            {
                First = Index - Visible + 1;
            }

            if (First > ListStock.Count - Visible)
            {
                First = System.Math.Max(0, ListStock.Count - Visible);
            }

            int RowY = Y + 84;
            int Last = System.Math.Min(ListStock.Count, First + Visible);
            for (int S = First; S < Last; S++)
            {
                bool Selected = S == Index && !OnGrab && !OuterFocused;
                Rectangle SelectedRectangleBeforeSelection2 = new Rectangle(X + 12, RowY, 180, 28);

                Color Selectedcolor2;

                if (Selected)
                {
                    Selectedcolor2 = new Color(220, 230, 245, 255);
                }
                else
                {
                    Selectedcolor2 = new Color(20, 40, 80, 180);
                }

                g.Draw(Pixel, SelectedRectangleBeforeSelection2, Selectedcolor2);
                Color SelectedTextColor2;

                if (Selected)
                {
                    SelectedTextColor2 = Color.Gray;
                }
                else
                {
                    SelectedTextColor2 = Color.White;
                }

                TextHelper.DrawText(g, ListStock[S].Name, new Vector2(X + 20, RowY + 4), SelectedTextColor2);
                RowY += RowH;
            }

            if (ListStock.Count == 0 || Index < 0 || Index >= ListStock.Count)
            {
                DrawFunds(g, Pixel, X, Y, W, H, Funds);
                return;
            }

            CatalogItem Card = ListStock[Index];
            int CardX = X + 214;
            TextHelper.DrawText(g, Card.Name, new Vector2(CardX, Y + 84), Color.White);
            DrawPreview(g, Card, new Rectangle(CardX, Y + 112, 200, 150));
            TextHelper.DrawText(g, "$ " + Card.Price, new Vector2(CardX + 220, Y + 120), Color.Gold);
            int StatY = Y + 150;
            StatY = Stat(g, "Comfort", Card.Comfort, CardX + 220, StatY);
            StatY = Stat(g, "Food", Card.Food, CardX + 220, StatY);
            StatY = Stat(g, "Fun", Card.Fun, CardX + 220, StatY);
            StatY = Stat(g, "Hygiene", Card.Hygiene, CardX + 220, StatY);
            Stat(g, "Room", Card.Room, CardX + 220, StatY);
            Wrap(g, Card.Description, CardX, Y + 276);
            DrawFunds(g, Pixel, X, Y, W, H, Funds);
        }

        static void DrawFunds(CustomSpriteBatch g, Texture2D Pixel, int X, int Y, int W, int H, int Funds)
        {
            g.Draw(Pixel, new Rectangle(X, Y + H - 36, W, 36), new Color(20, 40, 70, 255));
            TextHelper.DrawText(g, "Funds", new Vector2(X + 16, Y + H - 28), Color.White);
            TextHelper.DrawText(g, "$ " + Funds, new Vector2(X + W - 140, Y + H - 28), Color.Gold);
        }

        static int Stat(CustomSpriteBatch g, string Name, int Value, int X, int Y)
        {
            if (Value <= 0)
            {
                return Y;
            }

            TextHelper.DrawText(g, Name + "  " + Value, new Vector2(X, Y), Color.White);
            return Y + 22;
        }

        static void Wrap(CustomSpriteBatch g, string Text, int X, int Y)
        {
            if (string.IsNullOrEmpty(Text))
            {
                return;
            }

            string[] ArrayWords = Text.Split(' ');
            string Line = "";
            int Row = 0;
            for (int W = 0; W < ArrayWords.Length; W++)
            {
                string Next;
                if (Line.Length == 0)
                {
                    Next = ArrayWords[W];
                }
                else
                {
                    Next = Line + " " + ArrayWords[W];
                }
                if (Next.Length > 58 && Line.Length > 0)
                {
                    TextHelper.DrawText(g, Line, new Vector2(X, Y + Row * 20), Color.LightGray);
                    Row++;
                    Line = ArrayWords[W];
                }
                else
                {
                    Line = Next;
                }
            }

            if (Line.Length > 0)
            {
                TextHelper.DrawText(g, Line, new Vector2(X, Y + Row * 20), Color.LightGray);
            }
        }

        internal static void DrawPreview(CustomSpriteBatch g, CatalogItem Card, Rectangle Frame)
        {
            g.End();
            GraphicsDevice Device = g.GraphicsDevice;
            Viewport Previous = Device.Viewport;
            RasterizerState PreviousRaster = Device.RasterizerState;
            Device.Viewport = new Viewport(Frame.X, Frame.Y, Frame.Width, Frame.Height);
            Device.RasterizerState = RasterizerState.CullCounterClockwise;
            Device.Clear(ClearOptions.DepthBuffer, Color.Transparent, 1f, 0);
            FurnitureItem Box = new FurnitureItem();
            float Fit = FitOf(Card);
            Box.Width = 24f * Fit;
            Box.Height = 18f * Fit;
            Box.Length = 24f * Fit;
            Box.Swatch = Card.Swatch;
            Box.Model = Card.Model;
            Box.ModelMeters = Card.ModelMeters;
            Box.ModelShift = Card.ModelShift;
            if (!string.IsNullOrEmpty(Card.Model) && Card.Rise > 0f)
            {
                Box.Height = 32f * Card.Rise * Fit;
                float WidthAdjustment;

                if (Card.Span > 0f)
                {
                    WidthAdjustment = Card.Span;
                }
                else
                {
                    WidthAdjustment = 0.75f;
                }

                Box.Width = 32f * (WidthAdjustment) * Fit;
                float LengthAdjustment;

                if (Card.Depth > 0f)
                {
                    LengthAdjustment = Card.Depth;
                }
                else
                {
                    LengthAdjustment = 0.75f;
                }

                Box.Length = 32f * (LengthAdjustment) * Fit;
            }

            Vector3 Target = new Vector3(0f, Box.Height * 0.5f, 0f);
            float Radius = 0.5f * new Vector3(Box.Width, Box.Height, Box.Length).Length();
            if (Radius < 4f)
            {
                Radius = 4f;
            }

            Vector3 Back = Vector3.Normalize(new Vector3(1f, 0.72f, 1f));
            float Distance = Radius / (float)System.Math.Sin(MathHelper.PiOver4 * 0.5f) * 1.35f;
            Vector3 Eye = Target + Back * Distance;
            Matrix View = Matrix.CreateLookAt(Eye, Target, Vector3.Up);
            float Aspect = Frame.Width / (float)System.Math.Max(1, Frame.Height);
            float Near = System.Math.Max(0.1f, Distance * 0.02f);
            float Far = Distance + Radius * 4f;
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Aspect, Near, Far);
            PlacedBoxDraw.Show(Device, Box, View, Projection);
            Device.Viewport = Previous;
            Device.RasterizerState = PreviousRaster;
            g.Begin();
        }

        static string Short(CatalogPage Page)
        {
            if (Page == CatalogPage.Comfort)
            {
                return "Seating";
            }

            if (Page == CatalogPage.Electronics)
            {
                return "Electric";
            }

            if (Page == CatalogPage.Surfaces)
            {
                return "Surfaces";
            }

            if (Page == CatalogPage.Plumbing)
            {
                return "Plumbing";
            }

            if (Page == CatalogPage.Decorative)
            {
                return "Decor";
            }

            if (Page == CatalogPage.Hobby)
            {
                return "Hobby";
            }

            if (Page == CatalogPage.Cavern)
            {
                return "Cavern";
            }

            return "Misc";
        }

        static CatalogItem TavernMountainBackdrop()
        {
            CatalogItem Card = TavernDressing("Tavern Mountain Backdrop", 60, "A rocky backdrop for the tavern's surroundings.", 9.995794296f, 3.087708235f, 9.996321678f, PlaceRule.Floor);
            const float OverviewScale = 3.378f;
            Card.Span *= OverviewScale;
            Card.Rise *= OverviewScale;
            Card.Depth *= OverviewScale;
            return Card;
        }

        static CatalogItem TavernFog(string Name, float Size)
        {
            CatalogItem Card = TavernDressing(Name, 0, "A thin, transparent sheet of scenery fog.", Size, Size, 0.02f, PlaceRule.Floor);
            Card.Model = TavernModels + "Tavern Fog.glb";
            Card.ModelMeters = 1f;
            Card.IsFogCard = true;
            return Card;
        }

        static CatalogItem TavernWindowTrim(string Name, int Price, string Description, float Width, float Height, float Depth)
        {
            CatalogItem Card = TavernDressing(Name, Price, Description, Width, Height, Depth, PlaceRule.Wall);
            Card.MountsOnWindows = true;
            return Card;
        }

        static CatalogItem TavernDressing(string Name, int Price, string Description, float Width, float Height, float Depth, PlaceRule Rule)
        {
            CatalogItem Card = TavernItem(CatalogPage.Decorative, Name, Price, Description, 0, Height, Width, Depth, Height, Rule);
            Card.Kind = BoxKind.Passable;
            Card.Room = 0;
            return Card;
        }

        static CatalogItem HearthvaleWindowCurtain(string Name, int Price, float Span, float Rise, float Depth)
        {
            CatalogItem Card = HearthvaleWallDressing(Name, Price, "A short Hearthvale curtain for a window.", Span, Rise, Depth);
            Card.MountsOnWindows = true;
            return Card;
        }

        static CatalogItem HearthvaleHanger(string Name, string Art, int Price, string Description, float Span, float Rise, float Depth, HangingMount Mount)
        {
            CatalogItem Card = HearthvaleItem(CatalogPage.Decorative, Name, Price, Description, 0, Span, Rise, Depth, PlaceRule.Hanging);
            Card.Model = "Content/Life Sim/Assets/Models/Build Mode/Hearthvale/" + Art + ".glb";
            Card.Kind = BoxKind.Passable;
            Card.Hanging = Mount;
            if (Mount.Kind == HangingKinds.Lantern)
            {
                Card.HasPointLight = true;
            }
            if (Mount.Kind == HangingKinds.Sign)
            {
                Card.ModelShift = new Vector3(0f, 0f, -Depth * .5f);
            }
            return Card;
        }

        static CatalogItem HearthvaleBeamCorner(string Name, float Span, float Rise, float Depth)
        {
            return HearthvaleItem(CatalogPage.Decorative, Name, 12, "A metal joint block that snaps onto a Hearthvale bar beam.", 0, Span, Rise, Depth, PlaceRule.BeamCorner);
        }

        static CatalogItem HearthvaleDiningTable(string Name, int Price, string Description, float Span, float Rise, float Depth, bool RequireTabletopAtCenter = false)
        {
            CatalogItem Card = HearthvaleItem(CatalogPage.Surfaces, Name, Price, Description, 0, Span, Rise, Depth, PlaceRule.Floor);
            Card.AlignWithFloor = true;
            Card.RequireTabletopAtCenter = RequireTabletopAtCenter;
            return Card;
        }

        static CatalogItem HearthvaleCounterSection(string Name, int Price, string Description, float Span, float Rise, float Depth, float LeftJoin, float RightJoin, float JoinDepth)
        {
            CatalogItem Card = HearthvaleDiningTable(Name, Price, Description, Span, Rise, Depth, true);
            Card.CounterSection = true;
            Card.CounterLeftJoin = LeftJoin;
            Card.CounterRightJoin = RightJoin;
            Card.CounterJoinDepth = JoinDepth;
            Card.DrinkServiceSide = DrinkServiceSides.Back;
            return Card;
        }

        static CatalogItem HearthvaleTableProp(string Name, int Price, string Description, float Span, float Rise, float Depth)
        {
            CatalogItem Card = HearthvaleItem(CatalogPage.Decorative, Name, Price, Description, 0, Span, Rise, Depth, PlaceRule.Surface);
            Card.FlatTableProp = true;
            return Card;
        }

        static CatalogItem HearthvaleNotice(string Name, int Price, float Span, float Rise, float Depth, float ContactDepth)
        {
            CatalogItem Card = HearthvaleItem(CatalogPage.Decorative, Name, Price, "Fastens to a clear spot on a Hearthvale noticeboard.", 0, Span, Rise, Depth, PlaceRule.Noticeboard);
            Card.Kind = BoxKind.Passable;
            Card.Room = 0;
            Card.NoticeContactDepth = ContactDepth;
            return Card;
        }

        static CatalogItem HearthvaleGlassBottle(string Name, int Price, string Description, float Span, float Rise, float Depth)
        {
            CatalogItem Card = HearthvaleTableProp(Name, Price, Description, Span, Rise, Depth);
            Card.HasGlazing = true;
            return Card;
        }

        static CatalogItem HearthvaleFloorProp(string Name, int Price, string Description, float Span, float Rise, float Depth)
        {
            CatalogItem Card = HearthvaleItem(CatalogPage.Decorative, Name, Price, Description, 0, Span, Rise, Depth, PlaceRule.Floor);
            Card.AlignWithFloor = true;
            return Card;
        }

        static CatalogItem HearthvaleFloorDecoration(string Name, int Price, string Description, float Span, float Rise, float Depth)
        {
            CatalogItem Card = HearthvaleItem(CatalogPage.Decorative, Name, Price, Description, 0, Span, Rise, Depth, PlaceRule.Floor);
            Card.Kind = BoxKind.Passable;
            Card.Room = 0;
            return Card;
        }

        static CatalogItem HearthvalePlankShelf(string Name, int Price, float Span, float Rise, float Depth)
        {
            CatalogItem Card = HearthvaleItem(CatalogPage.Surfaces, Name, Price, "A narrow wall shelf for plates, cups and small pottery.", 0, Span, Rise, Depth, PlaceRule.Wall);
            Card.FlushWallMount = true;
            Card.WallMountDepth = -Depth * .5f;
            return Card;
        }

        static CatalogItem HearthvaleLeaningBamboo(string Name, int Price, float Span, float Rise, float Depth, Vector2 ContactPoint, Vector2 FootPoint)
        {
            CatalogItem Card = HearthvaleWallTrophy(Name, Price, "A bamboo pole that leans against a wall.", Span, Rise, Depth, -Depth * .5f);
            Card.GroundedWallMount = true;
            Card.WallContactPoint = ContactPoint;
            Card.WallFootPoint = FootPoint;
            return Card;
        }

        static CatalogItem HearthvaleWallTrim(string Name, int Price, string Description, float Span, float Rise, float Depth)
        {
            CatalogItem Card = HearthvaleWallTrophy(Name, Price, Description, Span, Rise, Depth, -Depth * .5f);
            Card.WallTrim = true;
            return Card;
        }

        static CatalogItem HearthvaleWallTrophy(string Name, int Price, string Description, float Span, float Rise, float Depth, float MountDepth, float OverhangBottom = float.PositiveInfinity)
        {
            CatalogItem Card = HearthvaleWallDressing(Name, Price, Description, Span, Rise, Depth);
            Card.FlushWallMount = true;
            Card.WallMountDepth = MountDepth;
            Card.WallOverhangBottom = OverhangBottom;
            return Card;
        }

        static CatalogItem HearthvaleHighWallDressing(string Name, int Price, string Description, float Span, float Rise, float Depth, float PegHeight = 0f)
        {
            float OverhangBottom = float.PositiveInfinity;
            if (PegHeight > 0f)
            {
                OverhangBottom = 0f;
            }
            CatalogItem Card = HearthvaleWallTrophy(Name, Price, Description, Span, Rise, Depth, -Depth * .5f, OverhangBottom);
            Card.MountAtWallTop = true;
            Card.WallPegHeight = PegHeight;
            return Card;
        }

        static CatalogItem HearthvaleWallDressing(string Name, int Price, string Description, float Span, float Rise, float Depth)
        {
            CatalogItem Card = HearthvaleItem(CatalogPage.Decorative, Name, Price, Description, 0, Span, Rise, Depth, PlaceRule.Wall);
            Card.Kind = BoxKind.Passable;
            Card.Room = 0;
            return Card;
        }

        static CatalogItem HearthvaleItem(CatalogPage Page, string Name, int Price, string Description, int Comfort, float Span, float Rise, float Depth, PlaceRule Rule)
        {
            return Item(Page, "Hearthvale " + Name, Price, Description, Comfort, 0, 0, 0, 1, new Vector3(.55f, .36f, .23f),
                "Content/Life Sim/Assets/Models/Build Mode/Hearthvale/" + Name + ".glb", Rise, Span, Depth, Rise, Vector3.Zero, Rule);
        }

        static CatalogItem TavernItem(CatalogPage Page, string Name, int Price, string Description, int Comfort, float ModelMeters, float Span, float Depth, float Rise, PlaceRule Rule)
        {
            return Item(Page, Name, Price, Description, Comfort, 0, 0, 0, 1, new Vector3(.55f, .36f, .23f),
                TavernModels + Name + ".glb", ModelMeters, Span, Depth, Rise, Vector3.Zero, Rule);
        }

        static CatalogItem DungeonItem(string Name, string ModelName, int Price, string Description, float Span, float Depth, float Rise, PlaceRule Rule)
        {
            return Item(CatalogPage.Decorative, Name, Price, Description, 0, 0, 0, 0, 0, new Vector3(.42f, .4f, .37f), "Content/Life Sim/Assets/Models/" + ModelName + ".glb",
                Rise, Span, Depth, Rise, Vector3.Zero, Rule);
        }

        // Cave and tomb dressing. Formations authored at landscape size are scaled to fit a dug cavern; solid pieces collide with boxes read from the model.
        static CatalogItem CaveItem(string Name, int Price, string Description, float ModelMeters, float Span, float Depth, float Rise, PlaceRule Rule, bool Solid)
        {
            CatalogItem Card = Item(CatalogPage.Cavern, Name, Price, Description, 0, 0, 0, 0, 0, new Vector3(.42f, .4f, .37f), CaveModels + Name + ".glb", ModelMeters, Span, Depth, Rise, Vector3.Zero, Rule);
            if (!Solid)
            {
                Card.Kind = BoxKind.Passable;
            }
            return Card;
        }

        static CatalogItem PackItem(CatalogPage Page, string Name, int Price, string Description, int Comfort, int Food, int Fun, int Hygiene, int Room, Vector3 Swatch, string Model,
            float ModelMeters, float Span, float Depth, float Rise, Vector3 ModelShift, PlaceRule Rule)
        {
            CatalogItem Card = Item(Page, Name, Price, Description, Comfort, Food, Fun, Hygiene, Room, Swatch, Model, ModelMeters, Span, Depth, Rise, ModelShift, Rule);
            Card.ModelFit = FurniturePackFit;
            return Card;
        }

        static CatalogItem Item(CatalogPage Page, string Name, int Price, string Description, int Comfort, int Food, int Fun, int Hygiene, int Room, Vector3 Swatch, string Model = null,
            float ModelMeters = 0f, float Span = 0f, float Depth = 0f, float Rise = 0f, Vector3 ModelShift = default, PlaceRule Rule = PlaceRule.Floor)
        {
            CatalogItem Card = new CatalogItem();
            Card.Page = Page;
            Card.Name = Name;
            Card.Price = Price;
            Card.Description = Description;
            Card.Comfort = Comfort;
            Card.Food = Food;
            Card.Fun = Fun;
            Card.Hygiene = Hygiene;
            Card.Room = Room;
            Card.Swatch = Swatch;
            Card.Model = Model;
            Card.ModelMeters = ModelMeters;
            Card.Span = Span;
            Card.Depth = Depth;
            Card.Rise = Rise;
            Card.ModelShift = ModelShift;
            Card.ModelFit = 1f;
            Card.Rule = Rule;
            Card.Mount = -1f;
            return Card;
        }
    }
}
