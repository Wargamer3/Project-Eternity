using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    public class RacingMap : GameScreen
    {
        /// <summary>
        /// Race: every ship races. Vampire: a vampire bot joins last on the grid, starts after the others and converts the ships it hooks.
        /// Knockout: seven laps, the last ships knocked out at the end of each.
        /// Magnet: no weapon depots; every ship has a magnet whose ammo comes back over time.
        /// Velocity: the depots give the speed weapons, and the bots race faster with a stronger rubber band.
        /// Qualifier: a race against the map's first bot alone. Time attack: the player alone, without weapon depots.
        /// </summary>
        public enum RaceModes { Race, Vampire, Knockout, Magnet, Velocity, Qualifier, TimeAttack }

        private const string VampireCraftPath = "Vampire";
        public const string PlayerPilotName = "Player";
        /// <summary>
        /// Seconds between the end of a race without a player and its standings, FIRaceGameInfo's m_fDelayBeforeResultsScreen.
        /// </summary>
        public const float DelayBeforeResultsScreen = 5f;
        /// <summary>
        /// The most ships a race holds, players and bots, as the original cuts the map URL's NumBot to 8 minus NumPlay (0x82c7a3d0).
        /// </summary>
        public const int MaxRacerCount = 8;
        private const string VampirePilotName = "Vampire";
        private const string SceneryFolder = "Content/Racing/Scenery/";
        private const string SceneryExtension = ".glb";
        private const string SceneryShaderPath = "Shaders/Scenery Material";
        private const string SceneDisplayShaderPath = "Shaders/Racing Scene Display";

        private ShipWorld World;
        private List<Vehicule> ListVehicule;
        private List<PolygonMesh> ListObstacle;
        private List<Object3D> ListCollisionBox;
        private List<TrackMine> ListTrackMine;
        /// <summary>
        /// The race data of the scenery, null without scenery, and the scenery's track the map races on with its racing line, null when the map names none.
        /// </summary>
        public RaceTrackScenery TrackScenery;
        public RaceTrackLayout Layout;
        private RacingTrack Track;
        private List<WeaponDepot> ListWeaponDepot;
        private List<RepairBay> ListRepairBay;
        private List<WaterVolume> ListWaterVolume;
        private List<ResetVolume> ListResetVolume;
        /// <summary>
        /// The parts of the screen the race is seen in: one per local player, the first on top, or one following the first bot without a player.
        /// Before a race starts, a single view with a free camera, which the editor moves.
        /// </summary>
        public readonly List<RaceView> ListView;
        public RacingTrackInfo TrackInfo;
        /// <summary>
        /// Whether the editor shows the map, which then loads without its race.
        /// </summary>
        public bool IsEditor;
        /// <summary>
        /// Whether the race was started from the map editor, which leaves the player's records as they are.
        /// </summary>
        public bool IsTestRace;
        /// <summary>
        /// The roster's pilots that take part in the race, as the mode picks them.
        /// </summary>
        private List<RacingBotRosterPilot> ListRaceBot;
        /// <summary>
        /// The engine the race's bots take among their vehicle's, as their roster's engines and the difficulty blending choose it.
        /// </summary>
        private int BotEngineLevel;
        private RaceStandings Standings;
        private RaceWeapons Weapons;
        private RaceTrackMines TrackMines;
        private RaceRepairBays RepairBays;
        private RaceWaterVolumes WaterVolumes;
        private RaceResetVolumes ResetVolumes;
        private RaceResets Resets;
        private RaceKnockOuts KnockOuts;
        private RaceWrecks Wrecks;
        private RaceEnd End;
        private RaceLaps Laps;
        private RaceSplitTimes SplitTimes;
        /// <summary>
        /// A solo time attack's ghost: its recording of the player's race, and the map's best race flying beside it.
        /// </summary>
        private RaceGhostRun GhostRun;
        /// <summary>
        /// Records the race for its replay, null in a test race and in a replay. The replay that is watched has its recording and its run: where it is
        /// and which ship it follows; both are null in a race.
        /// </summary>
        private RaceReplayRecorder ReplayRecorder;
        private RaceReplayRecording PlayedReplay;
        private RaceReplayRun ReplayRun;
        private List<RaceTrackMine> ListReplayMine;
        /// <summary>
        /// The player's best races, and the one on this map in this mode.
        /// </summary>
        private RaceRecords PlayerRaceRecords;
        private RaceRecord PlayerRaceRecord;
        /// <summary>
        /// Set once the race's result scenes have opened, for the player's end of the race or, without a player, the race's.
        /// The race keeps going under them, its HUD hidden, and they are left to the series or the retry pop-up.
        /// </summary>
        private bool IsShowingResults;
        /// <summary>
        /// Seconds of the race's end waited, without a player, before the race standings open.
        /// </summary>
        private float ResultsDelayTime;
        /// <summary>
        /// The players racing on this screen, none when the bots race alone. The first player's records are kept when racing alone.
        /// </summary>
        private readonly List<RaceLocalPlayer> ListLocalPlayer;
        /// <summary>
        /// The inputs that pause the race: the local players', or the keyboard and the first pad without a player.
        /// The pause menu acts for the player whose input paused the race.
        /// </summary>
        private readonly List<RacingPlayerInput> ListPauseInput;
        private int PausingInputIndex;
        /// <summary>
        /// Whether the race beat the player's records, found as the player finishes alone, before they are kept, for the record pop-ups.
        /// </summary>
        private bool IsNewBestRaceTime;
        private bool IsNewBestCombatPoints;
        private TrackMineRenderer RaceTrackMineRenderer;
        private WaterRenderer TrackWaterRenderer;
        private CheckpointRenderer TrackCheckpointRenderer;
        private TrackTriggerRenderer TriggerRenderer;
        private SceneryModel Scenery;
        /// <summary>
        /// The map's cube the ships' paint reflects, null when the map gives none.
        /// </summary>
        private TextureCube LevelEnvironment;
        private SceneryDrawer SceneryRenderer;

        /// <summary>
        /// Made with the scenery, which draws them; null without scenery.
        /// </summary>
        private RaceEffects Effects;
        /// <summary>
        /// What the track's objects draw and block the ships with, placed with the track; null without scenery or track.
        /// </summary>
        private RaceTrackObjectPlacement TrackObjects;
        /// <summary>
        /// The effects of the weapons in play, made with the race and again with the scenery's effects.
        /// </summary>
        private RaceWeaponEffects WeaponEffects;
        private ShipSceneDepthDrawer ShipDepthDrawer;
        private Matrix SceneryToWorld;
        private VampireRace ActiveVampireRace;
        private KnockoutRace ActiveKnockoutRace;
        /// <summary>
        /// A training race's tips and their band, unused in the other races.
        /// </summary>
        private RaceTutorialTips TutorialTips;
        private RaceTutorialTipsHud TutorialTipsHud;
        /// <summary>
        /// The race's sounds, made with the map; the scenery's with the scenery, and the ships', weapons' and race's with the race.
        /// </summary>
        private RaceSounds Sounds;
        private RaceScenerySounds ScenerySounds;
        private RaceParticleSounds ParticleSounds;
        private List<ShipSounds> ListShipSounds;
        private RaceWeaponSounds WeaponSounds;
        private RaceEventSounds EventSounds;
        private bool HasStartedMusic;
        /// <summary>
        /// The loading screen loaded the race on its thread, so the race does not load again when it shows.
        /// </summary>
        private bool HasLoadedInBackground;
        /// <summary>
        /// The player's options, read as the map loads. The pause menu's options change them and apply them again.
        /// </summary>
        private readonly RacingOptions Options;
        private string MapPath;
        private readonly BotDifficultyConstants.Difficulties Difficulty;
        /// <summary>
        /// How far the bots' difficulty is moved toward the next one, from 0 to 1, as a career event sets it.
        /// </summary>
        private readonly float DifficultyBlending;
        public readonly RaceModes RaceMode;
        /// <summary>
        /// The race is an event of a career series, whose results it adds before the series standings. Its laps are the event's.
        /// </summary>
        public readonly bool HasSeriesRun;
        public readonly RacingCareerSeriesRun SeriesRun;
        /// <summary>
        /// The race is an event of the training, whose tutorial chooses the player's craft, the bots, the weapon depots and distributions, and the tips.
        /// Its laps are the event's.
        /// </summary>
        public readonly bool HasTrainingRun;
        public readonly RacingTrainingRun TrainingRun;
        public readonly RacingMenuSounds MenuSounds;
        /// <summary>
        /// The menus' art of the visit the race was started from, which the race's menus, result scenes and tutorial tips draw with;
        /// null in the editor, which shows none of them.
        /// </summary>
        public readonly RacingMenuArt MenuArt;
        private BotDifficultyConstants BotDifficulty;
        private RaceHudArt HudArt;
        /// <summary>
        /// The track's radar map picture from its scenery, null when the track has none.
        /// </summary>
        private Texture2D sprTrackPicture;
        /// <summary>
        /// The world time the HUD materials animate with, in seconds.
        /// </summary>
        private float HudMaterialTime;

        public RacingMap()
            : this("New Item")
        {
        }

        public RacingMap(string MapPath)
            : this(MapPath, new List<RaceLocalPlayer>(), BotDifficultyConstants.Difficulties.Expert, 0f, RaceModes.Race, false, null, false, null, null, null)
        {
        }

        /// <summary>
        /// A race of the players given, which start behind the bots, each in a view of the screen; with none, the view follows the first bot.
        /// </summary>
        public RacingMap(string MapPath, List<RaceLocalPlayer> ListLocalPlayer, BotDifficultyConstants.Difficulties Difficulty, RaceModes RaceMode, RacingMenuSounds MenuSounds,
            RacingMenuArt MenuArt)
            : this(MapPath, ListLocalPlayer, Difficulty, 0f, RaceMode, false, null, false, null, MenuSounds, MenuArt)
        {
        }

        /// <summary>
        /// The current event of a career series, with the players' crafts for the series.
        /// </summary>
        public RacingMap(RacingCareerSeriesRun SeriesRun, RacingMenuSounds MenuSounds, RacingMenuArt MenuArt)
            : this(SeriesRun.GetCurrentEvent().MapPath, SeriesRun.GetRaceLocalPlayers(), SeriesRun.GetEventDifficulty(), SeriesRun.GetEventDifficultyBlending(), SeriesRun.GetCurrentEvent().RaceMode,
                  true, SeriesRun, false, null, MenuSounds, MenuArt)
        {
        }

        /// <summary>
        /// The current event of a training run, with its tutorial's craft.
        /// </summary>
        public RacingMap(RacingTrainingRun TrainingRun, RacingMenuSounds MenuSounds, RacingMenuArt MenuArt)
            : this(TrainingRun.GetCurrentEvent().MapPath, RaceLocalPlayer.GetSoloPlayers(new RacingCraft(RacingCraft.GetContentCraftFilePath(TrainingRun.GetCurrentTutorial().CraftPath))),
                  TrainingRun.GetEventDifficulty(), TrainingRun.GetEventDifficultyBlending(), TrainingRun.GetCurrentEvent().RaceMode, false, null, true, TrainingRun, MenuSounds,
                  MenuArt)
        {
        }

        /// <summary>
        /// A saved race to watch again: its map and its ships, flying the poses they were recorded on, with nobody racing.
        /// </summary>
        public RacingMap(RaceReplayRecording Replay, RacingMenuSounds MenuSounds, RacingMenuArt MenuArt)
            : this(Replay.MapPath, new List<RaceLocalPlayer>(), BotDifficultyConstants.Difficulties.Expert, 0f, Replay.RaceMode, false, null, false, null, MenuSounds, MenuArt)
        {
            PlayedReplay = Replay;
        }

        private RacingMap(string MapPath, List<RaceLocalPlayer> ListLocalPlayer, BotDifficultyConstants.Difficulties Difficulty, float DifficultyBlending, RaceModes RaceMode,
            bool HasSeriesRun, RacingCareerSeriesRun SeriesRun, bool HasTrainingRun, RacingTrainingRun TrainingRun, RacingMenuSounds MenuSounds, RacingMenuArt MenuArt)
        {
            this.MapPath = MapPath;
            this.ListLocalPlayer = ListLocalPlayer;
            this.Difficulty = Difficulty;
            this.DifficultyBlending = DifficultyBlending;
            this.RaceMode = RaceMode;
            this.HasSeriesRun = HasSeriesRun;
            this.SeriesRun = SeriesRun;
            this.HasTrainingRun = HasTrainingRun;
            this.TrainingRun = TrainingRun;
            this.MenuSounds = MenuSounds;
            this.MenuArt = MenuArt;
            HasLoadedInBackground = false;

            ListVehicule = new List<Vehicule>();
            ListObstacle = new List<PolygonMesh>();
            ListCollisionBox = new List<Object3D>();
            ListWeaponDepot = new List<WeaponDepot>();
            ListTrackMine = new List<TrackMine>();
            ListRepairBay = new List<RepairBay>();
            ListWaterVolume = new List<WaterVolume>();
            ListResetVolume = new List<ResetVolume>();
            TrackInfo = new RacingTrackInfo();
            ListRaceBot = new List<RacingBotRosterPilot>();
            PlayerRaceRecords = new RaceRecords();
            ListShipSounds = new List<ShipSounds>();
            Options = new RacingOptions();
            ListView = new List<RaceView>();
            ListPauseInput = new List<RacingPlayerInput>();
            foreach (RaceLocalPlayer LocalPlayer in ListLocalPlayer)
            {
                ListPauseInput.Add(LocalPlayer.Input);
            }

            if (ListLocalPlayer.Count == 0)
            {
                ListPauseInput.Add(new RacingPlayerInput(true, true, PlayerIndex.One));
            }

            PausingInputIndex = 0;
        }

        /// <summary>
        /// A new race of the same map, ships and settings, as the pause menu restarts it.
        /// </summary>
        public RacingMap CreateRestartedRace()
        {
            if (HasSeriesRun)
            {
                return new RacingMap(SeriesRun, MenuSounds, MenuArt);
            }

            if (HasTrainingRun)
            {
                return new RacingMap(TrainingRun, MenuSounds, MenuArt);
            }

            List<RaceLocalPlayer> ListRestartedPlayer = new List<RaceLocalPlayer>();
            foreach (RaceLocalPlayer LocalPlayer in ListLocalPlayer)
            {
                ListRestartedPlayer.Add(new RaceLocalPlayer(LocalPlayer.Craft, LocalPlayer.PilotName, LocalPlayer.Input));
            }

            RacingMap RestartedRace = new RacingMap(MapPath, ListRestartedPlayer, Difficulty, RaceMode, MenuSounds, MenuArt);
            RestartedRace.IsTestRace = IsTestRace;
            return RestartedRace;
        }

        /// <summary>
        /// The loading screen of a new race of the same map, ships and settings: a training race's shows its tutorial's tips.
        /// </summary>
        public GameScreen CreateRestartedRaceLoadingScreen()
        {
            if (HasTrainingRun)
            {
                return new RacingTrainingLoadingScreen(new RacingMap(TrainingRun, MenuSounds, MenuArt), TrainingRun.GetCurrentLoadingScene());
            }

            return new RacingLoadingScreen(CreateRestartedRace());
        }

        /// <summary>
        /// Loads the race on the loading screen's thread while the screen turns its ring, as the original streams the map behind 15_Loading.
        /// The race then shows without loading again.
        /// </summary>
        public void LoadInBackground()
        {
            LoadRace();
            HasLoadedInBackground = true;
        }

        public override void Load()
        {
            if (HasLoadedInBackground)
            {
                HasLoadedInBackground = false;
                return;
            }

            LoadRace();
        }

        private void LoadRace()
        {
            if (World != null)
            {
                World.Dispose();
            }

            World = new ShipWorld();
            if (Sounds != null)
            {
                Sounds.Release();
            }

            Sounds = new RaceSounds();
            Options.LoadOptions();
            Sounds.ApplyVolumes(Options);
            HasStartedMusic = false;
            HudArt = new RaceHudArt(Content);

            HudMaterialTime = 0f;
            DisposeViews();
            ListView.Add(new RaceView(0, 1, null, new FreeCamera(GraphicsDevice), CreateSceneTarget()));
            ShipDepthDrawer = new ShipSceneDepthDrawer(GraphicsDevice, Content.Load<Effect>(ShipSceneDepthDrawer.DepthShaderPath));
            TrackWaterRenderer = new WaterRenderer(GraphicsDevice);
            TriggerRenderer = new TrackTriggerRenderer(GraphicsDevice);

            if (!string.IsNullOrEmpty(MapPath))
            {
                FileStream FS = new FileStream("Content/Racing/Maps/" + MapPath + ".pem", FileMode.Open, FileAccess.Read);
                BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
                BR.BaseStream.Seek(0, SeekOrigin.Begin);

                ReadMap(BR);

                BR.Close();
                FS.Close();

                LoadScenery();
            }

            if (IsEditor)
            {
                return;
            }

            if (PlayedReplay != null)
            {
                StartReplay();
                return;
            }

            AddRaceBots();
            bool HasRacers = ListLocalPlayer.Count > 0 || ListRaceBot.Count > 0;
            if (Track != null && HasRacers)
            {
                StartRace();
            }
        }

        /// <summary>
        /// Reads the scenery TrackInfo names in place of the one drawn before, or draws none when it names none. The ships collide with the scenery read,
        /// and its water volumes act on them. The map then races on the scenery's track TrackInfo names.
        /// </summary>
        public void LoadScenery()
        {
            if (Scenery != null)
            {
                Effects.Dispose();
                Effects = null;
                Scenery.Dispose();
                Scenery = null;
                DisposeLevelEnvironment();
                ScenerySounds.Stop();
                ScenerySounds = null;
                ParticleSounds = null;
            }

            World.RemoveScenery();
            TrackObjects = null;
            TrackScenery = null;
            ListWaterVolume.Clear();
            ListResetVolume.Clear();

            if (!string.IsNullOrEmpty(TrackInfo.SceneryPath))
            {
                if (SceneryRenderer == null)
                {
                    SceneryRenderer = new SceneryDrawer(GraphicsDevice, Content.Load<Effect>(SceneryShaderPath));
                    SceneryToWorld = GetSceneryToWorld();
                }

                string SceneryFilePath = SceneryFolder + TrackInfo.SceneryPath + SceneryExtension;
                Scenery = new SceneryModel(GraphicsDevice, SceneryFilePath);
                LevelEnvironment = RacingEnvironmentCube.LoadSceneryCube(GraphicsDevice, Content, SceneryFilePath);
                Effects = new RaceEffects(GraphicsDevice, Scenery);
                if (Weapons != null)
                {
                    WeaponEffects = new RaceWeaponEffects(Weapons);
                }
                SceneryCollisionPlacement.AddColliders(World, Scenery, SceneryToWorld);
                World.StartTrackObjectShapes();
                TrackScenery = new RaceTrackScenery(SceneryFilePath);
                ScenerySounds = new RaceScenerySounds(Sounds, TrackScenery.Document);
                ScenerySounds.StartAmbientSounds();
                ParticleSounds = new RaceParticleSounds(Sounds, Scenery, Effects);
                ListWaterVolume.AddRange(TrackScenery.ListWaterVolume);
                ListResetVolume.AddRange(TrackScenery.ListResetVolume);
            }

            LoadTrack();
        }

        /// <summary>
        /// Takes the scenery's track TrackInfo names, with its weapon gates as weapon depots and its repair bays, places what its objects draw and
        /// block the ships with, and builds its racing line. The map has no track when the scenery has fewer, and no racing line while the track has no checkpoint.
        /// </summary>
        public void LoadTrack()
        {
            Layout = null;
            if (TrackObjects != null)
            {
                TrackObjects.Remove();
                TrackObjects = null;
            }

            if (sprTrackPicture != null)
            {
                sprTrackPicture.Dispose();
                sprTrackPicture = null;
            }

            Track = null;
            TrackCheckpointRenderer = null;
            ListWeaponDepot.Clear();
            ListRepairBay.Clear();

            if (TrackScenery == null || TrackInfo.TrackIndex >= TrackScenery.ListLayout.Count)
            {
                return;
            }

            Layout = TrackScenery.ListLayout[TrackInfo.TrackIndex];
            if (Layout.HasMiniMapImage())
            {
                sprTrackPicture = Texture2D.FromStream(GraphicsDevice, new MemoryStream(TrackScenery.Document.ReadImageBytes(Layout.GetMiniMapImage())));
            }

            foreach (RaceTrackObject WeaponGate in Layout.ListWeaponGate)
            {
                ListWeaponDepot.Add(new WeaponDepot(WeaponGate, TrackScenery.WeaponGateClass));
            }

            foreach (RaceTrackObject Bay in Layout.ListRepairBay)
            {
                ListRepairBay.Add(new RepairBay(Bay, TrackScenery.RepairBayClass));
            }

            TrackObjects = new RaceTrackObjectPlacement(Effects, World, SceneryToWorld);
            TrackObjects.Place(TrackScenery, Layout, HasWeaponDepots());

            if (Layout.ListCheckpoint.Count > 0)
            {
                Track = new RacingTrack(Layout, TrackScenery);
                TrackCheckpointRenderer = new CheckpointRenderer(GraphicsDevice, Track.ListCheckpoint);
            }
        }

        /// <summary>
        /// Each ship is lit by the level's lights where it is, as the craft selection and the podium light theirs, and its paint reflects the
        /// map's cube. The scenery holds Unreal's coordinates, which the simulation's are, as (X, Z, Y). A scenery without lighting leaves the
        /// parts' own light.
        /// </summary>
        private void LightShips()
        {
            foreach (Vehicule ReflectingShip in ListVehicule)
            {
                ReflectingShip.SetLevelEnvironment(LevelEnvironment);
            }

            if (Scenery == null || Scenery.Lighting == null)
            {
                return;
            }

            foreach (Vehicule LitShip in ListVehicule)
            {
                System.Numerics.Vector3 ShipLocation = LitShip.Simulation.PhysicsState.Position;
                Vector3 SceneryShipLocation = new Vector3(ShipLocation.X, ShipLocation.Z, ShipLocation.Y);
                LitShip.SetLight(RacingShipLighting.GetShipLight(Scenery.Lighting, SceneryToWorld, SceneryShipLocation));
            }
        }

        /// <summary>
        /// The scenery's glTF axes hold Unreal's coordinates as (X, Z, Y), in Unreal's units, as the Fatal Inertia Explorer writes them. The ship rules
        /// work in Unreal's coordinates (ShipSimulationSpace), so the scenery is taken to the world's axes and units as the ships are.
        /// </summary>
        private static Matrix GetSceneryToWorld()
        {
            Matrix GltfToSimulation = new Matrix(1f, 0f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 0f, 1f);
            Matrix SimulationToWorld = Matrix.Identity;
            SimulationToWorld.Right = ToXna(ShipSimulationSpace.ToWorldAxes(System.Numerics.Vector3.UnitX));
            SimulationToWorld.Up = ToXna(ShipSimulationSpace.ToWorldAxes(System.Numerics.Vector3.UnitY));
            SimulationToWorld.Backward = ToXna(ShipSimulationSpace.ToWorldAxes(System.Numerics.Vector3.UnitZ));
            return GltfToSimulation * SimulationToWorld * Matrix.CreateScale(1f / ShipSimulationSpace.UnitsPerWorldUnit);
        }

        private static Vector3 ToXna(System.Numerics.Vector3 Value)
        {
            return new Vector3(Value.X, Value.Y, Value.Z);
        }

        private static System.Numerics.Vector3 ToNumerics(Vector3 Value)
        {
            return new System.Numerics.Vector3(Value.X, Value.Y, Value.Z);
        }

        private void DisposeLevelEnvironment()
        {
            if (LevelEnvironment != null)
            {
                LevelEnvironment.Dispose();
                LevelEnvironment = null;
            }
        }

        public override void Unload()
        {
            if (Scenery != null)
            {
                Effects.Dispose();
                Effects = null;
                Scenery.Dispose();
                Scenery = null;
                DisposeLevelEnvironment();
            }

            SceneryRenderer = null;
            foreach (Vehicule LoadedShip in ListVehicule)
            {
                LoadedShip.Unload();
            }

            DisposeViews();
            Sounds.Release();
            World.Dispose();
            World = null;

            base.Unload();
        }

        /// <summary>
        /// Puts each bot's vehicle on the start grid, then gives every bot its driver once all of them are in the standings.
        /// The players start behind the bots, and in a vampire race the vampire bot behind everyone. The views then follow their ships.
        /// </summary>
        private void StartRace()
        {
            Standings = new RaceStandings(Track, Layout, TrackInfo, RaceMode, GetNumberOfLaps());
            BotDifficulty = new BotDifficultyConstants(Difficulty, DifficultyBlending);
            List<WeaponDepot> ListRaceWeaponDepot = GetRaceWeaponDepots();
            Weapons = new RaceWeapons(Standings, ListRaceWeaponDepot, World, Difficulty, GetPlayerDistributionHeader(), GetBotDistributionHeader());
            WeaponEffects = new RaceWeaponEffects(Weapons);
            TrackMines = new RaceTrackMines(ListTrackMine, Standings, Weapons, World);
            RepairBays = new RaceRepairBays(ListRepairBay, Standings, World);
            WaterVolumes = new RaceWaterVolumes(ListWaterVolume, Standings, World);
            Resets = new RaceResets(Standings, World, Weapons.Cables);
            ResetVolumes = new RaceResetVolumes(ListResetVolume, Standings, World, Resets);
            End = new RaceEnd(Standings, Difficulty, ListRaceWeaponDepot.Count, Weapons.WeaponSettings.Magnet.MagnetMayhemReloadInterval);
            Wrecks = new RaceWrecks(World);
            KnockOuts = new RaceKnockOuts(Standings, World, Weapons.Cables, End, Wrecks, Weapons.MiniMapBlasts);
            PlayerRaceRecords.LoadRecords();
            PlayerRaceRecord = PlayerRaceRecords.GetRaceRecord(MapPath, RaceMode);
            SplitTimes = new RaceSplitTimes(Standings, PlayerRaceRecord);
            IsNewBestRaceTime = false;
            IsNewBestCombatPoints = false;
            IsShowingResults = false;
            ResultsDelayTime = 0f;
            RequireFocus = true;
            RaceTrackMineRenderer = new TrackMineRenderer(GraphicsDevice);
            List<RacingVehicle> ListBotVehicle = new List<RacingVehicle>();
            List<RaceProgress> ListBotProgress = new List<RaceProgress>();

            for (int B = 0; B < ListRaceBot.Count; ++B)
            {
                RacingCraft BotCraft = new RacingCraft(RacingCraft.GetContentCraftFilePath(ListRaceBot[B].CraftPath));
                RacingVehicle BotVehicle = new RacingVehicle(BotCraft.VehiclePath);
                if (BotEngineLevel < BotVehicle.ListEngine.Count)
                {
                    BotCraft.EngineName = BotVehicle.ListEngine[BotEngineLevel].Name;
                }

                Vehicule BotShip = new Vehicule3D(GraphicsDevice, GetStartPosition(B), BotCraft.Paint, BotVehicle.Model, BotCraft.GetListModelPart(BotVehicle), BotVehicle.Effects);
                BotShip.SoundSettings = BotVehicle.Sounds;
                BotShip.ImpactSettings = BotVehicle.Impacts;
                BotShip.Rotate(GetStartYaw(B), 0f, 0f);
                World.Add(BotShip, BotVehicle, BotCraft);
                BotShip.Load(Content, GraphicsDevice);
                ListVehicule.Add(BotShip);
                ListBotVehicle.Add(BotVehicle);
                ListBotProgress.Add(Standings.AddShip(BotShip, true, ListRaceBot[B].Callsign, BotCraft));
            }

            for (int B = 0; B < ListBotProgress.Count; ++B)
            {
                RaceProgress BotProgress = ListBotProgress[B];
                ActionPanelRacingBot BotDriver = new ActionPanelRacingBot(BotProgress.Ship, Standings, BotProgress, Weapons, Resets, World, ListBotVehicle[B].AIShip,
                    ListRaceBot[B].DriverSkill, ListRaceBot[B].AimingSkill, ListRaceBot[B].Combativeness, GetDesiredRank(B, ListBotVehicle), BotDifficulty, RaceMode == RaceModes.Vampire);
                BotProgress.Ship.ListActionMenuChoice.Add(BotDriver);
            }

            for (int P = 0; P < ListLocalPlayer.Count; ++P)
            {
                AddPlayerShip(ListLocalPlayer[P], ListRaceBot.Count + P);
            }

            GhostRun = null;
            if (RaceMode == RaceModes.TimeAttack && ListLocalPlayer.Count == 1)
            {
                GhostRun = CreateGhostRun();
            }

            if (RaceMode == RaceModes.Vampire)
            {
                ActiveVampireRace = new VampireRace(Standings, Weapons, End);
                AddVampireBotShip(ListVehicule.Count);
                Laps = new RaceLaps(Standings, End, VampireRace.LapPoints);
            }
            else
            {
                Laps = new RaceLaps(Standings, End, 0);
            }

            if (RaceMode == RaceModes.Knockout)
            {
                ActiveKnockoutRace = new KnockoutRace(Standings, End);
            }

            if (HasTrainingRun)
            {
                TutorialTips = new RaceTutorialTips(TrainingRun.GetCurrentTutorial(), Standings, ListLocalPlayer[0].Progress);
                TutorialTipsHud = new RaceTutorialTipsHud(TutorialTips, MenuArt, Options);
            }

            ReplayRecorder = null;
            if (!IsTestRace)
            {
                ReplayRecorder = new RaceReplayRecorder(Standings, Effects, TrackMines, MapPath, RaceMode);
            }

            StartViews();
            Sounds.WatchedShip = ListView[0].WatchedShip;
            List<SceneryPhysicalMaterial> ListSceneryMaterial = World.GetListSceneryMaterial();
            foreach (RaceProgress RacingProgress in Standings.ListRaceProgress)
            {
                ListShipSounds.Add(new ShipSounds(RacingProgress, RacingProgress.Ship.SoundSettings, Sounds, ListSceneryMaterial));
            }

            WeaponSounds = new RaceWeaponSounds(Weapons, TrackMines, Standings, Sounds);
            EventSounds = new RaceEventSounds(Standings, ActiveKnockoutRace, Sounds);
        }

        /// <summary>
        /// Puts every ship of the replay on the start grid with the craft it flew, held by the replay's run, and follows the first with the view.
        /// </summary>
        private void StartReplay()
        {
            List<Vehicule> ListReplayShip = new List<Vehicule>();
            for (int S = 0; S < PlayedReplay.ListShipRecording.Count; ++S)
            {
                RacingCraft ReplayCraft = new RacingCraft(PlayedReplay.ListShipRecording[S].ArrayCraftByte);
                RacingVehicle ReplayVehicle = new RacingVehicle(ReplayCraft.VehiclePath);
                Vehicule ReplayShip = new Vehicule3D(GraphicsDevice, GetStartPosition(S), ReplayCraft.Paint, ReplayVehicle.Model, ReplayCraft.GetListModelPart(ReplayVehicle),
                    ReplayVehicle.Effects);
                ReplayShip.SoundSettings = ReplayVehicle.Sounds;
                ReplayShip.ImpactSettings = ReplayVehicle.Impacts;
                ReplayShip.Rotate(GetStartYaw(S), 0f, 0f);
                World.Add(ReplayShip, ReplayVehicle, ReplayCraft);
                ReplayShip.Load(Content, GraphicsDevice);
                ListVehicule.Add(ReplayShip);
                ListReplayShip.Add(ReplayShip);
            }

            ListReplayMine = new List<RaceTrackMine>();
            foreach (TrackMine PlacedMine in ListTrackMine)
            {
                ListReplayMine.Add(new RaceTrackMine(PlacedMine));
            }

            RaceTrackMineRenderer = new TrackMineRenderer(GraphicsDevice);
            RaceReplayEffectPlayer EffectPlayer = new RaceReplayEffectPlayer(Effects, PlayedReplay.ListEffectTrack);
            ReplayRun = new RaceReplayRun(PlayedReplay, ListReplayShip, ListReplayMine, EffectPlayer, World);
            for (int S = 0; S < ListReplayShip.Count; ++S)
            {
                ListReplayShip[S].ListActionMenuChoice.Add(new ActionPanelRacingReplay(ListReplayShip[S], ReplayRun, S));
            }

            DisposeViews();
            RaceView ReplayView = new RaceView(0, 1, ReplayRun.GetWatchedShip(), new RaceReplayCamera(GraphicsDevice, ReplayRun), CreateSceneTarget());
            Viewport ViewViewport = ReplayView.GetViewport(GraphicsDevice.PresentationParameters);
            ReplayView.Camera.SetAspectRatio(ViewViewport.Width / (float)ViewViewport.Height);
            ListView.Add(ReplayView);
            Sounds.WatchedShip = ReplayView.WatchedShip;
            if (ScenerySounds != null)
            {
                ScenerySounds.StartMusic();
            }
        }

        /// <summary>
        /// The replay's buttons: left and right seek, held they scrub, up and down change the speed, confirm pauses, the left and right buttons follow another
        /// ship, X changes the camera, Y opens the standings, where up and down choose a pilot and confirm follows it, and back closes the standings or leaves
        /// the replay for the menu. Returns whether the replay was left.
        /// </summary>
        private bool UpdateReplayInput(float RealDeltaTime)
        {
            if (InputHelper.InputCancelPressed() || ListPauseInput[0].IsPausePressed())
            {
                if (ReplayRun.IsStandingsOpen)
                {
                    InputHelper.ResetState();
                    ReplayRun.ToggleStandings();
                    return false;
                }

                InputHelper.ResetState();
                MenuSounds.PlaySceneClosed();
                MenuSounds.StartMenuMusic();
                RemoveScreen(this);
                return true;
            }

            if (InputHelper.InputCommand2Pressed())
            {
                ReplayRun.ToggleStandings();
            }
            else if (InputHelper.InputCommand1Pressed())
            {
                ReplayRun.ChangeCameraMode();
            }

            if (InputHelper.InputLButtonPressed())
            {
                ReplayRun.ChangeWatchedShip(-1);
            }
            else if (InputHelper.InputRButtonPressed())
            {
                ReplayRun.ChangeWatchedShip(1);
            }

            if (ReplayRun.IsStandingsOpen)
            {
                if (InputHelper.InputConfirmPressed())
                {
                    ReplayRun.ChooseStandingsSelection();
                }
                else if (InputHelper.InputUpPressed())
                {
                    ReplayRun.MoveStandingsSelection(-1);
                }
                else if (InputHelper.InputDownPressed())
                {
                    ReplayRun.MoveStandingsSelection(1);
                }
            }
            else if (InputHelper.InputConfirmPressed())
            {
                ReplayRun.TogglePause();
            }
            else if (InputHelper.InputUpPressed())
            {
                ReplayRun.ChangeSpeed(1);
            }
            else if (InputHelper.InputDownPressed())
            {
                ReplayRun.ChangeSpeed(-1);
            }

            int ScrubDirection = 0;
            if (InputHelper.InputLeftHold())
            {
                ScrubDirection = -1;
            }
            else if (InputHelper.InputRightHold())
            {
                ScrubDirection = 1;
            }

            ReplayRun.UpdateScrub(ScrubDirection, RealDeltaTime);
            ShowWatchedReplayShip();

            return false;
        }

        /// <summary>
        /// The view and the sounds follow the ship the replay watches.
        /// </summary>
        private void ShowWatchedReplayShip()
        {
            RaceView ReplayView = ListView[0];
            Vehicule WatchedShip = ReplayRun.GetWatchedShip();
            if (ReplayView.WatchedShip != WatchedShip)
            {
                ReplayView.WatchedShip = WatchedShip;
                Sounds.WatchedShip = WatchedShip;
            }
        }

        /// <summary>
        /// The race just raced as a replay, ended where it is now, for the player to keep; null when the race records none.
        /// </summary>
        public RaceReplayRecording GetRecordedReplay()
        {
            if (ReplayRecorder == null)
            {
                return null;
            }

            ReplayRecorder.Stop();

            return ReplayRecorder.Recording;
        }

        /// <summary>
        /// A career or training event's laps, or the track layout's.
        /// </summary>
        private int GetNumberOfLaps()
        {
            if (HasSeriesRun)
            {
                return SeriesRun.GetCurrentEvent().LapCount;
            }

            if (HasTrainingRun)
            {
                return TrainingRun.GetCurrentEvent().LapCount;
            }

            return Layout.NumberOfLaps;
        }

        /// <summary>
        /// The bots come from the career event's roster, or else from the difficulty's, and take the roster's engine for the difficulty blending.
        /// A qualifier races alone the roster's pilot whose craft is the player's vehicle, or its first pilot, and a time attack no bot.
        /// The other races take the roster's pilots in order, as many as fit beside the player in MaxRacerCount, and no more than a training
        /// event's tutorial races.
        /// </summary>
        private void AddRaceBots()
        {
            ListRaceBot.Clear();
            if (RaceMode == RaceModes.TimeAttack)
            {
                return;
            }

            RacingBotRoster RaceRoster = GetBotRoster(new RacingBotRosters());
            BotEngineLevel = RaceRoster.GetEngineLevel(DifficultyBlending);
            if (RaceMode == RaceModes.Qualifier)
            {
                ListRaceBot.Add(GetQualifierPilot(RaceRoster));
                return;
            }

            int MaxBotCount = MaxRacerCount - ListLocalPlayer.Count;

            if (HasTrainingRun)
            {
                MaxBotCount = Math.Min(MaxBotCount, TrainingRun.GetCurrentTutorial().BotCount);
            }

            for (int B = 0; B < RaceRoster.ListPilot.Count && B < MaxBotCount; ++B)
            {
                ListRaceBot.Add(RaceRoster.ListPilot[B]);
            }
        }

        private RacingBotRoster GetBotRoster(RacingBotRosters BotRosters)
        {
            if (HasSeriesRun && SeriesRun.GetCurrentEvent().HasBotRoster())
            {
                return BotRosters.DicRosterByName[SeriesRun.GetCurrentEvent().BotRosterName];
            }

            return BotRosters.DicRosterByDifficulty[Difficulty];
        }

        private RacingBotRosterPilot GetQualifierPilot(RacingBotRoster RaceRoster)
        {
            if (ListLocalPlayer.Count == 0)
            {
                return RaceRoster.ListPilot[0];
            }

            foreach (RacingBotRosterPilot RosterPilot in RaceRoster.ListPilot)
            {
                RacingCraft PilotCraft = new RacingCraft(RacingCraft.GetContentCraftFilePath(RosterPilot.CraftPath));
                if (PilotCraft.VehiclePath == ListLocalPlayer[0].Craft.VehiclePath)
                {
                    return RosterPilot;
                }
            }

            return RaceRoster.ListPilot[0];
        }

        /// <summary>
        /// A training event's tutorial chooses whether the map's weapon depots are placed. A magnet race and a time attack leave them out.
        /// </summary>
        private bool HasWeaponDepots()
        {
            if (HasTrainingRun)
            {
                return TrainingRun.GetCurrentTutorial().HasWeaponDepots;
            }

            return RaceMode != RaceModes.Magnet && RaceMode != RaceModes.TimeAttack;
        }

        private List<WeaponDepot> GetRaceWeaponDepots()
        {
            if (!HasWeaponDepots())
            {
                return new List<WeaponDepot>();
            }

            return ListWeaponDepot;
        }

        /// <summary>
        /// A training event's tutorial may name the distribution the player's weapons are drawn from; the other races use the race mode's.
        /// </summary>
        private string GetPlayerDistributionHeader()
        {
            if (HasTrainingRun && TrainingRun.GetCurrentTutorial().HasCustomDistributions())
            {
                return TrainingRun.GetCurrentTutorial().PlayerDistributionHeader;
            }

            return WeaponDistribution.GetRankHeader(RaceMode);
        }

        private string GetBotDistributionHeader()
        {
            if (HasTrainingRun && TrainingRun.GetCurrentTutorial().HasCustomDistributions())
            {
                return TrainingRun.GetCurrentTutorial().BotDistributionHeader;
            }

            return WeaponDistribution.GetRankHeader(RaceMode);
        }

        /// <summary>
        /// The map's best race, when there is one, flies again from the start line as a ship that nothing touches.
        /// </summary>
        private RaceGhostRun CreateGhostRun()
        {
            RaceProgress PlayerProgress = ListLocalPlayer[0].Progress;
            if (!RaceGhostRecording.HasGhostFile(MapPath))
            {
                return new RaceGhostRun(MapPath, Standings, PlayerProgress, World);
            }

            RaceGhostRecording BestRecording = RaceGhostRecording.LoadFile(MapPath);
            RacingCraft GhostCraft = new RacingCraft(BestRecording.ArrayCraftByte);
            RacingVehicle GhostVehicle = new RacingVehicle(GhostCraft.VehiclePath);
            Vehicule GhostShip = new Vehicule3D(GraphicsDevice, GetStartPosition(0), GhostCraft.Paint, GhostVehicle.Model, GhostCraft.GetListModelPart(GhostVehicle), GhostVehicle.Effects);
            GhostShip.SoundSettings = GhostVehicle.Sounds;
            GhostShip.ImpactSettings = GhostVehicle.Impacts;
            GhostShip.Rotate(GetStartYaw(0), 0f, 0f);
            World.Add(GhostShip, GhostVehicle, GhostCraft);
            GhostShip.Load(Content, GraphicsDevice);
            GhostShip.ListActionMenuChoice.Add(new ActionPanelRacingGhost(GhostShip));
            ListVehicule.Add(GhostShip);

            return new RaceGhostRun(MapPath, Standings, PlayerProgress, World, BestRecording, GhostShip);
        }

        private void AddPlayerShip(RaceLocalPlayer LocalPlayer, int GridIndex)
        {
            RacingCraft PlayerCraft = LocalPlayer.Craft;
            LocalPlayer.Vehicle = new RacingVehicle(PlayerCraft.VehiclePath);
            Vehicule PlayerShip = new Vehicule3D(GraphicsDevice, GetStartPosition(GridIndex), PlayerCraft.Paint, LocalPlayer.Vehicle.Model, PlayerCraft.GetListModelPart(LocalPlayer.Vehicle),
                LocalPlayer.Vehicle.Effects);
            PlayerShip.SoundSettings = LocalPlayer.Vehicle.Sounds;
            PlayerShip.ImpactSettings = LocalPlayer.Vehicle.Impacts;
            PlayerShip.Rotate(GetStartYaw(GridIndex), 0f, 0f);
            World.Add(PlayerShip, LocalPlayer.Vehicle, PlayerCraft);
            PlayerShip.Load(Content, GraphicsDevice);
            ListVehicule.Add(PlayerShip);
            LocalPlayer.Progress = Standings.AddShip(PlayerShip, false, LocalPlayer.PilotName, PlayerCraft);
            PlayerShip.ListActionMenuChoice.Add(new ActionPanelPlayerAction(PlayerShip, Resets, Options, LocalPlayer.Input));
        }

        /// <summary>
        /// A player's ship that finished without being knocked out keeps flying, driven by a bot of full skill, aim and combativeness.
        /// </summary>
        private void TakeOverPlayerShip(RaceLocalPlayer LocalPlayer)
        {
            RaceProgress PlayerProgress = LocalPlayer.Progress;
            ActionPanelRacingBot TakeOverDriver = new ActionPanelRacingBot(PlayerProgress.Ship, Standings, PlayerProgress, Weapons, Resets, World, LocalPlayer.Vehicle.AIShip, 1f, 1f, 1f, 1,
                BotDifficulty, RaceMode == RaceModes.Vampire);
            PlayerProgress.Ship.ListActionMenuChoice.Add(TakeOverDriver);
            LocalPlayer.IsShipTakenOver = true;
        }

        private RacingSceneTarget CreateSceneTarget()
        {
            return new RacingSceneTarget(GraphicsDevice, Content.Load<Effect>(SceneDisplayShaderPath), RacingScreenMaterials.Load(GraphicsDevice, Content));
        }

        private void DisposeViews()
        {
            foreach (RaceView DisposedView in ListView)
            {
                DisposedView.SceneTarget.Dispose();
            }

            ListView.Clear();
        }

        /// <summary>
        /// One view per local player, following the player's ship, or without a player one following the first bot.
        /// Each camera keeps the field of view's height whatever the view's shape, as the original's FindNewFOV widens it with the view.
        /// </summary>
        private void StartViews()
        {
            DisposeViews();
            if (ListLocalPlayer.Count == 0)
            {
                AddRaceView(0, 1, ListVehicule[0]);
            }

            for (int P = 0; P < ListLocalPlayer.Count; ++P)
            {
                AddRaceView(P, ListLocalPlayer.Count, ListLocalPlayer[P].Progress.Ship);
            }
        }

        private void AddRaceView(int ViewIndex, int ViewCount, Vehicule WatchedShip)
        {
            RaceView NewView = new RaceView(ViewIndex, ViewCount, WatchedShip, new ChaseCamera(GraphicsDevice, WatchedShip), CreateSceneTarget());
            Viewport ViewViewport = NewView.GetViewport(GraphicsDevice.PresentationParameters);
            NewView.Camera.SetAspectRatio(ViewViewport.Width / (float)ViewViewport.Height);
            NewView.ScreenEffects = new RaceScreenEffects(NewView.SceneTarget.ScreenMaterials, Weapons, ActiveKnockoutRace);
            NewView.Hud = new RaceViewHud(NewView, Standings, Weapons, HudArt, Options, RaceMode, TrackScenery, Layout, sprTrackPicture, ActiveVampireRace, ActiveKnockoutRace);
            ListView.Add(NewView);
        }

        /// <summary>
        /// The vampire bot aims for first place, to catch the leader. It has full skill, aim and combativeness.
        /// </summary>
        private void AddVampireBotShip(int GridIndex)
        {
            RacingCraft VampireCraft = new RacingCraft(RacingCraft.GetContentCraftFilePath(VampireCraftPath));
            RacingVehicle VampireVehicle = new RacingVehicle(VampireCraft.VehiclePath);
            Vehicule VampireShip = new Vehicule3D(GraphicsDevice, GetStartPosition(GridIndex), VampireCraft.Paint, VampireVehicle.Model, VampireCraft.GetListModelPart(VampireVehicle),
                VampireVehicle.Effects);
            VampireShip.SoundSettings = VampireVehicle.Sounds;
            VampireShip.ImpactSettings = VampireVehicle.Impacts;
            VampireShip.Rotate(GetStartYaw(GridIndex), 0f, 0f);
            World.Add(VampireShip, VampireVehicle, VampireCraft);
            VampireShip.Load(Content, GraphicsDevice);
            ListVehicule.Add(VampireShip);

            RaceProgress VampireProgress = Standings.AddShip(VampireShip, true, VampirePilotName, VampireCraft);
            RacingBot VampireBot = new RacingBot(VampireShip, Standings, VampireProgress, Weapons, Resets, World, VampireVehicle.AIShip, 1f, 1f, 1f, 1, BotDifficulty, true);
            VampireShip.ListActionMenuChoice.Add(new ActionPanelVampireBot(VampireShip, VampireBot, ActiveVampireRace));
            ActiveVampireRace.AddVampireBot(VampireShip);
        }

        /// <summary>
        /// The ships start at the track's player starts, in their order, in world units.
        /// </summary>
        private Vector3 GetStartPosition(int GridIndex)
        {
            System.Numerics.Vector3 WorldPosition = ShipSimulationSpace.ToWorldUnits(Layout.ListPlayerStart[GridIndex].Location);

            return new Vector3(WorldPosition.X, WorldPosition.Y, WorldPosition.Z);
        }

        /// <summary>
        /// The yaw that turns a ship to face the way its player start faces. A ship with no rotation faces the world's -Z.
        /// </summary>
        private float GetStartYaw(int GridIndex)
        {
            System.Numerics.Vector3 WorldForward = ShipSimulationSpace.ToWorldAxes(Layout.ListPlayerStart[GridIndex].GetYawDirection());

            return MathF.Atan2(-WorldForward.X, -WorldForward.Z);
        }

        /// <summary>
        /// Bots aim for places in order of driver skill, best first. Equal skills keep the list order.
        /// </summary>
        private int GetDesiredRank(int BotIndex, List<RacingVehicle> ListBotVehicle)
        {
            float RankingSkill = GetRankingSkill(BotIndex, ListBotVehicle);
            int DesiredRank = 1;

            for (int B = 0; B < ListRaceBot.Count; ++B)
            {
                float OtherRankingSkill = GetRankingSkill(B, ListBotVehicle);
                if (OtherRankingSkill > RankingSkill || (OtherRankingSkill == RankingSkill && B < BotIndex))
                {
                    ++DesiredRank;
                }
            }

            return DesiredRank;
        }

        /// <summary>
        /// In a velocity race, the ship's offset is added to the driver skill.
        /// </summary>
        private float GetRankingSkill(int BotIndex, List<RacingVehicle> ListBotVehicle)
        {
            float RankingSkill = ListRaceBot[BotIndex].DriverSkill;
            if (RaceMode == RaceModes.Velocity)
            {
                RankingSkill += ListBotVehicle[BotIndex].AIShip.VelocityRankingSkillOffset;
            }

            return RankingSkill;
        }

        public void Save()
        {
            FileStream FS = new FileStream("Content/Racing/Maps/" + MapPath + ".pem", FileMode.Create);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            WriteMap(BW);

            BW.Flush();
            BW.Close();
            FS.Close();

            if (TrackScenery != null)
            {
                TrackScenery.Save();
            }
        }

        private void WriteMap(BinaryWriter BW)
        {
            BW.Write(ListCollisionBox.Count);
            for (int C = 0; C < ListCollisionBox.Count; ++C)
            {
                ListCollisionBox[C].Save(BW);
            }

            TrackInfo.Save(BW);

            BW.Write(ListTrackMine.Count);
            foreach (TrackMine SavedTrackMine in ListTrackMine)
            {
                SavedTrackMine.SaveMine(BW);
            }
        }

        /// <summary>
        /// Reads the collision boxes, the settings and the mines WriteMap wrote, in place of the map's.
        /// </summary>
        private void ReadMap(BinaryReader BR)
        {
            ListCollisionBox.Clear();
            ListTrackMine.Clear();

            int ListCollisionBoxCount = BR.ReadInt32();
            for (int C = 0; C < ListCollisionBoxCount; ++C)
            {
                ListCollisionBox.Add(CollisionBox.Load(BR, GraphicsDevice, ListView[0].Camera.Projection));
            }

            PlaceCollisionBoxes(null);
            TrackInfo = new RacingTrackInfo(BR);

            int ListTrackMineCount = BR.ReadInt32();
            for (int M = 0; M < ListTrackMineCount; ++M)
            {
                ListTrackMine.Add(new TrackMine(BR, GraphicsDevice, ListView[0].Camera.Projection));
            }
        }

        /// <summary>
        /// Everything the editor changes in the map as bytes, for its undo: what the map's file holds, and the scenery's tracks.
        /// </summary>
        public byte[] CreateSnapshot()
        {
            MemoryStream SnapshotStream = new MemoryStream();
            BinaryWriter BW = new BinaryWriter(SnapshotStream, Encoding.UTF8);
            WriteMap(BW);
            if (TrackScenery != null)
            {
                BW.Write(TrackScenery.GetTracksText());
            }

            BW.Close();

            return SnapshotStream.ToArray();
        }

        /// <summary>
        /// Puts the map back as it was when CreateSnapshot gave the snapshot, on the scenery it has kept since.
        /// </summary>
        public void RestoreSnapshot(byte[] ArraySnapshotByte)
        {
            BinaryReader BR = new BinaryReader(new MemoryStream(ArraySnapshotByte), Encoding.UTF8);
            ReadMap(BR);
            if (TrackScenery != null)
            {
                TrackScenery.RestoreTracks(BR.ReadString());
            }

            BR.Close();
            LoadTrack();
        }
        
        public static VertexPositionNormalTexture[] CreateCube()
        {
            Vector2 Texcoords = new Vector2(0f, 0f);
            Vector3[] face = new Vector3[4];

            //FrontTopLeft
            face[0] = new Vector3(1f, 1f, 0.0f);
            //FrontBottomLeft
            face[1] = new Vector3(-1f, -1f, 0.0f);
            //FrontTopRight
            face[2] = new Vector3(-1f, 1f, 0.0f);
            //FrontBottomRight
            face[3] = new Vector3(-1f, -1f, 0.0f);

            Matrix RotZ180 = Matrix.CreateRotationZ(
                               -(float)Math.PI);

            VertexPositionNormalTexture[] vertexes = new VertexPositionNormalTexture[36];
            
            //front face
            for (int i = 0; i <= 2; i++)
            {
                vertexes[i] =
                  new VertexPositionNormalTexture(
                       face[i] + Vector3.UnitZ,
                             Vector3.UnitZ, Texcoords);

                vertexes[i + 3] =
                  new VertexPositionNormalTexture(
                       Vector3.Transform(face[i], RotZ180) + Vector3.UnitZ,
                             Vector3.UnitZ, Texcoords);
            }

            Matrix RotY180 = Matrix.CreateRotationY(
                               -(float)Math.PI);

            //Back face
            for (int i = 0; i <= 2; i++)
            {
                vertexes[i + 6] =
                   new VertexPositionNormalTexture(
                        Vector3.Transform(vertexes[i].Position, RotY180),
                            -Vector3.UnitZ, Texcoords);

                vertexes[i + 6 + 3] =
                   new VertexPositionNormalTexture(
                        Vector3.Transform(vertexes[i + 3].Position, RotY180),
                            -Vector3.UnitZ, Texcoords);
            }
            //left face
            Matrix RotY90 = Matrix.CreateRotationY(
                               -(float)Math.PI / 2f);

            Matrix RotY270 = Matrix.CreateRotationY(
                               (float)Math.PI / 2f);

            for (int i = 0; i <= 2; i++)
            {
                vertexes[i + 12] =
                   new VertexPositionNormalTexture(
                        Vector3.Transform(vertexes[i].Position, RotY90),
                            -Vector3.UnitX, Texcoords);

                vertexes[i + 12 + 3] =
                   new VertexPositionNormalTexture(
                        Vector3.Transform(vertexes[i + 3].Position, RotY90),
                            -Vector3.UnitX, Texcoords);
            }

            //Right face
            for (int i = 0; i <= 2; i++)
            {
                vertexes[i + 18] =
                   new VertexPositionNormalTexture(
                        Vector3.Transform(vertexes[i].Position, RotY270),
                            Vector3.UnitX, Texcoords);

                vertexes[i + 18 + 3] =
                   new VertexPositionNormalTexture(
                        Vector3.Transform(vertexes[i + 3].Position, RotY270),
                            Vector3.UnitX, Texcoords);
            }

            //Top face
            Matrix RotX90 = Matrix.CreateRotationX(
                                -(float)Math.PI / 2f);
            Matrix RotX270 = Matrix.CreateRotationX(
                                (float)Math.PI / 2f);

            for (int i = 0; i <= 2; i++)
            {
                vertexes[i + 24] =
                   new VertexPositionNormalTexture(
                        Vector3.Transform(vertexes[i].Position, RotX90),
                            -Vector3.UnitY, Texcoords);

                vertexes[i + 24 + 3] =
                   new VertexPositionNormalTexture(
                        Vector3.Transform(vertexes[i + 3].Position, RotX90),
                            -Vector3.UnitY, Texcoords);
            }

            //Bottom face
            for (int i = 0; i <= 2; i++)
            {
                vertexes[i + 30] =
                   new VertexPositionNormalTexture(
                        Vector3.Transform(vertexes[i].Position, RotX270),
                            Vector3.UnitY, Texcoords);

                vertexes[i + 30 + 3] =
                   new VertexPositionNormalTexture(
                        Vector3.Transform(vertexes[i + 3].Position, RotX270),
                            Vector3.UnitY, Texcoords);
            }

            return vertexes;
        }

        public Object3D GetCollisionBox(int Index)
        {
            return ListCollisionBox[Index];
        }

        public CollisionBox GetCollisionBoxUnderMouse(int MouseX, int MouseY, Viewport ActiveViewport, Matrix View, Matrix Projection)
        {
            foreach (CollisionBox ActiveCollisionBox in ListCollisionBox)
            {
                bool ActiveCollisionBoxSelected = ActiveCollisionBox.CollideWithMouse(MouseX, MouseY, ActiveViewport, View, Projection, Matrix.Identity);
                if (ActiveCollisionBoxSelected)
                    return ActiveCollisionBox;
            }

            return null;
        }

        public int GetCollisionBoxCount()
        {
            return ListCollisionBox.Count;
        }

        public CollisionBox CreateCollisionBox()
        {
            CollisionBox NewCollisionBox = new CollisionBox(GraphicsDevice, ListView[0].Camera.Projection);
            ListCollisionBox.Add(NewCollisionBox);

            return NewCollisionBox;
        }

        public void RemoveCollisionBox(int Index)
        {
            ListCollisionBox.RemoveAt(Index);
        }

        /// <summary>
        /// Puts the collision boxes back in the world where the editor left them, except the moving object when it is one of them, so that it does not stand on itself.
        /// </summary>
        public void PlaceCollisionBoxes(Object3D MovingObject)
        {
            World.RemoveTrackBoxes();
            foreach (Object3D PlacedBox in ListCollisionBox)
            {
                if (PlacedBox != MovingObject)
                {
                    World.AddTrack(PlacedBox);
                }
            }
        }

        /// <summary>
        /// Whether the ray, whose direction is normalized, meets the ground the map's objects stand on within the distance, and where. All are in the world's axes and units.
        /// </summary>
        public bool CastGroundRay(Vector3 Origin, Vector3 Direction, float MaximumDistance, out Vector3 GroundPosition)
        {
            System.Numerics.Vector3 HitPosition;
            System.Numerics.Vector3 RayOrigin = new System.Numerics.Vector3(Origin.X, Origin.Y, Origin.Z);
            System.Numerics.Vector3 RayDirection = new System.Numerics.Vector3(Direction.X, Direction.Y, Direction.Z);
            bool HasHit = World.CastMapGroundRay(RayOrigin, RayDirection, MaximumDistance, out HitPosition);
            GroundPosition = ToXna(HitPosition);

            return HasHit;
        }

        /// <summary>
        /// Gives the collision boxes and the mines the projection of the editor's camera.
        /// </summary>
        public void SetProjection(Matrix Projection)
        {
            foreach (Object3D ActiveCollisionBox in ListCollisionBox)
            {
                ActiveCollisionBox.SetProjection(Projection);
            }

            foreach (TrackMine PlacedMine in ListTrackMine)
            {
                PlacedMine.SetProjection(Projection);
            }
        }

        public int GetTrackMineCount()
        {
            return ListTrackMine.Count;
        }

        public TrackMine GetTrackMine(int Index)
        {
            return ListTrackMine[Index];
        }

        public TrackMine GetTrackMineUnderMouse(int MouseX, int MouseY, Viewport ActiveViewport, Matrix View, Matrix Projection)
        {
            foreach (TrackMine PlacedMine in ListTrackMine)
            {
                if (PlacedMine.CollideWithMouse(MouseX, MouseY, ActiveViewport, View, Projection, Matrix.Identity))
                {
                    return PlacedMine;
                }
            }

            return null;
        }

        public TrackMine CreateTrackMine()
        {
            TrackMine NewTrackMine = new TrackMine(GraphicsDevice, ListView[0].Camera.Projection);
            ListTrackMine.Add(NewTrackMine);

            return NewTrackMine;
        }

        public void RemoveTrackMine(int Index)
        {
            ListTrackMine.RemoveAt(Index);
        }

        /// <summary>
        /// The race advances by the frame time scaled by the world's time dilation, which time lapses lower. A local player's pause input opens
        /// the pause menu until the race is over or its results show, and the race stops underneath it.
        /// The ships' simulation reads the camera where the last frame left it; the cameras follow their ships once the world has stepped,
        /// as Unreal places its view after the physics, so the view shows the ships where they are drawn.
        /// </summary>
        public override void Update(GameTime gameTime)
        {
            foreach (RacingPlayerInput PauseInput in ListPauseInput)
            {
                PauseInput.Update();
            }

            if (ReplayRun != null && UpdateReplayInput((float)gameTime.ElapsedGameTime.TotalSeconds))
            {
                return;
            }

            if (End != null && !End.IsRaceOver && !IsShowingResults)
            {
                for (int I = 0; I < ListPauseInput.Count; ++I)
                {
                    if (ListPauseInput[I].IsPausePressed())
                    {
                        PausingInputIndex = I;
                        PushScreen(new RacingPauseScreen(this, Sounds, RaceMode, Options));
                        return;
                    }
                }
            }

            float WorldTimeDilation = 1f;
            if (Weapons != null)
            {
                WorldTimeDilation = Weapons.TimeDilators.WorldTimeDilation;
            }

            if (TutorialTips != null)
            {
                WorldTimeDilation *= TutorialTips.GetWorldTimeDilation();
            }

            GameTime RaceGameTime = new GameTime(gameTime.TotalGameTime, TimeSpan.FromTicks((long)(gameTime.ElapsedGameTime.Ticks * (double)WorldTimeDilation)));
            float DeltaTime = (float)RaceGameTime.ElapsedGameTime.TotalSeconds;
            HudMaterialTime += DeltaTime;

            foreach (RaceView ActiveView in ListView)
            {
                if (ActiveView.WatchedShip != null)
                {
                    ActiveView.WatchedShip.Simulation.CameraLocation = GetSimulationCameraLocation(ActiveView);
                }
            }

            if (World != null)
            {
                World.ListViewLocation.Clear();
                foreach (RaceView ActiveView in ListView)
                {
                    World.ListViewLocation.Add(GetSimulationCameraLocation(ActiveView));
                }
            }

            if (SceneryRenderer != null)
            {
                float ParticleDeltaTime = DeltaTime;
                if (ReplayRun != null)
                {
                    ParticleDeltaTime = ReplayRun.GetEffectDeltaTime(DeltaTime);
                }

                SceneryRenderer.AdvanceTime(DeltaTime);
                Scenery.TickParticles(ParticleDeltaTime);
            }

            if (Standings != null)
            {
                Standings.Countdown.Update(DeltaTime);
                Standings.Update();
                SplitTimes.Update(DeltaTime);
                Laps.Update(DeltaTime);
                foreach (RaceView ActiveView in ListView)
                {
                    ActiveView.Hud.UpdateProgress(DeltaTime);
                }
            }

            if (ActiveKnockoutRace != null)
            {
                ActiveKnockoutRace.Update();
                foreach (RaceView ActiveView in ListView)
                {
                    ActiveView.Hud.UpdateKnockoutRace(DeltaTime);
                }
            }

            for (int V = ListVehicule.Count - 1; V >= 0; --V)
            {
                ListVehicule[V].Update(RaceGameTime);
            }

            if (Weapons != null)
            {
                Weapons.Update(DeltaTime);
                TrackMines.Update(DeltaTime);
                RepairBays.Update();
                WaterVolumes.Update(DeltaTime);
                ResetVolumes.Update();
            }

            float TutorialTimeDilatorOpacity = 0f;
            if (TutorialTips != null)
            {
                TutorialTips.Update((float)gameTime.ElapsedGameTime.TotalSeconds, DeltaTime);
                TutorialTimeDilatorOpacity = 1f - TutorialTips.GetWorldTimeDilation();
            }

            if (Standings != null)
            {
                foreach (RaceView ActiveView in ListView)
                {
                    ActiveView.Hud.UpdateNames(DeltaTime);
                    ActiveView.ScreenEffects.Update(DeltaTime, Standings.GetRaceProgress(ActiveView.WatchedShip), GetSimulationCameraLocation(ActiveView), TutorialTimeDilatorOpacity);
                    ActiveView.SceneTarget.ScreenMaterials.SetTime(HudMaterialTime);
                }
            }

            if (Resets != null)
            {
                Resets.Update(DeltaTime);
            }

            if (KnockOuts != null)
            {
                KnockOuts.Update(DeltaTime);
            }

            if (ActiveVampireRace != null && Standings.Countdown.IsRacing())
            {
                ActiveVampireRace.Update(DeltaTime);
                foreach (RaceView ActiveView in ListView)
                {
                    ActiveView.Hud.UpdateVampireRace(DeltaTime);
                }
            }

            if (End != null)
            {
                UpdateRaceEnd(DeltaTime);
            }

            if (GhostRun != null)
            {
                GhostRun.Update();
            }

            if (ReplayRecorder != null)
            {
                ReplayRecorder.Update((float)gameTime.ElapsedGameTime.TotalSeconds, End.IsRaceOver);
            }

            if (ReplayRun != null)
            {
                ReplayRun.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            }


            if (World != null)
            {
                World.WorldTimeDilation = WorldTimeDilation;
                World.Step(DeltaTime);
            }

            foreach (RaceView ActiveView in ListView)
            {
                ActiveView.Camera.Update(RaceGameTime);
            }

            if (Effects != null)
            {
                if (ReplayRun == null)
                {
                    for (int V = ListVehicule.Count - 1; V >= 0; --V)
                    {
                        ListVehicule[V].UpdateEffects(Effects, DeltaTime);
                    }
                }

                if (WeaponEffects != null)
                {
                    WeaponEffects.Update(Effects, DeltaTime);
                }

                if (Wrecks != null)
                {
                    Wrecks.UpdateEffects(Effects, DeltaTime);
                }

                Effects.Update();
            }

            UpdateSounds((float)gameTime.ElapsedGameTime.TotalSeconds, DeltaTime);
        }

        private static System.Numerics.Vector3 GetSimulationCameraLocation(RaceView ActiveView)
        {
            return ShipSimulationSpace.ToSimulationUnits(ToNumerics(ActiveView.Camera.CameraPosition3D));
        }

        /// <summary>
        /// The sounds are heard from the first view's camera and advance in real time; the race's sounds follow the race's own time.
        /// The scenery's music starts with the race and fades out once every player has finished. The particle systems play their emitters' sounds.
        /// </summary>
        private void UpdateSounds(float RealDeltaTime, float DeltaTime)
        {
            Camera3D ListenerCamera = ListView[0].Camera;
            Sounds.UpdateListener(ToXna(GetSimulationCameraLocation(ListView[0])), ToXna(ShipSimulationSpace.ToSimulationAxes(ToNumerics(ListenerCamera.Right))), RealDeltaTime);
            if (ParticleSounds != null)
            {
                ParticleSounds.Update();
            }

            if (Standings != null)
            {
                foreach (ShipSounds ActiveShipSounds in ListShipSounds)
                {
                    ActiveShipSounds.Update(IsDrivenByLocalPlayer(ActiveShipSounds.ShipProgress));
                }

                WeaponSounds.Update(Sounds, DeltaTime);
                EventSounds.Update(DeltaTime, Standings.GetRaceProgress(ListView[0].WatchedShip), ListView[0].ScreenEffects.KnockoutWarningOpacity, Sounds);
                if (!HasStartedMusic && Standings.Countdown.IsRacing() && ScenerySounds != null)
                {
                    HasStartedMusic = true;
                    ScenerySounds.StartMusic();
                }

                if (End.HaveAllPlayersFinished && ScenerySounds != null)
                {
                    Sounds.EndRaceForPlayers(ScenerySounds.GetMusicCue());
                }
            }

            Sounds.Update(RealDeltaTime);
        }

        /// <summary>
        /// A local player's ship, until the bot that takes it over at the finish drives it.
        /// </summary>
        private bool IsDrivenByLocalPlayer(RaceProgress ShipProgress)
        {
            foreach (RaceLocalPlayer LocalPlayer in ListLocalPlayer)
            {
                if (LocalPlayer.Progress == ShipProgress && !LocalPlayer.IsShipTakenOver)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The HUD of every view follows the player's options again, after the pause menu's options changed them.
        /// </summary>
        public void ApplyHudOptions()
        {
            foreach (RaceView ActiveView in ListView)
            {
                ActiveView.Hud.ApplyOptions();
            }
        }

        /// <summary>
        /// The pause menu can forfeit the race of the player who paused while that player still races it: started, neither finished nor knocked out.
        /// </summary>
        public bool CanForfeit()
        {
            return PausingInputIndex < ListLocalPlayer.Count && Standings.Countdown.IsRacing() && ListLocalPlayer[PausingInputIndex].IsRacing();
        }

        /// <summary>
        /// The player who paused gives up the race: the forfeit sound plays and the ship explodes, which knocks it out of the race for good.
        /// </summary>
        public void ForfeitPlayerRace()
        {
            RaceProgress PlayerProgress = ListLocalPlayer[PausingInputIndex].Progress;
            Sounds.PlayToPlayer(Sounds.Settings.ForfeitSound);
            PlayerProgress.HasForfeited = true;
            PlayerProgress.Ship.Simulation.Damage.Forfeit();
        }

        /// <summary>
        /// Once every player has finished, the race ends, the vampire or knockout race's way in those races.
        /// A local player's ship that finishes without being knocked out is taken over by a bot. A player racing alone opens the end message once the
        /// race has ended, finished, knocked out or forfeited, the first of the result scenes, as the original opens Fatal_UI_EndMessage; in a split
        /// screen, each player's end message and lap times show in that player's view.
        /// Without a player, the race standings open DelayBeforeResultsScreen seconds after the race ends, the original's m_fDelayBeforeResultsScreen.
        /// The race keeps updating under its result scenes.
        /// </summary>
        private void UpdateRaceEnd(float DeltaTime)
        {
            if (ListLocalPlayer.Count == 1)
            {
                UpdateSoloPlayerEnd();
            }
            else if (ListLocalPlayer.Count > 1)
            {
                UpdateSplitScreenPlayersEnd(DeltaTime);
            }

            if (End.HaveAllPlayersFinished && !End.IsRaceOver)
            {
                if (ActiveVampireRace != null)
                {
                    ActiveVampireRace.EndRace();
                }
                else if (ActiveKnockoutRace != null)
                {
                    ActiveKnockoutRace.EndRace();
                }
                else
                {
                    End.EndRace();
                }
            }

            if (ListLocalPlayer.Count == 0 && End.IsRaceOver && !IsShowingResults)
            {
                ResultsDelayTime += DeltaTime;
                if (ResultsDelayTime >= DelayBeforeResultsScreen)
                {
                    OpenResults();
                    PushScreen(new RacingRaceStandingsScreen(new RacingRaceResults(this, Standings, new List<RaceProgress>(), MenuSounds, false, false)));
                }
            }
        }

        /// <summary>
        /// A player racing alone keeps the race's records, whose new bests are found before they are kept, for the record pop-ups.
        /// A player the vampire converted has not finished the race: its time is no record.
        /// </summary>
        private void UpdateSoloPlayerEnd()
        {
            RaceLocalPlayer SoloPlayer = ListLocalPlayer[0];
            RaceProgress PlayerProgress = SoloPlayer.Progress;
            if (IsShowingResults || !PlayerProgress.IsFinished)
            {
                return;
            }

            if (!PlayerProgress.IsKnockedOut)
            {
                if (!PlayerProgress.Ship.IsVampire)
                {
                    KeepPlayerRecords(PlayerProgress);
                }

                TakeOverPlayerShip(SoloPlayer);
            }

            RacingRaceResults Results = new RacingRaceResults(this, Standings, GetListLocalPlayerProgress(), MenuSounds, IsNewBestRaceTime, IsNewBestCombatPoints);
            OpenResults();
            PushScreen(new RacingRaceEndMessageScreen(Results));
        }

        /// <summary>
        /// Each split screen player whose race ended sees its end message, then its lap times, in its view, as the original opens Fatal_UI_EndMessage
        /// and Fatal_UI_LapTimes_Splitscreen for their owner; no records are kept. Once the race is over, the confirm of a player reading its lap
        /// times opens the race standings over the whole screen, as the scene opens Fatal_UI_RaceStandingsSingle once m_bEventFinished is set.
        /// </summary>
        private void UpdateSplitScreenPlayersEnd(float DeltaTime)
        {
            if (IsShowingResults)
            {
                return;
            }

            foreach (RaceLocalPlayer LocalPlayer in ListLocalPlayer)
            {
                RaceProgress PlayerProgress = LocalPlayer.Progress;
                if (!PlayerProgress.IsFinished)
                {
                    continue;
                }

                if (!PlayerProgress.IsKnockedOut && !LocalPlayer.IsShipTakenOver)
                {
                    TakeOverPlayerShip(LocalPlayer);
                }

                if (LocalPlayer.SplitScreenResults == null)
                {
                    LocalPlayer.SplitScreenResults = new RacingSplitScreenResults(PlayerProgress);
                }

                LocalPlayer.SplitScreenResults.Update(DeltaTime);
                if (End.IsRaceOver && LocalPlayer.SplitScreenResults.IsShowingLapTimes() && LocalPlayer.Input.IsConfirmPressed())
                {
                    InputHelper.ResetState();
                    MenuSounds.PlaySceneOpened();
                    OpenResults();
                    PushScreen(new RacingRaceStandingsScreen(new RacingRaceResults(this, Standings, GetListLocalPlayerProgress(), MenuSounds, false, false)));
                    return;
                }
            }
        }

        private List<RaceProgress> GetListLocalPlayerProgress()
        {
            List<RaceProgress> ListLocalPlayerProgress = new List<RaceProgress>();
            foreach (RaceLocalPlayer LocalPlayer in ListLocalPlayer)
            {
                ListLocalPlayerProgress.Add(LocalPlayer.Progress);
            }

            return ListLocalPlayerProgress;
        }

        private void KeepPlayerRecords(RaceProgress PlayerProgress)
        {
            if (IsTestRace)
            {
                return;
            }

            IsNewBestRaceTime = PlayerRaceRecord.IsNewBestRaceTime(PlayerProgress);
            if (IsNewBestRaceTime && GhostRun != null)
            {
                GhostRun.SaveNewRecording(ListLocalPlayer[0].Craft);
            }

            IsNewBestCombatPoints = PlayerRaceRecord.IsNewBestCombatPoints(PlayerProgress);
            if (PlayerRaceRecord.RecordFinishedRace(PlayerProgress))
            {
                PlayerRaceRecords.SaveRecords();
            }
        }

        /// <summary>
        /// The race keeps updating under its result scenes, which take the input.
        /// </summary>
        private void OpenResults()
        {
            IsShowingResults = true;
            RequireFocus = false;
        }

        /// <summary>
        /// The race standings were confirmed: a career race leaves for the series, a training run playing all its series' events goes on to the
        /// next one with its tutorial's loading screen, and any other race opens the retry pop-up over the race.
        /// </summary>
        public void LeaveRaceStandings(RacingRaceResults Results)
        {
            if (HasSeriesRun)
            {
                RemoveScreen(this);
                ContinueSeries();
            }
            else if (HasTrainingRun && TrainingRun.HasNextEvent())
            {
                RemoveScreen(this);
                TrainingRun.StartNextEvent();
                PushScreen(new RacingTrainingLoadingScreen(new RacingMap(TrainingRun, MenuSounds, MenuArt), TrainingRun.GetCurrentLoadingScene()));
            }
            else
            {
                PushScreen(new RacingRetryRacePopupScreen(Results));
            }
        }

        /// <summary>
        /// Adds the event's results to the series. A series of a single event ends with the race standings, as the original's SingleRaceCup;
        /// the others show the series standings.
        /// </summary>
        private void ContinueSeries()
        {
            SeriesRun.AddEventResult(Standings);
            if (SeriesRun.IsSingleRaceSeries())
            {
                PushScreen(new RacingCareerRewardsScreen(MenuSounds, MenuArt, SeriesRun));
            }
            else
            {
                PushScreen(new RacingCareerStandingsScreen(MenuSounds, MenuArt, SeriesRun));
            }
        }

        /// <summary>
        /// Draws each view's scene into its linear target, of the view's size, before the screen draws them on the display.
        /// </summary>
        public override void BeginDraw(CustomSpriteBatch g)
        {
            PresentationParameters Presentation = GraphicsDevice.PresentationParameters;
            LightShips();
            foreach (RaceView ActiveView in ListView)
            {
                Viewport ViewViewport = ActiveView.GetViewport(Presentation);
                ActiveView.SceneTarget.Begin(ViewViewport.Width, ViewViewport.Height, Color.Black);
                DrawMap(g, ActiveView);

                for (int V = ListVehicule.Count - 1; V >= 0; --V)
                {
                    if (ListVehicule[V].Simulation.Damage.State != ShipDamage.DamageStates.Sploded && !ListVehicule[V].IsHidden)
                    {
                        ListVehicule[V].Draw(g, ActiveView.Camera.View, ActiveView.Camera.Projection);
                    }
                }

                DrawShipSceneDepth(ActiveView);
                DrawMapBlended(ActiveView);

                if (Weapons != null)
                {
                    RaceTrackMineRenderer.Draw(TrackMines.ListMine, ActiveView.Camera.View, ActiveView.Camera.Projection);
                }
                else if (ReplayRun != null)
                {
                    RaceTrackMineRenderer.Draw(ListReplayMine, ActiveView.Camera.View, ActiveView.Camera.Projection);
                }

                ActiveView.SceneTarget.End(GetSceneryPostProcess(ActiveView));
            }
        }

        /// <summary>
        /// Lays each view's scene over its part of the screen, then, until the results show, each view's HUD or split screen results over it and the
        /// tips' band over all.
        /// </summary>
        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Viewport ScreenViewport = GraphicsDevice.Viewport;
            foreach (RaceView ActiveView in ListView)
            {
                GraphicsDevice.Viewport = ActiveView.GetViewport(GraphicsDevice.PresentationParameters);
                ActiveView.SceneTarget.DrawOnViewport(GetSceneryPostProcess(ActiveView));
            }

            GraphicsDevice.Viewport = ScreenViewport;
            if (IsShowingResults)
            {
                g.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
                return;
            }

            if (Standings != null)
            {
                DrawViewOverlays(g);
            }

            if (TutorialTipsHud != null)
            {
                TutorialTipsHud.Draw(g, HudMaterialTime);
            }

            if (ReplayRun != null)
            {
                RaceReplayHud.Draw(g, MenuArt, HudMaterialTime, ReplayRun);
            }

            g.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
        }

        /// <summary>
        /// Each view's HUD, or once its split screen player's race has ended that player's end message and lap times instead.
        /// </summary>
        private void DrawViewOverlays(CustomSpriteBatch g)
        {
            for (int V = 0; V < ListView.Count; ++V)
            {
                RaceView ActiveView = ListView[V];
                if (ListLocalPlayer.Count > 1 && ListLocalPlayer[V].SplitScreenResults != null)
                {
                    ListLocalPlayer[V].SplitScreenResults.Draw(g, MenuArt, HudMaterialTime, ActiveView.GetReferenceBounds());
                }
                else
                {
                    ActiveView.Hud.Draw(g, HudArt, HudMaterialTime);
                }
            }
        }

        /// <summary>
        /// Draws the map without its race over the current viewport, through the linear target, as the editor shows it.
        /// </summary>
        public void DrawMapOnViewport(CustomSpriteBatch g)
        {
            RaceView EditorView = ListView[0];
            Viewport ActiveViewport = GraphicsDevice.Viewport;
            EditorView.SceneTarget.Begin(ActiveViewport.Width, ActiveViewport.Height, Color.Black);
            DrawMap(g, EditorView);
            DrawMapBlended(EditorView);
            DrawEditorMarkers(EditorView.Camera);
            EditorView.SceneTarget.End(GetSceneryPostProcess(EditorView));
            EditorView.SceneTarget.DrawOnViewport(GetSceneryPostProcess(EditorView));
        }

        /// <summary>
        /// The post-process the scenery gives the view, or null: made from its watched ship's speed and drain, or standing still when no ship is watched.
        /// </summary>
        private SceneryPostProcess GetSceneryPostProcess(RaceView ActiveView)
        {
            if (Scenery == null || Scenery.PostProcess == null)
            {
                return null;
            }

            Vehicule WatchedShip = ActiveView.WatchedShip;
            if (Standings == null || WatchedShip == null)
            {
                return RacePostProcess.GetFramePostProcess(Scenery.PostProcess, 0f, false, 0f);
            }

            float WatchedSpeed = WatchedShip.Simulation.PhysicsState.LinearVelocityMagnitude;
            if (Standings.GetRaceProgress(WatchedShip).IsFinished)
            {
                WatchedSpeed = 0f;
            }

            return RacePostProcess.GetFramePostProcess(Scenery.PostProcess, WatchedSpeed, WatchedShip.Drain.IsHooked, WatchedShip.Drain.GetPostProcessShare());
        }

        /// <summary>
        /// Draws the scenery's opaque part seen from the view, with its reflections and its depth, then the map's collision boxes and, before the race, its mines.
        /// </summary>
        private void DrawMap(CustomSpriteBatch g, RaceView ActiveView)
        {
            Camera3D ViewCamera = ActiveView.Camera;
            if (Scenery != null)
            {
                SceneryRenderer.DrawOpaque(Scenery, ViewCamera.View, ViewCamera.Projection, SceneryToWorld, ActiveView.SceneTarget.LinearTarget, ActiveView.SceneTarget.SceneDepthTarget);
            }

            g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            g.GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
            g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;

            for (int C = ListCollisionBox.Count - 1; C >= 0; --C)
            {
                ListCollisionBox[C].Draw(g, ViewCamera.View);
            }

            if (TrackMines == null)
            {
                for (int M = ListTrackMine.Count - 1; M >= 0; --M)
                {
                    ListTrackMine[M].Draw(g, ViewCamera.View);
                }
            }
        }

        /// <summary>
        /// Draws, for the editor, the scenery's water volumes, the track's checkpoint gates and the trigger boxes of its weapon depots, when the race
        /// has them, and of its repair bays, see-through. The race draws none of them: it shows the scenery's own water and the meshes of the track's objects.
        /// </summary>
        private void DrawEditorMarkers(Camera3D EditorCamera)
        {
            TrackWaterRenderer.Draw(ListWaterVolume, EditorCamera.View, EditorCamera.Projection);
            if (Track == null)
            {
                return;
            }

            TrackCheckpointRenderer.Draw(EditorCamera.View, EditorCamera.Projection);
            TriggerRenderer.Draw(GetRaceWeaponDepots(), ListRepairBay, EditorCamera.View, EditorCamera.Projection);
        }

        /// <summary>
        /// Writes the ships' depth into the scene depth the scenery wrote, which the scenery's blended part and the depth of field read.
        /// Without scenery there is no scene depth.
        /// </summary>
        private void DrawShipSceneDepth(RaceView ActiveView)
        {
            if (Scenery == null)
            {
                return;
            }

            ShipDepthDrawer.Begin(ActiveView.SceneTarget.SceneDepthTarget, ActiveView.Camera.View, ActiveView.Camera.Projection, 1f / SceneryToWorld.Right.Length());
            for (int V = ListVehicule.Count - 1; V >= 0; --V)
            {
                if (ListVehicule[V].Simulation.Damage.State != ShipDamage.DamageStates.Sploded && !ListVehicule[V].IsHidden)
                {
                    ListVehicule[V].DrawSceneDepth(ShipDepthDrawer);
                }
            }

            ShipDepthDrawer.End(ActiveView.SceneTarget.LinearTarget);
        }

        /// <summary>
        /// Draws the scenery's blended part seen from the view over what the scene holds, on the scenery's depth, with the copies of the scene it reads.
        /// </summary>
        private void DrawMapBlended(RaceView ActiveView)
        {
            if (Scenery != null)
            {
                RacingSceneTarget ViewSceneTarget = ActiveView.SceneTarget;
                SceneryRenderer.DrawBlended(Scenery, ActiveView.Camera.View, ActiveView.Camera.Projection, SceneryToWorld, ViewSceneTarget.LinearTarget, ViewSceneTarget.SceneDepthTarget,
                    ViewSceneTarget.SceneColorTarget);
            }
        }
    }
}
