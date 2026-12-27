using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.AI;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Scripts;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Characters;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.BattleMapScreen.Online;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public abstract class DeathmatchMapCutsceneScriptHolder : CutsceneScriptHolder
    {
        public abstract class DeathmatchMapScript : CutsceneActionScript
        {
            protected DeathmatchMap Map;

            protected DeathmatchMapScript(DeathmatchMap Map, int ScriptWidth, int ScriptHeight, string Name, string[] NameTriggers, string[] NameEvents)
                : base(ScriptWidth, ScriptHeight, Name, NameTriggers, NameEvents)
            {
                this.Map = Map;
            }
        }

        public abstract class DeathmatchMapDataContainer : CutsceneDataContainer
        {
            protected DeathmatchMap Map;

            protected DeathmatchMapDataContainer(DeathmatchMap Map, int ScriptWidth, int ScriptHeight, string Name)
                : base(ScriptWidth, ScriptHeight, Name)
            {
                this.Map = Map;
            }
        }
    }

    public partial class DeathmatchMap : BattleMap, IProjectile3DSandbox
    {
        public static readonly string MapType = "Deathmatch";
        
        public Texture2D sprTileBorderRed;
        public Texture2D sprTileBorderBlue;

        #region Variables

        public override MovementAlgorithmTile CursorTerrain { get { return GetTerrain(CursorPosition); } }

        private List<Player> ListLocalPlayerInfo;
        public List<Player> ListPlayer;
        public List<Player> ListLocalPlayer { get { return ListLocalPlayerInfo; } }
        public List<Player> ListAllPlayer { get { return ListPlayer; } }

        public List<DelayedAttack> ListDelayedAttack;
        public List<PERAttack> ListPERAttack;
        public MovementAlgorithm Pathfinder;
        public LayerHolderDeathmatch LayerManager;
        public UnitAndTerrainValues TerrainRestrictions;

        public NonDemoScreen NonDemoScreen;
        public SpiritMenu SpiritMenu;
        public MapMenu BattleMapMenu;
        public UnitDeploymentScreen UnitDeploymentScreen;
        public DeathmatchParams GlobalBattleParams;
        public List<DeathmatchMutator> ListMutator;
        public Dictionary<Vector3, DestructibleTerrain> DicTemporaryTerrain;//Temporary obstacles
        public readonly List<DeathmatchMap> ListPlatformMap;//The maps of ListPlatform.
        private Matrix InverseWorld;

        public int ActiveSquadIndex
        {
            get
            {
                return _ActiveSquadIndex;
            }
            set
            {
                if (value >= 0)
                {
                    _ActiveSquadIndex = value;
                    _ActiveSquad = ListPlayer[ActivePlayerIndex].ListSquad[value];
                }
                else
                {
                    _ActiveSquadIndex = -1;
                    _ActiveSquad = null;
                }
            }
        }

        private int _ActiveSquadIndex;//Unit selected by the active player.
        public Squad ActiveSquad { get { return _ActiveSquad; } }

        private Squad _ActiveSquad;

        public int TargetSquadIndex
        {
            get
            {
                return _TargetSquadIndex;
            }
            set
            {
                if (value >= 0)
                {
                    _TargetSquadIndex = value;
                    _TargetSquad = ListPlayer[TargetPlayerIndex].ListSquad[value];
                }
                else
                {
                    _TargetSquadIndex = -1;
                    _TargetSquad = null;
                }
            }
        }

        private int _TargetSquadIndex;//Unit targetted by the active player.
        public Squad TargetSquad { get { return _TargetSquad; } }

        private Squad _TargetSquad;
        public int TargetPlayerIndex;//Player of controling TargetUnit.

        #endregion

        public DeathmatchMap()
            : this(new DeathmatchParams(new BattleContext()))
        {
            DeathmatchParams.DicParams.TryAdd(string.Empty, GlobalBattleParams);
        }

        public DeathmatchMap(DeathmatchParams Params)
            : base()
        {
            this.Params = GlobalBattleParams = Params;
            Params.AttackParams.SharedParams.Content = Content;

            GameRule = new SinglePlayerGameRule(this);
            LayerManager = new LayerHolderDeathmatch(this);
            MapEnvironment = new EnvironmentManagerDeathmatch(this);
            ListActionMenuChoice = new ActionPanelHolderDeathmatch(this);
            Params.ActiveParser = new DeathmatchFormulaParser(this);
            ActivePlayerIndex = 0;
            ListPlayer = new List<Player>();
            ListLocalPlayerInfo = new List<Player>();
            RequireFocus = false;
            RequireDrawFocus = true;
            CoversScreensBelow = true;
            Pathfinder = new MovementAlgorithmDeathmatch(this);
            ListDelayedAttack = new List<DelayedAttack>();
            ListPERAttack = new List<PERAttack>();
            ListMutator = new List<DeathmatchMutator>();
            DicTemporaryTerrain = new Dictionary<Vector3, DestructibleTerrain>();
            ListPlatformMap = new List<DeathmatchMap>();
            InverseWorld = Matrix.Identity;

            UnitAndTerrainValues.Default = TerrainRestrictions = new UnitAndTerrainValues();
            TerrainRestrictions.Load();
        }

        public DeathmatchMap(GameModeInfo GameInfo, DeathmatchParams Params)
            : this(Params)
        {
            CursorPosition = new Vector3(9, 13, 0);
            CursorPositionVisible = CursorPosition;

            ListTileSet = new List<Texture2D>();
            ListTilesetPreset = new List<TilesetPreset>();
            ListTemporaryTilesetPreset = new List<DestructibleTilesetPreset>();
            Camera2DPosition = Vector3.Zero;
            ActiveSquadIndex = -1;

            if (GameInfo == null)
            {
                GameRule = new SinglePlayerGameRule(this);
            }
            else
            {
                GameRule = GameInfo.GetRule(this);
                if (GameRule == null)
                {
                    GameRule = new SinglePlayerGameRule(this);
                }
            }
        }

        public DeathmatchMap(string BattleMapPath, GameModeInfo GameInfo, DeathmatchParams Params)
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

            MapScript.SaveMapScripts(BW, ListMapScript);

            SaveTilesets(BW);

            SaveTemporaryTerrain(BW);

            LayerManager.Save(BW);

            MapEnvironment.Save(BW);

            FS.Close();
            BW.Close();
        }

        private void SaveTemporaryTerrain(BinaryWriter BW)
        {
            List<KeyValuePair<Vector3, DestructibleTerrain>> ListMapTerrain = new List<KeyValuePair<Vector3, DestructibleTerrain>>();
            foreach (KeyValuePair<Vector3, DestructibleTerrain> ActiveTemporaryTerrain in DicTemporaryTerrain)
            {
                if (ActiveTemporaryTerrain.Value.OwnerProp == null)
                {
                    ListMapTerrain.Add(ActiveTemporaryTerrain);
                }
            }

            BW.Write(ListMapTerrain.Count);

            foreach (KeyValuePair<Vector3, DestructibleTerrain> ActiveTemporaryTerrain in ListMapTerrain)
            {
                BW.Write((int)ActiveTemporaryTerrain.Key.X);
                BW.Write((int)ActiveTemporaryTerrain.Key.Y);
                BW.Write((int)ActiveTemporaryTerrain.Key.Z);
                BW.Write(ActiveTemporaryTerrain.Value.Defense);
                BW.Write(ActiveTemporaryTerrain.Value.MaxHP);
                ActiveTemporaryTerrain.Value.ReplacementTerrain.Save(BW);
                ActiveTemporaryTerrain.Value.ReplacementTile.Save(BW);
            }
        }

        public override void Load()
        {
            if (PlayerRoster == null)
            {
                PlayerRoster = new Roster();
                PlayerRoster.LoadRoster();
            }

            base.Load();
            if (!IsServer)
            {
                LoadPreBattleMenu();
            }
            LoadMap();
            LoadMapAssets();
            LoadDeathmatchAIScripts();

            Dictionary<string, CutsceneScript> DeathmatchMapScripts = CutsceneScriptHolder.LoadAllScripts(typeof(DeathmatchMapCutsceneScriptHolder), this);
            foreach (CutsceneScript ActiveListScript in DeathmatchMapScripts.Values)
            {
                DicCutsceneScript.Add(ActiveListScript.Name, ActiveListScript);
            }

            SpiritMenu = new SpiritMenu(this);
            if (!IsServer)
            {
                SpiritMenu.Load();
            }

            BattleMapMenu = new MapMenu(this);
            if (!IsServer)
            {
                BattleMapMenu.Load(Content, FMODSystem);
            }

            UnitDeploymentScreen = new UnitDeploymentScreen(PlayerRoster);
            if (!IsServer)
            {
                UnitDeploymentScreen.Load(Content);
            }

            NonDemoScreen = new NonDemoScreen(this);
            if (!IsServer)
            {
                NonDemoScreen.Load();

                fntArial12 = Content.Load<SpriteFont>("Fonts/Arial12");
                sprTileBorderRed = Content.Load<Texture2D>("Sorcerer Street/Ressources/Tile Border Red Tile");
                sprTileBorderBlue = Content.Load<Texture2D>("Sorcerer Street/Ressources/Tile Border Blue Tile");
            }
        }

        public override void Load(byte[] ArrayGameData)
        {
            ByteReader BR = new ByteReader(ArrayGameData);

            int ListCharacterCount = BR.ReadInt32();
            for (int P = 0; P < ListCharacterCount; ++P)
            {
                string PlayerID = BR.ReadString();
                string PlayerName = BR.ReadString();
                int PlayerTeam = BR.ReadInt32();
                bool IsPlayerControlled = BR.ReadBoolean();
                Color PlayerColor = Color.FromNonPremultiplied(BR.ReadByte(), BR.ReadByte(), BR.ReadByte(), 255);

                byte LocalPlayerIndex = BR.ReadByte();

                Player NewPlayer;
                if (PlayerManager.OnlinePlayerID == PlayerID)
                {
                    NewPlayer = new Player((BattleMapPlayer)PlayerManager.ListLocalPlayer[LocalPlayerIndex]);
                    NewPlayer.TeamIndex = PlayerTeam;
                    NewPlayer.Color = PlayerColor;
                    AddLocalCharacter(NewPlayer);
                    //NewPlayer.InputManagerHelper = new PlayerRobotInputManager();
                    //NewPlayer.UpdateControls(GameplayTypes.MouseAndKeyboard);
                }
                else
                {
                    NewPlayer = new Player(PlayerName, "Online", true, true, PlayerTeam, PlayerColor);
                    NewPlayer.LocalPlayerIndex = LocalPlayerIndex;
                    ListAllPlayer.Add(NewPlayer);
                }

                NewPlayer.IsPlayerControlled = IsPlayerControlled;
                NewPlayer.Inventory.ActiveLoadout.ListSpawnSquad.Clear();
                int ArraySquadLength = BR.ReadInt32();
                for (int S = 0; S < ArraySquadLength; ++S)
                {
                    float SquadX = BR.ReadFloat();
                    float SquadY = BR.ReadFloat();
                    float SquadZ = BR.ReadFloat();
                    bool SquadIsPlayerControlled = BR.ReadBoolean();

                    int UnitsInSquad = BR.ReadInt32();
                    Unit[] ArrayNewUnit = new Unit[UnitsInSquad];
                    for (int U = 0; U < UnitsInSquad; ++U)
                    {
                        string UnitTypeName = BR.ReadString();
                        string RelativePath = BR.ReadString();

                        ArrayNewUnit[U] = PlayerManager.DicUnitType[UnitTypeName].FromFile(RelativePath, ContentFallback, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget);

                        int ArrayCharacterLength = BR.ReadInt32();
                        ArrayNewUnit[U] .ArrayCharacterActive = new Character[UnitsInSquad];
                        for (int C = 0; C < ArrayCharacterLength; ++C)
                        {
                            string CharacterPath = BR.ReadString();
                            ArrayNewUnit[U].ArrayCharacterActive[C] = new Character(CharacterPath, ContentFallback, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                            ArrayNewUnit[U].ArrayCharacterActive[C].Level = 1;
                        }
                    }

                    Unit Leader = ArrayNewUnit[0];

                    Unit WingmanA = null;
                    if (UnitsInSquad > 1)
                    {
                        WingmanA = ArrayNewUnit[1];

                    }

                    Unit WingmanB = null;
                    if (UnitsInSquad > 2)
                    {
                        WingmanB = ArrayNewUnit[2];

                    }
                    Squad NewSquad = new Squad("", Leader, WingmanA, WingmanB);
                    NewSquad.SetPosition(new Vector3(SquadX, SquadY, SquadZ));
                    NewSquad.IsPlayerControlled = SquadIsPlayerControlled;
                    NewPlayer.Inventory.ActiveLoadout.ListSpawnSquad.Add(NewSquad);
                }
            }

            BattleMapPath = BR.ReadString();

            Load();
            for (int P = 0; P < ListPlayer.Count; P++)
            {
                Player ActivePlayer = ListPlayer[P];
                foreach (Squad ActiveSquad in ActivePlayer.Inventory.ActiveLoadout.ListSpawnSquad)
                {
                    ActiveSquad.ReloadSkills(GlobalBattleParams.DicUnitType, GlobalBattleParams.DicRequirement, GlobalBattleParams.DicEffect, GlobalBattleParams.DicAutomaticSkillTarget, GlobalBattleParams.DicManualSkillTarget);
                    Vector3 SquadGridPosition = ConvertToGridPosition(ActiveSquad.Position);
                    SpawnSquad(P, ActiveSquad, 0, new Vector2(SquadGridPosition.X, SquadGridPosition.Y), (int)SquadGridPosition.Z);
                }
            }

            OnlineClient.Host.Send(new ClientIsReadyScriptClient());
            BR.Clear();
        }

        private void LoadMap()
        {
            //Clear everything.
            ListBackgroundsPath = new List<string>();
            ListForegroundsPath = new List<string>();
            FileStream FS = new FileStream("Content/Deathmatch/Maps/" + BattleMapPath + ".pem", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            BR.BaseStream.Seek(0, SeekOrigin.Begin);

            //Map parameters.
            MapName = Path.GetFileNameWithoutExtension(BattleMapPath);

            LoadProperties(BR);

            ListMapScript = MapScript.LoadMapScripts(BR, DicMapEvent, DicMapCondition, DicMapTrigger, out ListMapEvent);

            LoadTilesets(BR);

            LoadTemporaryTerrain(BR);

            LayerManager = new LayerHolderDeathmatch(this, BR);

            MapEnvironment = new EnvironmentManagerDeathmatch(BR, this);

            BR.Close();
            FS.Close();
        }

        private void LoadTemporaryTerrain(BinaryReader BR)
        {
            int DicTemporaryTerrainCount = BR.ReadInt32();

            for (int T = 0; T < DicTemporaryTerrainCount; ++T)
            {
                int GridX = BR.ReadInt32();
                int GridY = BR.ReadInt32();
                int LayerIndex = BR.ReadInt32();
                int Defense = BR.ReadInt32();
                int MaxHP = BR.ReadInt32();
                Terrain ReplacementTerrain = new Terrain(BR, GridX, GridY, TileSize.X, TileSize.Y, LayerIndex, LayerHeight, LayerIndex);
                DrawableTile ReplacementTile = new DrawableTile(BR, TileSize.X, TileSize.Y);

                var NewTerrain = new DestructibleTerrain();
                NewTerrain.ReplacementTerrain = ReplacementTerrain;
                NewTerrain.ReplacementTile = ReplacementTile;
                NewTerrain.Defense = Defense;
                NewTerrain.RemainingHP = MaxHP;

                DicTemporaryTerrain.Add(new Vector3(GridX, GridY, LayerIndex), NewTerrain);
            }
        }

        public void LoadDeathmatchAIScripts()
        {
            AIScriptHolder.DicAIScripts.Clear();

            foreach (KeyValuePair<string, List<AIScript>> ActiveListScript in ReflectionHelper.GetContentByName<AIScript>(typeof(CoreAI), Directory.GetFiles("AI", "*.dll")))
            {
                for (int S = ActiveListScript.Value.Count - 1; S >= 0; --S)
                    AIScriptHolder.DicAIScripts.Add(ActiveListScript.Value[S].Name, ActiveListScript.Value[S]);
            }
            foreach (KeyValuePair<string, List<AIScript>> ActiveListScript in ReflectionHelper.GetContentByName<AIScript>(typeof(DeathmatchAIScriptHolder), Directory.GetFiles("AI", "*.dll")))
            {
                for (int S = ActiveListScript.Value.Count - 1; S >= 0; --S)
                    AIScriptHolder.DicAIScripts.Add(ActiveListScript.Value[S].Name, ActiveListScript.Value[S]);
            }
        }

        protected override void LoadInteractiveProps()
        {
            base.LoadInteractiveProps();

            foreach (KeyValuePair<string, InteractiveProp> ActiveProp in InteractiveProp.LoadFromAssemblyFiles(Directory.GetFiles("Props/Deathmatch Map", "*.dll"), this))
            {
                ActiveProp.Value.LoadPreset(Content);
                DicInteractiveProp.Add(ActiveProp.Value.PropName, ActiveProp.Value);
            }
        }

        protected override TilesetPreset ReadTileset(string TilesetPresetPath, bool IsAutotile, int Index)
        {
            if (IsAutotile)
            {
                return TilesetPreset.FromFile("Deathmatch/Autotiles Presets/" + TilesetPresetPath + ".peat", TilesetPresetPath, Index);
            }
            else
            {
                return TilesetPreset.FromFile("Deathmatch/Tilesets Presets/" + TilesetPresetPath + ".pet", TilesetPresetPath, Index);
            }
        }

        public override void InitOnlineClient(BattleMapOnlineClient OnlineClient, CommunicationClient OnlineCommunicationClient, RoomInformations Room)
        {
            base.InitOnlineClient(OnlineClient, OnlineCommunicationClient, Room);

            Dictionary<string, OnlineScript> DicNewScript = new Dictionary<string, OnlineScript>();
            DicNewScript.Add(MoveUnitScriptClient.ScriptName, new MoveUnitScriptClient(OnlineClient));
            OnlineClient.Host.AddOrReplaceScripts(DicNewScript);
        }

        public override void SharePlayer(BattleMapPlayer SharedPlayer, bool IsLocal)
        {
            Player NewPlayer = new Player(SharedPlayer);
            ListPlayer.Add(NewPlayer);

            if (IsLocal)
            {
                ListLocalPlayerInfo.Add(NewPlayer);
            }
        }

        protected override void DoAddLocalPlayer(OnlinePlayerBase NewPlayer)
        {
            Player NewDeahtmatchPlayer = new Player((BattleMapPlayer)NewPlayer);

            ListPlayer.Add(NewDeahtmatchPlayer);
            ListLocalPlayerInfo.Add(NewDeahtmatchPlayer);
        }

        public void AddLocalCharacter(Player NewLocalCharacter)
        {
            ListPlayer.Add(NewLocalCharacter);
            ListLocalPlayerInfo.Add(NewLocalCharacter);
        }

        public override void SetMutators(List<Mutator> ListMutator)
        {
            foreach (DeathmatchMutator ActiveMutator in ListMutator)
            {
                this.ListMutator.Add(ActiveMutator);
            }
        }

        public override void TogglePreview(bool UsePreview)
        {
            ShowUnits = UsePreview;

            if (!UsePreview)
            {
                //Reset game
                if (IsInit)
                {
                    Init();
                }
            }

            LayerManager.TogglePreview(UsePreview);
        }

        public void Reset()
        {
            LayerManager.LayerHolderDrawable.Reset();
            MapEnvironment.Reset();
        }

        public byte GetTerrainType(Vector3 WorldPosition)
        {
            return GetTerrain(WorldPosition).TerrainTypeIndex;
        }

        public DeathmatchTerrainBonusInfo GetTerrainInfo(Vector3 WorldPosition)
        {
            return GetTerrain(WorldPosition).BonusInfo;
        }

        /// <summary>
        /// The squares of the platforms are found from the main map, a WorldPosition is the same for all of them.
        /// </summary>
        public Terrain GetTerrain(Vector3 WorldPosition)
        {
            return GetMapAtPosition(WorldPosition).GetOwnTerrain(WorldPosition);
        }

        /// <summary>
        /// The platform that has a square there, or this map. The empty squares of a platform don't hide what is under them.
        /// </summary>
        public DeathmatchMap GetMapAtPosition(Vector3 WorldPosition)
        {
            DeathmatchMap MapAtPosition = this;

            foreach (DeathmatchMap PlatformMap in ListPlatformMap)
            {
                Terrain PlatformTerrain = PlatformMap.GetOwnTerrain(WorldPosition);
                if (PlatformTerrain == null)
                {
                    continue;
                }

                if (PlatformTerrain.TerrainTypeIndex != UnitStats.TerrainVoidIndex)
                {
                    return PlatformMap;
                }

                if (GetOwnTerrain(WorldPosition) == null)
                {
                    MapAtPosition = PlatformMap;
                }
            }

            return MapAtPosition;
        }

        public DeathmatchMap GetOwnerMap(MovementAlgorithmTile ActiveTerrain)
        {
            foreach (DeathmatchMap PlatformMap in ListPlatformMap)
            {
                if (PlatformMap == ActiveTerrain.Owner)
                {
                    return PlatformMap;
                }
            }

            return this;
        }

        /// <summary>
        /// The GridPosition of a square is the one it has on its own map. This one is counted from the main map, like the result of ConvertToGridPosition.
        /// </summary>
        public Vector3 GetGridPosition(MovementAlgorithmTile ActiveTerrain)
        {
            Vector3 OwnGridPosition = new Vector3(ActiveTerrain.GridPosition.X, ActiveTerrain.GridPosition.Y, ActiveTerrain.LayerIndex);

            return ConvertToGridPosition(GetOwnerMap(ActiveTerrain).GetCellWorldPosition(OwnGridPosition));
        }

        /// <summary>
        /// The center of the bottom of a cell of this map.
        /// </summary>
        private Vector3 GetCellWorldPosition(Vector3 GridPosition)
        {
            Vector3 CellCenter = Vector3.Transform(new Vector3((GridPosition.X + 0.5f) * TileSize.X, GridPosition.Z * LayerHeight, (GridPosition.Y + 0.5f) * TileSize.Y), _World);

            return new Vector3(CellCenter.X, CellCenter.Z, CellCenter.Y);
        }

        public Vector3 ConvertToLocalPosition(Vector3 WorldPosition)
        {
            Vector3 LocalPosition = Vector3.Transform(new Vector3(WorldPosition.X, WorldPosition.Z, WorldPosition.Y), InverseWorld);

            return new Vector3(LocalPosition.X, LocalPosition.Z, LocalPosition.Y);
        }

        /// <summary>
        /// A corner of a cell becomes another one when a platform is turned, only the center stays inside the same cell.
        /// </summary>
        public override Vector3 ConvertToGridPosition(Vector3 WorldPosition)
        {
            Vector3 GridPosition = base.ConvertToGridPosition(WorldPosition);

            if (!IsAPlatform)
            {
                return GridPosition;
            }

            return base.ConvertToGridPosition(ConvertToLocalPosition(new Vector3((GridPosition.X + 0.5f) * TileSize.X, (GridPosition.Y + 0.5f) * TileSize.Y, WorldPosition.Z)));
        }

        private Terrain GetOwnTerrain(Vector3 WorldPosition)
        {
            WorldPosition = ConvertToGridPosition(WorldPosition);

            if (WorldPosition.X < 0 || WorldPosition.X >= MapSize.X || WorldPosition.Y < 0 || WorldPosition.Y >= MapSize.Y || WorldPosition.Z < 0 || WorldPosition.Z > LayerManager.ListLayer.Count)
            {
                return null;
            }

            DestructibleTerrain TemporaryTerrain;
            if (DicTemporaryTerrain.TryGetValue(WorldPosition, out TemporaryTerrain))
            {
                return TemporaryTerrain.ReplacementTerrain;
            }

            Terrain ActiveTerrain = null;
            if (WorldPosition.Z < LayerManager.ListLayer.Count)
            {
                ActiveTerrain = LayerManager.ListLayer[(int)WorldPosition.Z].ArrayTerrain[(int)WorldPosition.X, (int)WorldPosition.Y];
            }

            //The top of a block that fills its layer is at the bottom of the empty layer above it.
            if (WorldPosition.Z > 0 && (ActiveTerrain == null || ActiveTerrain.TerrainTypeIndex == UnitStats.TerrainVoidIndex))
            {
                Terrain LowerTerrain = LayerManager.ListLayer[(int)WorldPosition.Z - 1].ArrayTerrain[(int)WorldPosition.X, (int)WorldPosition.Y];
                if (LowerTerrain.Height >= 1 && LowerTerrain.TerrainTypeIndex != UnitStats.TerrainVoidIndex && LowerTerrain.TerrainTypeIndex != UnitStats.TerrainWallIndex)
                {
                    return LowerTerrain;
                }
            }

            return ActiveTerrain;
        }

        /// <summary>
        /// Null outside of the map. The squares of the platforms are counted from the main map, they can be before its first one or after its last one.
        /// </summary>
        public Terrain GetTerrainAtGridPosition(int GridX, int GridY, int LayerIndex)
        {
            if (ListPlatformMap.Count > 0)
            {
                Vector3 WorldPosition = GetCellWorldPosition(new Vector3(GridX, GridY, LayerIndex));
                DeathmatchMap OwnerMap = GetMapAtPosition(WorldPosition);
                if (OwnerMap != this)
                {
                    Vector3 OwnGridPosition = OwnerMap.ConvertToGridPosition(WorldPosition);

                    return OwnerMap.GetTerrainAtGridPosition((int)OwnGridPosition.X, (int)OwnGridPosition.Y, (int)OwnGridPosition.Z);
                }
            }

            if (GridX < 0 || GridX >= MapSize.X || GridY < 0 || GridY >= MapSize.Y || LayerIndex < 0 || LayerIndex >= LayerManager.ListLayer.Count)
            {
                return null;
            }

            DestructibleTerrain TemporaryTerrain;
            if (DicTemporaryTerrain.TryGetValue(new Vector3(GridX, GridY, LayerIndex), out TemporaryTerrain))
            {
                return TemporaryTerrain.ReplacementTerrain;
            }

            return LayerManager.ListLayer[LayerIndex].ArrayTerrain[GridX, GridY];
        }

        /// <summary>
        /// Null outside of the map.
        /// </summary>
        public Terrain GetNeighbourTerrain(Vector3 WorldPosition, int GridOffsetX, int GridOffsetY, int LayerOffset)
        {
            Vector3 GridPosition = ConvertToGridPosition(WorldPosition);

            return GetTerrainAtGridPosition((int)GridPosition.X + GridOffsetX, (int)GridPosition.Y + GridOffsetY, (int)GridPosition.Z + LayerOffset);
        }

        /// <summary>
        /// A squad and the cursor stand on the center of a terrain. The WorldPosition of a terrain and the points of a path are its corner.
        /// </summary>
        public Vector3 GetCenterWorldPosition(MovementAlgorithmTile ActiveTerrain)
        {
            return ActiveTerrain.WorldPosition + new Vector3(TileSize.X / 2, TileSize.Y / 2, 0);
        }

        public MapLayer GetLayer(Vector3 WorldPosition)
        {
            Terrain ActiveTerrain = GetTerrain(WorldPosition);

            return GetOwnerMap(ActiveTerrain).LayerManager.ListLayer[ActiveTerrain.LayerIndex];
        }

        /// <summary>
        /// Null when the square has no teleporter. The exit is counted from the main map, it can be on a platform.
        /// </summary>
        public Terrain GetTeleporterExit(MovementAlgorithmTile ActiveTerrain)
        {
            foreach (TeleportPoint ActiveTeleport in GetOwnerMap(ActiveTerrain).LayerManager.ListLayer[ActiveTerrain.LayerIndex].ListTeleportPoint)
            {
                if (ActiveTeleport.Position.X == ActiveTerrain.GridPosition.X && ActiveTeleport.Position.Y == ActiveTerrain.GridPosition.Y)
                {
                    return GetTerrainAtGridPosition(ActiveTeleport.OtherMapEntryPoint.X, ActiveTeleport.OtherMapEntryPoint.Y, ActiveTeleport.OtherMapEntryLayer);
                }
            }

            return null;
        }

        public override bool HasTeleporterBetween(Vector3 StartWorldPosition, Vector3 EndWorldPosition)
        {
            bool IsNextTo = Math.Abs(EndWorldPosition.X - StartWorldPosition.X) <= TileSize.X && Math.Abs(EndWorldPosition.Y - StartWorldPosition.Y) <= TileSize.Y;
            if (!IsNextTo && GetMapAtPosition(StartWorldPosition) != GetMapAtPosition(EndWorldPosition))
            {
                return true;
            }

            Terrain StartTerrain = GetTerrain(StartWorldPosition);
            if (StartTerrain == null)
            {
                return false;
            }

            Terrain ExitTerrain = GetTeleporterExit(StartTerrain);

            return ExitTerrain != null && ExitTerrain == GetTerrain(EndWorldPosition);
        }

        /// <summary>
        /// The speed of squads and projectiles and the radius of explosions are in tiles.
        /// </summary>
        public Vector3 ConvertToWorldDistance(Vector3 GridDistance)
        {
            return new Vector3(GridDistance.X * TileSize.X, GridDistance.Y * TileSize.Y, GridDistance.Z * LayerHeight);
        }

        public Vector3 ConvertToGridDistance(Vector3 WorldDistance)
        {
            return new Vector3(WorldDistance.X / TileSize.X, WorldDistance.Y / TileSize.Y, WorldDistance.Z / LayerHeight);
        }

        public override bool IsInsideMap(Vector3 WorldPosition)
        {
            foreach (DeathmatchMap PlatformMap in ListPlatformMap)
            {
                if (PlatformMap.IsInsideMap(WorldPosition))
                {
                    return true;
                }
            }

            return base.IsInsideMap(ConvertToLocalPosition(WorldPosition));
        }

        public bool IsInsideLayers(Vector3 WorldPosition)
        {
            return GetTerrain(WorldPosition) != null;
        }

        public List<MovementAlgorithmTile> GetAllTerrain(UnitMapComponent ActiveUnit, DeathmatchMap ActiveMap)
        {
            List<MovementAlgorithmTile> ListTerrainFound = new List<MovementAlgorithmTile>();
            for (int X = 0; X < ActiveUnit.ArrayMapSize.GetLength(0); ++X)
            {
                for (int Y = 0; Y < ActiveUnit.ArrayMapSize.GetLength(1); ++Y)
                {
                    if (ActiveUnit.ArrayMapSize[X, Y])
                    {
                        ListTerrainFound.Add(ActiveMap.GetTerrain(new Vector3(ActiveUnit.Position.X + X * TileSize.X, ActiveUnit.Position.Y + Y * TileSize.Y, ActiveUnit.Position.Z)));
                    }
                }
            }

            return ListTerrainFound;
        }

        public override void Update(GameTime gameTime)
        {
            GlobalBattleParams.Map = this;

            if (!IsFrozen)
            {
                // Preview off leaves ShowUnits false, which used to freeze weather. The editor
                // still needs rain and the day-night clock while units stay hidden.
                if (ShowUnits || IsEditor)
                {
                    MapEnvironment.Update(gameTime);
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

                foreach (BattleMapPlatform MovingPlatform in ListPlatform)
                {
                    MovingPlatform.Map.CursorPosition = CursorPosition;
                    MovingPlatform.Update(gameTime);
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
                if (MovementAnimation.Count > 0)
                {
                    MovementAnimation.MoveSquad(gameTime, this);
                }
                if (!MovementAnimation.IsBlocking || MovementAnimation.Count == 0)
                {
                    GameRule.Update(gameTime);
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

            LayerManager.Update(UpdateTime);

            if (!ListPlayer[ActivePlayerIndex].IsPlayerControlled && ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().Update(UpdateTime);
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            g.GraphicsDevice.SetRenderTarget(null);
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            GraphicsDevice.Clear(Color.Black);

            if (ShowUnits)
            {
                BeginDrawNightOverlay(g);
            }

            LayerManager.BeginDraw(g);

            g.End();

            foreach (BattleMapPlatform ActivePlatform in ListPlatform)
            {
                ActivePlatform.BeginDraw(g);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (!IsInit)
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

                //Run during initialization
                ShakingRenderTraget = new RenderTarget2D(GraphicsDevice, Constants.Width, Constants.Height, false,
                    GraphicsDevice.PresentationParameters.BackBufferFormat, DepthFormat.Depth24);

                GraphicsDevice.SetRenderTarget(ShakingRenderTraget);

                g.Begin();
            }

            if (ListBackground.Count > 0 && Show3DObjects)
            {
                g.End();
                for (int B = 0; B < ListBackground.Count; B++)
                {
                    ListBackground[B].Draw(g, Constants.Width, Constants.Height);
                }
                g.Begin();
            }

            LayerManager.Draw(g);

            foreach (DeathmatchMap PlatformMap in ListPlatformMap)
            {
                PlatformMap.Camera3D = Camera3D;
                PlatformMap.Camera3DOverride = Camera3DOverride;
                PlatformMap.LayerManager.Draw(g);
            }

            if (ShowUnits)
            {
                DrawNightOverlay(g);
            }

            if (ListForeground.Count > 0)
            {
                g.End();
                for (int F = 0; F < ListForeground.Count; F++)
                {
                    ListForeground[F].Draw(g, Constants.Width, Constants.Height);
                }
                g.Begin();
            }

            GameRule.Draw(g);

            if (IsOnTop && !IsEditor)
            {
                if (ListActionMenuChoice.HasMainPanel)
                {
                    ListActionMenuChoice.Last().Draw(g);
                }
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
                Vector2 Translation = new Vector2(ShakeOffsetX + ShakeAngleVariation.X * (float)Math.Sin(ShakeCounter),
                                                                                                    ShakeOffsetY + ShakeAngleVariation.Y * (float)Math.Sin(ShakeCounter));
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
                        IsShaking = false;
                }

                g.Draw(ShakingRenderTraget, Translation, null, Color.White,
                    0.0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.9f);
            }

            #endregion

            #region Handle fade to black

            if (FadeIsActive && !IsEditor)
            {
                g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), Color.FromNonPremultiplied(0, 0, 0, (int)FadeAlpha));
            }

            #endregion
        }

        private void BeginDrawNightOverlay(CustomSpriteBatch g)
        {
            for (int P = 0; P < ListPlayer.Count; P++)
            {
                for (int S = 0; S < ListPlayer[P].ListSquad.Count; S++)
                {
                    if (ListPlayer[P].ListSquad[S].CurrentLeader != null)
                    {
                        ListPlayer[P].ListSquad[S].DrawTimeOfDayOverlayOnMap(g, ListPlayer[P].ListSquad[S].Position, 24);
                    }
                }
            }
        }

        private void DrawNightOverlay(CustomSpriteBatch g)
        {
            for (int P = 0; P < ListPlayer.Count; P++)
            {
                for (int S = 0; S < ListPlayer[P].ListSquad.Count; S++)
                {
                    if (!ListPlayer[P].ListSquad[S].IsDead)
                    {
                        ListPlayer[P].ListSquad[S].DrawOverlayOnMap(g, ListPlayer[P].ListSquad[S].Position);
                    }
                }
            }
        }

        public bool IsOnScreen(Squad ActiveSquad)
        {
            return ActiveSquad.X >= Camera2DPosition.X && ActiveSquad.Y >= Camera2DPosition.Y
                && ActiveSquad.X < Camera2DPosition.X + ScreenSize.X * TileSize.X && ActiveSquad.Y < Camera2DPosition.Y + ScreenSize.Y * TileSize.Y;
        }

        public void CenterCamera()
        {
            if (ActiveSquad == null)
                return;

            if (!IsOnScreen(ActiveSquad))
            {
                PushScreen(new CenterOnSquadCutscene(null, this, ActiveSquad.Position));
            }
        }
        
        public void UpdateAllAttacks(Unit CurrentUnit, Vector3 StartPosition, int UnitTeam, bool CanMove)
        {
            CurrentUnit.DisableAllAttacks();

            for (int P = 0; P < ListPlayer.Count; P++)
            {
                for (int U = 0; U < ListPlayer[P].ListSquad.Count; U++)
                {
                    if (ListPlayer[P].ListSquad[U].CurrentLeader == null)
                        continue;

                    CurrentUnit.UpdateAllAttacks(StartPosition, UnitTeam, ListPlayer[P].ListSquad[U].Position, ListPlayer[P].TeamIndex,
                            ListPlayer[P].ListSquad[U].ArrayMapSize, TileSize, ListPlayer[P].ListSquad[U].CurrentTerrainIndex, CanMove);
                }
            }
        }

        public int GetSquadMaxMovement(Squad ActiveSquad)
        {
            int StartingMV = ActiveSquad.CurrentLeader.MaxMovement;//Maximum distance you can reach.
            StartingMV += ActiveSquad.CurrentLeader.Boosts.MovementModifier;

            for (int U = ActiveSquad.UnitsAliveInSquad - 1; U >= 1; --U)
            {
                StartingMV += ActiveSquad[U].MaxMovement;
            }

            StartingMV = (int)Math.Ceiling((double)(StartingMV / ActiveSquad.UnitsAliveInSquad));

            return StartingMV;
        }

        public List<MovementAlgorithmTile> GetMVChoice(Squad ActiveSquad, DeathmatchMap ActiveMap)
        {
            int StartingMV = GetSquadMaxMovement(ActiveSquad);//Maximum distance you can reach.

            //Init A star.
            List<MovementAlgorithmTile> ListAllNode = Pathfinder.FindPath(GetAllTerrain(ActiveSquad, ActiveMap), ActiveSquad, ActiveSquad.CurrentLeader.UnitStat, StartingMV, false);

            List<MovementAlgorithmTile> MovementChoice = new List<MovementAlgorithmTile>();

            for (int i = 0; i < ListAllNode.Count; i++)
            {
                ListAllNode[i].ParentTemp = null;//Unset parents
                ListAllNode[i].MovementCost = 0;

                if (ListAllNode[i].TerrainTypeIndex == UnitStats.TerrainWallIndex || ListAllNode[i].TerrainTypeIndex == UnitStats.TerrainVoidIndex)
                {
                    continue;
                }
                bool UnitFound = false;
                for (int P = 0; P < ListPlayer.Count && !UnitFound; P++)
                {
                    int SquadIndex = CheckForSquadAtPosition(P, ListAllNode[i].WorldPosition, Vector3.Zero);
                    if (SquadIndex >= 0)
                        UnitFound = true;
                }
                //If there is no Unit.
                if (!UnitFound)
                    MovementChoice.Add(ListAllNode[i]);
            }
            
            return MovementChoice;
        }

        /// <summary>
        /// A squad bigger than one tile must be able to reach every tile it will cover.
        /// </summary>
        public List<MovementAlgorithmTile> GetMVChoiceForWholeSquad(Squad ActiveSquad)
        {
            List<MovementAlgorithmTile> ListMVChoice = GetMVChoice(ActiveSquad, this);
            List<MovementAlgorithmTile> ListFinalMVChoice = new List<MovementAlgorithmTile>();

            foreach (MovementAlgorithmTile ActiveTerrain in ListMVChoice)
            {
                bool CanMove = true;

                for (int X = 0; X < ActiveSquad.ArrayMapSize.GetLength(0) && CanMove; ++X)
                {
                    for (int Y = 0; Y < ActiveSquad.ArrayMapSize.GetLength(1) && CanMove; ++Y)
                    {
                        Terrain CoveredTerrain = GetOwnerMap(ActiveTerrain).GetTerrainAtGridPosition(ActiveTerrain.GridPosition.X + X, ActiveTerrain.GridPosition.Y + Y, ActiveTerrain.LayerIndex);
                        CanMove = ListMVChoice.Contains(CoveredTerrain);
                    }
                }

                if (CanMove)
                {
                    ListFinalMVChoice.Add(ActiveTerrain);
                }
            }

            return ListFinalMVChoice;
        }

        public List<MovementAlgorithmTile> GetAttackChoice(Squad ActiveSquad, int RangeMaximum)
        {
            Vector3 SquadGridPosition = ConvertToGridPosition(ActiveSquad.Position);

            //Init A star.
            List<MovementAlgorithmTile> ListAllNode = Pathfinder.FindPath(GetAllTerrain(ActiveSquad, this), ActiveSquad, ActiveSquad.CurrentLeader.UnitStat, RangeMaximum, true);

            List<MovementAlgorithmTile> MovementChoice = new List<MovementAlgorithmTile>();

            for (int i = 0; i < ListAllNode.Count; i++)
            {
                ListAllNode[i].ParentTemp = null;//Unset parents
                ListAllNode[i].MovementCost = 0;

                if (ListAllNode[i].TerrainTypeIndex == UnitStats.TerrainWallIndex || ListAllNode[i].TerrainTypeIndex == UnitStats.TerrainVoidIndex)
                {
                    continue;
                }

                //An attack doesn't go through a teleporter.
                Vector3 TargetGridPosition = GetGridPosition(ListAllNode[i]);
                if (Math.Abs(TargetGridPosition.X - SquadGridPosition.X) + Math.Abs(TargetGridPosition.Y - SquadGridPosition.Y) > RangeMaximum)
                {
                    continue;
                }

                MovementChoice.Add(ListAllNode[i]);
            }

            return MovementChoice;
        }

        public List<MovementAlgorithmTile> GetMVChoicesTowardPoint(Squad ActiveSquad, Vector3 DestinationWorldPosition, bool IgnoreObstacles)
        {
            int MaxMovement = GetSquadMaxMovement(ActiveSquad);//Maximum distance you can reach.

            Terrain DestinationTerrain = GetTerrain(DestinationWorldPosition);
            Vector3 PathEnd = new Vector3(DestinationTerrain.WorldPosition.X, DestinationTerrain.WorldPosition.Y, DestinationTerrain.LayerIndex);

            //Init A star.
            List<MovementAlgorithmTile> ListAllNode = Pathfinder.FindPath(GetAllTerrain(ActiveSquad, this), ActiveSquad, ActiveSquad.CurrentLeader.UnitStat, PathEnd, IgnoreObstacles);

            MovementAlgorithmTile ActiveNode = ListAllNode[ListAllNode.Count - 1];

            if (ActiveNode != DestinationTerrain)
            {
                bool EmptyNodeFound = false;
                int Offset = 1;

                while (!EmptyNodeFound && Offset < 5)
                {
                    for (int i = ListAllNode.Count - 1; i >= 0 && !EmptyNodeFound; i--)
                    {
                        for (int X = -Offset; X <= Offset && !EmptyNodeFound; ++X)
                        {
                            for (int Y = -Offset; Y <= Offset && !EmptyNodeFound; ++Y)
                            {
                                if (ListAllNode[i].GridPosition.X == DestinationTerrain.GridPosition.X + X && ListAllNode[i].GridPosition.Y == DestinationTerrain.GridPosition.Y + Y
                                    && ListAllNode[i].LayerIndex == DestinationTerrain.LayerIndex && ListAllNode[i].Owner == DestinationTerrain.Owner)
                                {
                                    ActiveNode = ListAllNode[i];
                                    EmptyNodeFound = true;
                                }
                            }
                        }
                    }

                    ++Offset;
                }

                if (!EmptyNodeFound)
                {
                    for (int i = ListAllNode.Count - 1; i >= 0; i--)
                    {
                        ListAllNode[i].ParentTemp = null;//Unset parents
                        ListAllNode[i].MovementCost = 0;
                    }

                    return ListAllNode;
                }
            }

            Terrain StartTerrain = GetTerrain(ActiveSquad.Position);
            List<MovementAlgorithmTile> ListPathNode = new List<MovementAlgorithmTile>();

            while (ActiveNode != null)
            {
                if (ListPathNode.Contains(ActiveNode.ParentReal))
                {
                    break;
                }
                if (ActiveNode == StartTerrain)
                {
                    ListPathNode.Add(ActiveNode);
                    break;
                }
                if (ActiveNode.MovementCost <= MaxMovement)
                {
                    ListPathNode.Add(ActiveNode);
                }

                ActiveNode = ActiveNode.ParentReal;
            }

            for (int i = ListAllNode.Count - 1; i >= 0; i--)
            {
                ListAllNode[i].ParentTemp = null;//Unset parents
                ListAllNode[i].MovementCost = 0;
            }

            ListPathNode.Reverse();

            return ListPathNode;
        }

        public Vector3 GetNextLayerTile(MovementAlgorithmTile StartingPosition, int GridOffsetX, int GridOffsetY, float MaxClearance, float ClimbValue, out List<MovementAlgorithmTile> ListLayerPossibility)
        {
            ListLayerPossibility = new List<MovementAlgorithmTile>();
            DeathmatchMap OwnerMap = GetOwnerMap(StartingPosition);

            byte CurrentTerrainIndex = StartingPosition.TerrainTypeIndex;
            TerrainType CurrentTerrainType = TerrainRestrictions.ListTerrainType[CurrentTerrainIndex];

            bool IsOnUsableTerrain = CurrentTerrainType.ListRestriction.Count > 0;

            float CurrentZ = StartingPosition.WorldPosition.Z;

            MovementAlgorithmTile ClosestLayerIndexDown = null;
            MovementAlgorithmTile ClosestLayerIndexUp = StartingPosition;
            float ClosestTerrainDistanceDown = float.MaxValue;
            float ClosestTerrainDistanceUp = float.MinValue;


            for (int L = 0; L < OwnerMap.LayerManager.ListLayer.Count; L++)
            {
                float LayerWorldZ = OwnerMap.GetLayerWorldZ(L);
                Vector3 NextWorldPosition = new Vector3(StartingPosition.WorldPosition.X + GridOffsetX * TileSize.X, StartingPosition.WorldPosition.Y + GridOffsetY * TileSize.Y, LayerWorldZ);
                MovementAlgorithmTile NextTerrain = GetTerrain(NextWorldPosition);
                if (NextTerrain == null)
                {
                    continue;
                }

                byte NextTerrainIndex = NextTerrain.TerrainTypeIndex;
                TerrainType NextTerrainType = TerrainRestrictions.ListTerrainType[NextTerrainIndex];
                bool IsNextTerrainnUsable = NextTerrainType.ListRestriction.Count > 0 && NextTerrainType.ActivationName == CurrentTerrainType.ActivationName
                    && !IsUnderAnotherTerrain(NextTerrain);

                int PreviousTerrain = GetTerrainType(new Vector3(StartingPosition.WorldPosition.X, StartingPosition.WorldPosition.Y, LayerWorldZ));
                TerrainType PreviousTerrainType = TerrainRestrictions.ListTerrainType[PreviousTerrain];
                bool IsPreviousTerrainnUsable = PreviousTerrainType.ListRestriction.Count > 0 && PreviousTerrainType.ActivationName == CurrentTerrainType.ActivationName;

                if (L > StartingPosition.LayerIndex && PreviousTerrainType.ListRestriction.Count == 0)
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
                            if (ZDiff <= ClosestTerrainDistanceDown && HasEnoughClearance(NextTerrainZ, NextWorldPosition, OwnerMap, L, MaxClearance))
                            {
                                ClosestTerrainDistanceDown = ZDiff;
                                ClosestLayerIndexDown = NextTerrain;
                                ListLayerPossibility.Add(NextTerrain);
                            }
                        }
                        else
                        {
                            float ZDiff = NextTerrainZ - CurrentZ;
                            if (ZDiff >= ClosestTerrainDistanceUp && ZDiff <= ClimbValue * LayerHeight)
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
                    if (NextTerrain.LayerIndex == StartingPosition.LayerIndex && NextTerrainIndex == CurrentTerrainIndex)
                    {
                        return NextTerrain.WorldPosition;
                    }
                    //Prioritize going upward
                    else if (NextTerrain.LayerIndex > StartingPosition.LayerIndex)
                    {
                        float ZDiff = NextTerrainZ - CurrentZ;
                        if (ZDiff < ClosestTerrainDistanceUp && ZDiff <= ClimbValue * LayerHeight)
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

        private float GetLayerWorldZ(int LayerIndex)
        {
            return _World.Translation.Y + LayerIndex * LayerHeight;
        }

        private bool IsUnderAnotherTerrain(MovementAlgorithmTile ActiveTerrain)
        {
            return GetTerrain(ActiveTerrain.WorldPosition) != ActiveTerrain;
        }

        private bool HasEnoughClearance(float CurrentZ, Vector3 NextWorldPosition, DeathmatchMap OwnerMap, int StartLayer, float MaxClearance)
        {
            for (int L = StartLayer + 1; L < OwnerMap.LayerManager.ListLayer.Count; L++)
            {
                Terrain ActiveTerrain = GetTerrain(new Vector3(NextWorldPosition.X, NextWorldPosition.Y, OwnerMap.GetLayerWorldZ(L)));
                if (ActiveTerrain == null)
                {
                    continue;
                }

                byte NextTerrainType = ActiveTerrain.TerrainTypeIndex;
                float NextTerrainZ = ActiveTerrain.WorldPosition.Z;

                float ZDiff = NextTerrainZ - CurrentZ;

                if (TerrainRestrictions.ListTerrainType[NextTerrainType].ListRestriction.Count > 0 && ZDiff != 0 && ZDiff < MaxClearance * LayerHeight)
                {
                    return false;
                }
            }

            return true;
        }

        public void FinalizeMovement(Squad ActiveSquad, int UsedMovement, List<Vector3> ListMVHoverPoints)
        {
            Params.GlobalContext.ListAttackPickedUp.Clear();
            Params.GlobalContext.ListMVPoints.Clear();

            Params.GlobalContext.ListMVPoints.AddRange(ListMVHoverPoints);

            ActiveSquad.CurrentTerrainIndex = GetTerrain(ActiveSquad.Position).TerrainTypeIndex;
            HashSet<MapLayer> ListCrossedLayer = new HashSet<MapLayer>();
            List<Terrain> ListCrossedTerrain = new List<Terrain>(ListMVHoverPoints.Count);

            if (ListMVHoverPoints.Count > 0)
            {
                float TotalENCost = 0;
                foreach (Vector3 TerrainCrossed in ListMVHoverPoints)
                {
                    Terrain CrossedTerrain = GetTerrain(TerrainCrossed);
                    TotalENCost += TerrainRestrictions.GetENCost(ActiveSquad, ActiveSquad.CurrentLeader.UnitStat, CrossedTerrain.TerrainTypeIndex);
                    ListCrossedLayer.Add(GetLayer(TerrainCrossed));
                    ListCrossedTerrain.Add(CrossedTerrain);
                }
                if (TotalENCost > 0)
                {
                    for (int U = ActiveSquad.UnitsAliveInSquad - 1; U >= 0; --U)
                    {
                        ActiveSquad[U].ConsumeEN((int)TotalENCost);
                    }
                }

                foreach (MapLayer ActiveLayer in ListCrossedLayer)
                {
                    for (int P = ActiveLayer.ListProp.Count - 1; P >= 0; P--)
                    {
                        ActiveLayer.ListProp[P].FinishMoving(ActiveSquad, ListMVHoverPoints);
                    }

                    for (int A = ActiveLayer.ListAttackPickup.Count - 1; A >= 0; A--)
                    {
                        Core.Attacks.TemporaryAttackPickup ActiveAttack = ActiveLayer.ListAttackPickup[A];
                        if (ListCrossedTerrain.Contains(ActiveLayer.ArrayTerrain[(int)ActiveAttack.Position.X, (int)ActiveAttack.Position.Y]))
                        {
                            ActiveSquad.CurrentLeader.AddTemporaryAttack(ActiveAttack, Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget);
                            Params.GlobalContext.ListAttackPickedUp.Add(ActiveAttack.AttackName);
                            ActiveLayer.ListAttackPickup.RemoveAt(A);
                        }
                    }

                    for (int I = ActiveLayer.ListHoldableItem.Count - 1; I >= 0; I--)
                    {
                        HoldableItem ActiveItem = ActiveLayer.ListHoldableItem[I];
                        foreach (Vector3 MovedOverPoint in ListMVHoverPoints)
                        {
                            ActiveItem.OnMovedOverBeforeStop(ActiveSquad, MovedOverPoint, ActiveSquad.Position);
                        }

                        ActiveItem.OnUnitStop(ActiveSquad);
                    }
                }
            }

            ActivateAutomaticSkills(ActiveSquad, ActiveSquad.CurrentLeader, BaseSkillRequirement.AfterMovingRequirementName, ActiveSquad, ActiveSquad.CurrentLeader);
            UpdateMapEvent(EventTypeUnitMoved, 0);
            UpdateMapEvent(WeaponPickedUpMap, 0);
            LayerManager.UnitMoved(ActivePlayerIndex);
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

                BW.AppendByte(ActivePlayer.LocalPlayerIndex);

                BW.AppendInt32(ActivePlayer.ListSquad.Count);
                foreach (Squad ActiveSquad in ActivePlayer.ListSquad)
                {
                    BW.AppendFloat(ActiveSquad.X);
                    BW.AppendFloat(ActiveSquad.Y);
                    BW.AppendFloat(ActiveSquad.Z);
                    BW.AppendBoolean(ActiveSquad.IsPlayerControlled);

                    BW.AppendInt32(ActiveSquad.UnitsInSquad);
                    for (int U = 0; U < ActiveSquad.UnitsInSquad; ++U)
                    {
                        Unit ActiveUnit = ActiveSquad.At(U);
                        BW.AppendString(ActiveUnit.UnitTypeName);
                        BW.AppendString(ActiveUnit.RelativePath);

                        BW.AppendInt32(ActiveUnit.ArrayCharacterActive.Length);
                        for (int C = 0; C < ActiveUnit.ArrayCharacterActive.Length; ++C)
                        {
                            BW.AppendString(ActiveUnit.ArrayCharacterActive[C].FullName);
                        }
                    }
                }
            }

            BW.AppendString(BattleMapPath);

            byte[] Data = BW.GetBytes();
            BW.ClearWriteBuffer();
            return Data;
        }

        public override void RemoveOnlinePlayer(string PlayerID, IOnlineConnection activePlayer)
        {

        }

        public bool IsActivePlayerLocal(int PlayerIndex)
        {
            return ListLocalPlayerInfo.Contains(ListPlayer[PlayerIndex]);
        }

        public override string ToString()
        {
            return "Deathmatch Mode";
        }
    }
}
