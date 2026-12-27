using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Scripts;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Attacks;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.AnimationScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;
using static ProjectEternity.Core.Units.UnitMapComponent;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetMap : BattleMap, IProjectile3DSandbox
    {
        public enum Checkpoints { North, South, West, East }

        public static readonly string MapType = "Sorcerer Street";
        public const string EventTypeMapChangeSwitch = "Map Change Switch";
        public const string EventTypePlayerExhausted = "Player Exhausted";
        public const string EventTypeMatchStart = "Match Start";
        public const string EventTypePlayerTurnStart = "Player Turn Start";
        public const string EventTypePlayerStopped = "Player Stopped";
        public const string OnLapBonusRequirementName = "Sorcerer Street On Lap Bonus";
        public const string OtherPlayerLapBonusRequirementName = "Sorcerer Street Other Player Lap Bonus";
        public const string OnSummonedRequirementName = "Sorcerer Street On Summoned";
        public const string OnLandCommandRequirementName = "Sorcerer Street On Land Command";
        public const string OnDiceRolledRequirementName = "Sorcerer Street On Dice Rolled";
        public const string OnEnchantedRequirementName = "Sorcerer Street On Enchanted";
        public const string EventTypePlayerActionDone = "Player Action Done";
        public const string EventTypeMatchOver = "Match Over";
        public const int TurnStartOutput = 0;
        public const int TurnStartMagicGoalOutput = 1;
        public const int StoppedHasPassedFortOutput = 0;
        public const int StoppedOnFortOutput = 1;
        public const int StoppedOnOwnLandOutput = 2;
        public const int StoppedPassedOwnLandOutput = 3;
        public const int StoppedOnVacantLandOutput = 4;
        public const int StoppedOnEnemyLandOutput = 5;
        public const int ActionChainFormedOutput = 0;
        public const int ActionLandLevelRaisedOutput = 1;
        public const int ActionMagicGoalOutput = 2;

        private const float WalkTilesPerSecond = 2f * 60f / 39.370079f;
        private const float NativeSquareSize = 39.370079f;
        private const float BoardCameraFieldOfView = 0.2991931f;
        private const float BoardCameraNearPlane = 1f;
        private const float BoardCameraFarPlane = 32767f;
        private const float BoardCameraDistance = 542.125977f;
        private const float BoardCameraPitchAngle = 55f;
        private const float BoardCameraYawAngle = 45f;
        public const string IsometricCameraType = "Isometric";
        private const float MagicEffectMaximumDepth = 0.01f;
        private const float IsometricCameraPitchAngle = 60f;
        private const float IsometricCameraViewHeightInSquares = 4.949747f;
        // Lower and wider than the usual camera, for a board whose scenery is all around it.
        public const string PanoramicCameraType = "Panoramic";
        private const float PanoramicCameraFieldOfView = 0.8377580f;
        private const float PanoramicCameraDistance = 374.0158f;
        private const float PanoramicCameraPitchAngle = 67f;

        #region Ressources

        public SpriteFont fntMenuText;
        public SpriteFont fntDefaultText;

        public Texture2D sprActiveCreatureCursor;
        public Texture2D sprPlayerBackground;
        public Texture2D sprPlayerBlue1;
        public Texture2D sprPlayerBlue2;
        public Texture2D sprPlayerRed1;
        public Texture2D sprPlayerRed2;
        public List<Texture2D> ListTeamIcon;

        public DialogBox DialogBox;
        public MiniMap MiniMap;
        public Dictionary<string, Timeline> DicDialogueTimelineByType;

        public Texture2D sprTerritory;
        public Texture2D sprMap;
        public Texture2D sprInfo;
        public Texture2D sprOptions;
        public Texture2D sprHelp;
        public Texture2D sprEndTurn;
        public Texture2D sprReturn;
        public Texture2D sprSuspend;
        public Texture2D sprCheat;

        public Texture2D sprDirectionNorth;
        public Texture2D sprDirectionEast;
        public Texture2D sprDirectionWest;
        public Texture2D sprDirectionSouth;
        public Texture2D sprDirectionNorthFilled;
        public Texture2D sprDirectionEastFilled;
        public Texture2D sprDirectionWestFilled;
        public Texture2D sprDirectionSouthFilled;

        public Texture2D sprTowerPopupBackground;
        public Texture2D sprTowerPopupRing;
        public Texture2D sprTowerPopupEast;
        public Texture2D sprTowerPopupWest;
        public Texture2D sprTowerPopupSouth;
        public Texture2D sprTowerPopupNorth;


        public CardSymbols Symbols;

        public Texture2D sprTileBorderDefault;
        public Texture2D[] ArrayTileBorderRed;
        public Texture2D[] ArrayTileBorderBlue;
        public Texture2D[] ArrayTileBorderGreen;
        public Texture2D[] ArrayTileBorderYellow;

        #endregion

        public static Color TextColor = Color.FromNonPremultiplied(210, 210, 210, 255);

        public List<DelayedAttack> ListDelayedAttack;
        public List<PERAttack> ListPERAttack;

        public readonly Vector3 LastPosition;
        private List<Player> ListLocalPlayerInfo;
        public List<Player> ListPlayer;
        public Dictionary<int, Team> DicTeam;
        private TextInput ChatInput;
        public int MagicAtStart;
        public int MagicGainPerLap;
        public int TowerMagicGain;
        public int MagicGoal;
        public int RoundLimit;
        public bool SpeakNewRound;
        private SorcererStreetCinematicScreen OpeningCinematic;
        private SorcererStreetCinematicScreen ClosingCinematic;
        private Player MatchWinner;
        public bool CanSuspend;//False when nothing could resume the match later, so leaving it gives it up.
        public DateTime MatchStartTime;
        public bool SpokeCurtain;
        public int BoardMusicSlot;
        public string sndSecondBoardThemePath;
        public string sndCreatureBattleThemePath;
        public FMOD.FMODSound sndSecondBoardTheme;
        public FMOD.FMODSound sndCreatureBattleTheme;
        public int LowestDieRoll;
        public int HighestDieRoll;
        public string CardSeries;//Series of the cards given after the match and recommended for the books, empty for every series
        public BoardLighting Lighting;
        public BoardCardReward CardReward;
        public readonly BoardModelLights ModelLights;
        private readonly BoardDaylight Daylight;
        private readonly BoardWeather ShownWeather;
        public readonly MatchWeather Weather;
        public List<Checkpoints> ListCheckpoint;
        public bool HasCastle;
        public bool HasPathSwitch;
        public PathSwitches PathSwitches;
        public string NeutralMorphElement;//Land made by a neutral creature on a Morph land.
        public List<TerrainSorcererStreet> ListSummonedCreature;
        public Dictionary<CreatureCard.ElementalAffinity, byte> DicCreatureCountByElementType;
        public int TotalCreaturesDestroyed;
        public string LastDestroyedCreaturePath;
        public bool HasPendingArrival;
        public string PendingArrivalAnimationPath;
        public Dictionary<ElementalAffinity, int> DicSymbolValue;
        public readonly MovementAlgorithm Pathfinder;
        public readonly SorcererStreetPlayerContext GlobalPlayerContext;
        public readonly SorcererStreetBattleContext GlobalSorcererStreetBattleContext;
        public readonly SorcererStreetBattleParams SorcererStreetParams;
        public LayerHolderSorcererStreet LayerManager;
        public List<Area> ListArea;
        public List<SquareRoads> ListSquareRoads;
        public readonly List<BoardPlatform> ListBoardPlatform;
        public readonly List<PlatformRotation> ListPlatformRotation;
        public readonly List<ModelRotation> ListModelRotation;
        public List<TerrainSorcererStreet> ListPassedTerrain;
        public List<TerrainSorcererStreet> ListHighlightedTerrain;
        public Dictionary<Vector3, TerrainSorcererStreet> DicTemporaryTerrain;//Temporary obstacles
        public SorcererStreetTerrainHolder TerrainHolder;

        public SpellInvasion ActiveSpellInvasion;
        public SpellActivationContext PendingAISpellContext;

        public Rendering.BattleBackground BattleBackground;
        public readonly SpellVisuals SpellVisuals;
        public readonly WorldAnimationPool WorldAnimations;
        public readonly QuotePortraits QuotePortraits;

        public readonly SymbolEconomy SymbolEconomy;
        public readonly ShrineEventDraw ShrineEventDraw;
        public ActionPanelShrineEventAnimation ActiveShrineEventAnimation;
        public ActionPanelTransportAnimation ActiveTransportAnimation;
        public ActionPanelSpecialTerrainBookDrawChoice ActiveSpecialTerrainBookDrawChoice;
        public CheckpointAnimation ActiveCheckpointAnimation;

        public readonly RelocationLandChangeHelper RelocationLandChanges;
        public readonly LandEffectHelper LandEffects;
        public readonly DirectionArrowHelper DirectionArrows;
        public readonly PlayerMovementHelper PlayerMovements;
        public readonly CreatureActionHelper CreatureActions;

        public override MovementAlgorithmTile CursorTerrain
        {
            get
            {
                TerrainSorcererStreet PlatformSquare = GetPlatformSquare(new Vector3(CursorPosition.X, CursorPosition.Y, CursorPosition.Z * LayerHeight));
                if (PlatformSquare != null)
                {
                    return PlatformSquare;
                }

                return LayerManager.ListLayer[(int)CursorPosition.Z].ArrayTerrain[(int)CursorPosition.X / TileSize.X, (int)CursorPosition.Y / TileSize.Y];
            }
        }
        public List<Player> ListLocalPlayer
        {
            get
            {
                return ListLocalPlayerInfo;
            }
        }
        public List<Player> ListAllPlayer
        {
            get
            {
                return ListPlayer;
            }
        }

        public readonly List<BoardMutator> ListActiveMutator;
        public int NormalDiceCount;//Dice rolled by a player without an effect on the dice.
        public bool HasFatigueRule;//Placed and commanded creatures become fatigued, and the lands of the others can all be commanded.
        public WorldEnchant ActiveWorldEnchant;
        public WeatherAbility ActiveWeatherAbility;//Chosen at the start of each player's turn
        private readonly List<SpellCreatureResult> ListPendingCreatureHPChange;

        public TerritoryAbilitySource PendingTerritoryAbility;
        private AIBattleSimulation AIBattleSimulation;

        public SorcererStreetMap()
            : this(new SorcererStreetBattleParams(new SorcererStreetBattleContext()))
        {
            SorcererStreetParams.ActiveParser = new SorcererStreetFormulaParser(SorcererStreetParams);
            foreach (SorcererStreetMutator AvailableMutator in SorcererStreetMutator.LoadAvailableMutators())
            {
                SorcererStreetParams.DicMutator.Add(AvailableMutator.Name, AvailableMutator);
            }
            SorcererStreetBattleParams.DicParams.TryAdd(string.Empty, SorcererStreetParams);
        }

        public SorcererStreetMap(SorcererStreetBattleParams Params)
            : base()
        {
            PendingArrivalAnimationPath = string.Empty;
            ListActiveMutator = new List<BoardMutator>();
            ListPendingCreatureHPChange = new List<SpellCreatureResult>();
            CanSuspend = true;
            SpellVisuals = new SpellVisuals(this);
            WorldAnimations = new WorldAnimationPool(this);
            QuotePortraits = new QuotePortraits(this);
            RelocationLandChanges = new RelocationLandChangeHelper(this);
            LandEffects = new LandEffectHelper(this);
            DirectionArrows = new DirectionArrowHelper(this);
            PlayerMovements = new PlayerMovementHelper(this);
            CreatureActions = new CreatureActionHelper();
            ShrineEventDraw = new ShrineEventDraw();
            this.Params = SorcererStreetParams = Params;

            GlobalSorcererStreetBattleContext = SorcererStreetParams.GlobalContext;
            GlobalPlayerContext = SorcererStreetParams.GlobalPlayerContext;

            LowestDieRoll = 1;
            HighestDieRoll = 6;
            NormalDiceCount = 1;
            CardSeries = string.Empty;
            Lighting = new BoardLighting();
            CardReward = new BoardCardReward();
            ModelLights = new BoardModelLights();
            Daylight = new BoardDaylight();
            ShownWeather = new BoardWeather(this);
            Weather = new MatchWeather();
            UpdateModelLighting();
            BoardMusicSlot = 0;
            sndSecondBoardThemePath = "";
            sndCreatureBattleThemePath = "";

            DicTemporaryTerrain = new Dictionary<Vector3, TerrainSorcererStreet>();

            RequireDrawFocus = false;
            CoversScreensBelow = true;
            ListActionMenuChoice = new ActionPanelHolderSorcererStreet(this);
            Pathfinder = new MovementAlgorithmSorcererStreet(this);
            DicTeam = new Dictionary<int, Team>();
            ListPlayer = new List<Player>();
            ListLocalPlayerInfo = new List<Player>();
            ListDelayedAttack = new List<DelayedAttack>();
            ListPERAttack = new List<PERAttack>();
            ListArea = new List<Area>();
            ListSquareRoads = new List<SquareRoads>();
            ListBoardPlatform = new List<BoardPlatform>();
            ListPlatformRotation = new List<PlatformRotation>();
            ListModelRotation = new List<ModelRotation>();
            ListPassedTerrain = new List<TerrainSorcererStreet>();
            ListHighlightedTerrain = new List<TerrainSorcererStreet>();

            ListTilesetPreset = new List<TilesetPreset>();
            LayerManager = new LayerHolderSorcererStreet(this);
            MapEnvironment = new EnvironmentManagerSorcererStreet(this);
            Params.ActiveParser = new SorcererStreetFormulaParser(Params);
            ListCheckpoint = new List<Checkpoints>();
            PathSwitches = new PathSwitches();
            NeutralMorphElement = TerrainSorcererStreet.NeutralElement;
            ListSummonedCreature = new List<TerrainSorcererStreet>();
            DicCreatureCountByElementType = new Dictionary<CreatureCard.ElementalAffinity, byte>();
            DicCreatureCountByElementType.Add(ElementalAffinity.Air, 0);
            DicCreatureCountByElementType.Add(ElementalAffinity.Earth, 0);
            DicCreatureCountByElementType.Add(ElementalAffinity.Fire, 0);
            DicCreatureCountByElementType.Add(ElementalAffinity.Water, 0);
            DicCreatureCountByElementType.Add(ElementalAffinity.Neutral, 0);

            DicSymbolValue = new Dictionary<ElementalAffinity, int>();
            DicSymbolValue.Add(ElementalAffinity.Air, 0);
            DicSymbolValue.Add(ElementalAffinity.Earth, 0);
            DicSymbolValue.Add(ElementalAffinity.Fire, 0);
            DicSymbolValue.Add(ElementalAffinity.Water, 0);
            DicSymbolValue.Add(ElementalAffinity.Neutral, 0);

            CursorPosition = new Vector3(0, 0, 0);
            CursorPositionVisible = CursorPosition;

            TerrainHolder = new SorcererStreetTerrainHolder();
            GlobalSorcererStreetBattleContext.TerrainHolder = TerrainHolder;
            SymbolEconomy = new SymbolEconomy(this);

            ListTileSet = new List<Texture2D>();
            this.Camera2DPosition = Vector3.Zero;
        }

        public SorcererStreetMap(GameModeInfo GameInfo, SorcererStreetBattleParams Params)
            : this(Params)
        {
            CursorPosition = new Vector3(9, 13, 0);
            CursorPositionVisible = CursorPosition;

            ListTileSet = new List<Texture2D>();
            ListTilesetPreset = new List<TilesetPreset>();
            Camera2DPosition = Vector3.Zero;

            if (GameInfo == null)
            {
                GameRule = new DeathmatchGameRule(this, new DeathmatchGameInfo(true, null));
            }
            else
            {
                GameRule = GameInfo.GetRule(this);
                if (GameRule == null)
                {
                    GameRule = new DeathmatchGameRule(this, new DeathmatchGameInfo(true, null));
                }
            }
        }

        public SorcererStreetMap(string BattleMapPath, GameModeInfo GameInfo, SorcererStreetBattleParams Params)
            : this(GameInfo, Params)
        {
            this.BattleMapPath = BattleMapPath;
        }

        public override void Save(string FilePath)
        {
            //Create the Part file.
            FileStream FS = new FileStream(FilePath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);

            SaveProperties(BW);

            BW.Write(MagicAtStart);
            BW.Write(MagicGainPerLap);
            BW.Write(TowerMagicGain);
            BW.Write(MagicGoal);
            BW.Write((byte)LowestDieRoll);
            BW.Write((byte)HighestDieRoll);
            BW.Write(CardSeries);
            Lighting.Save(BW);

            MapScript.SaveMapScripts(BW, ListMapScript);

            SaveTilesets(BW);

            LayerManager.Save(BW);

            MapEnvironment.Save(BW);

            SaveAreas(BW);

            CardReward.Save(BW);

            SaveSquareRoads(BW);

            FS.Close();
            BW.Close();
        }

        public void UpdateModelLighting()
        {
            Lighting.UpdateSceneLighting(ModelLights.SceneryLighting, Daylight.Tint);
        }

        private void UpdateWeather(GameTime gameTime)
        {
            if (IsCinematicCoveringBoard() && !IsBoardIntroductionPlaying())
            {
                ShownWeather.StopSounds();
                return;
            }

            ShownWeather.Update(gameTime, Weather.GetWeather(MapEnvironment.GetFullZone().GetCurrentTimePeriod()));
        }

        private void UpdateDaylight()
        {
            Vector3 CurrentTint = ShownWeather.GetLight(BoardDaylight.GetTint(MapEnvironment.GetFullZone().TimeOfDayColor));
            if (CurrentTint == Daylight.Tint)
            {
                return;
            }

            ShowDaylight(CurrentTint);
            foreach (BoardPlatform LitPlatform in ListBoardPlatform)
            {
                LitPlatform.PlatformMap.ShowDaylight(CurrentTint);
            }
        }

        private void ShowDaylight(Vector3 CurrentTint)
        {
            Daylight.Tint = CurrentTint;
            UpdateModelLighting();
            LayerManager.UpdateTileLighting();
        }

        public override SceneLighting GetModelLighting()
        {
            return ModelLights.SceneryLighting;
        }

        public override void AddModelLights(Animated3DModel LitModel, Matrix World)
        {
            ModelLights.AddModelLights(LitModel, World);
        }

        private void SaveSquareRoads(BinaryWriter BW)
        {
            List<SquareRoads> ListChangedRoads = new List<SquareRoads>();
            foreach (SquareRoads EditedRoads in ListSquareRoads)
            {
                if (!EditedRoads.AreAllOpen())
                {
                    ListChangedRoads.Add(EditedRoads);
                }
            }

            BW.Write(ListChangedRoads.Count);
            foreach (SquareRoads ChangedRoads in ListChangedRoads)
            {
                ChangedRoads.Save(BW);
            }
        }

        private void SaveAreas(BinaryWriter BW)
        {
            BW.Write((byte)ListArea.Count);
            foreach (Area ActiveArea in ListArea)
            {
                BW.Write(ActiveArea.Name);
                BW.Write((byte)ActiveArea.ListTerrainInArea.Count);
                foreach (TerrainSorcererStreet ActiveTile in ActiveArea.ListTerrainInArea)
                {
                    BW.Write(ActiveTile.GridPosition.X);
                    BW.Write(ActiveTile.GridPosition.Y);
                    BW.Write(ActiveTile.LayerIndex);
                }
            }
        }

        public override void Load()
        {
            base.Load();
            DicMapEvent.Add(EventTypeMapChangeSwitch, new BattleEvent(EventTypeMapChangeSwitch, new string[] { "Switch Reached" }));
            DicMapEvent.Add(EventTypePlayerExhausted, new BattleEvent(EventTypePlayerExhausted, new string[] { "Before Castle Return" }));
            DicMapEvent.Add(EventTypeMatchStart, new BattleEvent(EventTypeMatchStart, new string[] { "Board Shown" }));
            DicMapEvent.Add(EventTypePlayerTurnStart, new BattleEvent(EventTypePlayerTurnStart, new string[] { "Turn Start", "Magic Goal Reached" }));
            DicMapEvent.Add(EventTypePlayerStopped, new BattleEvent(EventTypePlayerStopped, new string[] { "Has Passed A Fort", "Stopped On Fort", "Stopped On Own Land", "Passed Own Land", "Stopped On Vacant Land", "Stopped On Enemy Land" }));
            DicMapEvent.Add(EventTypePlayerActionDone, new BattleEvent(EventTypePlayerActionDone, new string[] { "Chain Formed", "Land Level Raised", "Magic Goal Reached" }));
            DicMapEvent.Add(EventTypeMatchOver, new BattleEvent(EventTypeMatchOver, new string[] { "Team 0 Won", "Team 1 Won", "Team 2 Won", "Team 3 Won" }));
            if (!IsServer)
            {
                ChatInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(15, Constants.Height - 26), new Vector2(470, 20), SendMessage);
                BattleBackground = new Rendering.BattleBackground(GraphicsDevice);
            }

            TerrainHolder.LoadData();
            LoadMap();
            SetBoardCamera();
            LoadMapAssets();
            if (!IsServer)
            {
                foreach (BoardMutator ActiveMutator in ListActiveMutator)
                {
                    ActiveMutator.LoadContent(this);
                }
            }
            LandEffects.Preload();
            RelocationLandChanges.Preload();
            if (!IsServer && !IsEditor)
            {
                PreloadTerrainContent();
                PreloadWeatherSounds();
            }
            foreach (Player PreloadingPlayer in ListPlayer)
            {
                SpellVisuals.Preload(PreloadingPlayer);
                QuotePortraits.Preload(PreloadingPlayer);
            }

            Dictionary<string, CutsceneScript> DicConquestScript = CutsceneScriptHolder.LoadAllScripts(typeof(SorcererStreetMapCutsceneScriptHolder), this);
            foreach (CutsceneScript ConquestScript in DicConquestScript.Values)
            {
                DicCutsceneScript.Add(ConquestScript.Name, ConquestScript);
            }
        }

        public void PreloadWeatherSounds()
        {
            ShownWeather.PreloadSounds(Weather.GetPossibleWeathers(MapEnvironment.GetFullZone()));
        }

        private void PreloadTerrainContent()
        {
            List<string> ListAnimationPath = new List<string>();
            PreloadSquares(LayerManager.ListLayer, ListAnimationPath);
            foreach (BoardPlatform ActivePlatform in ListBoardPlatform)
            {
                PreloadSquares(ActivePlatform.PlatformMap.LayerManager.ListLayer, ListAnimationPath);
            }

            WorldAnimations.Preload(ListAnimationPath);
        }

        private void PreloadSquares(List<MapLayer> ListLayer, List<string> ListAnimationPath)
        {
            foreach (MapLayer ActiveLayer in ListLayer)
            {
                foreach (TerrainSorcererStreet BoardTerrain in ActiveLayer.ArrayTerrain)
                {
                    string TerrainType = TerrainHolder.ListTerrainType[BoardTerrain.TerrainTypeIndex];
                    if (TerrainSorcererStreet.IsCreatureLand(TerrainType))
                    {
                        BattleBackground.LoadArena(TerrainType);
                    }
                    BoardTerrain.PreloadContent(this, ListAnimationPath);
                }
            }
        }

        public float GetNativeToBoardScale()
        {
            return TileSize.X / NativeSquareSize;
        }

        /// <summary>
        /// Places a world animation on the board. A world animation reverses the depth of its models while the board does not, so it is reversed again here: what was made to face the camera faces it.
        /// </summary>
        public Matrix GetWorldAnimationTransform(Vector3 WorldPosition, float Scale)
        {
            float BoardScale = GetNativeToBoardScale() * Scale;
            return Matrix.CreateScale(BoardScale, BoardScale, -BoardScale) * Matrix.CreateTranslation(WorldPosition);
        }

        public Vector3 GetTerritoryCenter(TerrainSorcererStreet Territory)
        {
            return Territory.WorldPosition + new Vector3(TileSize.X / 2, TileSize.Y / 2, 0);
        }

        public void SetBoardCamera()
        {
            float NativeToBoardScale = GetNativeToBoardScale();
            float FarPlane = BoardCameraFarPlane * NativeToBoardScale;
            Camera3DDistance = BoardCameraDistance * NativeToBoardScale;
            Camera3DPitchAngle = BoardCameraPitchAngle;
            Camera3DYawAngle = BoardCameraYawAngle;
            float FieldOfView = BoardCameraFieldOfView;
            if (CameraType == IsometricCameraType)
            {
                Camera3DPitchAngle = IsometricCameraPitchAngle;
            }
            else if (CameraType == PanoramicCameraType)
            {
                Camera3DDistance = PanoramicCameraDistance * NativeToBoardScale;
                Camera3DPitchAngle = PanoramicCameraPitchAngle;
                FieldOfView = PanoramicCameraFieldOfView;
            }

            if (IsServer)
            {
                return;
            }

            if (CameraType == IsometricCameraType)
            {
                // The scenery comes closer than the camera at the bottom of the screen.
                Camera3D = new OrthographicCamera(GraphicsDevice, IsometricCameraViewHeightInSquares * TileSize.X, -FarPlane, FarPlane);
            }
            else
            {
                Camera3D = new DefaultCamera(GraphicsDevice, FieldOfView, BoardCameraNearPlane * NativeToBoardScale, FarPlane);
            }
        }

        /// <summary>
        /// Moving the camera away changes nothing in the isometric view, so its projection is scaled instead.
        /// </summary>
        public Matrix GetProjectionAtDistance(Matrix BoardProjection, float DistanceRatio)
        {
            if (CameraType != IsometricCameraType)
            {
                return BoardProjection;
            }

            return BoardProjection * Matrix.CreateScale(1 / DistanceRatio, 1 / DistanceRatio, 1);
        }

        public void AddCheckpoint(Checkpoints NewCheckpoint)
        {
            if (!ListCheckpoint.Contains(NewCheckpoint))
            {
                ListCheckpoint.Add(NewCheckpoint);
            }
        }

        public int GetLapStopCount()
        {
            if (HasCastle)
            {
                return ListCheckpoint.Count + 1;
            }

            return ListCheckpoint.Count;
        }

        protected override void LoadMapInterface()
        {
            LoadBoardSprites();
            sprCursor = sprActiveCreatureCursor;
        }

        public void LoadBoardSprites()
        {
            if (!IsServer)
            {
                fntMenuText = Content.Load<SpriteFont>("Fonts/Arial30");
                fntDefaultText = Content.Load<SpriteFont>("Fonts/Oxanium Bold Bigger");
                sprActiveCreatureCursor = Content.Load<Texture2D>("Sorcerer Street/Ressources/Active Creature Cursor");
                sprTerritory = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Cards/Territory");
                sprMap = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Cards/Map");
                sprInfo = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Cards/Info");
                sprOptions = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Cards/Options");
                sprHelp = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Cards/Help");
                sprEndTurn = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Cards/End");
                sprReturn = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Cards/Return");
                sprSuspend = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Cards/Suspend");
                sprCheat = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Cards/Cheat");
                DialogBox = new DialogBox(Content);
                MiniMap = new MiniMap(Content);
                DicDialogueTimelineByType = AnimationClass.LoadAllTimelines();
                sprPlayerBackground = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Player Background");
                sprPlayerBlue1 = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Player Blue 1");
                sprPlayerBlue2 = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Player Blue 2");
                sprPlayerRed1 = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Player Red 1");
                sprPlayerRed2 = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Player Red 2");
                ListTeamIcon = new List<Texture2D>();
                ListTeamIcon.Add(Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Teams/Red Team"));
                ListTeamIcon.Add(Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Teams/Blue Team"));
                ListTeamIcon.Add(Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Teams/Yellow Team"));
                ListTeamIcon.Add(Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Teams/Green Team"));
                sprDirectionNorth = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/North Black");
                sprDirectionWest = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/West Black");
                sprDirectionEast = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/East Black");
                sprDirectionSouth = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/South Black");
                sprDirectionNorthFilled = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/North White");
                sprDirectionWestFilled = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/West White");
                sprDirectionEastFilled = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/East White");
                sprDirectionSouthFilled = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/South White");
                sprTowerPopupBackground = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/Inner Ring");
                sprTowerPopupRing = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/Quarter Ring");
                sprTowerPopupEast = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/East Tower");
                sprTowerPopupWest = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/West Tower");
                sprTowerPopupSouth = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/South Tower");
                sprTowerPopupNorth = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/North Tower");
                Symbols = CardSymbols.Symbols;
                sprTileBorderDefault = Content.Load<Texture2D>("Sorcerer Street/Ressources/Borders/Border Default");
                ArrayTileBorderRed = LoadTileBorderLevels("Red");
                ArrayTileBorderBlue = LoadTileBorderLevels("Blue");
                ArrayTileBorderGreen = LoadTileBorderLevels("Green");
                ArrayTileBorderYellow = LoadTileBorderLevels("Yellow");
            }
        }

        public override void Load(byte[] ArrayGameData)
        {
            ByteReader BR = new ByteReader(ArrayGameData);

            int ListCharacterCount = BR.ReadByte();
            for (int P = 0; P < ListCharacterCount; ++P)
            {
                string PlayerID = BR.ReadString();
                string PlayerName = BR.ReadString();
                int PlayerTeam = BR.ReadInt32();
                bool IsPlayerControlled = BR.ReadBoolean();
                Color PlayerColor = Color.FromNonPremultiplied(BR.ReadByte(), BR.ReadByte(), BR.ReadByte(), 255);
                int PlayerMagic = BR.ReadInt32();

                Player NewPlayer = null;
                bool IsExistingPlayer = false;
                foreach (Player ActivePlayer in PlayerManager.ListLocalPlayer)
                {
                    if (PlayerManager.OnlinePlayerID == PlayerID)
                    {
                        NewPlayer = new Player(ActivePlayer, SorcererStreetParams, Content);
                        NewPlayer.TeamIndex = PlayerTeam;
                        NewPlayer.Color = PlayerColor;
                        AddLocalCharacter(NewPlayer);
                        //NewPlayer.InputManagerHelper = new PlayerRobotInputManager();
                        //NewPlayer.UpdateControls(GameplayTypes.MouseAndKeyboard);
                        IsExistingPlayer = true;
                        break;
                    }
                }

                if (!IsExistingPlayer)
                {
                    foreach (Player ActivePlayer in Room.ListRoomPlayer)
                    {
                        if (ActivePlayer.ConnectionID == PlayerID)
                        {
                            NewPlayer = new Player(ActivePlayer, SorcererStreetParams, Content);
                            ListAllPlayer.Add(NewPlayer);
                            PlayerMovements.AddPlayer(NewPlayer);
                            break;
                        }
                    }
                }

                NewPlayer.TeamIndex = PlayerTeam;
                NewPlayer.Color = PlayerColor;
                NewPlayer.Gold = PlayerMagic;
                NewPlayer.ListRemainingCardInDeck.Clear();
                NewPlayer.ListCardInHand.Clear();

                if (!DicTeam.ContainsKey(PlayerTeam))
                {
                    DicTeam.Add(PlayerTeam, new Team(PlayerTeam));
                }

                DicTeam[PlayerTeam].ListPlayer.Add(NewPlayer);

                byte ListRemainingCardInDeckCount = BR.ReadByte();
                for (int C = 0; C < ListRemainingCardInDeckCount; ++C)
                {
                    string CardType = BR.ReadString();
                    string CardPath = BR.ReadString();

                    foreach (Card ActiveCard in NewPlayer.ListCardInDeck)
                    {
                        if (ActiveCard.CardType == CardType && ActiveCard.Path == CardPath)
                        {
                            NewPlayer.ListRemainingCardInDeck.Add(ActiveCard);
                            break;
                        }
                    }
                }

                byte CardInHand = BR.ReadByte();
                for (int C = 0; C < CardInHand; ++C)
                {
                    string CardType = BR.ReadString();
                    string CardPath = BR.ReadString();

                    foreach (Card ActiveCard in NewPlayer.ListCardInDeck)
                    {
                        if (ActiveCard.CardType == CardType && ActiveCard.Path == CardPath)
                        {
                            NewPlayer.ListCardInHand.Add(ActiveCard);
                            break;
                        }
                    }
                }

                NewPlayer.IsPlayerControlled = IsPlayerControlled;
            }

            UpdatePlayersRank();

            BattleMapPath = BR.ReadString();

            Load();

            OnlineClient.Host.Send(new ClientIsReadyScriptClient());

            BR.Clear();
        }

        public void LoadMap(bool BackgroundOnly = false)
        {
            //Clear everything.
            ListTileSet = new List<Texture2D>();
            FileStream FS = new FileStream(ContentPaths.GetReadPath("Content/Sorcerer Street/Maps/" + BattleMapPath + ".pem"), FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            BR.BaseStream.Seek(0, SeekOrigin.Begin);

            //Map parameters.
            MapName = Path.GetFileName(BattleMapPath);

            LoadProperties(BR);
            if (!IsAPlatform)
            {
                SorcererStreetAudio.Load(this);
            }

            MagicAtStart = BR.ReadInt32();
            MagicGainPerLap = BR.ReadInt32();
            TowerMagicGain = BR.ReadInt32();
            MagicGoal = BR.ReadInt32();
            LowestDieRoll = BR.ReadByte();
            HighestDieRoll = BR.ReadByte();
            CardSeries = BR.ReadString();
            Lighting = new BoardLighting(BR);
            UpdateModelLighting();

            ListMapScript = MapScript.LoadMapScripts(BR, DicMapEvent, DicMapCondition, DicMapTrigger, out ListMapEvent);

            LoadTilesets(BR);

            LayerManager = new LayerHolderSorcererStreet(this, BR);

            MapEnvironment = new EnvironmentManagerSorcererStreet(BR, this);

            LoadAreas(BR);

            CardReward = new BoardCardReward(BR);

            LoadSquareRoads(BR);

            if (IsEditor)
            {
                ListMapEvent.Clear();
            }
            else
            {
                AddPlatformSquaresToAreas();
            }

            BR.Close();
            FS.Close();

            TogglePreview(BackgroundOnly);
        }

        private void LoadSquareRoads(BinaryReader BR)
        {
            int ListSquareRoadsCount = BR.ReadInt32();
            ListSquareRoads = new List<SquareRoads>(ListSquareRoadsCount);
            for (int R = 0; R < ListSquareRoadsCount; R++)
            {
                SquareRoads LoadedRoads = new SquareRoads(BR);
                ListSquareRoads.Add(LoadedRoads);
                LayerManager.ListLayer[LoadedRoads.LayerIndex].ArrayTerrain[LoadedRoads.GridPosition.X, LoadedRoads.GridPosition.Y].CustomRoads = LoadedRoads;
            }
        }

        private void LoadAreas(BinaryReader BR)
        {
            byte ListAreaCount = BR.ReadByte();
            ListArea = new List<Area>(ListAreaCount);
            for (int A = 0; A < ListAreaCount; A++)
            {
                string ActiveAreaName = BR.ReadString();
                byte ListTerrainCount = BR.ReadByte();
                Area LoadedArea = new Area(ActiveAreaName);
                LoadedArea.ListTerrainInArea = new List<TerrainSorcererStreet>(ListTerrainCount);

                for (int T = 0; T < ListTerrainCount; T++)
                {
                    int GridX = BR.ReadInt32();
                    int GridY = BR.ReadInt32();
                    int LayerIndex = BR.ReadInt32();

                    TerrainSorcererStreet FoundTile = LayerManager.ListLayer[LayerIndex].ArrayTerrain[GridX, GridY];
                    LoadedArea.ListTerrainInArea.Add(FoundTile);
                }

                ListArea.Add(LoadedArea);
            }
        }

        private void AddPlatformSquaresToAreas()
        {
            foreach (BoardPlatform ActivePlatform in ListBoardPlatform)
            {
                foreach (Area PlatformArea in ActivePlatform.PlatformMap.ListArea)
                {
                    Area BoardArea = null;
                    foreach (Area ExistingArea in ListArea)
                    {
                        if (ExistingArea.Name == PlatformArea.Name)
                        {
                            BoardArea = ExistingArea;
                            break;
                        }
                    }

                    if (BoardArea == null)
                    {
                        BoardArea = new Area(PlatformArea.Name);
                        ListArea.Add(BoardArea);
                    }

                    BoardArea.ListTerrainInArea.AddRange(PlatformArea.ListTerrainInArea);
                }
            }
        }

        protected override TilesetPreset ReadTileset(string TilesetPresetPath, bool IsAutotile, int Index)
        {
            return SorcererStreetTilesetPreset.FromFile(TilesetPresetPath, Index);
        }

        private void SendMessage(TextInput Sender, string InputMessage)
        {
            ChatInput.SetText(string.Empty);
            OnlineCommunicationClient.SendMessage(OnlineCommunicationClient.Chat.ActiveTabID, new ChatManager.ChatMessage(DateTime.UtcNow, InputMessage, ChatManager.MessageColors.White));
        }

        public List<int> GetOccupiedPlayerIndexes()
        {
            List<int> ListOccupiedPlayerIndex = new List<int>();
            for (int P = 0; P < ListPlayer.Count; P++)
            {
                if (ListPlayer[P].OnlinePlayerType != OnlinePlayerBase.PlayerTypeNA)
                {
                    ListOccupiedPlayerIndex.Add(P);
                }
            }

            return ListOccupiedPlayerIndex;
        }

        public void AddPlayer(Player NewPlayer)
        {
            if (NewPlayer.TeamIndex >= 0)
            {
                if (NewPlayer.Inventory.Character.Character.SpriteMap != null)
                {
                    NewPlayer.Inventory.Character.Character.LoadCharacterModel(Content);
                    NewPlayer.GamePiece.Unit3DSprite = new Core.Units.UnitMap3D(GameScreen.GraphicsDevice, Content.Load<Effect>("Shaders/Squad shader 3D"), NewPlayer.Inventory.Character.Character.SpriteMap, 1, 1f, 0f);
                    NewPlayer.GamePiece.Unit3DSprite.UnitEffect3D.Parameters["World"].SetValue(Matrix.Identity);
                    NewPlayer.GamePiece.Unit3DSprite.UnitEffect3D.Parameters["Size"].SetValue(new Vector2(TileSize.X * 2f, TileSize.Y * 2f));
                }
                if (NewPlayer.Inventory.Character.Character.GLTFModel != null)
                {
                    NewPlayer.GamePiece.UnitGltfModel = NewPlayer.Inventory.Character.Character.GLTFModel;
                    NewPlayer.GamePiece.UnitGltfModel.Lighting = ModelLights.PieceLighting;
                }
            }

            ListPlayer.Add(NewPlayer);
            ListLocalPlayerInfo.Add(NewPlayer);
            PlayerMovements.AddPlayer(NewPlayer);
            SpellVisuals.Preload(NewPlayer);
            QuotePortraits.Preload(NewPlayer);
        }

        public void AddLocalCharacter(Player NewLocalCharacter)
        {
            ListPlayer.Add(NewLocalCharacter);
            ListLocalPlayerInfo.Add(NewLocalCharacter);
            PlayerMovements.AddPlayer(NewLocalCharacter);
            SpellVisuals.Preload(NewLocalCharacter);
            QuotePortraits.Preload(NewLocalCharacter);
        }

        public void EndPlayerPhase()
        {
            ListActionMenuChoice.RemoveAllActionPanels();
            ListActionMenuChoice.Add(new ActionPanelMagicCheck(this));
            ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelLandChainUpdate(this));
        }

        public void PayTollAndEndPlayerPhase()
        {
            ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelEndPlayerPhase(this));
        }

        public void RecordRoundTotalMagic()
        {
            foreach (Team ActiveTeam in DicTeam.Values)
            {
                ActiveTeam.RecordTotalMagic(GameTurn);
            }
        }

        public void OnNewTurn()
        {
            RecordRoundTotalMagic();
            ActivePlayerIndex = 0;
            GameTurn++;
            SpeakNewRound = true;
            PathSwitches.StartRound();
            //The first round starts at the hour chosen for the board.
            if (GameTurn > 1)
            {
                MapEnvironment.OnNewTurn();
                Weather.StartRound();
            }

            UpdateMapEvent(EventTypeTurn, 0);
        }

        public AIBattleSimulation GetAIBattleSimulation()
        {
            if (AIBattleSimulation == null)
            {
                AIBattleSimulation = new AIBattleSimulation(SorcererStreetParams);
            }

            return AIBattleSimulation;
        }

        public GlobalCreatureAbilities GetGlobalCreatureAbilities()
        {
            return GlobalCreatureAbilities.GetAllActiveGlobalAbilities(ListSummonedCreature, ActiveWorldEnchant, ActiveWeatherAbility);
        }

        public bool UpdateMapEventUntilPanelOpens(string EventType, List<int> ListOutputIndex)
        {
            foreach (int OutputIndex in ListOutputIndex)
            {
                ActionPanel PreviousLastPanel = null;
                if (ListActionMenuChoice.HasMainPanel)
                {
                    PreviousLastPanel = ListActionMenuChoice.Last();
                }

                UpdateMapEvent(EventType, OutputIndex);
                if (ListActionMenuChoice.HasMainPanel && ListActionMenuChoice.Last() != PreviousLastPanel)
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasTeamReachedMagicGoal(Player TeamMember)
        {
            return MagicGoal > 0 && TeamMember.TeamIndex >= 0 && DicTeam[TeamMember.TeamIndex].TotalMagic >= MagicGoal;
        }

        public bool HasAlliedPlayers()
        {
            foreach (Team MatchTeam in DicTeam.Values)
            {
                if (MatchTeam.ListPlayer.Count > 1)
                {
                    return true;
                }
            }

            return false;
        }

        public void UpdateTotalMagic()
        {
            foreach (Team ActiveTeam in DicTeam.Values)
            {
                ActiveTeam.TotalMagic = 0;
                ActiveTeam.DicCreatureCountByElementType.Clear();
            }

            foreach (TerrainSorcererStreet ActiveTerrain in ListSummonedCreature)
            {
                if (ActiveTerrain.PlayerOwner != null && ActiveTerrain.DefendingCreature != null)
                {
                    DicTeam[ActiveTerrain.PlayerOwner.TeamIndex].IncreaseChainLevels(ActiveTerrain.TerrainTypeIndex);
                }
            }

            foreach (TerrainSorcererStreet ActiveTerrain in ListSummonedCreature)
            {
                Team ActiveTeam = DicTeam[ActiveTerrain.PlayerOwner.TeamIndex];
                ActiveTerrain.UpdateValue(GetTerrainChainLevel(ActiveTerrain), ActiveTerrain.DefendingCreature);
                ActiveTeam.TotalMagic += ActiveTerrain.CurrentValue;
            }

            SymbolEconomy.Update();
            foreach (Player ActivePlayer in ListPlayer)
            {
                if (ActivePlayer.TeamIndex >= 0)
                {
                    Team ActiveTeam = DicTeam[ActivePlayer.TeamIndex];
                    ActiveTeam.TotalMagic += ActivePlayer.Gold + SymbolEconomy.GetHoldingValue(ActivePlayer);
                }
            }

            UpdatePlayersRank();
            int PreviousBoardMusicSlot = BoardMusicSlot;
            UpdateSelectedBoardMusic();
            SorcererStreetAudio.PlayChangedBoardMusic(this, PreviousBoardMusicSlot);
        }

        public string GetRememberedBoardMusicPath()
        {
            if (BoardMusicSlot == 1)
            {
                return SorcererStreetAudio.GetSecondBoardMusicPath(sndBattleThemePath);
            }

            return sndBattleThemePath;
        }

        public void UpdateSelectedBoardMusic()
        {
            if (BoardMusicSlot != 0 || MagicGoal <= 0)
            {
                return;
            }

            int HalfGoal = MagicGoal / 2;
            foreach (Team ActiveTeam in DicTeam.Values)
            {
                if (ActiveTeam.TotalMagic >= HalfGoal)
                {
                    BoardMusicSlot = 1;
                    return;
                }
            }
        }

        public int GetMagicRank(Player RankedPlayer)
        {
            Team RankedTeam = DicTeam[RankedPlayer.TeamIndex];
            int MagicRank = 1;
            foreach (Team OtherTeam in DicTeam.Values)
            {
                if (OtherTeam.TotalMagic > RankedTeam.TotalMagic || (OtherTeam.TotalMagic == RankedTeam.TotalMagic && OtherTeam.TeamIndex < RankedTeam.TeamIndex))
                {
                    MagicRank++;
                }
            }

            return MagicRank;
        }

        public void UpdatePlayersRank()
        {
            List<Team> ListTeamByTotalMagic = new List<Team>(DicTeam.Values);
            ListTeamByTotalMagic.Sort((FirstTeam, SecondTeam) =>
            {
                int MagicComparison = SecondTeam.TotalMagic.CompareTo(FirstTeam.TotalMagic);
                if (MagicComparison != 0)
                {
                    return MagicComparison;
                }
                return FirstTeam.TeamIndex.CompareTo(SecondTeam.TeamIndex);
            });

            for (int P = 0; P < ListTeamByTotalMagic.Count; ++P)
            {
                ListTeamByTotalMagic[P].Rank = P + 1;
            }
        }

        /// <summary>
        /// Puts a creature on a land without any of the effects or animations of a summon.
        /// </summary>
        public void StationCreature(TerrainSorcererStreet Territory, Player CreatureOwner, CreatureCard StationedCreature)
        {
            Territory.DefendingCreature = StationedCreature;
            Territory.PlayerOwner = CreatureOwner;
            CreatureOwner.ListSummonedCreature.Add(Territory);
            ListSummonedCreature.Add(Territory);
            PlaceCreaturePiece(StationedCreature, Territory);
        }

        public void OnCreatureSummon(CreatureCard SummonedCreature, TerrainSorcererStreet ActiveTerrain, bool ActivateSummonEffects = true)
        {
            PlaceCreaturePiece(SummonedCreature, ActiveTerrain);

            if (ActivateSummonEffects || SummonedCreature.Enchant != null)
            {
                ActivateCreaturePlacement(ActiveTerrain, ActivateSummonEffects);
            }
            if (ActiveTerrain.DefendingCreature == SummonedCreature)
            {
                if (ActivateSummonEffects)
                {
                    FatigueActingCreature(SummonedCreature);
                }

                foreach (BoardMutator ActiveMutator in ListActiveMutator)
                {
                    ActiveMutator.OnCreatureSummoned(ActiveTerrain);
                }
            }
        }

        private void PlaceCreaturePiece(CreatureCard SummonedCreature, TerrainSorcererStreet ActiveTerrain)
        {
            SummonedCreature.GamePiece.SetPosition(ActiveTerrain.WorldPosition + new Vector3(TileSize.X / 2, TileSize.Y / 2, 0));

            CountCreatureElements(SummonedCreature);
        }

        private void CountCreatureElements(CreatureCard CountedCreature)
        {
            foreach (CreatureCard.ElementalAffinity CreatureElement in CountedCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity)
            {
                byte ChainValue;

                if (!DicCreatureCountByElementType.TryGetValue(CreatureElement, out ChainValue))
                {
                    DicCreatureCountByElementType.Add(CreatureElement, 1);
                }
                else
                {
                    DicCreatureCountByElementType[CreatureElement] = (byte)(ChainValue + 1);
                }
            }
        }

        public void OnCreatureDeath(CreatureCard KilledCreature)
        {
            RecordCreatureDeath(KilledCreature);
            OnCreatureRemoved(KilledCreature);
        }

        public void RecordCreatureDeath(CreatureCard Creature)
        {
            LastDestroyedCreaturePath = Creature.Path;
            TotalCreaturesDestroyed++;
            GlobalSorcererStreetBattleContext.TotalCreaturesDestroyed = TotalCreaturesDestroyed;
            foreach (Player RewardedPlayer in ListPlayer)
            {
                RewardedPlayer.Gold += RewardedPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).CreatureDeathReward;
            }
        }

        private void OnCreatureRemoved(CreatureCard Creature)
        {
            Creature.ClearEnchant();
            UncountCreatureElements(Creature);
        }

        private void UncountCreatureElements(CreatureCard UncountedCreature)
        {
            foreach (CreatureCard.ElementalAffinity CreatureElement in UncountedCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity)
            {
                byte ChainValue;

                if (!DicCreatureCountByElementType.TryGetValue(CreatureElement, out ChainValue))
                {
                    DicCreatureCountByElementType.Add(CreatureElement, 0);
                }
                else
                {
                    DicCreatureCountByElementType[CreatureElement] = (byte)Math.Max(0, ChainValue - 1);
                }
            }
        }

        public void ReplaceDefendingCreature(TerrainSorcererStreet Territory, CreatureCard ReplacementCreature)
        {
            UncountCreatureElements(Territory.DefendingCreature);
            Territory.DefendingCreature = ReplacementCreature;
            CountCreatureElements(ReplacementCreature);
        }

        public override void TogglePreview(bool UsePreview)
        {
            ShowUnits = UsePreview;
            if (MenuHelper.sprArrowUp == null)
            {
                MenuHelper.Init(Content);
            }

            if (!UsePreview)
            {
                //Reset game
                if (IsInit)
                {
                    Init();
                }
            }

            if (!IsServer)
            {
                ListBackground.Clear();
                ListForeground.Clear();

                for (int B = 0; B < ListBackgroundsPath.Count; B++)
                {
                    ListBackground.Add(AnimationBackground.LoadAnimationBackground(ListBackgroundsPath[B], Content, GraphicsDevice));
                }

                for (int F = 0; F < ListForegroundsPath.Count; F++)
                {
                    ListForeground.Add(AnimationBackground.LoadAnimationBackground(ListForegroundsPath[F], Content, GraphicsDevice));
                }
            }

            LayerManager.TogglePreview(UsePreview);
            MapEnvironment.Reset();
        }

        public void Reset()
        {
            LayerManager.LayerHolderDrawable.Reset();
            MapEnvironment.Reset();
        }

        public override bool CheckForObstacleAtPosition(Vector3 Position, Vector3 Displacement)
        {
            return false;
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetAudio.Update(this);
            GlobalSorcererStreetBattleContext.AbilityPlayback.UpdateCompletingAbilitySounds();
            SorcererStreetParams.Map = this;

            if (OnlineCommunicationClient != null)
            {
                OnlineCommunicationClient.ExecuteDelayedScripts();

                if (KeyboardHelper.KeyPressed(Microsoft.Xna.Framework.Input.Keys.Enter))
                {
                    IsChatOpen = !IsChatOpen;

                }
                if (IsChatOpen)
                {
                    ChatHelper.UpdateChat(gameTime, OnlineCommunicationClient.Chat, ChatInput);
                }
            }

            if (!IsFrozen)
            {
                GlobalSorcererStreetBattleContext.DrawMessage.Update();
                RelocationLandChanges.Update(gameTime);
                LandEffects.Update(gameTime);
                DirectionArrows.Update(gameTime);
                PlayerMovements.Update(gameTime);
                CreatureActions.Update(gameTime);
                MenuHelper.UpdateAnimationTimer(gameTime);

                if (ShowUnits)
                {
                    MapEnvironment.Update(gameTime);
                    // A platform takes the light and the weather of its board.
                    if (!IsAPlatform)
                    {
                        UpdateWeather(gameTime);
                        UpdateDaylight();
                    }
                }

                if (Show3DObjects)
                {
                    for (int B = 0; B < ListBackground.Count; ++B)
                    {
                        ListBackground[B].Update(gameTime);
                    }

                    for (int F = 0; F < ListForeground.Count; ++F)
                    {
                        ListForeground[F].Update(gameTime);
                    }
                }

                LayerManager.Update(gameTime);

                foreach (BoardPlatform ActivePlatform in ListBoardPlatform)
                {
                    ActivePlatform.MovePieces(ListPlayer);
                }

                if (GlobalSorcererStreetBattleContext.Background != null)
                {
                    GlobalSorcererStreetBattleContext.Background.Update(gameTime);
                }

                UpdateCursorVisiblePosition(gameTime);

                if (!IsOnTop || IsAPlatform)//Everything should be handled by the main map.
                {
                    return;
                }

                if (!IsInit)
                {
                    Init();
                }
                if (OpeningCinematic != null)
                {
                    if (OpeningCinematic.Alive)
                    {
                        return;
                    }

                    OpeningCinematic = null;
                    Camera3DOverride = null;
                    RequireFocus = true;
                    StartOpeningTurn();
                }
                if (ClosingCinematic != null)
                {
                    if (ClosingCinematic.Alive)
                    {
                        return;
                    }

                    ClosingCinematic = null;
                    LeaveMatch();
                    return;
                }

                if (MovementAnimation.Count > 0)
                {
                    MovementAnimation.MoveSquad(gameTime, this, WalkTilesPerSecond);
                }
                if (!MovementAnimation.IsBlocking || MovementAnimation.Count == 0)
                {
                    UpdateMutators(gameTime);
                    GameRule.Update(gameTime);
                    ShowPendingCreatureHPChanges();
                }

                foreach (BattleMapPlatform ActivePlatform in ListPlatform)
                {
                    ActivePlatform.Update(gameTime);
                }
            }
        }

        public override void Update(double ElapsedSeconds)
        {
            GameTime UpdateTime = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(ElapsedSeconds));

            if (!IsInit)
            {
                if (ListGameScreen.Count == 0)
                {
                    Load();
                    Init();
                    TogglePreview(true);

                    if (ListGameScreen.Count == 0)
                    {
                    }
                    else
                    {
                        IsInit = false;
                    }
                }
                else
                {
                    ListGameScreen[0].Update(UpdateTime);
                    if (!ListGameScreen[0].Alive)
                    {
                        ListGameScreen.RemoveAt(0);
                    }

                    if (ListGameScreen.Count == 0)
                    {
                        IsInit = true;
                    }
                }
            }

            if (!GameGroup.IsGameReady)
            {
                return;
            }

            if (!IsServer)
            {
                LayerManager.Update(UpdateTime);
            }

            UpdateMutators(UpdateTime);
            if (!ListPlayer[ActivePlayerIndex].IsPlayerControlled && ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().Update(UpdateTime);
            }
            ShowPendingCreatureHPChanges();
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            if (IsCinematicCoveringBoard())
            {
                return;
            }

            g.GraphicsDevice.SetRenderTarget(null);
            if (GlobalSorcererStreetBattleContext.Background != null)
            {
                GlobalSorcererStreetBattleContext.Background.Prepare(GraphicsDevice.PresentationParameters.BackBufferWidth, GraphicsDevice.PresentationParameters.BackBufferHeight);
            }
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            GraphicsDevice.Clear(Color.Black);

            LayerManager.BeginDraw(g);

            g.End();

            if (IsOnTop)
            {
                if (ListActionMenuChoice.HasMainPanel)
                {
                    ListActionMenuChoice.Last().BeginDraw(g);
                }
            }

            foreach (BattleMapPlatform ActivePlatform in ListPlatform)
            {
                ActivePlatform.BeginDraw(g);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (!IsInit || IsCinematicCoveringBoard())
            {
                return;
            }

            if (!IsAPlatform)
            {
                g.GraphicsDevice.Clear(Color.Black);
            }

            //Handle screen shaking.
            if (IsShaking)
            {
                g.End();
                ResizeShakingRenderTarget();
                GraphicsDevice.SetRenderTarget(ShakingRenderTraget);
                g.Begin();
            }

            if (IsBattleCoveringBoard())
            {
                g.End();
                g.Begin();
                GlobalSorcererStreetBattleContext.Background.Draw(g, Constants.Width, Constants.Height);
            }
            else
            {
                DrawBoard(g);
            }

            GameRule.Draw(g);
            if (IsOnTop)
            {
                if (ListActionMenuChoice.HasMainPanel)
                {
                    ListActionMenuChoice.Last().Draw(g);
                }
            }

            GlobalSorcererStreetBattleContext.DrawMessage.Draw(g, fntMenuText, Content);
            if (OnlineCommunicationClient != null && IsChatOpen)
            {
                ChatHelper.DrawChat(g, fntMenuText, OnlineCommunicationClient.Chat, ChatInput);
            }

        #region Handle screen shaking.
            if (IsShaking)
            {
                g.End();
                //Switches rendertarget back to backbuffer
                GraphicsDevice.SetRenderTarget(null);
                GraphicsDevice.Clear(Color.Black);
                g.Begin();
                // counter is a float initially set to zero
                ShakeCounter += 0.45f;
                Vector2 Translation = new Vector2(ShakeOffsetX + ShakeAngleVariation.X * (float)Math.Sin(ShakeCounter), ShakeOffsetY + ShakeAngleVariation.Y * (float)Math.Sin(ShakeCounter));
                //Reached the peak of the sin function.
                if (ShakeCounter >= MathHelper.PiOver2)
                {
                    //Remember where and how the shake ended.
                    ShakeOffsetX = ShakeOffsetX + ShakeAngleVariation.X;
                    ShakeOffsetY = ShakeOffsetY + ShakeAngleVariation.Y;
                    //Calculate new shake angle.
                    ShakeAngle = (ShakeAngle + 150 + RandomHelper.Next(60)) % 360;
                    float Angle = MathHelper.ToRadians(ShakeAngle);
                    ShakeAngleVariation.X = (float)Math.Cos(Angle);
                    ShakeAngleVariation.Y = (float)Math.Sin(Angle);
                    float DestinationX = ShakeRadiusMax * ShakeAngleVariation.X;
                    float DestinationY = ShakeRadiusMax * ShakeAngleVariation.Y;
                    ShakeAngleVariation.X = DestinationX - ShakeOffsetX;
                    ShakeAngleVariation.Y = DestinationY - ShakeOffsetY;
                    ShakeCounter = 0;
                    if (IsShakingEnded)
                    {
                        IsShaking = false;
                    }
                }

                Vector2 ShakenScale = new Vector2(Constants.Width / Convert.ToSingle(ShakingRenderTraget.Width), Constants.Height / Convert.ToSingle(ShakingRenderTraget.Height));
                g.Draw(ShakingRenderTraget, Translation, null, Color.White, 0.0f, Vector2.Zero, ShakenScale, SpriteEffects.None, 0.9f);
            }

        #endregion
        #region Handle fade to black
            if (FadeIsActive)
            {
                g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), Color.FromNonPremultiplied(0, 0, 0, (int)FadeAlpha));
            }
        #endregion
        }

        private void ResizeShakingRenderTarget()
        {
            int ScreenWidth = GraphicsDevice.PresentationParameters.BackBufferWidth;
            int ScreenHeight = GraphicsDevice.PresentationParameters.BackBufferHeight;
            if (ShakingRenderTraget != null)
            {
                if (ShakingRenderTraget.Width == ScreenWidth && ShakingRenderTraget.Height == ScreenHeight)
                {
                    return;
                }

                ShakingRenderTraget.Dispose();
            }

            ShakingRenderTraget = new RenderTarget2D(GraphicsDevice, ScreenWidth, ScreenHeight, false, GraphicsDevice.PresentationParameters.BackBufferFormat, DepthFormat.Depth24);
        }

        public void WriteTerritory(ByteWriter BW, MovementAlgorithmTile Territory)
        {
            BW.AppendInt32((int)Math.Floor(Territory.WorldPosition.X / TileSize.X));
            BW.AppendInt32((int)Math.Floor(Territory.WorldPosition.Y / TileSize.Y));
            BW.AppendFloat(Territory.WorldPosition.Z);
        }

        public TerrainSorcererStreet ReadTerritory(ByteReader BR)
        {
            int BoardCellX = BR.ReadInt32();
            int BoardCellY = BR.ReadInt32();
            float WorldZ = BR.ReadFloat();
            return GetTerrain(new Vector3(BoardCellX * TileSize.X, BoardCellY * TileSize.Y, WorldZ));
        }

        /// <summary>
        /// Every square of the board, the ones on its platforms included.
        /// </summary>
        public List<TerrainSorcererStreet> GetBoardSquares()
        {
            List<TerrainSorcererStreet> ListBoardSquare = new List<TerrainSorcererStreet>();
            AddSquares(ListBoardSquare, LayerManager.ListLayer);
            foreach (BoardPlatform ActivePlatform in ListBoardPlatform)
            {
                AddSquares(ListBoardSquare, ActivePlatform.PlatformMap.LayerManager.ListLayer);
            }

            return ListBoardSquare;
        }

        private static void AddSquares(List<TerrainSorcererStreet> ListBoardSquare, List<MapLayer> ListLayer)
        {
            foreach (MapLayer SquareLayer in ListLayer)
            {
                foreach (TerrainSorcererStreet Square in SquareLayer.ArrayTerrain)
                {
                    ListBoardSquare.Add(Square);
                }
            }
        }

        public TerrainSorcererStreet GetPlatformSquare(Vector3 WorldPosition)
        {
            foreach (BoardPlatform ActivePlatform in ListBoardPlatform)
            {
                TerrainSorcererStreet PlatformSquare = ActivePlatform.GetSquare(WorldPosition);
                if (PlatformSquare != null)
                {
                    return PlatformSquare;
                }
            }

            return null;
        }

        public TerrainSorcererStreet GetTerrain(Vector3 GridPosition)
        {
            TerrainSorcererStreet PlatformSquare = GetPlatformSquare(GridPosition);
            if (PlatformSquare != null)
            {
                return PlatformSquare;
            }

            GridPosition = ConvertToGridPosition(GridPosition);

            if (GridPosition.X < 0 || GridPosition.X >= MapSize.X || GridPosition.Y < 0 || GridPosition.Y >= MapSize.Y || GridPosition.Z < 0 || GridPosition.Z >= LayerManager.ListLayer.Count)
            {
                return null;
            }

            TerrainSorcererStreet TemporaryTerrain;
            if (DicTemporaryTerrain.TryGetValue(GridPosition, out TemporaryTerrain))
            {
                return TemporaryTerrain;
            }

            return LayerManager.ListLayer[(int)GridPosition.Z].ArrayTerrain[(int)GridPosition.X, (int)GridPosition.Y];
        }

        public Vector3 GetNextLayerTile(MovementAlgorithmTile StartingPosition, int GridOffsetX, int GridOffsetY, float MaxClearance, float ClimbValue,
            out List<MovementAlgorithmTile> ListLayerPossibility)
        {
            ListLayerPossibility = new List<MovementAlgorithmTile>();
            int NextX = (int)Math.Floor(StartingPosition.WorldPosition.X / TileSize.X) + GridOffsetX;
            int NextY = (int)Math.Floor(StartingPosition.WorldPosition.Y / TileSize.Y) + GridOffsetY;

            if (NextX < 0 || NextX >= MapSize.X || NextY < 0 || NextY >= MapSize.Y)
            {
                return StartingPosition.WorldPosition;
            }

            byte CurrentTerrainIndex = StartingPosition.TerrainTypeIndex;

            float CurrentZ = StartingPosition.WorldPosition.Z;

            MovementAlgorithmTile ClosestLayerIndexDown = null;
            MovementAlgorithmTile ClosestLayerIndexUp = StartingPosition;
            float ClosestTerrainDistanceDown = float.MaxValue;
            float ClosestTerrainDistanceUp = float.MinValue;

            bool IsOnUsableTerrain = CurrentTerrainIndex > 0;

            for (int L = 0; L < LayerManager.ListLayer.Count; L++)
            {
                MovementAlgorithmTile NextTerrain = GetTerrain(new Vector3(NextX * TileSize.X, NextY * TileSize.Y, L * LayerHeight));
                byte NextTerrainIndex = NextTerrain.TerrainTypeIndex;
                bool IsNextTerrainnUsable = NextTerrainIndex > 0;

                Terrain PreviousTerrain = GetTerrain(new Vector3(StartingPosition.WorldPosition.X, StartingPosition.WorldPosition.Y, L));
                bool IsPreviousTerrainnUsable = PreviousTerrain.TerrainTypeIndex > 0;

                if (L > StartingPosition.LayerIndex && PreviousTerrain.TerrainTypeIndex == 0)//Void, abort
                {
                    break;
                }

                float NextTerrainZ = NextTerrain.WorldPosition.Z;

                //Check lower or higher neighbors if on solid ground
                if (IsOnUsableTerrain)
                {
                    if (IsNextTerrainnUsable)
                    {
                        //Prioritize going downward
                        if (NextTerrainZ <= CurrentZ)
                        {
                            float ZDiff = CurrentZ - NextTerrainZ;
                            if (ZDiff <= ClosestTerrainDistanceDown && HasEnoughClearance(NextTerrainZ, NextX, NextY, L, MaxClearance))
                            {
                                ClosestTerrainDistanceDown = ZDiff;
                                ClosestLayerIndexDown = NextTerrain;
                                ListLayerPossibility.Add(NextTerrain);
                            }
                        }
                        else
                        {
                            float ZDiff = NextTerrainZ - CurrentZ;
                            if (ZDiff >= ClosestTerrainDistanceUp && ZDiff <= ClimbValue)
                            {
                                if (IsPreviousTerrainnUsable)
                                {
                                    ClosestTerrainDistanceUp = ZDiff;
                                    ClosestLayerIndexUp = NextTerrain;
                                    ListLayerPossibility.Add(NextTerrain);
                                }
                            }
                        }
                    }
                }
                //Already in void, check for any neighbors
                else
                {
                    if (NextTerrainZ == StartingPosition.LayerIndex && NextTerrainIndex == CurrentTerrainIndex)
                    {
                        return NextTerrain.WorldPosition;
                    }
                    //Prioritize going upward
                    else if (NextTerrainZ > StartingPosition.LayerIndex)
                    {
                        float ZDiff = NextTerrainZ - CurrentZ;
                        if (ZDiff < ClosestTerrainDistanceUp && ZDiff <= ClimbValue)
                        {
                            ClosestTerrainDistanceUp = ZDiff;
                            ClosestLayerIndexUp = NextTerrain;
                            ListLayerPossibility.Add(NextTerrain);
                        }
                    }
                }
            }

            if (ClosestLayerIndexDown != null)
            {
                return ClosestLayerIndexDown.WorldPosition;
            }
            else
            {
                return ClosestLayerIndexUp.WorldPosition;
            }
        }

        private bool HasEnoughClearance(float CurrentZ, int NextX, int NextY, int StartLayer, float MaxClearance)
        {
            for (int L = StartLayer + 1; L < LayerManager.ListLayer.Count; L++)
            {
                Terrain ActiveTerrain = GetTerrain(new Vector3(NextX, NextY, L));

                byte NextTerrainType = ActiveTerrain.TerrainTypeIndex;
                float NextTerrainZ = ActiveTerrain.WorldPosition.Z;

                float ZDiff = NextTerrainZ - CurrentZ;

                if (NextTerrainType > 0 && ZDiff < MaxClearance)
                {
                    return false;
                }
            }

            return true;
        }

        public void CenterCamera()
        {
            if (ListPlayer[ActivePlayerIndex].GamePiece.X < Camera2DPosition.X || ListPlayer[ActivePlayerIndex].GamePiece.Y < Camera2DPosition.Y
                || ListPlayer[ActivePlayerIndex].GamePiece.X >= Camera2DPosition.X + ScreenSize.X || ListPlayer[ActivePlayerIndex].GamePiece.Y >= Camera2DPosition.Y + ScreenSize.Y)
            {
                PushScreen(new CenterOnSquadCutscene(null, this, ListPlayer[ActivePlayerIndex].GamePiece.Position));
            }
        }

        public MapAttackTarget CheckForEnemies(int ActivePlayerIndex, Vector3 PositionToCheck, bool FriendlyFire)
        {
            for (int P = 0; P < ListPlayer.Count; P++)
            {
                int TargetFound = CheckForTargetAtPosition(P, PositionToCheck, Vector3.Zero);

                if (TargetFound >= -1 && (FriendlyFire || ListPlayer[ActivePlayerIndex].TeamIndex != ListPlayer[P].TeamIndex))
                {
                    return new MapAttackTarget(P, TargetFound);
                }
            }

            return null;
        }

        public int CheckForTargetAtPosition(int PlayerIndex, Vector3 Position, Vector3 Displacement)
        {
            if (ListPlayer[PlayerIndex].TeamIndex < 0)
            {
                return -2;
            }

            Vector3 FinalPosition = Position + Displacement;
            if (FinalPosition.X < 0 || FinalPosition.X >= MapSize.X || FinalPosition.Y < 0 || FinalPosition.Y >= MapSize.Y)
            {
                return -2;
            }

            Player ActivePlayer = ListPlayer[PlayerIndex];
            if (ActivePlayer.GamePiece.Position.X == FinalPosition.X && ActivePlayer.GamePiece.Position.Y == FinalPosition.Y)
            {
                return -1;
            }
            else
            {
                for (int C = 0; C < ActivePlayer.ListSummonedCreature.Count; C++)
                {
                    SorcererStreetUnit ActiveCreature = ActivePlayer.ListSummonedCreature[C].DefendingCreature.GamePiece;
                    if (ActiveCreature.Position.X == FinalPosition.X && ActiveCreature.Position.Y == FinalPosition.Y)
                    {
                        return C;
                    }
                }
            }

            return -2;
        }

        public void AttackWithExplosion(int ActivePlayerIndex, SorcererStreetUnit Owner, ExplosionOptions ExplosionOption, Vector3 Position)
        {
            Stack<MapAttackTarget> ListAttackTarget = new Stack<MapAttackTarget>();

            for (float X = -ExplosionOption.ExplosionRadius; X < ExplosionOption.ExplosionRadius; ++X)
            {
                for (float Y = -ExplosionOption.ExplosionRadius; Y < ExplosionOption.ExplosionRadius; ++Y)
                {
                    for (float Z = -ExplosionOption.ExplosionRadius; Z < ExplosionOption.ExplosionRadius; ++Z)
                    {
                        if (Math.Abs(X) + Math.Abs(Y) + Math.Abs(Z) < ExplosionOption.ExplosionRadius)
                        {
                            MapAttackTarget ActiveTarget = CheckForEnemies(ActivePlayerIndex, new Vector3(Position.X + X, Position.Y + Y, Position.Z + Z), true);

                            if (ActiveTarget != null)
                            {
                                ListAttackTarget.Push(ActiveTarget);
                            }
                        }
                    }
                }
            }

            if (ListAttackTarget.Count > 0)
            {
                foreach (MapAttackTarget ActiveTarget in ListAttackTarget)
                {
                    if (ActiveTarget.TerritoryIndex >= 0)
                    {
                        SorcererStreetUnit CreatureToKill = ListPlayer[ActiveTarget.PlayerIndex].ListSummonedCreature[ActiveTarget.TerritoryIndex].DefendingCreature.GamePiece;

                        TerrainSorcererStreet SquadTerrain = GetTerrain(CreatureToKill.Position);

                        Vector3 FinalSpeed = new Vector3(CreatureToKill.Position.X - Position.X, CreatureToKill.Position.Y - Position.Y, SquadTerrain.WorldPosition.Z - Position.Z);

                        float DiffTotal = FinalSpeed.Length() / 3f;

                        if (DiffTotal < ExplosionOption.ExplosionRadius)
                        {
                            float WindForce = 1 - (DiffTotal / ExplosionOption.ExplosionRadius);
                            float WindValue = ExplosionOption.ExplosionWindPowerAtEdge + WindForce * (ExplosionOption.ExplosionWindPowerAtCenter - ExplosionOption.ExplosionWindPowerAtEdge);

                            FinalSpeed.Normalize();

                            FinalSpeed *= WindValue;
                            CreatureToKill.Speed = FinalSpeed;

                            if (CreatureToKill.IsOnGround)
                            {
                                CreatureToKill.SetPosition(SquadTerrain.WorldPosition + new Vector3(0.5f, 0.5f, 0f));
                                if (FinalSpeed.Z < 0)
                                {
                                    CreatureToKill.IsOnGround = false;
                                }
                            }
                        }
                    }

                    AttackDirectly(ActivePlayerIndex, new List<Vector3>(), ListAttackTarget);
                }
            }
        }

        public void AttackDirectly(int ActivePlayerIndex, List<Vector3> ListMVHoverPoints, Stack<MapAttackTarget> ListMAPAttackTarget)
        {
            if (ListMAPAttackTarget.Count > 0)
            {
                foreach (MapAttackTarget FirstEnemy in ListMAPAttackTarget)
                {
                }
            }
        }

        public Stack<MapAttackTarget> GetEnemies(bool FriendlyFire, List<MovementAlgorithmTile> ListAttackPosition)
        {
            Stack<MapAttackTarget> ListMAPAttackTarget = new Stack<MapAttackTarget>();

            for (int P = 0; P < ListPlayer.Count; P++)
            {
                for (int I = 0; I < ListAttackPosition.Count; I++)
                {
                    //Find if a Unit is under the cursor.
                    int TargetIndex = CheckForTargetAtPosition(P, ListAttackPosition[I].WorldPosition, Vector3.Zero);
                    //If one was found.
                    if (TargetIndex >= 0 && (FriendlyFire || ListPlayer[ActivePlayerIndex].TeamIndex != ListPlayer[P].TeamIndex))
                    {
                        ListMAPAttackTarget.Push(new MapAttackTarget(P, TargetIndex));
                    }
                }
            }

            return ListMAPAttackTarget;
        }

        public List<MovementAlgorithmTile> GetAllTerrain(UnitMapComponent ActiveUnit, SorcererStreetMap ActiveMap)
        {
            List<MovementAlgorithmTile> ListTerrainFound = new List<MovementAlgorithmTile>();
            for (int X = 0; X < ActiveUnit.ArrayMapSize.GetLength(0); ++X)
            {
                for (int Y = 0; Y < ActiveUnit.ArrayMapSize.GetLength(1); ++Y)
                {
                    if (ActiveUnit.ArrayMapSize[X, Y])
                    {
                        ListTerrainFound.Add(ActiveMap.LayerManager.ListLayer[(int)ActiveUnit.Z].ArrayTerrain[(int)ActiveUnit.X + X, (int)ActiveUnit.Y + Y]);
                    }
                }
            }

            return ListTerrainFound;
        }

        public List<MovementAlgorithmTile> GetAttackChoice(SorcererStreetUnit ActiveSquad, int RangeMaximum)
        {
            SorcererStreetMap ActiveMap = this;
            if (ActivePlatform != null)
            {
                ActiveMap = (SorcererStreetMap)ActivePlatform.Map;
            }

            //Init A star.
            List<MovementAlgorithmTile> ListAllNode = Pathfinder.FindPath(GetAllTerrain(ActiveSquad, ActiveMap), ActiveSquad, ActiveSquad.UnitStat, RangeMaximum, true);

            List<MovementAlgorithmTile> ListMovementChoice = new List<MovementAlgorithmTile>();

            for (int N = 0; N < ListAllNode.Count; N++)
            {
                ListAllNode[N].ParentTemp = null;//Unset parents
                ListAllNode[N].MovementCost = 0;

                if (ListAllNode[N].TerrainTypeIndex == UnitStats.TerrainWallIndex || ListAllNode[N].TerrainTypeIndex == UnitStats.TerrainVoidIndex)
                {
                    continue;
                }

                ListMovementChoice.Add(ListAllNode[N]);
            }

            return ListMovementChoice;
        }

        public void SelectMAPEnemies(int ActivePlayerIndex, int ActiveSquadIndex, MAPAttackAttributes MAPAttributes, List<Vector3> ListMVHoverPoints, List<MovementAlgorithmTile> ListAttackChoice)
        {
            if (MAPAttributes.Delay > 0)
            {
                SorcererStreetUnit ActiveSquad = ListPlayer[ActivePlayerIndex].ListSummonedCreature[ActiveSquadIndex].DefendingCreature.GamePiece;
                ListDelayedAttack.Add(new DelayedAttack(ActiveSquad, ActivePlayerIndex, ListAttackChoice));
                ListActionMenuChoice.RemoveAllSubActionPanels();
                ActiveSquad.EndTurn();
            }
            else
            {
                Stack<MapAttackTarget> ListMAPAttackTarget = GetEnemies(MAPAttributes.FriendlyFire, ListAttackChoice);

                if (ListMAPAttackTarget.Count > 0)
                {
                    SorcererStreetParams.GlobalContext.ArrayAttackPosition = ListAttackChoice.ToArray();

                    AttackDirectly(ActivePlayerIndex, ListMVHoverPoints, ListMAPAttackTarget);
                }
            }
        }

        public override void Init()
        {
            if (IsAPlatform)
            {
                base.Init();
                return;
            }

            foreach (Player ActivePlayer in ListPlayer)
            {
                if (ActivePlayer.TeamIndex >= 0 && ActivePlayer.TeamIndex < ListMultiplayerColor.Count)
                {
                    ActivePlayer.Color = ListMultiplayerColor[ActivePlayer.TeamIndex];
                }
            }

            SymbolEconomy.Initialize();
            ShrineEventDraw.Reset();
            GameRule.Init();

            base.Init();
            if (OpeningCinematic == null && !IsEditor)
            {
                StartOpeningTurn();
            }
        }

        private bool IsBattleCoveringBoard()
        {
            return GlobalSorcererStreetBattleContext.Background != null && GlobalSorcererStreetBattleContext.Background.Opacity >= 1;
        }

        /// <summary>
        /// The board without the panels of the match.
        /// </summary>
        public void DrawBoard(CustomSpriteBatch g)
        {
            if (ListBackground.Count > 0 && Show3DObjects)
            {
                g.End();
                g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
                g.GraphicsDevice.BlendState = BlendState.AlphaBlend;
                g.GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
                g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
                for (int B = 0; B < ListBackground.Count; B++)
                {
                    ListBackground[B].Draw(g, Constants.Width, Constants.Height);
                    Camera3D BackgroundCamera = Camera3D;
                    if (Camera3DOverride != null)
                    {
                        BackgroundCamera = Camera3DOverride;
                    }
                    ListBackground[B].Draw3D(BackgroundCamera, Matrix.CreateTranslation(new Vector3(0, 0, 0)));
                }

                g.Begin();
                Daylight.DrawLight(g, Daylight.Tint);
            }

            LayerManager.Draw(g);

            foreach (BoardPlatform ActivePlatform in ListBoardPlatform)
            {
                ActivePlatform.Draw(g, Camera3D, Camera3DOverride);
            }

            if (LayerManager.IsBoardShownIn3D())
            {
                DrawMagicEffects(g.GraphicsDevice);
            }

            DrawWeather(g);

            if (ListForeground.Count > 0)
            {
                g.End();
                for (int F = 0; F < ListForeground.Count; F++)
                {
                    ListForeground[F].Draw(g, Constants.Width, Constants.Height);
                }

                g.Begin();
            }

            foreach (BoardMutator ActiveMutator in ListActiveMutator)
            {
                ActiveMutator.DrawBoard(g);
            }
        }

        /// <summary>
        /// The effects are centered on the feet of their target, so they are drawn in front of the squares that would hide their lower half.
        /// </summary>
        private void DrawMagicEffects(GraphicsDevice g)
        {
            Viewport BoardViewport = g.Viewport;
            Viewport EffectViewport = BoardViewport;
            EffectViewport.MaxDepth = MagicEffectMaximumDepth;
            g.Viewport = EffectViewport;
            g.DepthStencilState = DepthStencilState.Default;
            g.SamplerStates[0] = SamplerState.LinearWrap;

            Camera3D ShownCamera = GetShownCamera();
            if (ListActionMenuChoice.HasMainPanel && ListActionMenuChoice.Last() is ActionPanelSpellAnimation SpellPanel)
            {
                SpellPanel.DrawEffect(ShownCamera.View, ShownCamera.Projection);
            }

            if (ActiveShrineEventAnimation != null)
            {
                ActiveShrineEventAnimation.DrawEffect(g, ShownCamera.View, ShownCamera.Projection);
            }

            g.DepthStencilState = DepthStencilState.Default;
            g.Viewport = BoardViewport;
        }

        private void DrawWeather(CustomSpriteBatch g)
        {
            if (!LayerManager.IsBoardShownIn3D())
            {
                // A flat 2D board already has the color of the hour, only the clouds and the lightning are missing.
                Daylight.DrawLight(g, ShownWeather.GetLight(Vector3.One));
            }

            ShownWeather.Draw(g, GetShownCamera(), Daylight.Tint);
        }

        public void DrawWeatherBehindSquares(GraphicsDevice g)
        {
            ShownWeather.DrawBehindSquares(g, GetShownCamera(), Daylight.Tint);
        }

        private Camera3D GetShownCamera()
        {
            if (Camera3DOverride != null)
            {
                return Camera3DOverride;
            }

            return Camera3D;
        }

        private bool IsCinematicCoveringBoard()
        {
            if (OpeningCinematic != null && OpeningCinematic.Alive)
            {
                return true;
            }

            return ClosingCinematic != null && ClosingCinematic.Alive;
        }

        // The introduction films the board, so its weather goes on.
        private bool IsBoardIntroductionPlaying()
        {
            return OpeningCinematic != null && OpeningCinematic.IsFilmingWorld();
        }

        public Player GetStoryPlayer()
        {
            foreach (Player LocalPlayer in ListPlayer)
            {
                if (LocalPlayer.IsPlayerControlled && !LocalPlayer.IsOnline)
                {
                    return LocalPlayer;
                }
            }

            if (ListPlayer.Count > 0)
            {
                return ListPlayer[0];
            }

            return null;
        }

        public bool CanPlayOpeningCinematic()
        {
            if (IsServer || !IsOfflineOrServer || GameRule.Name == ArcadeGameInfo.ModeName)
            {
                return false;
            }

            if (OpeningCinematic != null)
            {
                return !OpeningCinematic.Alive;
            }

            return !IsInit;
        }

        public SorcererStreetCinematicScreen PlayOpeningCinematic(string SceneFile)
        {
            string ScenePath = ContentPaths.GetReadPath(Path.Combine("Content/Scenes/Sorcerer Street", SceneFile));
            OpeningCinematic = new SorcererStreetCinematicScreen(ScenePath, GetStoryPlayer());
            PushScreen(OpeningCinematic);
            return OpeningCinematic;
        }

        /// <summary>
        /// Films the board before the first turn. The music of the board starts with it and goes on in the match.
        /// </summary>
        public SorcererStreetCinematicScreen PlayBoardIntroduction(string SceneFile)
        {
            string ScenePath = ContentPaths.GetReadPath(Path.Combine("Content/Scenes/Sorcerer Street", SceneFile));
            BoardSceneWorld FilmedBoard = new BoardSceneWorld(this);
            OpeningCinematic = new SorcererStreetCinematicScreen(ScenePath, GetStoryPlayer(), FilmedBoard);
            Camera3DOverride = FilmedBoard.SceneCamera;
            // Under the scene, the board still moves with its fires, its water and its weather.
            RequireFocus = false;
            SorcererStreetAudio.PlayBoardMusic(this);
            PushScreen(OpeningCinematic);
            return OpeningCinematic;
        }

        public bool CanPlayClosingCinematic()
        {
            if (IsServer || !IsOfflineOrServer || GameRule.Name == ArcadeGameInfo.ModeName)
            {
                return false;
            }

            return ClosingCinematic == null || !ClosingCinematic.Alive;
        }

        public SorcererStreetCinematicScreen PlayClosingCinematic(string SceneFile)
        {
            string ScenePath = ContentPaths.GetReadPath(Path.Combine("Content/Scenes/Sorcerer Street", SceneFile));
            ClosingCinematic = new SorcererStreetCinematicScreen(ScenePath, GetStoryPlayer());
            PushScreen(ClosingCinematic);
            return ClosingCinematic;
        }

        public void FinishMatch(Player Winner)
        {
            MatchWinner = Winner;
            ListActionMenuChoice.RemoveAllActionPanels();

            switch (GameRule.Name)
            {
                case CampaignGameInfo.ModeName:
                case ArcadeGameInfo.ModeName:
                    CampaignGameRule.OpenMatchOverPhase(this, Winner);
                    break;

                default:
                    MatchResults.GiveGainsAndShowResults(this, Winner, new List<BookCovers.Cover>());
                    break;
            }
        }

        public bool IsMatchOver()
        {
            return MatchWinner != null;
        }

        public Player GetMatchWinner()
        {
            return MatchWinner;
        }

        public bool IsClosingCinematicPlaying()
        {
            return ClosingCinematic != null;
        }

        public void LeaveMatch()
        {
            if (OnlineClient != null)
            {
                OnlineClient.Host.IsGameReady = false;
            }

            RemoveScreen(this);
        }

        private void StartOpeningTurn()
        {
            MatchStartTime = DateTime.Now;

            if (IsOnlineClient)
            {
                if (ListAllPlayer[0].OnlinePlayerType == OnlinePlayerBase.PlayerTypePlayer)
                {
                    ListActionMenuChoice.Add(new ActionPanelPlayerDefault(this));
                }
            }
            else if (IsClient && ListPlayer.Count > 0)
            {
                ListActionMenuChoice.Add(new ActionPanelPlayerDefault(this));
                GlobalPlayerContext.SetPlayer(ActivePlayerIndex, ListPlayer[ActivePlayerIndex]);
            }

            OnNewTurn();
            MapEnvironment.OnNewPlayerPhase();
            SorcererStreetAudio.PlayBoardMusic(this);
            SorcererStreetAudio.PlayTurnStart(this);
            UpdateMapEvent(EventTypeMatchStart, 0);
        }

        /// <summary>
        /// Move the cursor on the map.
        /// </summary>
        /// <returns>Returns true if the cursor was moved</returns>
        public override bool CursorControl(GameTime gameTime, PlayerInput ActiveInputManager)
        {
            Point GridOffset;
            BattleMap ActiveMap;
            bool CursorMoved = CursorControlGrid(gameTime, ActiveInputManager, out GridOffset, out ActiveMap);
            if (CursorMoved)
            {
                Vector3 NextTerrain = GetNextLayerTile(ActiveMap.CursorTerrain, GridOffset.X, GridOffset.Y, 1f, 15f, out _);
                if (NextTerrain == ActiveMap.CursorTerrain.WorldPosition) //Force movement
                {
                    ActiveMap.CursorPosition.Z = NextTerrain.Z;
                    ActiveMap.CursorPosition.X = Math.Max(0, Math.Min((ActiveMap.MapSize.X - 1) * TileSize.X, NextTerrain.X + GridOffset.X * TileSize.X));
                    ActiveMap.CursorPosition.Y = Math.Max(0, Math.Min((ActiveMap.MapSize.Y - 1) * TileSize.Y, NextTerrain.Y + GridOffset.Y * TileSize.Y));
                }
                else
                {
                    ActiveMap.CursorPosition = NextTerrain;
                }

                foreach (TeleportPoint ActiveTeleport in LayerManager.ListLayer[(int)CursorPosition.Z].ListTeleportPoint)
                {
                    if (ActiveTeleport.Position.X == CursorPosition.X && ActiveTeleport.Position.Y == CursorPosition.Y)
                    {
                        CursorPosition.X = ActiveTeleport.OtherMapEntryPoint.X;
                        CursorPosition.Y = ActiveTeleport.OtherMapEntryPoint.Y;
                        CursorPosition.Z = ActiveTeleport.OtherMapEntryLayer;
                        break;
                    }
                }
            }

            if (ActiveInputManager.InputLButtonPressed())
            {
                if (ListPlayer[ActivePlayerIndex].ListSummonedCreature.Count == 0)
                {
                    return CursorMoved;
                }

                TerrainSorcererStreet ActiveSquad = null;
                int ActiveSquadIndex;
                int UnitIndex = 0;
                if (ActiveSquad != null)
                {
                    UnitIndex = ListPlayer[ActivePlayerIndex].ListSummonedCreature.IndexOf(ActiveSquad);
                }

                int StartIndex = UnitIndex;
                bool UnmovedSquadFound = false;
                do
                {
                    ++UnitIndex;
                    if (UnitIndex >= ListPlayer[ActivePlayerIndex].ListSummonedCreature.Count)
                    {
                        UnitIndex = 0;
                    }

                    if (!ListPlayer[ActivePlayerIndex].ListSummonedCreature[UnitIndex].DefendingCreature.GamePiece.IsActive
                        && ListPlayer[ActivePlayerIndex].ListSummonedCreature[UnitIndex].DefendingCreature.GamePiece.CanMove)
                    {
                        UnmovedSquadFound = true;
                    }
                }
                while (StartIndex != UnitIndex && !UnmovedSquadFound);
                if (!UnmovedSquadFound)
                {
                    do
                    {
                        if (++UnitIndex >= ListPlayer[ActivePlayerIndex].ListSummonedCreature.Count)
                        {
                            UnitIndex = 0;
                        }
                    }
                    while (!ListPlayer[ActivePlayerIndex].ListSummonedCreature[UnitIndex].DefendingCreature.GamePiece.IsActive);
                }

                ActiveSquadIndex = UnitIndex;
                CursorPosition = ActiveSquad.WorldPosition;
                CursorPositionVisible = CursorPosition;
                if (ActiveSquad.WorldPosition.X < Camera2DPosition.X || ActiveSquad.WorldPosition.Y < Camera2DPosition.Y || ActiveSquad.WorldPosition.X >= Camera2DPosition.X + ScreenSize.X
                    || ActiveSquad.WorldPosition.Y >= Camera2DPosition.Y + ScreenSize.Y)
                {
                    PushScreen(new CenterOnSquadCutscene(CenterCamera, this, ActiveSquad.WorldPosition));
                }
            }
            else if (ActiveInputManager.InputRButtonPressed())
            {
                if (ListPlayer[ActivePlayerIndex].ListSummonedCreature.Count == 0)
                {
                    return CursorMoved;
                }

                TerrainSorcererStreet ActiveSquad = null;
                int ActiveSquadIndex;
                int UnitIndex = 0;
                if (ActiveSquad != null)
                {
                    UnitIndex = ListPlayer[ActivePlayerIndex].ListSummonedCreature.IndexOf(ActiveSquad);
                }

                int StartIndex = UnitIndex;
                bool UnmovedSquadFound = false;
                do
                {
                    --UnitIndex;
                    if (UnitIndex < 0)
                    {
                        UnitIndex = ListPlayer[ActivePlayerIndex].ListSummonedCreature.Count - 1;
                    }

                    if (!ListPlayer[ActivePlayerIndex].ListSummonedCreature[UnitIndex].DefendingCreature.GamePiece.IsActive
                        && ListPlayer[ActivePlayerIndex].ListSummonedCreature[UnitIndex].DefendingCreature.GamePiece.CanMove)
                    {
                        UnmovedSquadFound = true;
                    }
                }
                while (StartIndex != UnitIndex && !UnmovedSquadFound);
                if (!UnmovedSquadFound)
                {
                    do
                    {
                        if (--UnitIndex < 0)
                        {
                            UnitIndex = ListPlayer[ActivePlayerIndex].ListSummonedCreature.Count - 1;
                        }
                    }
                    while (ListPlayer[ActivePlayerIndex].ListSummonedCreature[UnitIndex].DefendingCreature.GamePiece.IsActive);
                }

                ActiveSquadIndex = UnitIndex;
                CursorPosition = ActiveSquad.WorldPosition;
                CursorPositionVisible = CursorPosition;
                if (ActiveSquad.WorldPosition.X < Camera2DPosition.X || ActiveSquad.WorldPosition.Y < Camera2DPosition.Y || ActiveSquad.WorldPosition.X >= Camera2DPosition.X + ScreenSize.X
                    || ActiveSquad.WorldPosition.Y >= Camera2DPosition.Y + ScreenSize.Y)
                {
                    PushScreen(new CenterOnSquadCutscene(CenterCamera, this, ActiveSquad.WorldPosition));
                }
            }

            return CursorMoved;
        }

        public override void Resize(int Width, int Height)
        {
            base.Resize(Width, Height);
            Camera3D.SetAspectRatio(Width / (float)Height);
        }

        public override Vector3 ConvertToGridPosition(Vector3 WorldPosition)
        {
            Vector3 GridPosition = base.ConvertToGridPosition(WorldPosition);
            if (GridPosition.X < 0 || GridPosition.X >= MapSize.X || GridPosition.Y < 0 || GridPosition.Y >= MapSize.Y)
            {
                return GridPosition;
            }

            int GridX = (int)GridPosition.X;
            int GridY = (int)GridPosition.Y;
            int NearestSquareLayerIndex = -1;
            int NearestCellLayerIndex = -1;
            float NearestSquareDistance = float.MaxValue;
            float NearestCellDistance = float.MaxValue;

            for (int L = 0; L < LayerManager.ListLayer.Count; L++)
            {
                TerrainSorcererStreet LayerCell = LayerManager.ListLayer[L].ArrayTerrain[GridX, GridY];
                float CellDistance = Math.Abs(LayerCell.WorldPosition.Z - WorldPosition.Z);

                if (CellDistance < NearestCellDistance)
                {
                    NearestCellDistance = CellDistance;
                    NearestCellLayerIndex = L;
                }

                if (LayerCell.TerrainTypeIndex > 0 && CellDistance < NearestSquareDistance)
                {
                    NearestSquareDistance = CellDistance;
                    NearestSquareLayerIndex = L;
                }
            }

            if (NearestSquareLayerIndex >= 0)
            {
                GridPosition.Z = NearestSquareLayerIndex;
            }
            else if (NearestCellLayerIndex >= 0)
            {
                GridPosition.Z = NearestCellLayerIndex;
            }

            return GridPosition;
        }

        public override Vector3 GetFinalPosition(Vector3 WorldPosition)
        {
            foreach (BoardPlatform ActivePlatform in ListBoardPlatform)
            {
                TerrainSorcererStreet PlatformSquare = ActivePlatform.GetSquare(WorldPosition);
                if (PlatformSquare != null)
                {
                    return ActivePlatform.GetFinalPosition(WorldPosition, PlatformSquare);
                }
            }

            Vector3 GridPosition = ConvertToGridPosition(WorldPosition);
            int GridX = (int)GridPosition.X;
            int GridY = (int)GridPosition.Y;
            int LayerIndex = (int)GridPosition.Z;

            Terrain ActiveTerrain = LayerManager.ListLayer[LayerIndex].ArrayTerrain[GridX, GridY];
            DrawableTile ActiveTile = LayerManager.ListLayer[LayerIndex].ArrayTile[GridX, GridY];

            Vector2 PositionInTile = new Vector2(WorldPosition.X - ActiveTerrain.WorldPosition.X, WorldPosition.Y - ActiveTerrain.WorldPosition.Y);

            return WorldPosition + new Vector3(0, 0, ActiveTile.Terrain3DInfo.GetZOffset(PositionInTile, ActiveTerrain.Height));
        }

        public override Vector3 GetNextPosition(Vector3 WorldPosition, Vector3 Movement)
        {
            return GetFinalPosition(new Vector3(WorldPosition.X + Movement.X, WorldPosition.Y + Movement.Y, GetNextLayerTile(GetTerrain(WorldPosition), (int)(Movement.X / TileSize.X), (int)(Movement.Y / TileSize.Y), 1f, 15f, out _).Z));
        }

        public override Tile3D CreateTile3D(int TilesetIndex, Vector3 WorldPosition, Point Origin, Point TileSize, Point TextureSize, float PositionOffset)
        {
            Vector3 TopFrontLeft = GetFinalPosition(new Vector3(WorldPosition.X, WorldPosition.Y + TileSize.Y, WorldPosition.Z));
            Vector3 TopFrontRight = GetFinalPosition(new Vector3(WorldPosition.X + TileSize.X, WorldPosition.Y + TileSize.Y, WorldPosition.Z));
            Vector3 TopBackLeft = GetFinalPosition(new Vector3(WorldPosition.X, WorldPosition.Y, WorldPosition.Z));
            Vector3 TopBackRight = GetFinalPosition(new Vector3(WorldPosition.X + TileSize.X, WorldPosition.Y, WorldPosition.Z));

            return Terrain3D.CreateTile3D(TilesetIndex, TopFrontLeft, TopFrontRight, TopBackLeft, TopBackRight, TileSize, Origin, TextureSize.X, TextureSize.Y, PositionOffset);
        }

        public override void RemoveUnit(int PlayerIndex, object UnitToRemove)
        {
            /*ListPlayer[ActivePlayerIndex].ListSquad.Remove((SorcererStreetUnit)UnitToRemove);
            ListPlayer[ActivePlayerIndex].UpdateAliveStatus();*/
        }

        public override void AddUnit(int PlayerIndex, object UnitToAdd, Vector3 NewPosition)
        {
            /*SorcererStreetUnit ActiveSquad = (SorcererStreetUnit)UnitToAdd;
            for (int U = 0; U < ActiveSquad.UnitsInSquad; ++U)
            {
                ActiveSquad.At(U).ReinitializeMembers(DicUnitType[ActiveSquad.At(U).UnitTypeName]);
            }

            ActiveSquad.ReloadSkills(DicUnitType, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
            ListPlayer[PlayerIndex].ListSquad.Add(ActiveSquad);
            ListPlayer[PlayerIndex].UpdateAliveStatus();
            ActiveSquad.SetPosition(new Vector3(NewPosition.WorldPosition.X, NewPosition.WorldPosition.Y, NewPosition.LayerIndex));*/
        }

        public override void SharePlayer(BattleMapPlayer SharedPlayer, bool IsLocal)
        {
            /*Player NewPlayer = new Player(SharedPlayer);
            ListPlayer.Add(NewPlayer);

            if (IsLocal)
            {
                ListLocalPlayerInfo.Add(NewPlayer);
            }*/
        }

        protected override void DoAddLocalPlayer(OnlinePlayerBase NewPlayer)
        {
            Player NewDeahtmatchPlayer = new Player((Player)NewPlayer, SorcererStreetParams, Content);

            AddPlayer(NewDeahtmatchPlayer);
        }

        public override void RemoveOnlinePlayer(string PlayerID, IOnlineConnection ActivePlayer)
        {

        }

        public override byte[] GetSnapshotData()
        {
            ByteWriter BW = new ByteWriter();

            BW.AppendInt32(ListAllPlayer.Count);
            foreach (Player ActivePlayer in ListAllPlayer)
            {
                BW.AppendString(ActivePlayer.ConnectionID);
                BW.AppendString(ActivePlayer.Name);
                BW.AppendInt32(ActivePlayer.TeamIndex);
                BW.AppendBoolean(ActivePlayer.IsPlayerControlled);
                BW.AppendByte(ActivePlayer.Color.R);
                BW.AppendByte(ActivePlayer.Color.G);
                BW.AppendByte(ActivePlayer.Color.B);

                BW.AppendInt32(ActivePlayer.Gold);

                BW.AppendByte((byte)ActivePlayer.ListRemainingCardInDeck.Count);
                foreach (Card ActiveCard in ActivePlayer.ListRemainingCardInDeck)
                {
                    BW.AppendString(ActiveCard.CardType);
                    BW.AppendString(ActiveCard.Path);
                }

                BW.AppendByte((byte)ActivePlayer.ListCardInHand.Count);
                foreach (Card HandCard in ActivePlayer.ListCardInHand)
                {
                    BW.AppendString(HandCard.CardType);
                    BW.AppendString(HandCard.Path);
                }
            }

            BW.AppendString(BattleMapPath);

            byte[] ArrayMapData = BW.GetBytes();
            BW.ClearWriteBuffer();
            return ArrayMapData;
        }

        public void AddProjectile(Projectile3D NewProjectile)
        {
        }

        public override List<Vector3> GetCampaignEnemySpawnLocations()
        {
            List<Vector3> ListPossibleSpawnPoint = new List<Vector3>();

            foreach (BattleMapPlatform ActivePlatform in ListPlatform)
            {
                ListPossibleSpawnPoint.AddRange(ActivePlatform.Map.GetCampaignEnemySpawnLocations());
            }

            for (int L = 0; L < LayerManager.ListLayer.Count; L++)
            {
                MapLayer ActiveLayer = LayerManager.ListLayer[L];
                for (int S = 0; S < ActiveLayer.ListCampaignSpawns.Count; S++)
                {
                    if (ActiveLayer.ListCampaignSpawns[S].Tag == "E")
                    {
                        ListPossibleSpawnPoint.Add(new Vector3(ActiveLayer.ListCampaignSpawns[S].Position.X, ActiveLayer.ListCampaignSpawns[S].Position.Y, L));
                    }
                }
            }

            return ListPossibleSpawnPoint;
        }

        public override List<Vector3> GetMultiplayerSpawnLocations(int Team)
        {
            List<Vector3> ListPossibleSpawnPoint = new List<Vector3>();

            foreach (BattleMapPlatform ActivePlatform in ListPlatform)
            {
                ListPossibleSpawnPoint.AddRange(ActivePlatform.Map.GetMultiplayerSpawnLocations(Team));
            }

            string PlayerTag = (Team + 1).ToString();
            for (int L = 0; L < LayerManager.ListLayer.Count; L++)
            {
                MapLayer ActiveLayer = LayerManager.ListLayer[L];
                for (int S = 0; S < ActiveLayer.ListMultiplayerSpawns.Count; S++)
                {
                    if (ActiveLayer.ListMultiplayerSpawns[S].Tag == PlayerTag)
                    {
                        ListPossibleSpawnPoint.Add(new Vector3(ActiveLayer.ListMultiplayerSpawns[S].Position.X, ActiveLayer.ListMultiplayerSpawns[S].Position.Y, L));
                    }
                }
            }

            return ListPossibleSpawnPoint;
        }

        public override BattleMap LoadTemporaryMap(BinaryReader BR)
        {
            SuspendedBoard.Load(BR, this);
            ScreenSize = new Point(Constants.Width / TileSize.X, Constants.Height / TileSize.Y);
            IsInit = true;
            RequireDrawFocus = false;

            ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellCardSelectionPhase(this, ActivePlayerIndex));
            SorcererStreetAudio.PlayBoardMusic(this);
            SorcererStreetAudio.PlayTurnStart(this);
            return this;
        }

        public override void SaveTemporaryMap()
        {
            SuspendedMatch.Save(this);
        }

        public override GameScreen GetMultiplayerScreen()
        {
            throw new NotImplementedException();
        }

        public override BattleMap GetNewMap(GameModeInfo GameInfo, string ParamsID)
        {
            SorcererStreetBattleParams Params;
            SorcererStreetMap NewMap;

            if (!SorcererStreetBattleParams.DicParams.TryGetValue(ParamsID, out Params))
            {
                Params = new SorcererStreetBattleParams();
                Params.ActiveParser = new SorcererStreetFormulaParser(Params);
                SorcererStreetBattleParams.DicParams.TryAdd(ParamsID, Params);
                Params.Reload(this.Params, ParamsID);
            }

            NewMap = new SorcererStreetMap(GameInfo, Params);
            Params.Map = NewMap;
            return NewMap;
        }

        public override string GetMapType()
        {
            return MapType;
        }

        public override Dictionary<string, GameModeInfo> GetAvailableGameModes()
        {
            Dictionary<string, GameModeInfo> DicGameType = new Dictionary<string, GameModeInfo>();

            DicGameType.Add(DeathmatchGameInfo.ModeName, new DeathmatchGameInfo(true, null));
            DicGameType.Add(CampaignGameInfo.ModeName, new CampaignGameInfo(true, null));
            DicGameType.Add(ArcadeGameInfo.ModeName, new ArcadeGameInfo(true, null));

            return DicGameType;
        }

        private void UpdateMutators(GameTime gameTime)
        {
            foreach (BoardMutator ActiveMutator in ListActiveMutator)
            {
                ActiveMutator.UpdateBoard(gameTime);
            }
        }

        public void QueueCreatureHPChange(SpellCreatureResult CreatureBeforeDamage)
        {
            foreach (SpellCreatureResult PendingChange in ListPendingCreatureHPChange)
            {
                if (PendingChange.Creature == CreatureBeforeDamage.Creature)
                {
                    return;
                }
            }
            ListPendingCreatureHPChange.Add(CreatureBeforeDamage);
        }

        public void ShowPendingCreatureHPChanges()
        {
            if (ListPendingCreatureHPChange.Count == 0 || (ListActionMenuChoice.HasMainPanel && ListActionMenuChoice.Last() is ActionPanelSpellAnimation))
            {
                return;
            }
            SpellAnimationContent AreaDamage = new SpellAnimationContent(this, ListPendingCreatureHPChange);
            ListPendingCreatureHPChange.Clear();
            AreaDamage.ShowCreatureHPChanges();
        }

        public override void SetMutators(List<Mutator> ListMutator)
        {
            ListActiveMutator.Clear();
            HasFatigueRule = false;
            NormalDiceCount = 1;
            NeutralMorphElement = TerrainSorcererStreet.NeutralElement;
            Weather.WeatherChoice = MatchWeather.WeatherChoices.Board;
            foreach (SorcererStreetMutator SelectedMutator in ListMutator)
            {
                SelectedMutator.AddToMap(this);
            }
        }

        public override void AddPlatform(BattleMapPlatform NewPlatform)
        {
            ListPlatform.Add(NewPlatform);
            ListBoardPlatform.Add(new BoardPlatform(NewPlatform, (SorcererStreetMap)NewPlatform.Map));
        }

        public override void SetWorld(Matrix World)
        {
            if (World == _World)
            {
                return;
            }

            _World = World;

            float HalfTileX = TileSize.X / 2f;
            float HalfTileY = TileSize.Y / 2f;

            for (int L = 0; L < LayerManager.ListLayer.Count; ++L)
            {
                MapLayer ActiveLayer = LayerManager.ListLayer[L];
                for (int X = 0; X < MapSize.X; ++X)
                {
                    for (int Y = 0; Y < MapSize.Y; ++Y)
                    {
                        TerrainSorcererStreet ActiveTerrain = ActiveLayer.ArrayTerrain[X, Y];
                        Vector3 LocalCenter = new Vector3(X * TileSize.X + HalfTileX, (ActiveTerrain.Height + L) * LayerHeight, Y * TileSize.Y + HalfTileY);
                        Vector3 WorldCenter = Vector3.Transform(LocalCenter, World);

                        ActiveTerrain.WorldPosition = new Vector3((float)Math.Round(WorldCenter.X - HalfTileX), (float)Math.Round(WorldCenter.Z - HalfTileY), WorldCenter.Y);
                    }
                }
            }
        }

        public override Dictionary<string, ActionPanel> GetOnlineActionPanel()
        {
            Dictionary<string, ActionPanel> DicActionPanel = new Dictionary<string, ActionPanel>();

            Assembly ActiveAssembly = ReflectionHelper.LoadPluginAssembly("Mods/Project Eternity Sorcerer Street.dll");
            if (ActiveAssembly != null)
            {
                Dictionary<string, BattleMapActionPanel> DicActionPanelMap = BattleMapActionPanel.LoadFromAssembly(ActiveAssembly, typeof(ActionPanelSorcererStreet), this);
                foreach (KeyValuePair<string, BattleMapActionPanel> MapActionPanelEntry in DicActionPanelMap)
                {
                    DicActionPanel.Add(MapActionPanelEntry.Key, MapActionPanelEntry.Value);
                }

                DicActionPanelMap = BattleMapActionPanel.LoadFromAssembly(ActiveAssembly, typeof(ActionPanelCardSelectionPhase), this);
                foreach (KeyValuePair<string, BattleMapActionPanel> MapActionPanelEntry in DicActionPanelMap)
                {
                    DicActionPanel.Add(MapActionPanelEntry.Key, MapActionPanelEntry.Value);
                }
            }

            return DicActionPanel;
        }
        private Texture2D[] LoadTileBorderLevels(string ColorName)
        {
            Texture2D[] ArrayBorder = new Texture2D[5];
            for (int L = 1; L <= 5; L++)
            {
                ArrayBorder[L - 1] = Content.Load<Texture2D>("Sorcerer Street/Ressources/Borders/Border " + ColorName + " Level " + L);
            }
            return ArrayBorder;
        }

        public void RefreshLandBorders()
        {
            if (IsServer)
            {
                return;
            }
            LayerManager.LayerHolderDrawable.Reset();
        }

        public void RemoveSummonedCreature(TerrainSorcererStreet Terrain)
        {
            CreatureCard Creature = Terrain.DefendingCreature;
            OnCreatureRemoved(Creature);
            CreatureActions.StopAction(Creature);
            DicTeam[Terrain.PlayerOwner.TeamIndex].DecreaseChainLevels(Terrain.TerrainTypeIndex);
            Terrain.PlayerOwner.ListSummonedCreature.Remove(Terrain);
            ListSummonedCreature.Remove(Terrain);
            Terrain.DefendingCreature = null;
            Terrain.PlayerOwner = null;
            RefreshLandBorders();
        }

        public void RemoveDeadBattleCreatures()
        {
            SorcererStreetBattleContext Context = GlobalSorcererStreetBattleContext;
            List<CreatureCard> ListDeferredCreature = Context.ListDeferredSpellDeathCreature;
            if (Context.SelfCreature.FinalHP <= 0 && (ListDeferredCreature == null || !ListDeferredCreature.Contains(Context.SelfCreature.Creature)))
            {
                TerrainSorcererStreet SelfTerritory = GetTerrain(Context.SelfCreature.Creature.GamePiece.Position);
                if (SelfTerritory != null && SelfTerritory.DefendingCreature == Context.SelfCreature.Creature)
                {
                    KillCreature(SelfTerritory);
                }
            }

            if (Context.OpponentCreature.FinalHP <= 0 && (ListDeferredCreature == null || !ListDeferredCreature.Contains(Context.OpponentCreature.Creature)))
            {
                TerrainSorcererStreet OpponentTerritory = GetTerrain(Context.OpponentCreature.Creature.GamePiece.Position);
                if (OpponentTerritory != null && OpponentTerritory.DefendingCreature == Context.OpponentCreature.Creature)
                {
                    KillCreature(OpponentTerritory);
                }
            }

            UpdateTotalMagic();
        }

        public void KillCreature(TerrainSorcererStreet Territory)
        {
            KillCreature(Territory, null);
        }

        public void KillCreature(TerrainSorcererStreet Territory, SpellActivationContext SpellContext)
        {
            CreatureCard KilledCreature = Territory.DefendingCreature;
            ActivateCreatureDestroyedOutsideBattle(Territory, SpellContext);
            if (Territory.DefendingCreature != KilledCreature)
            {
                return;
            }

            RecordCreatureDeath(KilledCreature);
            RemoveSummonedCreature(Territory);
        }

        public void SetPendingArrival(string ArrivalAnimationPath)
        {
            HasPendingArrival = true;
            PendingArrivalAnimationPath = ArrivalAnimationPath;
        }

        public void ActivateLapBonusEnchants(Player BonusRecipient, int BonusAmount)
        {
            SorcererStreetBattleContext Context = GlobalSorcererStreetBattleContext;
            for (int P = 0; P < ListPlayer.Count; ++P)
            {
                Player EnchantOwner = ListPlayer[P];
                Enchant OwnerEnchant = EnchantOwner.Enchant;
                if (OwnerEnchant == null || OwnerEnchant.Skill == null)
                {
                    continue;
                }

                Context.SetMapEffectTarget(this, null, P, null, null, ListPlayer.IndexOf(BonusRecipient));
                Context.LapBonusAmount = BonusAmount;
                Context.EnchantmentSourcePlayer = OwnerEnchant.SourcePlayer;
                GlobalPlayerContext.SetPlayer(P, EnchantOwner);
                string RequirementName = OtherPlayerLapBonusRequirementName;
                if (EnchantOwner == BonusRecipient)
                {
                    RequirementName = OnLapBonusRequirementName;
                }

                foreach (BaseSkillActivation LapBonusActivation in OwnerEnchant.Skill.GetAvailableActivation(RequirementName))
                {
                    LapBonusActivation.Activate(OwnerEnchant.Skill.Name);
                }
            }

        }

        public void ActivateLapBonusCreatures(Player BonusRecipient)
        {
            SorcererStreetBattleContext Context = GlobalSorcererStreetBattleContext;
            int CreatureOwnerIndex = ListPlayer.IndexOf(BonusRecipient);
            GlobalPlayerContext.SetPlayer(CreatureOwnerIndex, BonusRecipient);
            //An ability can remove its creature from the board.
            List<TerrainSorcererStreet> ListOwnedTerritory = new List<TerrainSorcererStreet>(BonusRecipient.ListSummonedCreature);
            foreach (TerrainSorcererStreet OwnedTerritory in ListOwnedTerritory)
            {
                CreatureCard OwnedCreature = OwnedTerritory.DefendingCreature;
                if (OwnedCreature.IsParalyzed(SorcererStreetBattleContext.EffectActivationPhases.Enchant))
                {
                    continue;
                }

                Context.SetMapEffectTarget(this, OwnedCreature, CreatureOwnerIndex, OwnedTerritory, OwnedCreature, CreatureOwnerIndex);
                Context.SkillActivation.ActivateSkill(OwnedCreature.GetAvailableActivation(OnLapBonusRequirementName));
            }
        }

        public void ActivateCreaturePlacement(TerrainSorcererStreet Territory, bool ActivateSummonEffects)
        {
            SorcererStreetBattleContext Context = GlobalSorcererStreetBattleContext;
            CreatureCard PlacedCreature = Territory.DefendingCreature;
            int CreatureOwnerIndex = ListPlayer.IndexOf(Territory.PlayerOwner);
            Context.SetMapEffectTarget(this, PlacedCreature, CreatureOwnerIndex, Territory, PlacedCreature, CreatureOwnerIndex);
            GlobalPlayerContext.SetPlayer(CreatureOwnerIndex, Territory.PlayerOwner);
            if (ActivateSummonEffects)
            {
                Enchant PreviousEnchant = PlacedCreature.Enchant;
                Context.SkillActivation.ActivateSkill(PlacedCreature.GetAvailableActivation(OnSummonedRequirementName));
                if (PlacedCreature.Enchant != null && PlacedCreature.Enchant != PreviousEnchant)
                {
                    EnchantHelper.StartEnchantLifetimes(PlacedCreature.Enchant, CreatureOwnerIndex);
                }
            }

            if (Territory.DefendingCreature == PlacedCreature)
            {
                Enchant CreatureEnchant = PlacedCreature.Enchant;
                if (CreatureEnchant != null && CreatureEnchant.Skill != null)
                {
                    Context.SkillActivation.ActivateCreatureEnchant(CreatureEnchant, SorcererStreetOnCreateRequirement.Name, true);
                    Context.SkillActivation.ActivateCreatureEnchant(CreatureEnchant, SorcererStreetEnchantPhaseRequirement.Name, true);
                }
            }

        }

        public bool ActivateCreatureWalkedOver(TerrainSorcererStreet Territory, Player WalkingPlayer)
        {
            CreatureCard WalkedOverCreature = Territory.DefendingCreature;
            if (WalkedOverCreature == null || Territory.PlayerOwner == null || WalkedOverCreature.IsParalyzed(SorcererStreetBattleContext.EffectActivationPhases.Enchant))
            {
                return false;
            }

            SorcererStreetBattleContext Context = GlobalSorcererStreetBattleContext;
            int CreatureOwnerIndex = ListPlayer.IndexOf(Territory.PlayerOwner);
            int WalkingPlayerIndex = ListPlayer.IndexOf(WalkingPlayer);
            Context.SetMapEffectTarget(this, WalkedOverCreature, CreatureOwnerIndex, Territory, null, WalkingPlayerIndex);
            GlobalPlayerContext.SetPlayer(WalkingPlayerIndex, WalkingPlayer);
            GlobalPlayerContext.MovementStopRequested = false;
            Context.SkillActivation.ActivateSkill(WalkedOverCreature.GetAvailableActivation("Sorcerer Street On Walked Over"));
            bool StopMovement = GlobalPlayerContext.MovementStopRequested;
            GlobalPlayerContext.MovementStopRequested = false;
            return StopMovement;
        }

        public void ActivateCreatureDestroyedOutsideBattle(TerrainSorcererStreet Territory, SpellActivationContext SpellContext)
        {
            SorcererStreetBattleContext Context = GlobalSorcererStreetBattleContext;
            CreatureCard DestroyedCreature = Territory.DefendingCreature;
            if (Context.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle || DestroyedCreature == null)
            {
                return;
            }

            Enchant CreatureEnchant = DestroyedCreature.Enchant;
            SpellActivationContext DestroyingSpellContext = Context.SpellContext;
            int CreatureOwnerIndex = ListPlayer.IndexOf(Territory.PlayerOwner);
            Context.SetMapEffectTarget(this, DestroyedCreature, CreatureOwnerIndex, Territory, DestroyedCreature, CreatureOwnerIndex);
            if (SpellContext != null)
            {
                Context.SpellContext = SpellContext;
            }
            else
            {
                Context.SpellContext = DestroyingSpellContext;
            }

            if (CreatureEnchant != null)
            {
                Context.EnchantmentSourcePlayer = CreatureEnchant.SourcePlayer;
            }
            else
            {
                Context.EnchantmentSourcePlayer = null;
            }

            GlobalPlayerContext.SetPlayer(CreatureOwnerIndex, Territory.PlayerOwner);
            if (!DestroyedCreature.IsParalyzed(SorcererStreetBattleContext.EffectActivationPhases.Enchant))
            {
                Context.SkillActivation.ActivateSkill(DestroyedCreature.GetAvailableActivation("Sorcerer Street Destroyed By Spell"));
            }

            if (CreatureEnchant != null && CreatureEnchant.Skill != null)
            {
                foreach (BaseSkillActivation DestructionActivation in CreatureEnchant.Skill.GetAvailableActivation("Sorcerer Street Destroyed Outside Battle"))
                {
                    DestructionActivation.Activate(CreatureEnchant.Skill.Name);
                }
            }

        }

        public void ActivateCreatureMoved(TerrainSorcererStreet SourceTerritory, TerrainSorcererStreet DestinationTerritory)
        {
            SorcererStreetBattleContext Context = GlobalSorcererStreetBattleContext;
            CreatureCard MovedCreature = DestinationTerritory.DefendingCreature;
            int CreatureOwnerIndex = ListPlayer.IndexOf(DestinationTerritory.PlayerOwner);
            Context.SetMapEffectTarget(this, MovedCreature, CreatureOwnerIndex, DestinationTerritory, MovedCreature, CreatureOwnerIndex);
            Context.PreviousTerrain = SourceTerritory;
            Context.SkillActivation.ActivateSkill(MovedCreature.GetAvailableActivation("Sorcerer Street On Move"));
        }

        /// <summary>
        /// The owner of a land raised its level or changed its element with a territory command.
        /// </summary>
        public void ActivateLandCommand(TerrainSorcererStreet ChangedTerritory)
        {
            SorcererStreetBattleContext Context = GlobalSorcererStreetBattleContext;
            CreatureCard LandCreature = ChangedTerritory.DefendingCreature;
            int CreatureOwnerIndex = ListPlayer.IndexOf(ChangedTerritory.PlayerOwner);
            Context.SetMapEffectTarget(this, LandCreature, CreatureOwnerIndex, ChangedTerritory, LandCreature, CreatureOwnerIndex);
            if (Context.SkillActivation.CanCreatureUseEffect(LandCreature))
            {
                Context.SkillActivation.ActivateSkill(LandCreature.GetAvailableActivation(OnLandCommandRequirementName));
            }

            if (LandCreature.Enchant != null && LandCreature.Enchant.Skill != null)
            {
                Context.SkillActivation.ActivateCreatureEnchant(LandCreature.Enchant, OnLandCommandRequirementName, false);
            }

            FatigueActingCreature(LandCreature);
        }

        /// <summary>
        /// The creature was placed, was used for a territory command or used its territory ability.
        /// </summary>
        public void FatigueActingCreature(CreatureCard ActingCreature)
        {
            if (HasFatigueRule)
            {
                ActingCreature.BecomeFatigued();
            }
        }

        public void EndCreaturesFatigue(Player CreatureOwner)
        {
            foreach (TerrainSorcererStreet OwnedTerritory in CreatureOwner.ListSummonedCreature)
            {
                OwnedTerritory.DefendingCreature.IsFatigued = false;
            }
        }

        /// <summary>
        /// A single enchantment spell just enchanted the creature of the land.
        /// </summary>
        public void ActivateCreatureEnchanted(TerrainSorcererStreet Territory)
        {
            SorcererStreetBattleContext Context = GlobalSorcererStreetBattleContext;
            CreatureCard EnchantedCreature = Territory.DefendingCreature;
            int CreatureOwnerIndex = ListPlayer.IndexOf(Territory.PlayerOwner);
            Context.SetMapEffectTarget(this, EnchantedCreature, CreatureOwnerIndex, Territory, EnchantedCreature, CreatureOwnerIndex);
            if (Context.SkillActivation.CanCreatureUseEffect(EnchantedCreature))
            {
                Context.SkillActivation.ActivateSkill(EnchantedCreature.GetAvailableActivation(OnEnchantedRequirementName));
            }
        }

        public void ActivateDiceRolled(int RollingPlayerIndex, int DiceRoll)
        {
            SorcererStreetBattleContext Context = GlobalSorcererStreetBattleContext;
            foreach (TerrainSorcererStreet CreatureTerritory in new List<TerrainSorcererStreet>(ListSummonedCreature))
            {
                CreatureCard BoardCreature = CreatureTerritory.DefendingCreature;
                if (Context.SkillActivation.CanCreatureUseEffect(BoardCreature))
                {
                    int CreatureOwnerIndex = ListPlayer.IndexOf(CreatureTerritory.PlayerOwner);
                    Context.SetMapEffectTarget(this, BoardCreature, CreatureOwnerIndex, CreatureTerritory, BoardCreature, RollingPlayerIndex);
                    Context.DiceRoll = DiceRoll;
                    Context.SkillActivation.ActivateSkill(BoardCreature.GetAvailableActivation(OnDiceRolledRequirementName));
                }
            }
        }

        public void PlaceSpellCreature(TerrainSorcererStreet Terrain, Player Owner, CreatureCard Creature, bool Summoned = false)
        {
            Terrain.DefendingCreature = Creature;
            Terrain.PlayerOwner = Owner;
            Owner.ListSummonedCreature.Add(Terrain);
            ListSummonedCreature.Add(Terrain);
            DicTeam[Owner.TeamIndex].IncreaseChainLevels(Terrain.TerrainTypeIndex);
            OnCreatureSummon(Creature, Terrain, Summoned);
            UpdateTotalMagic();
            RefreshLandBorders();
        }


        public IEnumerable<TerrainSorcererStreet> GetTerritoriesWithinCreatureMovementRange(TerrainSorcererStreet Source, int MinimumDistance, int MaximumDistance)
        {
            if (Source == null)
            {
                yield break;
            }

            HashSet<TerrainSorcererStreet> VisitedTerritories = new HashSet<TerrainSorcererStreet> { Source };
            List<TerrainSorcererStreet> ListTerritoryAtDistance = new List<TerrainSorcererStreet> { Source };

            for (int S = 1; S <= MaximumDistance && ListTerritoryAtDistance.Count > 0; S++)
            {
                List<TerrainSorcererStreet> ListNextTerritory = new List<TerrainSorcererStreet>();

                foreach (TerrainSorcererStreet Territory in ListTerritoryAtDistance)
                {
                    Dictionary<float, TerrainSorcererStreet> DicNextTerritory = ActionPanelMovementPhase.GetNextTerrains(this, Territory.WorldPosition, DirectionNone, false);

                    foreach (TerrainSorcererStreet NextTerritory in DicNextTerritory.Values)
                    {
                        if (VisitedTerritories.Add(NextTerritory))
                        {
                            ListNextTerritory.Add(NextTerritory);

                            if (S >= MinimumDistance)
                            {
                                yield return NextTerritory;
                            }
                        }
                    }
                }

                ListTerritoryAtDistance = ListNextTerritory;
            }
        }

        public void BeginSpellInvasion(SpellInvasion Invasion)
        {
            ActiveSpellInvasion = Invasion;
            GlobalSorcererStreetBattleContext.Reset();
        }

        public void RecordDefeatedInvader()
        {
            SorcererStreetBattleContext Context = GlobalSorcererStreetBattleContext;
            BattleCreatureInfo DefeatedInvader = Context.InvaderCreature;
            if (Context.InvaderDeathRecorded || DefeatedInvader == null || DefeatedInvader.Creature == null || DefeatedInvader.Creature.CurrentHP > 0 || DefeatedInvader.DisplacedFromBattle
                || ActiveSpellInvasion != null)
            {
                return;
            }
            Context.InvaderDeathRecorded = true;
            RecordCreatureDeath(DefeatedInvader.Creature);
        }

        public void FinishBattleTurn()
        {
            SorcererStreetAudio.PlayBoardMusic(this);
            if (ActiveSpellInvasion == null)
            {
                RecordDefeatedInvader();
                if (GlobalSorcererStreetBattleContext.AttackerActsAgain)
                {
                    GlobalSorcererStreetBattleContext.AttackerActsAgain = false;
                    ListActionMenuChoice.RemoveAllActionPanels();
                    GetTerrain(ListPlayer[ActivePlayerIndex].GamePiece.Position).OnReached(this, ActivePlayerIndex, 0);
                    return;
                }

                EndPlayerPhase();
                return;
            }
            bool EndTurn = ActiveSpellInvasion.EndsPlayerPhase;
            ActiveSpellInvasion = null;
            GlobalSorcererStreetBattleContext.Reset();
            if (EndTurn)
            {
                PayTollAndEndPlayerPhase();
                return;
            }

            ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelLandChainUpdate(this));
        }


        public override void Unload()
        {
            // The lobby shows the same models of the characters.
            ModelLights.RemoveModelLights();

            foreach (Player LocalPlayer in ListPlayer)
            {
                int ControllerIndex = LocalPlayer.GetLocalControllerIndex();
                if (ControllerIndex >= 0)
                {
                    GamePad.SetVibration(ControllerIndex, 0, 0);
                }
            }

            foreach (ActionPanelCreatureReturnAnimation ReturnAnimation in ListActionMenuChoice.GetActionPanels().OfType<ActionPanelCreatureReturnAnimation>())
            {
                ReturnAnimation.Dispose();
            }

            if (ActiveShrineEventAnimation != null)
            {
                ActiveShrineEventAnimation.Dispose();
            }
            if (ActiveTransportAnimation != null)
            {
                ActiveTransportAnimation.Dispose();
            }
            if (ActiveSpecialTerrainBookDrawChoice != null)
            {
                ActiveSpecialTerrainBookDrawChoice.Unload();
            }
            if (ActiveCheckpointAnimation != null)
            {
                ActiveCheckpointAnimation.Unload();
            }
            SorcererStreetAudio.Unload(this);
            RelocationLandChanges.Unload();
            LandEffects.Unload();
            GlobalSorcererStreetBattleContext.AbilityPlayback.ClearAnimations();
            UnloadCombatantAnimations(GlobalSorcererStreetBattleContext.InvaderCreature);
            UnloadCombatantAnimations(GlobalSorcererStreetBattleContext.DefenderCreature);
            GlobalSorcererStreetBattleContext.Background = null;
            BattleBackground.Dispose();
            SpellVisuals.Unload();
            WorldAnimations.Unload();
            QuotePortraits.Unload();
            if (ShakingRenderTraget != null)
            {
                ShakingRenderTraget.Dispose();
            }
            LayerManager.Unload();
            ShownWeather.Unload();

            foreach (Player BoardPlayer in ListPlayer)
            {
                if (BoardPlayer.GamePiece.Unit3DSprite != null)
                {
                    BoardPlayer.GamePiece.Unit3DSprite.Unload();
                }
            }

            base.Unload();
        }

        private static void UnloadCombatantAnimations(BattleCreatureInfo Combatant)
        {
            if (Combatant == null)
            {
                return;
            }

            if (Combatant.Animation != null && Combatant.Animation.ActiveAnimation != null)
            {
                Combatant.Animation.ActiveAnimation.Unload();
            }

            if (Combatant.EffectAnimation != null)
            {
                Combatant.EffectAnimation.ActiveAnimation.Unload();
            }
        }


        public Area GetTerrainArea(TerrainSorcererStreet Terrain)
        {
            foreach (Area ActiveArea in ListArea)
            {
                if (ActiveArea.ListTerrainInArea.Contains(Terrain))
                {
                    return ActiveArea;
                }
            }
            return null;
        }

        public int GetTerrainChainLevel(TerrainSorcererStreet Terrain)
        {
            return GetTerrainChainLevel(Terrain, GetGlobalCreatureAbilities().ChainPairedElements);
        }

        public int GetTerrainChainLevel(TerrainSorcererStreet Terrain, bool ChainPairedElements)
        {
            if (Terrain.PlayerOwner == null || Terrain.DefendingCreature == null)
            {
                return 1;
            }
            Area ActiveArea = GetTerrainArea(Terrain);
            int ChainLevel = 0;
            foreach (TerrainSorcererStreet OtherTerritory in ActiveArea.ListTerrainInArea)
            {
                if (OtherTerritory.DefendingCreature != null && OtherTerritory.PlayerOwner != null && OtherTerritory.PlayerOwner.TeamIndex == Terrain.PlayerOwner.TeamIndex
                    && HaveChainedElements(OtherTerritory.TerrainTypeIndex, Terrain.TerrainTypeIndex, ChainPairedElements))
                {
                    ChainLevel++;
                }
            }
            return ChainLevel;
        }

        /// <summary>
        /// Lands of the same type chain together. When the elements are paired, Fire lands also chain with Earth lands and Water lands with Air lands.
        /// </summary>
        public bool HaveChainedElements(byte FirstTerrainTypeIndex, byte SecondTerrainTypeIndex, bool ChainPairedElements)
        {
            if (FirstTerrainTypeIndex == SecondTerrainTypeIndex)
            {
                return true;
            }

            return ChainPairedElements && ArePairedElements(TerrainHolder.ListTerrainType[FirstTerrainTypeIndex], TerrainHolder.ListTerrainType[SecondTerrainTypeIndex]);
        }

        private static bool ArePairedElements(string FirstElement, string SecondElement)
        {
            switch (FirstElement)
            {
                case TerrainSorcererStreet.FireElement:
                    return SecondElement == TerrainSorcererStreet.EarthElement;

                case TerrainSorcererStreet.EarthElement:
                    return SecondElement == TerrainSorcererStreet.FireElement;

                case TerrainSorcererStreet.WaterElement:
                    return SecondElement == TerrainSorcererStreet.AirElement;

                case TerrainSorcererStreet.AirElement:
                    return SecondElement == TerrainSorcererStreet.WaterElement;

                default:
                    return false;
            }
        }

        public int GetTeamChainLevel(Area ChainArea, int TeamIndex, ElementalAffinity Element)
        {
            bool ChainPairedElements = GetGlobalCreatureAbilities().ChainPairedElements;
            int ElementLandCount = 0;
            int PairedLandCount = 0;
            foreach (TerrainSorcererStreet AreaTerritory in ChainArea.ListTerrainInArea)
            {
                if (AreaTerritory.DefendingCreature == null || AreaTerritory.PlayerOwner == null || AreaTerritory.PlayerOwner.TeamIndex != TeamIndex)
                {
                    continue;
                }

                if (SymbolEconomy.GetSymbolElement(AreaTerritory) == Element)
                {
                    ElementLandCount++;
                }
                else if (ChainPairedElements && ArePairedElements(TerrainHolder.ListTerrainType[AreaTerritory.TerrainTypeIndex], Element.ToString()))
                {
                    PairedLandCount++;
                }
            }

            if (ElementLandCount == 0)
            {
                return 0;
            }

            return ElementLandCount + PairedLandCount;
        }
    }

    public sealed class MapAttackTarget
    {
        public readonly int PlayerIndex;
        public readonly int TerritoryIndex;

        public MapAttackTarget(int PlayerIndex, int TerritoryIndex)
        {
            this.PlayerIndex = PlayerIndex;
            this.TerritoryIndex = TerritoryIndex;
        }
    }
}
