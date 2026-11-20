using System;
using System.Collections.Generic;
using System.IO;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class NavMapGameManager : GameScreen
    {
        //SFX
        public FMODSound sndConfirm;

        public FMODSound sndSelection;
        public FMODSound sndDeny;
        public FMODSound sndCancel;

        public SpriteFont fntMenuText;

        private List<MapInfo> ListIdleMap;//Loaded but not updated
        private List<MapInfo> ListUpdatedMap;//Loaded and updated but invisible

        public List<PlayerOverseer> ListLocalPlayer;

        public const int MaximumMapLoadDistance = 100;
        public const float SimChunkRadius = 384f;
        public const float SimReleaseRadius = 512f;
        public const float DrawChunkRadius = 768f;

        public MapInfo RootMapContainer;
        public List<MapInfo> AllChunks;
        public readonly LotWorld Lots;
        public readonly HouseholdState Home;
        public readonly WorldClock Clock;
        public readonly PhysicsManager Physics;
        public readonly StructureWorld Structures;
        public readonly OverworldEncounterManager Encounters;
        public MapInfo FarChunk;
        public PlayerOneDevices PlayerOneChoice = PlayerOneDevices.KeyboardAndPad1;
        public bool SecondPlayerOnLeft;

        readonly HashSet<MapInfo> SimChunks;
        readonly List<MapInfo> LoadedGround;
        readonly List<Structure> ListDrawnStructure;
        readonly ControllerHelper[] PadHelpers;
        readonly PlayerOverseer[] Seats;
        readonly bool[] SeenConnected;
        PlayerOneDevices SeenChoice = PlayerOneDevices.KeyboardAndPad1;
        bool SeatsReady;
        BasicEffect CursorEffect;
        readonly VertexPositionColor[] CursorColumn;
        public bool ShowColliders;
        readonly List<PhysicsManager.ColliderOutline> ListCollider;
        VertexPositionColor[] ColliderLines;
        static readonly Vector3[] CubeCorners;
        static readonly int[] CubeEdges;

        public IList<MapInfo> UpdatedMaps
        {
            get
            {
                return ListUpdatedMap;
            }
        }

        static NavMapGameManager()
        {
            CubeCorners = new Vector3[]
            {
                new Vector3(-0.5f, -0.5f, -0.5f),
                new Vector3(0.5f, -0.5f, -0.5f),
                new Vector3(0.5f, -0.5f, 0.5f),
                new Vector3(-0.5f, -0.5f, 0.5f),
                new Vector3(-0.5f, 0.5f, -0.5f),
                new Vector3(0.5f, 0.5f, -0.5f),
                new Vector3(0.5f, 0.5f, 0.5f),
                new Vector3(-0.5f, 0.5f, 0.5f),
            };
            CubeEdges = new int[]
            {
                0,
                1,
                1,
                2,
                2,
                3,
                3,
                0,
                4,
                5,
                5,
                6,
                6,
                7,
                7,
                4,
                0,
                4,
                1,
                5,
                2,
                6,
                3,
                7
            };
        }


        public NavMapGameManager()
        {
            Lots = new LotWorld();
            Home = new HouseholdState();
            Clock = new WorldClock();
            Physics = new PhysicsManager();
            Structures = new StructureWorld();
            Encounters = new OverworldEncounterManager();
            SimChunks = new HashSet<MapInfo>();
            LoadedGround = new List<MapInfo>();
            ListDrawnStructure = new List<Structure>();
            PadHelpers = new ControllerHelper[4];
            Seats = new PlayerOverseer[4];
            SeenConnected = new bool[4];
            CursorColumn = MapCursor.CreateColumnVertices();
            ListCollider = new List<PhysicsManager.ColliderOutline>();
            ColliderLines = new VertexPositionColor[0];
            RenderCursors = new List<Map3DDrawable>();
            RenderWater = new List<Map3DDrawable>();
            RenderTerrain = new List<MapInfo>();
            RenderGrids = new List<LifeSimMap>();
            ListIdleMap = new List<MapInfo>();
            ListUpdatedMap = new List<MapInfo>();

            AllChunks = new List<MapInfo>();
            WorldStream.Start(this);

            ListLocalPlayer = new List<PlayerOverseer>();
            for (int P = 0; P < 4; P++)
            {
                PadHelpers[P] = new ControllerHelper((PlayerIndex)P);
            }

            LifeSimLoadScreen.Report("Waking characters");
            SyncPlayers(true);
            // The life cursor wakes the chunk under it. AwakeMap refuses a second copy.
            LifeSimLoadScreen.Report("Waking the ground");
            AwakeMap(RootMapContainer);
            LifeSync.Home = Home;
        }

        public override void Load()
        {
            LifeSimRenderResources.SetContent(GraphicsDevice, Content);
            LifeSimLoadScreen.Report("Loading sounds");
            LifeSimCharacterParams.Init();
            Encounters.Relations.LoadFromFile(Path.Combine("Content", "Life Sim", "Combat Relations", "Relations.csv"));
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial15");
            ActionLogHolder.InitTextParser(Content, fntMenuText, Color.White);

            sndConfirm = new FMODSound(FMODSystem, "Content/SFX/Confirm.mp3");
            sndDeny = new FMODSound(FMODSystem, "Content/SFX/Deny.mp3");
            sndSelection = new FMODSound(FMODSystem, "Content/SFX/Selection.mp3");
            sndCancel = new FMODSound(FMODSystem, "Content/SFX/Cancel.mp3");
            LifeSimLoadScreen.Report("Placing the field");
            SalamanderField.Place(this);
            WarmPicture();
        }

        void WarmPicture()
        {
            GraphicsDevice Device = GraphicsDevice;
            if (Device == null)
            {
                return;
            }

            LifeSimLoadScreen.Report("Painting the ground");
            HeightDraw.Warm(Device);
            LifeSimLoadScreen.Report("Growing the grass");
            GrassDraw.Warm(Device);
            LifeSimLoadScreen.Report("Leafing the trees");
            ForestScatter.Warm(Device);
            LifeSimLoadScreen.Report("Opening the sky");
            SkyDraw.Warm(Device);
            SceneShade.Warm(Device);
            LifeSimLoadScreen.Report("Filling the water");
            Ocean.Warm(Device);
            OceanField.Warm(Device);
            WaterDraw.Warm(Device, Content);
            LifeSimLoadScreen.Report("Setting the weather");
            WeatherDraw.Warm(this);
            LifeSimRenderResources.Get(Device).Shadows.Warm(Device);
            LifeSimLoadScreen.Report("Growing the forest");
            ForestScatter.MatchDetail();
        }

        public override void Unload()
        {
            GroundFootprints.Clear();
            SnowCover.Reset();
            if (CursorEffect != null)
            {
                CursorEffect.Dispose();
                CursorEffect = null;
            }

            Physics.Dispose();
            if (GraphicsDevice != null)
            {
                LifeSimRenderResources.ReleaseResources(GraphicsDevice, Content);
            }
            base.Unload();
        }

        public override void Update(GameTime gameTime)
        {
            if (GraphicsDevice != null)
            {
                LifeSimRenderResources.SetContent(GraphicsDevice, Content);
            }
            TerrainDigging.Update();
            PlaceFrames();
            EnvironmentManager RootClock = RootEnvironment();
            Clock.Read(RootClock);
            int LastDay = 0;
            if (RootClock != null && RootClock.GlobalZone != null)
            {
                LastDay = Clock.LastDayIndex(RootClock.GlobalZone.ListTimePeriod);
            }

            Clock.Advance(gameTime.ElapsedGameTime.TotalSeconds, LastDay);
            double Now = Clock.Day * Clock.HoursInDay + Clock.Hour;
            Home.Tick(Now);
            TownLife.Deliver(Now);
            LifeSync.Home = Home;
            LifeSync.Dungeon = Home.Dungeon;
            OreField.Tend(this);
            if (Home.Dungeon != null)
            {
                DungeonPay.Sweep(Home.Dungeon, Home);
            }

            if (Home.Dungeon != null)
            {
                Home.Dungeon.UpdateCharacters(gameTime);
            }

            SkyFade.Advance(this, gameTime.ElapsedGameTime.TotalSeconds);
            Climate.Advance(this, (float)gameTime.ElapsedGameTime.TotalSeconds);
            WeatherDraw.Simulate(this, ListLocalPlayer, gameTime.ElapsedGameTime.TotalSeconds);
            if (GraphicsDevice != null)
            {
                PlacedBoxDraw.Update(GraphicsDevice, gameTime);
            }
            float WaterDt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            WaterDraw.AdvanceClock(WaterDt);
            SkyDraw.Advance(WaterDt);
            foreach (MapInfo ActiveMap in ListUpdatedMap)
            {
                if (ActiveMap.Tracks != null)
                {
                    ActiveMap.Tracks.Tick(WaterDt);
                }
            }
            SyncPlayers(false);
            List<PlayerCharacter> ListPathing = new List<PlayerCharacter>();
            foreach (MapInfo ActiveMap in ListUpdatedMap)
            {
                if (ActiveMap.People != null)
                {
                    ListPathing.AddRange(ActiveMap.People);
                }
            }

            UpdateChunkStreaming(ListPathing);
            foreach (MapInfo ActiveMap in ListUpdatedMap)
            {
                if (SimChunks.Contains(ActiveMap))
                {
                    WaterPlace.DriftLooseProps(ActiveMap, WaterDt);
                }
            }

            ForestScatter.MatchDetail();
            foreach (MapInfo ActiveMap in ListUpdatedMap)
            {
                if (!SimChunks.Contains(ActiveMap))
                {
                    continue;
                }

                Physics.SyncChunkSolids(ActiveMap);
            }

            Physics.SyncStructures(Structures, SimChunks);
            Physics.Update();
            Climate.Drench(this, WaterDt);

            foreach (MapInfo ActiveMap in ListUpdatedMap)
            {
                if (!SimChunks.Contains(ActiveMap))
                {
                    continue;
                }

                WaterPlace.DriftPeople(ActiveMap, ActiveMap.People, WaterDt, Physics);
            }

            ListPathing.Clear();
            foreach (MapInfo ActiveMap in ListUpdatedMap)
            {
                if (ActiveMap.MapMapContainer == null)
                {
                    continue;
                }

                if (!SimChunks.Contains(ActiveMap))
                {
                    continue;
                }

                LifeSimMap Map = ActiveMap.MapMapContainer.ActiveMap as LifeSimMap;
                if (Map != null)
                {
                    Map.Update(gameTime);
                }

                if (ActiveMap.People != null)
                {
                    ListPathing.AddRange(ActiveMap.People);
                }
            }

            TownLife.Advance(this, gameTime.ElapsedGameTime.TotalSeconds * Clock.Multiplier * Clock.Pace);
            double Hour = Clock.Day * Clock.HoursInDay + Clock.Hour;
            for (int P = 0; P < ListPathing.Count; P++)
            {
                PlayerCharacter Who = ListPathing[P];
                Who.SimHour = Hour;
                Who.Money = Home.Funds;
                Who.DayAttackBonus = Who.Life.AttackNow(Hour);
                Who.DayCraftBonus = Who.Life.CraftNow(Hour);
                Who.Update(gameTime);
                MapInfo Stood;
                if (Who.SharedMapContex == null)
                {
                    Stood = null;
                }
                else
                {
                    Stood = Who.SharedMapContex.CurrentMapInfo;
                }
                if (Stood == null || Stood.MapMapContainer == null || Stood.MapMapContainer.ActiveMap == null)
                {
                    Who.Animation.PoseBody(gameTime);
                }

            }

            Encounters.Update(this, SimChunks, gameTime);

            for (int P = 0; P < ListLocalPlayer.Count; P++)
            {
                PlayerOverseer ActivePlayer = ListLocalPlayer[P];
                WorldAnchor.Push(ViewChunk(ActivePlayer));
                try
                {
                    ActivePlayer.Update(gameTime);
                }
                finally
                {
                    WorldAnchor.Pop();
                }
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            // Shadow and postprocess passes switch targets between local players.
            // Preserve panes already composited into the backbuffer.
            g.GraphicsDevice.PresentationParameters.RenderTargetUsage = RenderTargetUsage.PreserveContents;
            Viewport Full = g.GraphicsDevice.Viewport;
            int Live = 0;
            for (int L = 0; L < ListLocalPlayer.Count; L++)
            {
                if (ListLocalPlayer[L] != null)
                {
                    Live++;
                }
            }

            Rectangle[] ArrayPanes = SplitLayout.Panes(Live, Full.Width, Full.Height, SecondPlayerOnLeft);
            // Ripple, lightning, and ocean wave targets have to be filled before any pane.
            // Switching targets later discards the scene, which is the land and sky flicker.
            WeatherDraw.PrepareFrame(g, this);
            Ocean.Prepare(g.GraphicsDevice);
            g.GraphicsDevice.Viewport = Full;
            int Pane = 0;
            int Seat = 0;
            foreach (PlayerOverseer ActivePlayer in ListLocalPlayer)
            {
                Seat++;
                if (ActivePlayer == null)
                {
                    continue;
                }

                ActivePlayer.SeatIndex = Seat;
                ActivePlayer.Pane = ArrayPanes[Pane];
                Pane++;
                // DirectX Clear ignores the viewport and would wipe every pane drawn so far.
                g.GraphicsDevice.Viewport = new Viewport(ActivePlayer.Pane);
                WorldAnchor.Push(ViewChunk(ActivePlayer));
                try
                {
                    g.Begin();
                    ActivePlayer.Draw(g);
                    g.End();
                }
                finally
                {
                    WorldAnchor.Pop();
                }
            }

            g.GraphicsDevice.Viewport = Full;
            g.Begin();
        }

        void PlaceFrames()
        {
            SimOrigin.Rebuild(ListLocalPlayer);
            if (Physics != null)
            {
                Physics.Rebase();
            }
        }

        public MapInfo ViewChunk(PlayerOverseer Player)
        {
            if (Player == null || Player.Session == null || Player.Session.InDungeon)
            {
                return null;
            }

            PlayerCharacter Who;

            if (Player.Session.Controlled != null)
            {
                Who = Player.Session.Controlled;
            }
            else
            {
                Who = Player.Session.LifeSelection;
            }
            MapInfo Stood;
            if (Who == null || Who.SharedMapContex == null)
            {
                Stood = null;
            }
            else
            {
                Stood = Who.SharedMapContex.CurrentMapInfo;
            }
            if (Stood == null && Player.Cursor != null)
            {
                Stood = Player.Cursor.CurrentMapInfo;
            }

            return Stood;
        }

        EnvironmentManager RootEnvironment()
        {
            if (RootMapContainer == null || RootMapContainer.MapMapContainer == null)
            {
                return null;
            }

            LifeSimMap Root = RootMapContainer.MapMapContainer.ActiveMap as LifeSimMap;
            if (Root == null)
            {
                return null;
            }
            else
            {
                return Root.MapEnvironment;
            }
        }

        public List<AIBehavior> FindPath(MapInfo StartMap, Vector3 StartPosition, string Destination)
        {
            return null;
        }

        public List<AIBehavior> FindPath(PlayerCharacter ActiveCharacter, Vector3 Start, Vector3 End)
        {
            return null;
        }

    }
}
