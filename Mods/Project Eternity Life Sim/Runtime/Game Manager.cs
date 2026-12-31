using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    [FirstUpdateMethods(nameof(Update))]
    public partial class NavMapGameManager : GameScreen
    {
        //SFX
        public FMODSound sndConfirm;

        public FMODSound sndSelection;
        public FMODSound sndDeny;
        public FMODSound sndCancel;

        internal readonly List<ScenePlaytestBatch> ListPlaytestBatches;
        // How fast the world runs while the editor runs a playtest.
        public readonly PlaytestPace Pace;
        internal readonly ScenePlaySession ScenePlay;
        public SpriteFont fntMenuText;

        private List<MapInfo> ListIdleMap;//Loaded but not updated
        private List<MapInfo> ListUpdatedMap;//Loaded and updated but invisible
        // Past the chunks open around the players, those that live for the residents in them. Their people are drawn, not their ground.
        private readonly List<MapInfo> ListDistantMap;
        private readonly Dictionary<MapInfo, float> DicDistanceByDistantMap;

        public List<PlayerOverseer> ListLocalPlayer;

        public const int MaximumMapLoadDistance = 100;
        public const float SimChunkRadius = 384f;
        public const float SimReleaseRadius = 512f;
        public const float DrawChunkRadius = 768f;
        private const long AutosaveIntervalTicks = TimeSpan.TicksPerMinute * 10;
        // Segments of a ring drawn on the ground, such as the reach of a combatant.
        const int GroundRingSegments = 72;
        // How far above the ground the rings sit, enough to stay off the terrain between their vertices.
        const float GroundRingLift = 2f;
        // A ring follows the terrain when its center is this close to the ground under it.
        const float GroundRingTerrainTolerance = 16f;
        // The length of the pieces a ground path is cut into, so it follows the terrain between the points of the path.
        const float GroundPathStep = 8f;

        public MapInfo RootMapContainer;
        public List<MapInfo> AllChunks;
        public readonly LotWorld Lots;
        public readonly HouseholdState Home;
        public readonly WorldClock Clock;
        public readonly PhysicsManager Physics;
        public readonly StructureWorld Structures;
        public readonly OverworldEncounterManager Encounters;
        // Whether attacking, robbing and threatening the people of the towns is possible and has consequences. The game that opens the world decides.
        public bool HasCrimes;
        // Whether people and creatures notice each other from across a street outside the dungeons, or only when they are side by side. The game that opens the world decides.
        public bool HasWideSight;
        private readonly TrespassWatch Trespassers;
        private readonly CaptureWatch Captures;
        private readonly DisguiseWatch Disguises;
        private readonly CompanionWatch Followers;
        // Whether the walls, houses and floors between the camera and the watched character are left out, so that rooms show from above.
        public bool HidesViewBlockers = true;
        // Where the last view of the world was drawn from: the player's camera, or the one of the scene that plays.
        public Vector3 ViewedFrom;
        // The Outpost match played in this world, or null outside a match.
        public ArenaSession Arena;
        public MapInfo FarChunk;
        public PlayerOneDevices PlayerOneChoice = PlayerOneDevices.KeyboardAndPad1;
        public bool SecondPlayerOnLeft;

        Dictionary<object, Vector3> DicPreviousEye;
        Dictionary<object, Vector3> DicCurrentEye;
        readonly List<Vector3> ListEyeVelocity;
        readonly HashSet<Point> SetCollisionCells;
        readonly HashSet<MapInfo> SimChunks;
        readonly List<MapInfo> LoadedGround;
        // The chunks whose water the frame draws: every chunk whose ground it draws.
        readonly List<MapInfo> ListWaterChunk;
        readonly List<Structure> ListDrawnStructure;
        readonly HashSet<Structure> DetailedStructures;
        readonly List<MapInfo> ListGridChunks;
        readonly List<Structure> ListGridStructures;
        readonly HashSet<Structure> GridStructures;
        readonly ControllerHelper[] PadHelpers;
        readonly PlayerOverseer[] Seats;
        readonly bool[] SeenConnected;
        PlayerOneDevices SeenChoice = PlayerOneDevices.KeyboardAndPad1;
        bool SeatsReady;
        long AutosaveElapsedTicks;
        bool ManualSaveRequested;
        BasicEffect CursorEffect;
        readonly VertexPositionColor[] CursorColumn;
        readonly VertexPositionColor[] ArrayGroundRing;
        // The rings the panels ask for this frame, drawn on the ground between the terrain and the characters.
        readonly List<GroundRing> ListGroundRing;
        // The paths the panels ask for this frame, drawn on the ground with the rings.
        readonly List<GroundPath> ListGroundPath;
        readonly List<GroundArea> ListGroundArea;
        readonly List<VertexPositionColor> ListGroundPathVertex;
        // The sections of the spells' barriers the fight asks for this frame, drawn as boxes in the scene.
        readonly List<BarrierBox> ListBarrierBox;
        public bool ShowColliders;
        // The overlay of each render pass's GPU and CPU time, which F8 toggles.
        public bool ShowPassTimings;
        // Answers read-only requests on localhost once the world editor's Remote Control tab starts it.
        public readonly RemoteControlServer RemoteControl;
        // The rain and furniture sounds heard around the listener.
        public readonly AmbienceAudio Ambience;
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

        public IList<MapInfo> DistantMaps
        {
            get
            {
                return ListDistantMap;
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
            : this(WorldSlot.OpenOrCreate())
        {
        }

        public NavMapGameManager(WorldSlot SelectedWorld)
        {
            ListPlaytestBatches = new List<ScenePlaytestBatch>();
            Pace = new PlaytestPace();
            ScenePlay = new ScenePlaySession();
            RemoteControl = new RemoteControlServer();
            Ambience = new AmbienceAudio();
            Lots = new LotWorld();
            Home = new HouseholdState();
            Clock = new WorldClock();
            Physics = new PhysicsManager();
            Structures = new StructureWorld();
            Encounters = new OverworldEncounterManager();
            Trespassers = new TrespassWatch();
            Captures = new CaptureWatch();
            Disguises = new DisguiseWatch();
            Followers = new CompanionWatch();
            DicPreviousEye = new Dictionary<object, Vector3>();
            DicCurrentEye = new Dictionary<object, Vector3>();
            ListEyeVelocity = new List<Vector3>();
            SetCollisionCells = new HashSet<Point>();
            SimChunks = new HashSet<MapInfo>();
            LoadedGround = new List<MapInfo>();
            ListWaterChunk = new List<MapInfo>();
            ListDrawnStructure = new List<Structure>();
            DetailedStructures = new HashSet<Structure>();
            ListGridChunks = new List<MapInfo>();
            ListGridStructures = new List<Structure>();
            GridStructures = new HashSet<Structure>();
            PadHelpers = new ControllerHelper[4];
            Seats = new PlayerOverseer[4];
            SeenConnected = new bool[4];
            CursorColumn = MapCursor.CreateColumnVertices();
            ArrayGroundRing = new VertexPositionColor[GroundRingSegments * 6];
            ListGroundRing = new List<GroundRing>();
            ListGroundPath = new List<GroundPath>();
            ListGroundArea = new List<GroundArea>();
            ListGroundPathVertex = new List<VertexPositionColor>();
            ListBarrierBox = new List<BarrierBox>();
            ListCollider = new List<PhysicsManager.ColliderOutline>();
            ColliderLines = new VertexPositionColor[0];
            RenderCursors = new List<Map3DDrawable>();
            RenderWater = new List<Map3DDrawable>();
            RenderTerrain = new List<MapInfo>();
            ListVisibleForest = new List<MapInfo>();
            RenderGrids = new List<LifeSimMap>();
            ListIdleMap = new List<MapInfo>();
            ListUpdatedMap = new List<MapInfo>();
            ListDistantMap = new List<MapInfo>();
            DicDistanceByDistantMap = new Dictionary<MapInfo, float>();

            AllChunks = new List<MapInfo>();
            WorldStream.Start(this, SelectedWorld);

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

        internal bool DefersIdleGoalAI(PlayerCharacter Person)
        {
            // In a dungeon people follow their group or wait to be found: nobody goes about its day.
            if (WorldStream.DungeonPlaces.GetPlaceOf(Person) != null)
            {
                return true;
            }
            // Before the ground is ready, each route would stop the game for the time of its own mesh.
            if (WorldStream.Paths.IsPreparing(Person))
            {
                return true;
            }
            if (WorldStream.Slot != null && WorldStream.Slot.Logic.HoldsForTest(Person))
            {
                return true;
            }
            if (ListPlaytestBatches.Count > 0)
            {
                string Key = PlaytestStart.Key(Person);
                foreach (ScenePlaytestBatch Batch in ListPlaytestBatches)
                {
                    if (Batch.IncludesParticipant(Key))
                    {
                        return true;
                    }
                }
            }
            return false;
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
            LifeSimLoadScreen.Report("Preparing simulation code");
            FirstUpdateMethodsAttribute.Prepare();
            MethodPreparation.Start();
            LifeSimLoadScreen.Report("Preparing terrain contacts");
            PhysicsManager.WarmTerrainContacts();
            WarmPicture();
        }

        void WarmPicture()
        {
            GraphicsDevice Device = GraphicsDevice;
            if (Device == null)
            {
                return;
            }

            LifeSimLoadScreen.Report("Reading the building pieces");
            // Each catalog reads the shapes of its models at its first use, which would otherwise be the first town drawn.
            RuntimeHelpers.RunClassConstructor(typeof(WallCatalog).TypeHandle);
            RuntimeHelpers.RunClassConstructor(typeof(BuildCatalog).TypeHandle);
            LampGlow.ReadModelLights();
            PieceModel.AddFolder(CliffModelFolder.ModelFolder);
            PieceModel.AddFolder(VillageHouseLayout.ModelRoot);
            PieceModel.AddFolder(Shipwreck.ModelFolder);
            PieceModel.AddFolder(HighHall.ModelFolder);
            VillageProps.AddSolidModels();
            LifeSimRenderResources.Get(Device).TavernEffects.Warm();
            WorldBursts.Warm(Content);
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
            HorizonSheet.WarmReflection(Device);
            Ocean.Warm(Device);
            OceanField.Warm(Device);
            WaterDraw.Warm(Device, Content);
            LifeSimLoadScreen.Report("Setting the weather");
            WeatherDraw.Warm(this);
            LifeSimRenderResources.Get(Device).Shadows.Warm(Device);
            LifeSimLoadScreen.Report("Growing the forest");
            WarmStartingForest();
            LifeSimLoadScreen.Report("Preparing characters and collision");
            PrepareStartingSimulation();
            LifeSimLoadScreen.Report("Preparing starting views");
            WarmStartingViews();
            DrawOpeningView(Device);
            LifeSimCharacterParams.PrepareCatalogs();
        }

        void DrawOpeningView(GraphicsDevice Device)
        {
            // During loading the last presented image stays on screen. Warm the normal
            // passes on the backbuffer without presenting or touching an editor's target.
            if (Device.GetRenderTargets().Length != 0)
            {
                return;
            }
            using (SpriteBatch OpeningSprites = new SpriteBatch(Device))
            {
                CustomSpriteBatch OpeningBatch = new CustomSpriteBatch(OpeningSprites);
                Device.Clear(Color.Black);
                OpeningBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
                Draw(OpeningBatch);
                OpeningBatch.End();
            }
        }

        void PrepareStartingSimulation()
        {
            PlaceFrames();
            List<PlayerCharacter> ListResidents = new List<PlayerCharacter>();
            CollectActiveCharacters(ListResidents);
            UpdateChunkStreaming(ListResidents, 0f, true);
            SyncCollisionGeometry();

            GameTime StartingPose = new GameTime(TimeSpan.Zero, TimeSpan.Zero);
            foreach (MapInfo SimulatedChunk in SimChunks)
            {
                foreach (PlayerCharacter Resident in SimulatedChunk.People)
                {
                    if (Resident.SharedMapContex != null && (Resident.Animation.BodyModel != null || Resident.Unit3DModel != null))
                    {
                        Resident.Animation.PoseBody(StartingPose);
                    }
                }
            }
        }

        void WarmStartingViews()
        {
            Viewport Full = GraphicsDevice.Viewport;
            Rectangle[] ArrayPanes = GetViewPanes(Full);
            int PaneIndex = 0;
            foreach (PlayerOverseer LocalPlayer in ListLocalPlayer)
            {
                if (LocalPlayer == null)
                {
                    continue;
                }
                Rectangle Pane = ArrayPanes[PaneIndex++];
                if (LocalPlayer.Camera == null)
                {
                    continue;
                }

                Vector3 Eye = WorldAnchor.Render(LocalPlayer.Camera.CameraPosition3D);
                Vector3 Target = WorldAnchor.Render(LocalPlayer.Camera.LookAtTarget);
                if (Vector3.DistanceSquared(Eye, Target) < 0.01f)
                {
                    continue;
                }
                Matrix View = Matrix.CreateLookAt(Eye, Target, Vector3.Up);
                float Aspect = Convert.ToSingle(Pane.Width) / Pane.Height;
                BoundingFrustum Sight = new BoundingFrustum(View * Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Aspect, 1f, 10000f));
                // Neighboring ground can already be resident before the first streaming update wakes it.
                foreach (MapInfo StartingChunk in WorldStream.ByCoord.Values)
                {
                    if (StartingChunk.BodyReady && StreamingGround(StartingChunk) && ChunkVisible(StartingChunk, Sight, Eye))
                    {
                        HeightDraw.WarmStartingChunk(GraphicsDevice, StartingChunk, Eye);
                        GrassDraw.WarmView(GraphicsDevice, StartingChunk, Sight, Eye);
                    }
                }
            }
        }

        void WarmStartingForest()
        {
            if (GraphicsDevice != null)
            {
                LifeSimRenderResources.Get(GraphicsDevice).Forest.WarmStartingTrees(GraphicsDevice);
            }
        }

        public override void EndDraw(CustomSpriteBatch g)
        {
            RemoteControl.EndDraw(g);
        }

        public override void Unload()
        {
            RemoteControl.Stop();
            Ambience.Release();
            GroundFootprints.Clear();
            SnowCover.Reset();
            WaterDraw.ClearMeshes();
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
            LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.Update);
            UpdateOverworld(gameTime);
            LifeSimPassTimings.EndUpdatePass();
        }

        // The remote control, the simulation steps the pace asks for, the players' panels, the ambience and the saves.
        void UpdateOverworld(GameTime gameTime)
        {
            RemoteControl.Update(this, gameTime);
            if (ScenePlay.Paused())
            {
                return;
            }
            if (ScenePlaySession.InPreview && ScenePlaySession.Returning(GraphicsDevice.Viewport.Width))
            {
                RemoveScreen(this);
                return;
            }
            if (GraphicsDevice != null)
            {
                LifeSimRenderResources.SetContent(GraphicsDevice, Content);
            }
            ForestFrameTime = gameTime.TotalGameTime;
            TerrainDigging.Update();
            PlaceFrames();
            Pace.BeginFrame(gameTime);
            bool PausedForOrders = Encounters.IsPausedForOrders();
            if (!PausedForOrders)
            {
                for (int R = 0; R < Pace.RunCount; R++)
                {
                    UpdateSimulation(Pace.SimulationTime);
                }
            }
            if (Pace.RunCount == 0 || PausedForOrders)
            {
                // Paused, by the editor or for orders: the world stands still, but chunks still stream around the camera.
                SyncPlayers(false);
                List<PlayerCharacter> ListStreamed = new List<PlayerCharacter>();
                CollectActiveCharacters(ListStreamed);
                UpdateChunkStreaming(ListStreamed, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds), false);
            }
            LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.Players);

            // The panels ask again for their rings, paths and barrier boxes as they update.
            ListGroundRing.Clear();
            ListGroundPath.Clear();
            ListGroundArea.Clear();
            ListBarrierBox.Clear();
            Encounters.AddFieldOverlays(this);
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
            LifeSimPassTimings.EndUpdatePass();
            // After the panels, so the world editor has placed the listener at its focus.
            Ambience.Update(this, ListLocalPlayer, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
            LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.Saves);
            UpdateSaves(gameTime.ElapsedGameTime);
            LifeSimPassTimings.EndUpdatePass();
        }

        // Hours nobody plays, as those spent in a cell: the clock and the towns go on, and the people around take up their day at the new hour.
        public void PassHours(double Hours)
        {
            Clock.Advance(Hours / (Clock.Multiplier * Clock.Pace), GetLastDay());
            TownLife.Advance(this, Hours);
        }

        private int GetLastDay()
        {
            EnvironmentManager RootClock = RootEnvironment();
            if (RootClock == null || RootClock.GlobalZone == null)
            {
                return 0;
            }

            return Clock.LastDayIndex(RootClock.GlobalZone.ListTimePeriod);
        }

        // Advances the world by one frame time: clock, weather, physics, chunk maps, town life, characters and encounters.
        void UpdateSimulation(GameTime gameTime)
        {
            Clock.Read(RootEnvironment());
            Clock.Advance(gameTime.ElapsedGameTime.TotalSeconds, GetLastDay());
            Home.Tick(Clock.HoursPassed);
            LifeSync.Home = Home;
            OreField.Tend(this);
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
            CollectActiveCharacters(ListPathing);
            UpdateChunkStreaming(ListPathing, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds), false);
            List<MapInfo> ListLivingMap = GetLivingMaps();
            foreach (MapInfo ActiveMap in ListLivingMap)
            {
                if (SimChunks.Contains(ActiveMap))
                {
                    WaterPlace.DriftLooseProps(ActiveMap, WaterDt);
                }
            }

            LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.Physics);
            SyncCollisionGeometry();
            Physics.Update();
            LifeSimPassTimings.EndUpdatePass();
            Climate.Drench(this, WaterDt);

            foreach (MapInfo ActiveMap in ListLivingMap)
            {
                if (!SimChunks.Contains(ActiveMap))
                {
                    continue;
                }

                WaterPlace.DriftPeople(ActiveMap, ActiveMap.People, WaterDt, Physics);
            }

            ListPathing.Clear();
            foreach (MapInfo ActiveMap in ListLivingMap)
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
                    LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.ChunkMaps);
                    Map.Update(gameTime);
                    LifeSimPassTimings.EndUpdatePass();
                }

                if (ActiveMap.People != null)
                {
                    ListPathing.AddRange(ActiveMap.People);
                }
            }

            LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.TownLife);
            TownLife.Advance(this, gameTime.ElapsedGameTime.TotalSeconds * Clock.Multiplier * Clock.Pace);
            Trespassers.Advance(this, gameTime.ElapsedGameTime.TotalSeconds);
            Captures.Advance(this, gameTime.ElapsedGameTime.TotalSeconds);
            Disguises.Advance(this, gameTime.ElapsedGameTime.TotalSeconds);
            Followers.Advance(this, gameTime.ElapsedGameTime.TotalSeconds);
            LifeSimPassTimings.EndUpdatePass();
            LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.Characters);
            for (int P = 0; P < ListPathing.Count; P++)
            {
                PlayerCharacter Who = ListPathing[P];
                Who.SimHour = Clock.HoursPassed;
                Who.DayAttackBonus = Who.Life.AttackNow(Clock.HoursPassed);
                Who.DayCraftBonus = Who.Life.CraftNow(Clock.HoursPassed);
                float Distance;
                if (Who.SharedMapContex != null && Who.SharedMapContex.CurrentMapInfo != null && Who.DistantPace.AllowsLongSteps()
                    && DicDistanceByDistantMap.TryGetValue(Who.SharedMapContex.CurrentMapInfo, out Distance))
                {
                    Who.DistantPace.Update(gameTime, Distance);
                    continue;
                }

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

            LifeSimPassTimings.EndUpdatePass();
            if (Arena != null)
            {
                Arena.Update(this, gameTime.ElapsedGameTime.TotalSeconds);
            }

            SpeechBubbles.Advance(gameTime.ElapsedGameTime.TotalSeconds);
            // World logic runs in play, not while an admin edits the world, so its actions do not change what gets saved.
            if (WorldStream.Slot != null)
            {
                if (IsAdminOpen() && !WorldStream.Slot.Logic.IsTesting())
                {
                    WorldStream.Slot.Logic.Pause();
                }
                else
                {
                    WorldStream.Slot.Logic.Update(GetLivingMaps(), SimChunks, Clock.Hour);
                }
            }
            LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.Encounters);
            Encounters.Update(this, SimChunks, gameTime);
            LifeSimPassTimings.EndUpdatePass();
        }

        bool IsAdminOpen()
        {
            foreach (PlayerOverseer LocalPlayer in ListLocalPlayer)
            {
                if (LocalPlayer.Session != null && LocalPlayer.Session.AdminOpen)
                {
                    return true;
                }
            }
            return false;
        }

        internal void RequestManualSave()
        {
            ManualSaveRequested = true;
        }

        private void UpdateSaves(TimeSpan Elapsed)
        {
            AutosaveElapsedTicks += Elapsed.Ticks;
            bool AutosaveDue = AutosaveElapsedTicks >= AutosaveIntervalTicks;
            if (AutosaveDue)
            {
                AutosaveElapsedTicks %= AutosaveIntervalTicks;
            }

            bool ManualSave = ManualSaveRequested;
            ManualSaveRequested = false;
            bool SaveDue = AutosaveDue || ManualSave;
            string WorldSaveMessage = string.Empty;
            if (WorldStream.Slot != null && WorldStream.Slot.RestoredInterruptedSave)
            {
                WorldStream.Slot.RestoredInterruptedSave = false;
                WorldSaveMessage = "The last world save was interrupted. The map was restored to the save before it.";
            }
            if (SaveDue)
            {
                string WorldSaveError = WorldStream.SaveWorld();
                if (!string.IsNullOrEmpty(WorldSaveError))
                {
                    System.Diagnostics.Trace.WriteLine(WorldSaveError);
                    WorldSaveMessage = WorldSaveError;
                }
                else if (ManualSave)
                {
                    WorldSaveMessage = "World saved.";
                }
            }

            foreach (PlayerOverseer LocalPlayer in ListLocalPlayer)
            {
                string CharacterSaveMessage = LocalPlayer.UpdateCharacterSave(SaveDue, ManualSave);
                if (!string.IsNullOrEmpty(WorldSaveMessage) || !string.IsNullOrEmpty(CharacterSaveMessage))
                {
                    LocalPlayer.ShowMessage((WorldSaveMessage + " " + CharacterSaveMessage).Trim());
                }
            }
        }

        void CollectActiveCharacters(List<PlayerCharacter> ListResidents)
        {
            foreach (MapInfo ActiveChunk in GetLivingMaps())
            {
                if (ActiveChunk.People != null)
                {
                    ListResidents.AddRange(ActiveChunk.People);
                }
            }
        }

        void SyncCollisionGeometry()
        {
            foreach (MapInfo ActiveChunk in GetLivingMaps())
            {
                if (SimChunks.Contains(ActiveChunk))
                {
                    Physics.SyncChunkSolids(ActiveChunk, SetCollisionCells);
                }
            }
            Physics.SyncStructures(Structures, SimChunks);
            Physics.SyncBarriers(Encounters.GetSpellBarriers());
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            LifeSimRenderResources.Get(g.GraphicsDevice).Forest.UploadPrepared(g.GraphicsDevice, ForestFrameTime.TotalSeconds);
            // Shadow and postprocess passes switch targets between local players.
            // Preserve panes already composited into the backbuffer.
            g.GraphicsDevice.PresentationParameters.RenderTargetUsage = RenderTargetUsage.PreserveContents;
            Viewport Full = g.GraphicsDevice.Viewport;
            Rectangle[] ArrayPanes = GetViewPanes(Full);
            // Ripple, lightning, and ocean wave targets have to be filled before any pane.
            // Switching targets later discards the scene, which is the land and sky flicker.
            WeatherDraw.PrepareFrame(g, this);
            Ocean.Prepare(g.GraphicsDevice);
            g.GraphicsDevice.Viewport = Full;
            HeightDraw.BeginViews();
            LifeSimRenderResources.Get(g.GraphicsDevice).LoadedBuildingModelThisFrame = false;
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
                // What the camera shows and what the mouse points at in it have the proportions of the pane, not those of the window.
                if (ActivePlayer.Camera != null)
                {
                    ActivePlayer.Camera.SetAspectRatio(Convert.ToSingle(ActivePlayer.Pane.Width) / ActivePlayer.Pane.Height);
                }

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

            HeightDraw.EndViews();
            g.GraphicsDevice.Viewport = Full;
            g.Begin();
            if (ScenePlaySession.InPreview)
            {
                Rectangle Back = ScenePlaySession.ReturnButton(Full.Width);
                g.Draw(sprPixel, Back, new Color(27, 62, 55));
                g.DrawString(fntMenuText, "Return to editor  (F1)", new Vector2(Back.X + 8, Back.Y + 4), Color.White);
            }
        }

        Rectangle[] GetViewPanes(Viewport Full)
        {
            int Live = 0;
            foreach (PlayerOverseer LocalPlayer in ListLocalPlayer)
            {
                if (LocalPlayer != null)
                {
                    Live++;
                }
            }
            return SplitLayout.Panes(Live, Full.Width, Full.Height, SecondPlayerOnLeft);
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
            if (Player == null || Player.Session == null)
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
