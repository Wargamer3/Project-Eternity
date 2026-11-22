using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Scripts;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.AnimationScreen;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;
using ProjectEternity.Core.Attacks;
using ProjectEternity.Core.Units;
using System.Reflection;
using ProjectEternity.Core.Rendering;
using static ProjectEternity.Core.Units.UnitMapComponent;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetMap : BattleMap, IProjectile3DSandbox
    {
        public static readonly string MapType = "Sorcerer Street";

        #region Ressources

        public SpriteFont fntMenuText;
        public SpriteFont fntDefaultText;

        public Texture2D sprActiveCreatureCursor;
        public Texture2D sprPlayerBackground;
        public Texture2D sprPlayerBlue1;
        public Texture2D sprPlayerBlue2;
        public Texture2D sprPlayerRed1;
        public Texture2D sprPlayerRed2;

        public Texture2D sprPortraitStart;
        public Texture2D sprPortraitMiddle;
        public Texture2D sprPortraitEnd;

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

        public Texture2D sprTileset;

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
        public bool SpokeCurtain;
        public int BoardMusicSlot;
        public string sndSecondBoardThemePath;
        public string sndCreatureBattleThemePath;
        public FMOD.FMODSound sndSecondBoardTheme;
        public FMOD.FMODSound sndCreatureBattleTheme;
        public int LowestDieRoll;
        public int HighestDieRoll;
        public List<Checkpoints> ListCheckpoint;
        public List<TerrainSorcererStreet> ListSummonedCreature;
        public Dictionary<CreatureCard.ElementalAffinity, byte> DicCreatureCountByElementType;
        public int TotalCreaturesDestroyed;
        public string LastDestroyedCreaturePath;
        public Dictionary<ElementalAffinity, int> DicSymbolValue;
        public readonly MovementAlgorithm Pathfinder;
        public readonly SorcererStreetPlayerContext GlobalPlayerContext;
        public readonly SorcererStreetBattleContext GlobalSorcererStreetBattleContext;
        public readonly SorcererStreetBattleParams SorcererStreetParams;
        public LayerHolderSorcererStreet LayerManager;
        public List<Area> ListArea;
        public List<TerrainSorcererStreet> ListPassedTerrain;
        public List<TerrainSorcererStreet> ListHighlightedTerrain;
        public Dictionary<Vector3, TerrainSorcererStreet> DicTemporaryTerrain;//Temporary obstacles
        public SorcererStreetTerrainHolder TerrainHolder;

        public SpellInvasion ActiveSpellInvasion;
        public SpellActivationContext PendingAISpellContext;

        private readonly Dictionary<string, ProjectEternity.Core.Rendering.EffectPlayer> SpellVisuals;

        public readonly SymbolEconomy SymbolEconomy;

        private readonly List<RelocationLandChange> RelocationLandChanges;
        private EffectPlayer RelocationLandChangeVisual;
        private AlphaTestEffect RelocationLandChangeEffect;

        private const double RelocationLandChangeDelay = 60;
        private const double RelocationLandChangeLength = 81;
        private const string RelocationLandChangeClip = "EM_322 (RSE)";
        private const string RelocationLandChangeAsset = "Sorcerer Street/Effects/Map/Creature Relocation Land Change.pefx";

        public enum Checkpoints { North, South, West, East }
        public override MovementAlgorithmTile CursorTerrain
        {
            get
            {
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

        public TerritoryAbilityCast PendingTerritoryAbility { get; internal set; }

        public SorcererStreetMap()
            : this(new SorcererStreetBattleParams(new SorcererStreetBattleContext()))
        {
            SorcererStreetParams.ActiveParser = new SorcererStreetFormulaParser(SorcererStreetParams);
            SorcererStreetBattleParams.DicParams.TryAdd(string.Empty, SorcererStreetParams);
        }

        public SorcererStreetMap(SorcererStreetBattleParams Params)
            : base()
        {
            SpellVisuals = new Dictionary<string, ProjectEternity.Core.Rendering.EffectPlayer>(StringComparer.OrdinalIgnoreCase);
            RelocationLandChanges = new List<RelocationLandChange>();
            this.Params = SorcererStreetParams = Params;

            GlobalSorcererStreetBattleContext = SorcererStreetParams.GlobalContext;
            GlobalPlayerContext = SorcererStreetParams.GlobalPlayerContext;

            LowestDieRoll = 1;
            HighestDieRoll = 6;
            BoardMusicSlot = 0;
            sndSecondBoardThemePath = "";
            sndCreatureBattleThemePath = "";

            DicTemporaryTerrain = new Dictionary<Vector3, TerrainSorcererStreet>();

            RequireDrawFocus = false;
            ListActionMenuChoice = new ActionPanelHolderSorcererStreet(this);
            Pathfinder = new MovementAlgorithmSorcererStreet(this);
            DicTeam = new Dictionary<int, Team>();
            ListPlayer = new List<Player>();
            ListLocalPlayerInfo = new List<Player>();
            ListDelayedAttack = new List<DelayedAttack>();
            ListPERAttack = new List<PERAttack>();
            ListArea = new List<Area>();
            ListPassedTerrain = new List<TerrainSorcererStreet>();
            ListHighlightedTerrain = new List<TerrainSorcererStreet>();

            ListTilesetPreset = new List<TilesetPreset>();
            LayerManager = new LayerHolderSorcererStreet(this);
            MapEnvironment = new EnvironmentManagerSorcererStreet(this);
            Params.ActiveParser = new SorcererStreetFormulaParser(Params);
            ListCheckpoint = new List<Checkpoints>();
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

            MapScript.SaveMapScripts(BW, ListMapScript);

            SaveTilesets(BW);

            LayerManager.Save(BW);

            MapEnvironment.Save(BW);

            SaveAreas(BW);

            FS.Close();
            BW.Close();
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
            if (!IsServer)
            {
                ChatInput = new TextInput(fntMenuText, sprPixel, sprPixel, new Vector2(15, Constants.Height - 26), new Vector2(470, 20), SendMessage);
            }

            TerrainHolder.LoadData();
            LoadMap();
            LoadMapAssets();
            foreach (Player Player in ListPlayer)
            {
                PreloadSpellVisuals(Player);
            }

            Dictionary<string, CutsceneScript> ConquestScripts = CutsceneScriptHolder.LoadAllScripts(typeof(SorcererStreetMapCutsceneScriptHolder), this);
            foreach (CutsceneScript ActiveListScript in ConquestScripts.Values)
            {
                DicCutsceneScript.Add(ActiveListScript.Name, ActiveListScript);
            }
        }

        protected override void LoadMapInterface()
        {
            LoadBoardPresentation();
            sprCursor = sprActiveCreatureCursor;
        }

        public void LoadBoardPresentation()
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
                sprPortraitStart = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Info/Portrait Start");
                sprPortraitMiddle = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Info/Portrait Middle");
                sprPortraitEnd = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Info/Portrait End");
                sprPlayerBackground = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Player Background");
                sprPlayerBlue1 = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Player Blue 1");
                sprPlayerBlue2 = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Player Blue 2");
                sprPlayerRed1 = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Player Red 1");
                sprPlayerRed2 = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Player Red 2");
                sprDirectionNorth = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/South Black");
                sprDirectionWest = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/West Black");
                sprDirectionEast = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/East Black");
                sprDirectionSouth = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/South Black");
                sprDirectionNorthFilled = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/South White");
                sprDirectionWestFilled = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/West White");
                sprDirectionEastFilled = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/East White");
                sprDirectionSouthFilled = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/South White");
                sprTowerPopupBackground = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/Inner Ring");
                sprTowerPopupRing = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/Quarter Ring");
                sprTowerPopupEast = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/East Tower");
                sprTowerPopupWest = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/West Tower");
                sprTowerPopupSouth = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/South Tower");
                sprTowerPopupNorth = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Checkpoints/North Tower");
                sprTileset = Content.Load<Texture2D>("Sorcerer Street/Ressources/Land/Tiles");
                Symbols = CardSymbols.Symbols;
                sprTileBorderDefault = Content.Load<Texture2D>("Sorcerer Street/Ressources/Borders/Border Default");
                ArrayTileBorderRed = LoadTileBorderLevels("Red");
                ArrayTileBorderBlue = LoadTileBorderLevels("Blue");
                ArrayTileBorderGreen = LoadTileBorderLevels("Green");
                ArrayTileBorderYellow = LoadTileBorderLevels("Yellow");
                if (Symbols != null)
                {
                    Card.InitTextParser(this, Content, Symbols, fntMenuText, TextColor);
                }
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
                        NewPlayer = new Player(ActivePlayer, SorcererStreetParams);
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
                            NewPlayer = new Player(ActivePlayer, SorcererStreetParams);
                            ListAllPlayer.Add(NewPlayer);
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
            MapName = Path.GetFileNameWithoutExtension(BattleMapPath);

            LoadProperties(BR);
            SorcererStreetAudio.Load(this);

            MagicAtStart = BR.ReadInt32();
            MagicGainPerLap = BR.ReadInt32();
            TowerMagicGain = BR.ReadInt32();
            MagicGoal = BR.ReadInt32();
            LowestDieRoll = BR.ReadByte();
            HighestDieRoll = BR.ReadByte();

            ListMapScript = MapScript.LoadMapScripts(BR, DicMapEvent, DicMapCondition, DicMapTrigger, out ListMapEvent);

            LoadTilesets(BR);

            LayerManager = new LayerHolderSorcererStreet(this, BR);

            MapEnvironment = new EnvironmentManagerSorcererStreet(BR, this);

            LoadAreas(BR);

            BR.Close();
            FS.Close();

            TogglePreview(BackgroundOnly);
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
                    NewPlayer.GamePiece.Unit3DSprite = new Core.Units.UnitMap3D(GameScreen.GraphicsDevice, Content.Load<Effect>("Shaders/Squad shader 3D"), NewPlayer.Inventory.Character.Character.SpriteMap, 1, 1f, 0f);
                    NewPlayer.GamePiece.Unit3DSprite.UnitEffect3D.Parameters["World"].SetValue(Matrix.Identity);
                    NewPlayer.GamePiece.Unit3DSprite.UnitEffect3D.Parameters["Size"].SetValue(new Vector2(TileSize.X * 2f, TileSize.Y * 2f));
                }
                NewPlayer.Inventory.Character.Character.EnsureGltf(Content);
                if (NewPlayer.Inventory.Character.Character.GLTFModel != null)
                {
                    NewPlayer.GamePiece.UnitGltfModel = NewPlayer.Inventory.Character.Character.GLTFModel;
                }
                else if (NewPlayer.Inventory.Character.Character.Unit3DModel != null)
                {
                    NewPlayer.GamePiece.Unit3DModel = NewPlayer.Inventory.Character.Character.Unit3DModel;
                }
            }

            ListPlayer.Add(NewPlayer);
            ListLocalPlayerInfo.Add(NewPlayer);
            PreloadSpellVisuals(NewPlayer);
        }

        public void AddLocalCharacter(Player NewLocalCharacter)
        {
            ListPlayer.Add(NewLocalCharacter);
            ListLocalPlayerInfo.Add(NewLocalCharacter);
            PreloadSpellVisuals(NewLocalCharacter);
        }

        public void EndPlayerPhase()
        {
            ListActionMenuChoice.RemoveAllActionPanels();

            if (ListPlayer[ActivePlayerIndex].Gold < 0)
            {
                SorcererStreetAudio.PlayMagicExhausted(this);
                ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSellTerritory(this, ActivePlayerIndex));
            }
            else
            {
                ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelPlayerDefault(this));
            }
        }

        public void OnNewTurn()
        {
            ActivePlayerIndex = 0;
            GameTurn++;
            SpeakNewRound = true;

            UpdateMapEvent(EventTypeTurn, 0);
        }

        public bool AllowsTerrainSpell(ManualSkill Spell, TerrainSorcererStreet Terrain, SpellCard.SpellTypes SpellType, bool IsSingleTarget)
        {
            if (Spell == null || Terrain == null || Terrain.DefendingCreature == null || EnchantHelper.RemovesEnchantments(Spell))
            {
                return true;
            }
            CreatureCard Creature = Terrain.DefendingCreature;
            CardAbilities Abilities = Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            if (IsSingleTarget && Abilities.TargetProtection && !Creature.IsParalyzed(SorcererStreetBattleContext.EffectActivationPhases.Enchant))
            {
                return false;
            }
            bool Enchantment = SpellType == SpellCard.SpellTypes.SingleEnchant || SpellType == SpellCard.SpellTypes.MultiEnchant;
            if (!Enchantment)
            {
                return true;
            }
            bool OwnerProtection = Creature.Enchant != null && Terrain.PlayerOwner != null && Terrain.PlayerOwner.GetCurrentAbilities(
                SorcererStreetBattleContext.EffectActivationPhases.Enchant).CreatureEnchantProtection;
            return !Abilities.TargetEnchantProtection && !OwnerProtection;
        }

        public GlobalCreatureAbilities GetGlobalCreatureAbilities()
        {
            return GlobalCreatureAbilities.GetAllActiveGlobalAbilities(ListSummonedCreature);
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

        public void UpdatePlayersRank()
        {
            List<Team> SortedList = DicTeam.Values.OrderBy(P => P.TotalMagic).ThenBy(P => P.TeamIndex).ToList();

            for (int P = 0; P < SortedList.Count; ++P)
            {
                SortedList[P].Rank = P + 1;
            }
        }

        public void OnCreatureSummon(CreatureCard SummonedCreature, TerrainSorcererStreet ActiveTerrain, bool ActivateSummonEffects = true)
        {
            SummonedCreature.GamePiece.SetPosition(ActiveTerrain.WorldPosition + new Vector3(TileSize.X / 2, TileSize.Y / 2, 0));

            foreach (CreatureCard.ElementalAffinity ActiveElement in SummonedCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity)
            {
                byte ChainValue;

                if (!DicCreatureCountByElementType.TryGetValue(ActiveElement, out ChainValue))
                {
                    DicCreatureCountByElementType.Add(ActiveElement, 1);
                }
                else
                {
                    DicCreatureCountByElementType[ActiveElement] = (byte)(ChainValue + 1);
                }
            }
            if (ActivateSummonEffects || SummonedCreature.Enchant != null)
            {
                EnchantHelper.ActivateCreaturePlacement(this, ActiveTerrain, ActivateSummonEffects);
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
        }

        private void OnCreatureRemoved(CreatureCard Creature)
        {
            Creature.ClearEnchant();
            foreach (CreatureCard.ElementalAffinity ActiveElement in Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity)
            {
                byte ChainValue;

                if (!DicCreatureCountByElementType.TryGetValue(ActiveElement, out ChainValue))
                {
                    DicCreatureCountByElementType.Add(ActiveElement, 0);
                }
                else
                {
                    DicCreatureCountByElementType[ActiveElement] = (byte)Math.Max(0, ChainValue - 1);
                }
            }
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
                GlobalSorcererStreetBattleContext.AbilityPlayback.DrawMessage.Update();
                UpdateCreatureArrivalPresentation(gameTime);
                MenuHelper.UpdateAnimationTimer(gameTime);

                if (ShowUnits)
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
                GlobalSorcererStreetBattleContext.Background?.Update(gameTime);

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
                    MovementAnimation.MoveSquad(gameTime, this, 2);
                }
                if (!MovementAnimation.IsBlocking || MovementAnimation.Count == 0)
                {
                    GameRule.Update(gameTime);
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

            if (!ListPlayer[ActivePlayerIndex].IsPlayerControlled && ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().Update(UpdateTime);
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            g.GraphicsDevice.SetRenderTarget(null);
            // Render before the board; switching targets later can discard its queued or rendered contents.
            GlobalSorcererStreetBattleContext.Background?.Prepare(Constants.Width, Constants.Height);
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
                ShakingRenderTraget = new RenderTarget2D(GraphicsDevice, Constants.Width, Constants.Height, false, GraphicsDevice.PresentationParameters.BackBufferFormat, DepthFormat.Depth24);
                GraphicsDevice.SetRenderTarget(ShakingRenderTraget);
                g.Begin();
            }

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
            }

            LayerManager.Draw(g);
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
            if (IsOnTop)
            {
                if (ListActionMenuChoice.HasMainPanel)
                {
                    ListActionMenuChoice.Last().Draw(g);
                }
            }

            GlobalSorcererStreetBattleContext.AbilityPlayback.DrawMessage.Draw(g, fntMenuText, Content);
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

                g.Draw(ShakingRenderTraget, Translation, null, Color.White, 0.0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.9f);
            }

        #endregion
        #region Handle fade to black
            if (FadeIsActive)
            {
                g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), Color.FromNonPremultiplied(0, 0, 0, (int)FadeAlpha));
            }
        #endregion
        }

        public TerrainSorcererStreet GetTerrain(Vector3 GridPosition)
        {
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
            int NextX = StartingPosition.GridPosition.X + GridOffsetX;
            int NextY = StartingPosition.GridPosition.Y + GridOffsetY;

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
                MovementAlgorithmTile NextTerrain = GetTerrainIncludingPlatforms(StartingPosition, GridOffsetX, GridOffsetY, L);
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

        public MovementAlgorithmTile GetTerrainIncludingPlatforms(MovementAlgorithmTile StartingPosition, int OffsetX, int OffsetY, int NextLayerIndex)
        {
            if (!IsAPlatform)
            {
                foreach (BattleMapPlatform ActivePlatform in ListPlatform)
                {
                    MovementAlgorithmTile FoundTile = ((SorcererStreetMap)ActivePlatform.Map).LayerManager.ListLayer[NextLayerIndex].ArrayTerrain[StartingPosition.GridPosition.X + OffsetX, StartingPosition.GridPosition.Y + OffsetY];

                    if (FoundTile != null)
                    {
                        return FoundTile;
                    }
                }
            }

            return GetTerrain(new Vector3(StartingPosition.WorldPosition.X + OffsetX, (int)StartingPosition.WorldPosition.Y + OffsetY, NextLayerIndex));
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

        public Tuple<int, int> CheckForEnemies(int ActivePlayerIndex, Vector3 PositionToCheck, bool FriendlyFire)
        {
            for (int P = 0; P < ListPlayer.Count; P++)
            {
                int TargetFound = CheckForTargetAtPosition(P, PositionToCheck, Vector3.Zero);

                if (TargetFound >= -1 && (FriendlyFire || ListPlayer[ActivePlayerIndex].TeamIndex != ListPlayer[P].TeamIndex))
                {
                    return new Tuple<int, int>(P, TargetFound);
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
            Stack<Tuple<int, int>> ListAttackTarget = new Stack<Tuple<int, int>>();

            for (float OffsetX = -ExplosionOption.ExplosionRadius; OffsetX < ExplosionOption.ExplosionRadius; ++OffsetX)
            {
                for (float OffsetY = -ExplosionOption.ExplosionRadius; OffsetY < ExplosionOption.ExplosionRadius; ++OffsetY)
                {
                    for (float OffsetZ = -ExplosionOption.ExplosionRadius; OffsetZ < ExplosionOption.ExplosionRadius; ++OffsetZ)
                    {
                        if (Math.Abs(OffsetX) + Math.Abs(OffsetY) + Math.Abs(OffsetZ) < ExplosionOption.ExplosionRadius)
                        {
                            Tuple<int, int> ActiveTarget = CheckForEnemies(ActivePlayerIndex, new Vector3(Position.X + OffsetX, Position.Y + OffsetY, Position.Z + OffsetZ), true);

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
                foreach (Tuple<int, int> ActiveTarget in ListAttackTarget)
                {
                    if (ActiveTarget.Item2 >= 0)
                    {
                        SorcererStreetUnit CreatureToKill = ListPlayer[ActiveTarget.Item1].ListSummonedCreature[ActiveTarget.Item2].DefendingCreature.GamePiece;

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

        public void AttackDirectly(int ActivePlayerIndex, List<Vector3> ListMVHoverPoints, Stack<Tuple<int, int>> ListMAPAttackTarget)
        {
            if (ListMAPAttackTarget.Count > 0)
            {
                foreach (Tuple<int, int> FirstEnemy in ListMAPAttackTarget)
                {
                //ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelStartBattle(this, ActivePlayerIndex, CurrentAttack, ListMVHoverPoints, FirstEnemy.Item1, FirstEnemy.Item2, false));
                }
            }
        }

        public Stack<Tuple<int, int>> GetEnemies(bool FriendlyFire, List<MovementAlgorithmTile> ListAttackPosition)
        {
            Stack<Tuple<int, int>> ListMAPAttackTarget = new Stack<Tuple<int, int>>();//Player index, Squad index.

            for (int P = 0; P < ListPlayer.Count; P++)
            {
                for (int I = 0; I < ListAttackPosition.Count; I++)
                {
                    //Find if a Unit is under the cursor.
                    int TargetIndex = CheckForTargetAtPosition(P, ListAttackPosition[I].WorldPosition, Vector3.Zero);
                    //If one was found.
                    if (TargetIndex >= 0 && (FriendlyFire || ListPlayer[ActivePlayerIndex].TeamIndex != ListPlayer[P].TeamIndex))
                    {
                        ListMAPAttackTarget.Push(new Tuple<int, int>(P, TargetIndex));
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

            List<MovementAlgorithmTile> MovementChoice = new List<MovementAlgorithmTile>();

            for (int N = 0; N < ListAllNode.Count; N++)
            {
                ListAllNode[N].ParentTemp = null;//Unset parents
                ListAllNode[N].MovementCost = 0;

                if (ListAllNode[N].TerrainTypeIndex == UnitStats.TerrainWallIndex || ListAllNode[N].TerrainTypeIndex == UnitStats.TerrainVoidIndex)
                {
                    continue;
                }

                MovementChoice.Add(ListAllNode[N]);
            }

            return MovementChoice;
        }

        public void SelectMAPEnemies(int ActivePlayerIndex, int ActiveSquadIndex, MAPAttackAttributes MAPAttributes, List<Vector3> ListMVHoverPoints, List<MovementAlgorithmTile> AttackChoice)
        {
            if (MAPAttributes.Delay > 0)
            {
                SorcererStreetUnit ActiveSquad = ListPlayer[ActivePlayerIndex].ListSummonedCreature[ActiveSquadIndex].DefendingCreature.GamePiece;
                ListDelayedAttack.Add(new DelayedAttack(ActiveSquad, ActivePlayerIndex, AttackChoice));
                ListActionMenuChoice.RemoveAllSubActionPanels();
                ActiveSquad.EndTurn();
            }
            else
            {
                Stack<Tuple<int, int>> ListMAPAttackTarget = GetEnemies(MAPAttributes.FriendlyFire, AttackChoice);

                if (ListMAPAttackTarget.Count > 0)
                {
                    SorcererStreetParams.GlobalContext.ArrayAttackPosition = AttackChoice.ToArray();

                    AttackDirectly(ActivePlayerIndex, ListMVHoverPoints, ListMAPAttackTarget);
                }
            }
        }

        public override void Init()
        {
            foreach (Player ActivePlayer in ListPlayer)
            {
                if (ActivePlayer.TeamIndex >= 0 && ActivePlayer.TeamIndex < ListMultiplayerColor.Count)
                {
                    ActivePlayer.Color = ListMultiplayerColor[ActivePlayer.TeamIndex];
                }
            }

            SymbolEconomy.Initialize();
            GameRule.Init();

            if (IsOnlineClient)
            {
                if (ListAllPlayer[0].OnlinePlayerType == OnlinePlayerBase.PlayerTypePlayer)
                {
                    ListActionMenuChoice.Add(new ActionPanelPlayerDefault(this));
                    ActionPanelDialogPhase.AddIntrodctionIfAvailable(this);
                }
            }
            else if (IsClient && ListPlayer.Count > 0)
            {
                ListActionMenuChoice.Add(new ActionPanelPlayerDefault(this));
                ActionPanelDialogPhase.AddIntrodctionIfAvailable(this);
                GlobalPlayerContext.SetPlayer(ActivePlayerIndex, ListPlayer[ActivePlayerIndex]);
            }

            base.Init();

            OnNewTurn();
            SorcererStreetAudio.PlayBoardMusic(this);
            SorcererStreetAudio.PlayYourTurn(this);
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

        public override Vector3 GetFinalPosition(Vector3 WorldPosition)
        {
            int GridX = (int)WorldPosition.X / TileSize.X;
            int GridY = (int)WorldPosition.Y / TileSize.Y;
            int LayerIndex = (int)WorldPosition.Z / LayerHeight;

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
            Player NewDeahtmatchPlayer = new Player((Player)NewPlayer, SorcererStreetParams);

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
                foreach (Card ActiveCard in ActivePlayer.ListCardInHand)
                {
                    BW.AppendString(ActiveCard.CardType);
                    BW.AppendString(ActiveCard.Path);
                }
            }

            BW.AppendString(BattleMapPath);

            byte[] Data = BW.GetBytes();
            BW.ClearWriteBuffer();
            return Data;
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
                        ListPossibleSpawnPoint.Add(new Vector3(ActiveLayer.ListMultiplayerSpawns[S].Position.X, ActiveLayer.ListMultiplayerSpawns[S].Position.Y, L));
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
            throw new NotImplementedException();
        }

        public override void SaveTemporaryMap()
        {
            throw new NotImplementedException();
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
            return "Sorcerer Street";
        }

        public override Dictionary<string, GameModeInfo> GetAvailableGameModes()
        {
            Dictionary<string, GameModeInfo> DicGameType = new Dictionary<string, GameModeInfo>();

            DicGameType.Add(DeathmatchGameInfo.ModeName, new DeathmatchGameInfo(true, null));

            return DicGameType;
        }

        public override void SetMutators(List<Mutator> ListMutator)
        {
        }

        public override void AddPlatform(BattleMapPlatform NewPlatform)
        {
            /*foreach (Player ActivePlayer in ListPlayer)
            {
                NewPlatform.AddLocalPlayer(ActivePlayer);
            }
            */
            ListPlatform.Add(NewPlatform);
        }

        public override void SetWorld(Matrix World)
        {
            /*LayerManager.LayerHolderDrawable.SetWorld(World);

            for (int Z = 0; Z < LayerManager.ListLayer.Count; ++Z)
            {
                Vector3[] ArrayNewPosition = new Vector3[MapSize.X * MapSize.Y];
                for (int X = 0; X < MapSize.X; ++X)
                {
                    for (int Y = 0; Y < MapSize.Y; ++Y)
                    {
                        ArrayNewPosition[X + Y * MapSize.X] = new Vector3(X * 32, (LayerManager.ListLayer[Z].ArrayTerrain[X, Y].Height + Z) * 32, Y * 32);
                    }
                }

                Vector3.Transform(ArrayNewPosition, ref World, ArrayNewPosition);

                for (int X = 0; X < MapSize.X; ++X)
                {
                    for (int Y = 0; Y < MapSize.Y; ++Y)
                    {
                        LayerManager.ListLayer[Z].ArrayTerrain[X, Y].Position
                            = new Vector3((float)Math.Round(ArrayNewPosition[X + Y * MapSize.X].X / 32), (float)Math.Round(ArrayNewPosition[X + Y * MapSize.X].Z / 32), ArrayNewPosition[X + Y * MapSize.X].Y / 32);
                    }
                }
            }*/
        }

        public override Dictionary<string, ActionPanel> GetOnlineActionPanel()
        {
            Dictionary<string, ActionPanel> DicActionPanel = new Dictionary<string, ActionPanel>();

            Assembly ActiveAssembly = ReflectionHelper.LoadPluginAssembly("Mods/Project Eternity Sorcerer Street.dll");
            if (ActiveAssembly != null)
            {
                Dictionary<string, BattleMapActionPanel> DicActionPanelMap = BattleMapActionPanel.LoadFromAssembly(ActiveAssembly, typeof(ActionPanelSorcererStreet), this);
                foreach (KeyValuePair<string, BattleMapActionPanel> ActiveRequirement in DicActionPanelMap)
                {
                    DicActionPanel.Add(ActiveRequirement.Key, ActiveRequirement.Value);
                }

                DicActionPanelMap = BattleMapActionPanel.LoadFromAssembly(ActiveAssembly, typeof(ActionPanelCardSelectionPhase), this);
                foreach (KeyValuePair<string, BattleMapActionPanel> ActiveRequirement in DicActionPanelMap)
                {
                    DicActionPanel.Add(ActiveRequirement.Key, ActiveRequirement.Value);
                }
            }

            return DicActionPanel;
        }
        private sealed class RelocationLandChange
        {
            public readonly TerrainSorcererStreet Terrain;
            public double Frame;

            public RelocationLandChange(TerrainSorcererStreet Terrain)
            {
                this.Terrain = Terrain;
            }
        }


        public void ResolveBattleDisplacements()
        {
            SorcererStreetBattleContext Context = GlobalSorcererStreetBattleContext;
            foreach (BattleCreatureInfo DisplacedCreature in new[]
            {
                Context.InvaderCreature,
                Context.DefenderCreature
            }

            )
            {
                if (DisplacedCreature == null || !DisplacedCreature.DisplacedFromBattle || DisplacedCreature.DisplacementResolved)
                {
                    continue;
                }

                TerrainSorcererStreet Source = ListSummonedCreature.FirstOrDefault(Land => Land.DefendingCreature == DisplacedCreature.Creature);
                if (Source != null)
                {
                    RemoveSummonedCreature(Source);
                }

                if (DisplacedCreature.ExitDestination == SorcererStreetBattleContext.BattleExitDestinations.Hand)
                {
                    Context.ResolveBattleHandReturn(DisplacedCreature, SorcererStreetParams);
                    continue;
                }

                DisplacedCreature.DisplacementResolved = true;
                TerrainSorcererStreet[] Choices = LayerManager.ListLayer.SelectMany(Layer => Layer.ArrayTerrain.Cast<TerrainSorcererStreet>()).Where(Land => Land != null
                    && Land.DefendingCreature == null && IsCreatureLand(TerrainHolder.ListTerrainType[Land.TerrainTypeIndex])).ToArray();
                if (Choices.Length == 0)
                {
                    DisplacedCreature.Creature.CurrentHP = 0;
                    RecordCreatureDeath(DisplacedCreature.Creature);
                    continue;
                }

                TerrainSorcererStreet Destination = Choices[RandomHelper.Next(Choices.Length)];
                DisplacedCreature.Creature.Enchant = null;
                DisplacedCreature.Creature.ClearAbilities();
                PlaceSpellCreature(Destination, DisplacedCreature.Owner, DisplacedCreature.Creature);
                bool LandsFromAbove = DisplacedCreature == Context.DefenderCreature;
                if (!LandsFromAbove && TerrainHolder.ListTerrainType[Destination.TerrainTypeIndex] == TerrainSorcererStreet.MorphElement)
                {
                    ElementalAffinity[] Affinities = DisplacedCreature.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity;
                    string Element = Affinities.Length > 1 ? TerrainSorcererStreet.MultiElement : Affinities.Length == 1 ? Affinities[0].ToString() : TerrainSorcererStreet.NeutralElement;
                    ChangeTerrainElement(Destination, Element);
                    RelocationLandChanges.Add(new RelocationLandChange(Destination));
                }

                DisplacedCreature.Creature.GamePiece.StartArrival(LandsFromAbove);
                SorcererStreetAudio.PlayCreatureArrival(this, LandsFromAbove);
            }

            UpdateTotalMagic();
        }

        private void UpdateCreatureArrivalPresentation(GameTime Time)
        {
            double ElapsedFrames = Time.ElapsedGameTime.TotalSeconds * 60;
            for (int L = RelocationLandChanges.Count - 1; L >= 0; --L)
            {
                RelocationLandChange Change = RelocationLandChanges[L];
                double PreviousFrame = Change.Frame;
                Change.Frame += ElapsedFrames;
                if (PreviousFrame < RelocationLandChangeDelay && Change.Frame >= RelocationLandChangeDelay)
                {
                    SorcererStreetAudio.PlayRelocationLandChange(this);
                }

                if (Change.Frame >= RelocationLandChangeDelay + RelocationLandChangeLength)
                {
                    RelocationLandChanges.RemoveAt(L);
                }
            }
        }

        internal void DrawRelocationLandChanges(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            if (Content == null)
            {
                return;
            }

            foreach (RelocationLandChange Change in RelocationLandChanges)
            {
                if (Change.Frame < RelocationLandChangeDelay)
                {
                    continue;
                }

                if (RelocationLandChangeVisual == null)
                {
                    RelocationLandChangeVisual = GetSpellVisual(new SpellPresentation
                    {
                        Visual = Path.Combine(Content.RootDirectory, RelocationLandChangeAsset)
                    });
                    RelocationLandChangeVisual.IsLooping = false;
                    RelocationLandChangeVisual.PlayAnimation(RelocationLandChangeClip);
                    RelocationLandChangeEffect = new AlphaTestEffect(Device);
                }

                Vector3 Position = Change.Terrain.WorldPosition;
                Matrix World = Matrix.CreateScale(0.2f, 0.2f, -0.2f) * Matrix.CreateTranslation(Position.X, Position.Z, Position.Y);
                RelocationLandChangeVisual.SetAnimationSeconds((Change.Frame - RelocationLandChangeDelay) / 60, IncludeTextureClock: true);
                BlendState Blend = Device.BlendState;
                DepthStencilState Depth = Device.DepthStencilState;
                RasterizerState Rasterizer = Device.RasterizerState;
                SamplerState Sampler = Device.SamplerStates[0];
                try
                {
                    RelocationLandChangeVisual.Draw(Device, new GameTime(), RelocationLandChangeEffect, View, Projection, World);
                }
                finally
                {
                    Device.BlendState = Blend;
                    Device.DepthStencilState = Depth;
                    Device.RasterizerState = Rasterizer;
                    Device.SamplerStates[0] = Sampler;
                }
            }
        }

        private void ReleaseCreatureArrivalPresentation()
        {
            SorcererStreetAudio.Unload(this);
            RelocationLandChanges.Clear();
            RelocationLandChangeEffect?.Dispose();
            RelocationLandChangeEffect = null;
            RelocationLandChangeVisual = null;
        }

        public static bool IsCreatureLand(string Type)
        {
            return Type == TerrainSorcererStreet.NeutralElement || Type == TerrainSorcererStreet.FireElement || Type == TerrainSorcererStreet.WaterElement
                || Type == TerrainSorcererStreet.EarthElement || Type == TerrainSorcererStreet.AirElement || Type == TerrainSorcererStreet.MultiElement || Type == TerrainSorcererStreet.MorphElement;
        }

        public int GetSummonDiscardCount(CreatureCard Creature)
        {
            return GetGlobalCreatureAbilities().IgnoreSummoningRequirements ? 0 : Creature.DiscardCardRequired;
        }

        public bool CanSummonCreature(Player Owner, CreatureCard Creature, TerrainSorcererStreet Destination)
        {
            return CanSummonCreature(Owner, Creature, Destination, out _);
        }

        internal bool CanSummonCreature(Player Owner, CreatureCard Creature, TerrainSorcererStreet Destination, out bool InsufficientGold)
        {
            InsufficientGold = false;
            if (Owner == null || Creature == null || Destination == null || !Owner.ListCardInHand.Contains(Creature))
            {
                return false;
            }

            GlobalCreatureAbilities GlobalAbilities = GetGlobalCreatureAbilities();
            if (GlobalAbilities.PreventDuplicateSummoning)
            {
                foreach (TerrainSorcererStreet OccupiedTerritory in ListSummonedCreature)
                {
                    if (OccupiedTerritory.DefendingCreature != null && string.Equals(OccupiedTerritory.DefendingCreature.Path, Creature.Path, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                }
            }

            string TerrainType = TerrainHolder.ListTerrainType[Destination.TerrainTypeIndex];
            foreach (CreatureCard.ElementalAffinity ForbiddenElement in Creature.ArrayLandLimit)
            {
                if (string.Equals(ForbiddenElement.ToString(), TerrainType, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            if (!GlobalAbilities.IgnoreSummoningRequirements)
            {
                if (Owner.ListCardInHand.Count - 1 < Creature.DiscardCardRequired)
                {
                    return false;
                }
                foreach (KeyValuePair<CreatureCard.ElementalAffinity, int> TerrainRequirement in Creature.DicTerrainRequiement)
                {
                    int OwnedElementCount = 0;
                    foreach (TerrainSorcererStreet OwnedTerritory in Owner.ListSummonedCreature)
                    {
                        if (string.Equals(TerrainHolder.ListTerrainType[OwnedTerritory.TerrainTypeIndex], TerrainRequirement.Key.ToString(), StringComparison.OrdinalIgnoreCase))
                        {
                            OwnedElementCount++;
                        }
                    }
                    if (OwnedElementCount < TerrainRequirement.Value)
                    {
                        return false;
                    }
                }
            }
            return Owner.CanUseCard(Creature, this, null, out InsufficientGold);
        }

        public void PayCreatureSummon(Player Owner, CreatureCard Creature, TerrainSorcererStreet Destination, IReadOnlyList<Card> Sacrifices)
        {
            Sacrifices = Sacrifices ?? Array.Empty<Card>();
            if (!CanSummonCreature(Owner, Creature, Destination) || Sacrifices.Count != GetSummonDiscardCount(Creature) || Sacrifices.Distinct().Count() != Sacrifices.Count
                || Sacrifices.Any(Card => Card == Creature || !Owner.ListCardInHand.Contains(Card)))
            {
                throw new InvalidOperationException("The creature's summoning requirements or selected sacrifices are no longer valid.");
            }

            int Cost = Owner.GetFinalCardCost(Creature, this);
            Owner.Gold -= Cost;
            Owner.ListCardInHand.Remove(Creature);
            foreach (Card Sacrifice in Sacrifices)
            {
                Owner.ListCardInHand.Remove(Sacrifice);
            }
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
            if (Terrain?.DefendingCreature == null || Terrain.PlayerOwner == null || !ListSummonedCreature.Contains(Terrain) || !Terrain.PlayerOwner.ListSummonedCreature.Contains(Terrain))
            {
                throw new InvalidOperationException("Removing a creature requires a registered occupied territory.");
            }

            CreatureCard Creature = Terrain.DefendingCreature;
            OnCreatureRemoved(Creature);
            DicTeam[Terrain.PlayerOwner.TeamIndex].DecreaseChainLevels(Terrain.TerrainTypeIndex);
            Terrain.PlayerOwner.ListSummonedCreature.Remove(Terrain);
            ListSummonedCreature.Remove(Terrain);
            Terrain.DefendingCreature = null;
            Terrain.PlayerOwner = null;
            RefreshLandBorders();
        }

        public void PlaceSpellCreature(TerrainSorcererStreet Terrain, Player Owner, CreatureCard Creature, bool Summoned = false)
        {
            if (Terrain == null || Terrain.DefendingCreature != null || Terrain.PlayerOwner != null || ListSummonedCreature.Contains(Terrain) || !ListPlayer.Contains(Owner) || Creature == null)
            {
                throw new InvalidOperationException("Spell summoning requires a vacant territory, owner and creature.");
            }

            Terrain.DefendingCreature = Creature;
            Terrain.PlayerOwner = Owner;
            Owner.ListSummonedCreature.Add(Terrain);
            ListSummonedCreature.Add(Terrain);
            DicTeam[Owner.TeamIndex].IncreaseChainLevels(Terrain.TerrainTypeIndex);
            OnCreatureSummon(Creature, Terrain, Summoned);
            UpdateTotalMagic();
            RefreshLandBorders();
        }

        public void ChangeTerritoryOwner(TerrainSorcererStreet Terrain, Player Owner)
        {
            if (Terrain?.DefendingCreature == null || Terrain.PlayerOwner == null || !ListPlayer.Contains(Owner) || !ListSummonedCreature.Contains(Terrain))
            {
                throw new InvalidOperationException("Territory ownership requires an occupied territory and a map player.");
            }

            Player PreviousOwner = Terrain.PlayerOwner;
            if (Owner == PreviousOwner)
            {
                return;
            }

            PreviousOwner.ListSummonedCreature.Remove(Terrain);
            DicTeam[PreviousOwner.TeamIndex].DecreaseChainLevels(Terrain.TerrainTypeIndex);
            Terrain.PlayerOwner = Owner;
            Owner.ListSummonedCreature.Add(Terrain);
            DicTeam[Owner.TeamIndex].IncreaseChainLevels(Terrain.TerrainTypeIndex);
            UpdateTotalMagic();
            RefreshLandBorders();
        }

        public void TransformSummonedCreature(TerrainSorcererStreet Terrain, CreatureCard Replacement)
        {
            if (Terrain?.DefendingCreature == null || Terrain.PlayerOwner == null || Replacement == null || Replacement == Terrain.DefendingCreature)
            {
                throw new InvalidOperationException("Transformation requires an occupied territory and a different creature instance.");
            }

            Player Owner = Terrain.PlayerOwner;
            Replacement.Enchant = Terrain.DefendingCreature.Enchant;
            Replacement.ClearAbilities();
            RemoveSummonedCreature(Terrain);
            PlaceSpellCreature(Terrain, Owner, Replacement);
        }

        public void ChangeTerrainElement(TerrainSorcererStreet Terrain, string Type)
        {
            byte TerrainTypeIndex = Convert.ToByte(TerrainHolder.ListTerrainType.IndexOf(Type));

            if (Terrain.DefendingCreature != null && Terrain.PlayerOwner != null)
            {
                Team Owner = DicTeam[Terrain.PlayerOwner.TeamIndex];
                Owner.DecreaseChainLevels(Terrain.TerrainTypeIndex);
                Owner.IncreaseChainLevels(TerrainTypeIndex);
            }

            Terrain.TerrainTypeIndex = TerrainTypeIndex;
            if (!IsServer)
            {
                Reset();
            }

            UpdateTotalMagic();
        }

        public IReadOnlyList<string> GetMostNumerousTerrainTypes(TerrainSorcererStreet Terrain)
        {
            string[] Types =
            {
                "Earth",
                "Water",
                "Fire",
                "Air",
                "Neutral",
                "Multi"
            };
            if (Terrain?.PlayerOwner == null)
            {
                return Array.Empty<string>();
            }

            IGrouping<string, string>[] Groups = Terrain.PlayerOwner.ListSummonedCreature.Select(Land => TerrainHolder.ListTerrainType[Land.TerrainTypeIndex]).Where(Type => Array.IndexOf(Types, Type) >= 0).GroupBy(Type => Type).ToArray();
            if (Groups.Length == 0)
            {
                return Array.Empty<string>();
            }

            int Most = Groups.Max(Group => Group.Count());
            return Groups.Where(Group => Group.Count() == Most).Select(Group => Group.Key).OrderBy(Type => Array.IndexOf(Types, Type)).ToArray();
        }


        public TerritoryAbilityCast BeginTerritoryAbility(Player Owner, TerrainSorcererStreet Terrain, ManualSkill Spell)
        {
            if (Owner == null || Terrain?.DefendingCreature == null || Terrain.PlayerOwner != Owner || Spell == null)
            {
                throw new InvalidOperationException("A territory ability requires its occupied source territory and owner.");
            }

            PendingTerritoryAbility = new TerritoryAbilityCast(Owner, Terrain, Spell);
            GlobalPlayerContext.SetPlayer(ListPlayer.IndexOf(Owner), Owner);
            return PendingTerritoryAbility;
        }

        public void CancelTerritoryAbility()
        {
            if (PendingTerritoryAbility == null)
            {
                return;
            }

            PendingTerritoryAbility = null;
        }

        public List<TerrainSorcererStreet> GetOccupiedTerritoriesInPlayerArea(Player Player)
        {
            TerrainSorcererStreet PlayerTerritory = GetTerrain(Player.GamePiece.Position);
            List<TerrainSorcererStreet> ListTargetTerritory = new List<TerrainSorcererStreet>();
            foreach (Area Area in ListArea)
            {
                if (!Area.ListTerrainInArea.Contains(PlayerTerritory))
                {
                    continue;
                }

                foreach (TerrainSorcererStreet Territory in Area.ListTerrainInArea)
                {
                    if (Territory.DefendingCreature != null && !ListTargetTerritory.Contains(Territory))
                    {
                        ListTargetTerritory.Add(Territory);
                    }
                }
            }
            return ListTargetTerritory;
        }

        public bool MeetsSpellRequirements(ManualSkill Spell, Player SpellUser, Player TargetPlayer, TerrainSorcererStreet TargetTerritory)
        {
            if (TargetPlayer == null)
            {
                TargetPlayer = SpellUser;
            }

            SpellActivationContext ActiveSpell = SorcererStreetParams.GlobalSpellContext;
            if (ActiveSpell != null && ActiveSpell.SpellUser == SpellUser)
            {
                if (ActiveSpell.Target == TargetPlayer && ActiveSpell.Terrain == TargetTerritory)
                {
                    return MeetsSpellRequirements(Spell, ActiveSpell);
                }

                return MeetsSpellRequirements(Spell, new SpellActivationContext(ActiveSpell, TargetPlayer, null, ActiveSpell.Location, TargetTerritory));
            }

            if (PendingTerritoryAbility != null && PendingTerritoryAbility.Owner == SpellUser && PendingTerritoryAbility.Spell == Spell)
            {
                SpellActivationContext TerritorySpell = new SpellActivationContext(PendingTerritoryAbility);
                return MeetsSpellRequirements(Spell, new SpellActivationContext(TerritorySpell, TargetPlayer, null, TerritorySpell.Location, TargetTerritory));
            }

            return MeetsSpellRequirements(Spell, new SpellActivationContext(SpellUser, TargetPlayer, null, null, SpellActivationContext.CardLocations.Hand, TargetTerritory));
        }

        public bool MeetsSpellRequirements(ManualSkill Spell, SpellActivationContext SpellTargets)
        {
            CreatureCard TargetCreature = null;
            if (SpellTargets.Terrain != null)
            {
                TargetCreature = SpellTargets.Terrain.DefendingCreature;
            }

            int TargetPlayerIndex = ListPlayer.IndexOf(SpellTargets.Target);
            if (TargetPlayerIndex < 0)
            {
                TargetPlayerIndex = ListPlayer.IndexOf(SpellTargets.SpellUser);
            }

            SorcererStreetBattleContext BattleContext = GlobalSorcererStreetBattleContext;
            SorcererStreetBattleContext PreviousBattleContext = new SorcererStreetBattleContext(BattleContext);
            SpellActivationContext PreviousSpell = SorcererStreetParams.GlobalSpellContext;
            Player PreviousPlayer = GlobalPlayerContext.ActivePlayer;
            int PreviousPlayerIndex = GlobalPlayerContext.ActivePlayerIndex;
            try
            {
                BattleContext.SetMapEffectTarget(this, TargetCreature, TargetPlayerIndex, SpellTargets.Terrain, TargetCreature, TargetPlayerIndex);
                BattleContext.Selection = SpellTargets;
                SorcererStreetParams.GlobalSpellContext = SpellTargets;
                GlobalPlayerContext.SetPlayer(TargetPlayerIndex, ListPlayer[TargetPlayerIndex]);

                foreach (BaseSkillRequirement Requirement in Spell.ListRequirement)
                {
                    if (!Requirement.CanActivatePassive())
                    {
                        return false;
                    }
                }
                return true;
            }
            finally
            {
                BattleContext.RestoreActivation(PreviousBattleContext);
                SorcererStreetParams.GlobalSpellContext = PreviousSpell;
                GlobalPlayerContext.SetPlayer(PreviousPlayerIndex, PreviousPlayer);
            }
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
                EndPlayerPhase();
                return;
            }
            bool EndTurn = ActiveSpellInvasion.EndsPlayerPhase;
            ActiveSpellInvasion = null;
            GlobalSorcererStreetBattleContext.Reset();
            if (EndTurn)
            {
                EndPlayerPhase();
            }
        }


        public ProjectEternity.Core.Rendering.EffectPlayer GetSpellVisual(SpellPresentation Definition)
        {
            string Path = System.IO.Path.GetFullPath(Definition.Visual);
            if (!SpellVisuals.TryGetValue(Path, out ProjectEternity.Core.Rendering.EffectPlayer Model))
            {
                Model = new ProjectEternity.Core.Rendering.EffectPlayer(GameScreen.GraphicsDevice, Content, Path, null, SagaSceneLighting.Default);
                if (!Model.IsEffectModel)
                {
                    Model.Dispose();
                    throw new InvalidDataException("Spell presentation requires a visual effect asset.");
                }
                SpellVisuals.Add(Path, Model);
            }
            return Model;
        }

        private void PreloadSpellVisuals(Player Owner)
        {
            if (IsServer || Content == null || GameScreen.GraphicsDevice == null)
            {
                return;
            }

            // Startup pads the player list with empty slots created by Player(null, Params).
            if (Owner.Inventory == null)
            {
                return;
            }

            if (Owner.ListCardInDeck == null || Owner.ListCardInHand == null)
            {
                throw new InvalidOperationException("Spell preloading requires an initialized deck and hand for an occupied player slot.");
            }

            foreach (SpellCard Spell in Owner.ListCardInDeck.Concat(Owner.ListCardInHand).OfType<SpellCard>())
            {
                foreach (SorcererStreetEffect Effect in Spell.ListSpell.SelectMany(Skill => Skill.ListEffect).OfType<SorcererStreetEffect>())
                {
                    Effect.PreloadContent();
                }

                if (Spell.Presentation != null)
                {
                    GetSpellVisual(Spell.Presentation.ResolveAssets());
                }
            }
        }

        public override void Unload()
        {
            foreach (ActionPanelCreatureReturnPresentation Presentation in ListActionMenuChoice.GetActionPanels().OfType<ActionPanelCreatureReturnPresentation>())
            {
                Presentation.Dispose();
            }

            ReleaseCreatureArrivalPresentation();
            GlobalSorcererStreetBattleContext.ClearAbilityAnimations();
            GlobalSorcererStreetBattleContext.SelfCreature?.Animation?.ActiveAnimation?.Unload();
            GlobalSorcererStreetBattleContext.OpponentCreature?.Animation?.ActiveAnimation?.Unload();
            GlobalSorcererStreetBattleContext.Background?.Dispose();
            GlobalSorcererStreetBattleContext.Background = null;
            foreach (ProjectEternity.Core.Rendering.EffectPlayer Model in SpellVisuals.Values)
            {
                Model.Dispose();
            }

            SpellVisuals.Clear();
            base.Unload();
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
            if (Terrain.PlayerOwner == null || Terrain.DefendingCreature == null)
            {
                return 1;
            }
            Area ActiveArea = GetTerrainArea(Terrain);
            if (ActiveArea == null)
            {
                byte LegacyChain;
                DicTeam[Terrain.PlayerOwner.TeamIndex].DicCreatureCountByElementType.TryGetValue(Terrain.TerrainTypeIndex, out LegacyChain);
                return Math.Max(1, (int)LegacyChain);
            }
            int ChainLevel = 0;
            foreach (TerrainSorcererStreet Other in ActiveArea.ListTerrainInArea)
            {
                if (Other.DefendingCreature != null && Other.PlayerOwner != null && Other.PlayerOwner.TeamIndex == Terrain.PlayerOwner.TeamIndex && Other.TerrainTypeIndex == Terrain.TerrainTypeIndex)
                {
                    ChainLevel++;
                }
            }
            return ChainLevel;
        }

        public int? GetTerritoryAbilityCost(Player Owner, TerrainSorcererStreet Terrain)
        {
            if (Owner == null || !ListPlayer.Contains(Owner) || Terrain == null || Terrain.DefendingCreature == null || Terrain.DefendingCreature.TerritoryAbility == null)
            {
                return null;
            }
            return Terrain.DefendingCreature.TerritoryAbility.ActivationCost;
        }

        public bool CanUseTerritoryAbility(Player Owner, TerrainSorcererStreet Terrain)
        {
            int Cost;
            return CanUseTerritoryAbility(Owner, Terrain, out Cost);
        }

        internal bool CanUseTerritoryAbility(Player Owner, TerrainSorcererStreet Terrain, out int Cost)
        {
            Cost = -1;
            if (Owner == null || !ListPlayer.Contains(Owner) || Terrain == null || Terrain.PlayerOwner != Owner || Terrain.DefendingCreature == null || !Owner.ListSummonedCreature.Contains(Terrain)
                || !ListSummonedCreature.Contains(Terrain) || !GlobalSorcererStreetBattleContext.CanCreatureUseEffect(Terrain.DefendingCreature,
                SorcererStreetBattleContext.EffectActivationPhases.Enchant) || GetGlobalCreatureAbilities().DisableTerritoryAbilities)
            {
                return false;
            }

            int? AbilityCost = GetTerritoryAbilityCost(Owner, Terrain);
            if (!AbilityCost.HasValue)
            {
                return false;
            }
            Cost = AbilityCost.Value;
            return Cost >= 0 && Owner.Gold >= Cost;
        }

        public IReadOnlyList<TerrainSorcererStreet> GetTerritoryCreatureDestinations(Player Owner, TerrainSorcererStreet Source)
        {
            if (!CanMoveTerritoryCreature(Owner, Source))
            {
                return Array.Empty<TerrainSorcererStreet>();
            }

            CardAbilities Abilities = Source.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            List<TerrainSorcererStreet> ListMovementDestination = new List<TerrainSorcererStreet>();
            AddAdjacentTerritoryDestinations(Source, ListMovementDestination);
            AddFreeTravelDestinations(Source, Abilities, ListMovementDestination);

            bool CanInvade = !IsOnlineClient && OnlineServer == null;
            List<TerrainSorcererStreet> ListDestination = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet Land in ListMovementDestination)
            {
                if (IsLegalTerritoryDestination(Owner, Source, Land, CanInvade))
                {
                    ListDestination.Add(Land);
                }
            }
            return ListDestination;
        }

        private bool CanMoveTerritoryCreature(Player Owner, TerrainSorcererStreet Source)
        {
            if (Owner == null || Source == null || Source.DefendingCreature == null || Source.PlayerOwner != Owner)
            {
                return false;
            }
            if (!Owner.ListSummonedCreature.Contains(Source) || !ListSummonedCreature.Contains(Source))
            {
                return false;
            }
            CardAbilities Abilities = Source.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            if (Abilities.IsDefensive)
            {
                return false;
            }
            if (Source.DefendingCreature.IsParalyzed(SorcererStreetBattleContext.EffectActivationPhases.Enchant))
            {
                return false;
            }
            if (GetGlobalCreatureAbilities().DisableMoveAndExchange)
            {
                return false;
            }
            return true;
        }

        private void AddAdjacentTerritoryDestinations(TerrainSorcererStreet Source, List<TerrainSorcererStreet> ListDestination)
        {
            Dictionary<float, TerrainSorcererStreet> DicNeighbor = ActionPanelMovementPhase.GetNextTerrains(this, Source.WorldPosition, DirectionNone, false);
            foreach (TerrainSorcererStreet Land in DicNeighbor.Values)
            {
                if (!ListDestination.Contains(Land))
                {
                    ListDestination.Add(Land);
                }
            }
        }

        private void AddFreeTravelDestinations(TerrainSorcererStreet Source, CardAbilities Abilities, List<TerrainSorcererStreet> ListDestination)
        {
            if (!Abilities.FreeTravel && Abilities.ListFreeTravelTerrainType.Count == 0)
            {
                return;
            }
            Area ActiveArea = GetTerrainArea(Source);
            if (ActiveArea == null)
            {
                return;
            }
            foreach (TerrainSorcererStreet Land in ActiveArea.ListTerrainInArea)
            {
                if (Land.DefendingCreature != null || Land.PlayerOwner != null)
                {
                    continue;
                }
                string TerrainType = TerrainHolder.ListTerrainType[Land.TerrainTypeIndex];
                if (!Abilities.FreeTravel && !Abilities.ListFreeTravelTerrainType.Contains(TerrainType))
                {
                    continue;
                }
                if (!ListDestination.Contains(Land))
                {
                    ListDestination.Add(Land);
                }
            }
        }

        private bool IsLegalTerritoryDestination(Player Owner, TerrainSorcererStreet Source, TerrainSorcererStreet Land, bool CanInvade)
        {
            if (Land == Source || !(Land is ElementalTerrain))
            {
                return false;
            }
            if (Land.DefendingCreature == null)
            {
                return true;
            }
            return CanInvade && Land.CanBeInvadedBy(Owner);
        }

        public void MoveTerritoryCreature(Player Owner, TerrainSorcererStreet Source, TerrainSorcererStreet Destination)
        {
            if (Owner == null || Source == null || Destination == null || Source.DefendingCreature == null || Source.PlayerOwner != Owner || !Owner.ListSummonedCreature.Contains(Source)
                || !ListSummonedCreature.Contains(Source))
            {
                throw new InvalidOperationException("Moving a creature requires its occupied source territory and owner.");
            }

            CreatureCard Creature = Source.DefendingCreature;

            if (Destination.DefendingCreature != null)
            {
                ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellInvasion(this, new SpellInvasion(Owner, Creature, Source, Destination, true)));
            }
            else
            {
                RemoveSummonedCreature(Source);
                PlaceSpellCreature(Destination, Owner, Creature);
                EnchantHelper.OnCreatureMoved(this, Source, Destination);
            }
        }
    }
}
