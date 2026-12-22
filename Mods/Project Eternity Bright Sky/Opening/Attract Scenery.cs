using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The nine scenes of the attract movie as the game's InitProcA to InitProcI set them up (title/title.cpp).
    /// </summary>
    public static class AttractScenery
    {
        /// <summary>
        /// The script's scene numbers.
        /// </summary>
        public const int CastleScene = 0;
        public const int CaveScene = 1;
        public const int VillageScene = 2;
        public const int SnakeScene = 3;
        public const int HouseScene = 4;
        public const int RockScene = 5;
        public const int GoroScene = 6;
        public const int DranScene = 7;
        public const int ShipScene = 8;
        public const int TitleScene = 9;

        public const int WeaponActor = 8;

        private const string MainConfig = "c01d.cfg";
        private const float CastleNearFocus = 1000f;
        private const float CastleFarFocus = 2000f;
        private const float FieldNearFocus = 400f;
        private const float FieldFarFocus = 1000f;
        private const float BatScale = 5f;
        private const float ShipRockScale = 20f;

        /// <summary>
        /// Norn: the pieces of Brownboo, each at its place and turned about Y in degrees.
        /// </summary>
        private static readonly string[] ArrayVillagePiece =
        {
            "s04g01_0", "s04g02_0", "s04g04_0", "s04g06_0", "s04g03_0", "s04g05_0", "s04r01_0", "s04r02_0", "s04r03_0", "s04r05_0", "s04r06_0", "s04r07_0",
            "s04r08_0", "s04w01_0", "s04w02_0", "s04h01_0", "s04h02_0", "s04h03_0", "s04h03_0", "s04h03_0", "s04a01_0", "s04a01_0", "s04a01_0", "s04a01_0",
            "s04a01_0", "s04a01_0",
        };

        private static readonly Vector4[] ArrayVillagePlace =
        {
            Vector4.Zero, Vector4.Zero, Vector4.Zero, Vector4.Zero, Vector4.Zero, Vector4.Zero, new Vector4(0f, 0f, 74f, 0f), new Vector4(-56.68f, 0f, 47.566f, -50f),
            new Vector4(32.439f, 0f, -66.51f, 154f), new Vector4(82f, -10f, 109f, -90f), new Vector4(61.832f, 10f, -127f, -28f),
            new Vector4(-54.64f, 10f, -115.6f, 25f), new Vector4(-90.85f, 10f, 75.585f, 125f), Vector4.Zero, Vector4.Zero, new Vector4(0f, -10f, 0f, 0f),
            new Vector4(127f, -10f, 109f, 0f), new Vector4(-140f, -10f, 110f, 125f), new Vector4(90f, -10f, -180f, -28f), new Vector4(-80f, -10f, -170f, 25f),
            new Vector4(-63.15f, -15f, 128f, 50f), new Vector4(-126f, -15f, -110f, -20f), new Vector4(-178f, -15f, 46f, 10f), new Vector4(12f, -15f, -218f, -70f),
            new Vector4(204f, -15f, -152f, -140f), new Vector4(244f, -15f, 14f, 190f),
        };

        public static AttractSetup Create(int SceneNumber)
        {
            switch (SceneNumber)
            {
                case CastleScene:
                    return CreateCastle();

                case CaveScene:
                    return CreateCave();

                case VillageScene:
                    return CreateVillage();

                case SnakeScene:
                    return CreateSnake();

                case HouseScene:
                    return CreateHouse();

                case RockScene:
                    return CreateRocks();

                case GoroScene:
                    return CreateGoro();

                case DranScene:
                    return CreateDran();
            }

            return CreateShip();
        }

        private static AttractSetup CreateCastle()
        {
            AttractSetup Setup = CreateSetup(CastleScene, new string[] { "0201cp", "0202cp", "0203cp", "0204cp" }, new string[] { "s1402", "s1401" });
            Setup.ListActor.Add(new AttractActorSetup(0, "02c01d.cfg", 1f));
            Setup.ListActor.Add(new AttractActorSetup(1, "02c12a.cfg", 1f));
            Setup.ListActor.Add(new AttractActorSetup(2, "02c08a.cfg", 10f));
            Setup.ListActor.Add(new AttractActorSetup(3, "02c09a.cfg", 10f));
            float[] ArrayBatFrame = { 1f, 4f, 8f, 12f, 16f };
            for (int B = 0; B < ArrayBatFrame.Length; ++B)
            {
                AttractActorSetup Bat = new AttractActorSetup(AttractCastleScene.FirstBat + B, "02e04a.cfg", ArrayBatFrame[B]);
                Bat.Scale = BatScale;
                Setup.ListActor.Add(Bat);
            }

            Setup.FireLayers = DungeonFirePoint.TorchLayers;
            Setup.AreFiresInTenths = true;
            Setup.NearFocus = CastleNearFocus;
            Setup.FarFocus = CastleFarFocus;
            return Setup;
        }

        private static AttractSetup CreateCave()
        {
            AttractSetup Setup = CreateSetup(CaveScene, new string[] { "rm03cam", "rm04cam", "rm05cam" }, new string[] { "s4201", "s4202" });
            Setup.ListActor.Add(new AttractActorSetup(0, MainConfig, 1f, new string[] { "rm04c01d.cfg", "rm05c01d.cfg" }));
            Setup.ListActor.Add(new AttractActorSetup(1, "rm04e01a.cfg", 10f));
            Setup.ListActor.Add(new AttractActorSetup(AttractCaveScene.AtlaActor, "rm05saget.cfg", 30f));
            AttractActorSetup Waterfall = new AttractActorSetup(3, "d01o03_m.cfg", 1f);
            Waterfall.TextureAnimation = 0;
            Setup.ListActor.Add(Waterfall);
            Setup.ListActor.Add(new AttractActorSetup(AttractCaveScene.SlashActor, "rm04ex.cfg", 1f));
            Setup.ListActor.Add(new AttractActorSetup(WeaponActor, "c01w03.cfg", 1f));
            Setup.WeaponBearer = 0;
            Setup.FireLayers = DungeonFirePoint.TorchLayers;
            SetFieldFocus(Setup);
            return Setup;
        }

        private static AttractSetup CreateVillage()
        {
            AttractSetup Setup = CreateSetup(VillageScene, new string[] { "rm06cam" }, new string[0]);
            for (int P = 0; P < ArrayVillagePiece.Length; ++P)
            {
                Vector4 Place = ArrayVillagePlace[P];
                Setup.ListPlace.Add(CreatePlace(VillageScene, ArrayVillagePiece[P], new Vector3(Place.X, Place.Y, Place.Z), Place.W));
            }

            Setup.ListActor.Add(new AttractActorSetup(0, MainConfig, 10f));
            Setup.ListActor.Add(new AttractActorSetup(WeaponActor, "pat.cfg", 1f));
            Setup.FireLayers = DungeonFirePoint.GlowLayer;
            SetFieldFocus(Setup);
            return Setup;
        }

        private static AttractSetup CreateSnake()
        {
            AttractSetup Setup = CreateSetup(SnakeScene, new string[] { "rm07cam" }, new string[] { "s44g01_0", "s44g02_0" });
            AttractActorSetup Toan = new AttractActorSetup(0, MainConfig, 10f, new string[] { "rm07c01d.cfg" });
            Toan.TextureAnimation = 2;
            Setup.ListActor.Add(Toan);
            Setup.ListActor.Add(new AttractActorSetup(1, "rm07e54b.cfg", 10f));
            Setup.ListActor.Add(new AttractActorSetup(2, "rm07e54a.cfg", 10f));
            Setup.ListActor.Add(new AttractActorSetup(WeaponActor, "c01w11.cfg", 1f));
            Setup.WeaponBearer = 0;
            SetFieldFocus(Setup);
            return Setup;
        }

        private static AttractSetup CreateHouse()
        {
            AttractSetup Setup = CreateSetup(HouseScene, new string[] { "rm08cam", "rm09cam" }, new string[] { "s4501" });
            AttractActorSetup Toan = new AttractActorSetup(0, MainConfig, 1f, new string[] { "rm09c01d.cfg" });
            Toan.TextureAnimation = 2;
            Setup.ListActor.Add(Toan);
            AttractActorSetup Xiao = new AttractActorSetup(1, "rm09c04b.cfg", 1f);
            Xiao.TextureAnimation = 1;
            Setup.ListActor.Add(Xiao);
            return Setup;
        }

        private static AttractSetup CreateRocks()
        {
            AttractSetup Setup = CreateSetup(RockScene, new string[] { "rm10cam", "rm11cam" }, new string[] { "s4601", "s4602" });
            AttractActorSetup Toan = new AttractActorSetup(0, MainConfig, 150f, new string[] { "rm10c01d.cfg" });
            Toan.TextureAnimation = 4;
            Setup.ListActor.Add(Toan);
            Setup.ListActor.Add(new AttractActorSetup(1, "rm10c14a.cfg", 135f));
            Setup.ListActor.Add(new AttractActorSetup(2, "rm10c14b.cfg", 135f));
            Setup.ListActor.Add(new AttractActorSetup(3, "rm10c14c.cfg", 135f));
            Setup.ListActor.Add(new AttractActorSetup(4, "rm10c14d.cfg", 135f));
            Setup.ListActor.Add(new AttractActorSetup(5, "rm11rock.cfg", 1f));
            Setup.ListActor.Add(new AttractActorSetup(WeaponActor, "c01w01.cfg", 1f));
            Setup.WeaponBearer = 0;
            Setup.GroundActor = 5;
            SetFieldFocus(Setup);
            return Setup;
        }

        private static AttractSetup CreateGoro()
        {
            AttractSetup Setup = CreateSetup(GoroScene, new string[] { "rm12cam", "rm13cam", "rm14cam" }, new string[] { "s4701", "e02s01_0" });
            Setup.ListActor.Add(new AttractActorSetup(0, MainConfig, 10f, new string[] { "rm14ebc01d.cfg" }));
            Setup.ListActor.Add(new AttractActorSetup(1, "rm14ebc06a.cfg", 10f));
            Setup.ListActor.Add(new AttractActorSetup(2, "rm13c06a.cfg", 82f));
            SetFieldFocus(Setup);
            return Setup;
        }

        private static AttractSetup CreateDran()
        {
            AttractSetup Setup = CreateSetup(DranScene, new string[] { "rm15cam", "rm16cam" }, new string[] { "s4801", "s4802", "s4803", "s4804", "s4805", "s4806" });
            Setup.ListActor.Add(new AttractActorSetup(0, "rm15c12a.cfg", 10f));
            Setup.ListActor.Add(new AttractActorSetup(1, MainConfig, 70f));
            Setup.ListActor.Add(new AttractActorSetup(2, "f_boll_2.cfg", 20f));
            Setup.ListActor.Add(new AttractActorSetup(3, "rm16yuka.cfg", 2f));
            Setup.ListActor.Add(new AttractActorSetup(WeaponActor, "c01w01.cfg", 1f));
            Setup.WeaponBearer = 1;
            Setup.GroundActor = 3;
            Setup.IsGroundActorShadowed = true;
            Setup.FireLayers = DungeonFirePoint.TorchLayers;
            SetFieldFocus(Setup);
            return Setup;
        }

        private static AttractSetup CreateShip()
        {
            AttractSetup Setup = CreateSetup(ShipScene, new string[] { "rm17cam", "rm18cam" }, new string[] { "s24g01_0", "s24g02_0", "s24g03_0", "ship", "s24g04_0" });
            Setup.ListActor.Add(new AttractActorSetup(0, MainConfig, 1f, new string[] { "rm18c01d.cfg" }));
            Setup.ListActor.Add(new AttractActorSetup(1, "rm18ashiba.cfg", 23f));
            AttractActorSetup Rock = new AttractActorSetup(AttractShipScene.RockActor, "info2.cfg", 1f);
            Rock.Scale = ShipRockScale;
            Setup.ListActor.Add(Rock);
            SetFieldFocus(Setup);
            return Setup;
        }

        private static AttractSetup CreateSetup(int SceneNumber, string[] ArrayCameraName, string[] ArrayPieceName)
        {
            AttractSetup Setup = new AttractSetup(SceneNumber, ArrayCameraName);
            foreach (string PieceName in ArrayPieceName)
            {
                Setup.ListPlace.Add(CreatePlace(SceneNumber, PieceName, Vector3.Zero, 0f));
            }

            return Setup;
        }

        private static OpeningModelPlace CreatePlace(int SceneNumber, string PieceName, Vector3 Position, float Turn)
        {
            string ModelPath = BrightSkyContent.GetPackedModelPath(OpeningContent.GetAttractPackPath(SceneNumber), PieceName + OpeningContent.AttractModelExtension);
            return new OpeningModelPlace(ModelPath, string.Empty, Position, new Vector3(0f, MathHelper.ToRadians(Turn), 0f));
        }

        private static void SetFieldFocus(AttractSetup Setup)
        {
            Setup.NearFocus = FieldNearFocus;
            Setup.FarFocus = FieldFarFocus;
        }
    }
}
