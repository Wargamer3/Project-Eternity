using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Graphics;
using static ProjectEternity.Core.Characters.Character;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class StatsToAsign
    {
        public int PointsRemaning;//Used if Free Boosts
        public PlayerCharacter.CharacterStats[] ArrayStatToChoose;
        public List<PlayerCharacter.CharacterStats> ListStatChoosen;
    }

    public partial class PlayerCharacter : Object3D
    {
        public enum CharacterStats { STR, DEX, CON, INT, WIS, CHA, Free }
        public enum CharacterSexes { Male, Female }

        public enum SurfaceType { Normal, Ice, Mud }

        private Dictionary<string, List<AIBehavior>> DicBehaviorsByGoal;
        private Dictionary<string, object> DicObjectiveByName;

        public Dictionary<string, int> DicGoalByPriority;
        public List<string> ListAvailableGoal;

        public string PrimaryGoal;//Fallback in case actions get interrupted
        public ActionPanelHolderLifeSim ListActionMenuChoice;
        public List<AutomatedAction> ListCurrentAIObjectiveStep;

        public bool CanChangeAIPrimaryGoal;
        public bool AIControlled;
        public bool HiddenFromBattle;
        private double AITimer;

        public List<AIObjective> ListAIObjective;
        public List<Personality> ListPersonality;
        public List<AIBehavior> ListGrantedAutonomousBehaviors;
        public CharacterBelief Belief;
        public bool CopyLinksFromWorld;
        public float PerceptionRadius;
        public bool PassageAttemptFailed;
        public bool TurnBased;
        public int ActionPointsRemaining;
        public bool HasAffordableWindow;
        public double AffordableSeconds;

        public const double IdleRetrySeconds = 60;
        public const int ShortTermUrgencyMargin = 10;
        public const int HighPrecisionUrgencyMargin = 20;
        public const int CriticalHunger = 80;
        public const int CriticalSleep = 80;
        public const int CriticalHygiene = 80;
        public const int CriticalSocial = 80;
        public const int CriticalComfort = 80;
        public const int CriticalFun = 80;
        public const int CriticalBladder = 80;

        private Dictionary<string, AIBehavior> DicActionByKey;

        #region Stats

        public string RelativePath;
        public string Name;
        public string Description;

        public string SpritPortraitPath;
        public Texture2D SpriteUnit;

        public string SpriteMapPath;
        public Texture2D SpriteMap;
        public UnitMap3D Unit3DSprite;
        public string Model3DPath;
        public AnimatedModel Unit3DModel;
        public LifeSimModel BodyModel;
        public BodySprings BodySprings;
        public float BodyScale = 1f;

        public CharacterCapability[] ArrayCapability;
        public string[] ArrayCapabilityPath;
        public string AIProfilePath;
        public CharacterAIProfile AIProfile;
        public BaseAutomaticSkill[] ArrayPassiveSkill;
        public BaseAutomaticSkill[] ArrayRelationshipBonus;
        public SkillLevels[] ArrayPilotSkillLevels;
        public string Tags;
        public TagSystem TeamTags;
        public EffectHolder Effects;

        public CharacterAncestry Ancestry;
        public CharacterBackground Background;
        public CharacterClass Class;
        public CharacterDeity Deity;
        public CharacterHeritage Heritage;
        public Armor WornArmor;
        public int Age;
        public CharacterSexes CharacterSex;
        public List<Language> ListLanguage;

        public string ID;
        public bool IsInCombat;
        public bool InPractice;
        public string CurrentGoal;
        public string NextGoal;//Wait until Current Goal ends
        public int Level;
        public long Exp;
        public int CurrentHP;
        public int MaxHP;
        public int BonusHP;
        public int Mana;
        public int Money;
        public int Hunger;
        public int Hygiene;
        public int Sleep;
        public int Social;
        public int Comfort;
        public int Bladder;
        public int Fun;
        double HungerRemainder;
        double HygieneRemainder;
        double SleepRemainder;
        double SocialRemainder;
        double ComfortRemainder;
        double FunRemainder;
        double BladderRemainder;
        public int Intelligence;//used for AI

        public int AC;
        public int DC;
        public string DCType;
        public int STR;
        public int CON;
        public int DEX;
        public int INT;
        public int WIS;
        public int CHA;
        public Dictionary<string, ProficiencyLink> DicProficiencyLevelByName;
        public Dictionary<string, int> DicExtraStatByName;
        public Dictionary<string, CharacterSkill> DicSkillByName;

        #endregion

        public Dictionary<string, QuoteSet> DicAttackQuoteSet;

        public QuoteSet[] ArrayBaseQuoteSet;

        public List<string> ListQuoteSetVersusName;

        private InventoryContainer RootInventoryContainer;
        private KnowledgeContainer RootKnowledgeContainer;
        public ActionLogHolder Logs;

        public LifeSimCharacterParams SharedMapContex;//Context unique to each player

        public Vector3 MovementSpeed = Vector3.Zero;
        public Vector3 ExternalSpeed = Vector3.Zero;//Wind, etc

        public float BaseMoveSpeed = 30f;
        public float MovePace = 1f;
        public bool IgnoreTownSolids;
        public bool DungeonPose;
        public float SwimPace = 1f;
        public float WetLine;
        public float WetAmount;
        public bool WasInWater;
        public readonly SwimMotion Swimming;
        public readonly SeatMotion Seating;
        public readonly BedMotion BedRest;
        public readonly PickupMotion Pickup;
        public readonly SneakMotion Sneak;
        public readonly GroundLocomotion Locomotion;
        public readonly GroundTurnMotion Turning;
        public readonly WallBraceMotion WallBrace;
        public readonly JumpMotion Jumping;
        public readonly WeaponLocomotion OneHandedMovement;
        public readonly ArmedTraversal TraversalEquipment;
        public readonly WeaponLocomotion ShieldMovement;
        public readonly WeaponLocomotion TwoHandedMovement;
        public ItemHandover Handover;
        public float WallRunPace = 1f;
        public TraversalCapabilities Body;
        public ParkourMotion Parkour;
        public Pose CurrentPose;
        public NoisePrint Noise;
        public SurfaceType CurrentSurface = SurfaceType.Normal;

        public Camera3D Camera;

        public Color Color;
        public bool AIPrimaryGoalReached => ListAIObjective.Count == 0 && ListCurrentAIObjectiveStep.Count == 0;

        public int HungerBehaviorThreshold => NeedThreshold(CriticalHunger, ActivePersonality => ActivePersonality.HungerThresholdAdjustment);
        public int HygieneBehaviorThreshold => NeedThreshold(CriticalHygiene, ActivePersonality => ActivePersonality.HygieneThresholdAdjustment);
        public int SleepBehaviorThreshold => NeedThreshold(CriticalSleep, ActivePersonality => ActivePersonality.SleepThresholdAdjustment);
        public int SocialBehaviorThreshold => NeedThreshold(CriticalSocial, ActivePersonality => ActivePersonality.SocialThresholdAdjustment);
        public int ComfortBehaviorThreshold => NeedThreshold(CriticalComfort, ActivePersonality => ActivePersonality.ComfortThresholdAdjustment);
        public int FunBehaviorThreshold => NeedThreshold(CriticalFun, ActivePersonality => ActivePersonality.FunThresholdAdjustment);
        public int BladderBehaviorThreshold => NeedThreshold(CriticalBladder, ActivePersonality => ActivePersonality.BladderThresholdAdjustment);

        public List<Weapon> ListWeapon { get; internal set; }

        public int Happiness => Motives.Happiness(this);
        public bool HandingItem
        {
            get
            {
                return Handover != null && Handover.Active;
            }
        }

        public PlayerCharacter(NavMapGameManager MapManager, MapInfo CurrentMapInfo, Vector3 WorldPosition)
        {
            DicRelationshipByCharacter = new Dictionary<PlayerCharacter, CharacterRelationship>();
            ListNearStructure = new List<Structure>();
            ListNearPieces = new List<PieceGroup>();
            ArrayBaseQuoteSet = new QuoteSet[6];
            Swimming = new SwimMotion();
            Seating = new SeatMotion();
            BedRest = new BedMotion();
            Pickup = new PickupMotion();
            Sneak = new SneakMotion();
            Locomotion = new GroundLocomotion();
            Turning = new GroundTurnMotion();
            WallBrace = new WallBraceMotion();
            Jumping = new JumpMotion();
            OneHandedMovement = new WeaponLocomotion(Weapon.HandTypes.OneHand, "One Handed ", CarryArms.Right);
            TraversalEquipment = new ArmedTraversal();
            ShieldMovement = new WeaponLocomotion(Weapon.HandTypes.OneHand, "Shield ", CarryArms.Left);
            TwoHandedMovement = new WeaponLocomotion(Weapon.HandTypes.TwoHands, "Two Handed ", CarryArms.Both);
            Conditions = new List<ActiveCondition>();
            Defenses = new List<TypedDefense>();
            Slots = new int[11];
            CombatSpellLoadout = new List<SpellCard>();
            Feats = new List<Trait>();
            Persistent = new List<DamagePacket>();
            BreakPackets = new List<DamagePacket>();
            Life = new LifeSheet();
            RoadStructures = new List<Structure>();
            RoadGroups = new List<PieceGroup>();
            SharedMapContex = new LifeSimCharacterParams(this, MapManager, CurrentMapInfo);
            SetPosition(WorldPosition);

            DicBehaviorsByGoal = new Dictionary<string, List<AIBehavior>>();
            DicObjectiveByName = new Dictionary<string, object>();
            DicExtraStatByName = new Dictionary<string, int>();
            ListCurrentAIObjectiveStep = new List<AutomatedAction>();
            ListAIObjective = new List<AIObjective>();
            ListPersonality = new List<Personality>();
            ListGrantedAutonomousBehaviors = new List<AIBehavior>();
            Belief = new CharacterBelief();
            PerceptionRadius = 64;
            Body = new TraversalCapabilities();
            Body.CanSwim = true;
            CurrentPose = Pose.Stand;
            ListActionMenuChoice = new ActionPanelHolderLifeSim(MapManager);
            DicProficiencyLevelByName = new Dictionary<string, ProficiencyLink>();

            ArrayRelationshipBonus = new BaseAutomaticSkill[0];

            RootInventoryContainer = new InventoryContainer("Root");
            RootKnowledgeContainer = new KnowledgeContainer("Root");
            Logs = new ActionLogHolder();

            Ancestry = new CharacterAncestry();
            Background = new CharacterBackground();
            Class = new CharacterClass();
            Deity = new CharacterDeity();
            AIProfilePath = string.Empty;
            AIProfile = null;
        }

        public PlayerCharacter(string CharacterPath, ContentManager Content, NavMapGameManager MapManager = null, MapInfo CurrentMapInfo = null)
        {
            DicRelationshipByCharacter = new Dictionary<PlayerCharacter, CharacterRelationship>();
            ListNearStructure = new List<Structure>();
            ListNearPieces = new List<PieceGroup>();
            ArrayBaseQuoteSet = new QuoteSet[6];
            Swimming = new SwimMotion();
            Seating = new SeatMotion();
            BedRest = new BedMotion();
            Pickup = new PickupMotion();
            Sneak = new SneakMotion();
            Locomotion = new GroundLocomotion();
            Turning = new GroundTurnMotion();
            WallBrace = new WallBraceMotion();
            Jumping = new JumpMotion();
            OneHandedMovement = new WeaponLocomotion(Weapon.HandTypes.OneHand, "One Handed ", CarryArms.Right);
            TraversalEquipment = new ArmedTraversal();
            ShieldMovement = new WeaponLocomotion(Weapon.HandTypes.OneHand, "Shield ", CarryArms.Left);
            TwoHandedMovement = new WeaponLocomotion(Weapon.HandTypes.TwoHands, "Two Handed ", CarryArms.Both);
            Conditions = new List<ActiveCondition>();
            Defenses = new List<TypedDefense>();
            Slots = new int[11];
            CombatSpellLoadout = new List<SpellCard>();
            Feats = new List<Trait>();
            Persistent = new List<DamagePacket>();
            BreakPackets = new List<DamagePacket>();
            Life = new LifeSheet();
            RoadStructures = new List<Structure>();
            RoadGroups = new List<PieceGroup>();
            RelativePath = CharacterPath;
            SharedMapContex = new LifeSimCharacterParams(this, MapManager, CurrentMapInfo);
        
            DicBehaviorsByGoal = new Dictionary<string, List<AIBehavior>>();
            DicObjectiveByName = new Dictionary<string, object>();
            DicExtraStatByName = new Dictionary<string, int>();
            ListCurrentAIObjectiveStep = new List<AutomatedAction>();
            ListAIObjective = new List<AIObjective>();
            ListPersonality = new List<Personality>();
            ListGrantedAutonomousBehaviors = new List<AIBehavior>();
            Belief = new CharacterBelief();
            PerceptionRadius = 64;
            Body = new TraversalCapabilities();
            Body.CanSwim = true;
            CurrentPose = Pose.Stand;
            ListActionMenuChoice = new ActionPanelHolderLifeSim(MapManager);
            DicProficiencyLevelByName = new Dictionary<string, ProficiencyLink>();
        
            ArrayRelationshipBonus = new BaseAutomaticSkill[0];
        
            RootInventoryContainer = new InventoryContainer("Root");
            RootKnowledgeContainer = new KnowledgeContainer("Root");
            Logs = new ActionLogHolder();
        
            string CharacterFilePath = Path.Combine("Content", "Life Sim", "Characters", CharacterPath + ".pec");
            CombatFactionId = CombatRelations.LoadCharacterFactionId(CharacterFilePath);
            CombatSpellLoadout = SpellLoadout.Load(CharacterFilePath);
            StartingCombatLoadout = CharacterCombatLoadout.Load(CharacterFilePath);
            FileStream FS = new FileStream(CharacterFilePath, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
        
            Name = BR.ReadString();
            Description = BR.ReadString();
            ID = string.Empty;
        
            SpritPortraitPath = BR.ReadString();
            SpriteMapPath = BR.ReadString();
            Model3DPath = BR.ReadString();
            Tags = BR.ReadString();
        
            string AncestryPath = BR.ReadString();
            string BackgroundPath = BR.ReadString();
            string ClassPath = BR.ReadString();
            string DeityPath = BR.ReadString();
        
            if (string.IsNullOrEmpty(AncestryPath))
            {
                Ancestry = new CharacterAncestry();
            }
            else
            {
                Ancestry = new CharacterAncestry(AncestryPath, Content);
            }
        
            if (string.IsNullOrEmpty(BackgroundPath))
            {
                Background = new CharacterBackground();
            }
            else
            {
                Background = new CharacterBackground(BackgroundPath);
            }
        
            if (string.IsNullOrEmpty(ClassPath))
            {
                Class = new CharacterClass();
            }
            else
            {
                Class = new CharacterClass(ClassPath, Content);
            }
        
            if (string.IsNullOrEmpty(DeityPath))
            {
                Deity = new CharacterDeity();
            }
            else
            {
                Deity = new CharacterDeity(DeityPath, Content);
            }
        
        
            Age = BR.ReadByte();
            CharacterSex = (CharacterSexes)BR.ReadByte();
        
            byte ListLanguageCount = BR.ReadByte();
            ListLanguage = new List<Language>(ListLanguageCount);
            for (int L = 0; L < ListLanguageCount; ++L)
            {
                ListLanguage.Add(new Language(BR.ReadString()));
            }
        
        
            byte CapabilityCount = BR.ReadByte();
            ArrayCapability = new CharacterCapability[CapabilityCount];
            ArrayCapabilityPath = new string[CapabilityCount];
        
            for (int S = 0; S < CapabilityCount; ++S)
            {
                string CapabilityName = BR.ReadString();
                ArrayCapabilityPath[S] = CapabilityName;
                ArrayCapability[S] = new CharacterCapability(CapabilityName, Content);
            }
        
        
            AIProfilePath = BR.ReadString();
            if (string.IsNullOrEmpty(AIProfilePath))
            {
                AIProfile = null;
            }
            else
            {
                AIProfile = new CharacterAIProfile(AIProfilePath);
            }
            if (AIProfile != null)
            {
                AIProfile.LoadBehaviorSets();
            }
        
            byte SkillListCount = BR.ReadByte();
            ArrayPassiveSkill = new BaseAutomaticSkill[SkillListCount];
            ArrayPilotSkillLevels = new SkillLevels[SkillListCount];
        
            for (int S = 0; S < SkillListCount; ++S)
            {
                string RelativePath = BR.ReadString();
            }
        
        
            Int32 RelationshipBonusCount = BR.ReadInt32();
            ArrayRelationshipBonus = new BaseAutomaticSkill[RelationshipBonusCount];
        
            for (int S = 0; S < RelationshipBonusCount; ++S)
            {
                string RelationshipBonusName = BR.ReadString();
            }
        
            /*
            int ListQuoteSetVersusNameCount = BR.ReadInt32();
            int ListMapQuoteCount = BR.ReadInt32();
            int ListBaseCount = BR.ReadInt32();
            */
            FS.Close();
            BR.Close();
        
            if (Content != null)
            {
                string FinalSpriteMapPath = "\\Map Sprites\\" + CharacterPath;
                if (!string.IsNullOrEmpty(SpriteMapPath))
                {
                    FinalSpriteMapPath = "\\Map Sprites\\" + SpriteMapPath;
                }
        
        
                string FinalSpriteUnitPath = "\\Unit Sprites\\" + CharacterPath;
                if (!string.IsNullOrEmpty(SpritPortraitPath))
                {
                    FinalSpriteUnitPath = "\\Unit Sprites\\" + SpritPortraitPath;
                }
        
        
                string UnitDirectory = Path.GetDirectoryName("Content/Life Sim/Characters/");
                string XNADirectory = UnitDirectory.Substring(8);
        
                if (File.Exists(UnitDirectory + FinalSpriteMapPath + ".xnb"))
                {
                    SpriteMap = Content.Load<Texture2D>(XNADirectory + FinalSpriteMapPath);
                }
                else
                {
                    SpriteMap = Content.Load<Texture2D>("Life Sim/Characters/Default");
                }
        
        
                if (File.Exists(UnitDirectory + FinalSpriteUnitPath + ".xnb"))
                {
                    SpriteUnit = Content.Load<Texture2D>(XNADirectory + FinalSpriteUnitPath);
                }
                else
                {
                    SpriteUnit = Content.Load<Texture2D>("Life Sim/Characters/Default");
                }
        
        
                if (GameScreen.GraphicsDevice != null)
                {
                    WearSelectedBodyModel(GameScreen.GraphicsDevice);
                    RotationMatrix = Matrix.CreateFromAxisAngle(Vector3.UnitY, 0);
                }
            }
        
        
            BR.Close();
            FS.Close();
        }

        int NeedThreshold(int BaseThreshold, Func<Personality, int> Adjustment)
        {
            long Threshold = BaseThreshold;
            foreach (Personality ActivePersonality in ListPersonality)
            {
                Threshold += Adjustment(ActivePersonality);
            }

            return (int)Math.Clamp(Threshold, 0L, 100L);
        }

        public void Init()
        {
            RotationMatrix = Matrix.CreateFromAxisAngle(Vector3.UnitY, 0f);

            Ancestry.Init(SharedMapContex);
            Background.Init(SharedMapContex);
            Class.Init(SharedMapContex);
            Deity.Init(SharedMapContex);

            RootInventoryContainer.Init(SharedMapContex);

            if (ArrayCapability == null)
            {
                ArrayCapability = new CharacterCapability[0];
            }

            foreach (CharacterCapability ActiveCapability in ArrayCapability)
            {
                ActiveCapability.Init(SharedMapContex);
            }

            if (Level < 1 && StartingCombatLoadout != null && StartingCombatLoadout.Level > 0)
            {
                Level = StartingCombatLoadout.Level;
            }

            PrintedArmor = false;
            UpdateStats();
            if (StartingCombatLoadout != null && !StartingCombatLoadoutApplied)
            {
                StartingCombatLoadout.Apply(this);
                StartingCombatLoadoutApplied = true;
            }
            if (CurrentHP == 0 && MaxHP > 0)
            {
                CurrentHP = MaxHP;
            }

            InitAI();
        }

        public void UpdateStats()
        {
            if (DicProficiencyLevelByName == null)
            {
                DicProficiencyLevelByName = new Dictionary<string, ProficiencyLink>();
            }

            DicProficiencyLevelByName.Clear();
            STR = 0;
            DEX = 0;
            CON = 0;
            INT = 0;
            WIS = 0;
            CHA = 0;

            foreach (StatsToAsign ActiveStatBoost in Ancestry.ListStatBoosts)
            {
                foreach (CharacterStats ActiveStat in ActiveStatBoost.ArrayStatToChoose)
                {
                    switch (ActiveStat)
                    {
                        case CharacterStats.STR:
                            ++STR;
                            break;

                        case CharacterStats.DEX:
                            ++DEX;
                            break;

                        case CharacterStats.CON:
                            ++CON;
                            break;

                        case CharacterStats.INT:
                            ++INT;
                            break;

                        case CharacterStats.WIS:
                            ++WIS;
                            break;

                        case CharacterStats.CHA:
                            ++CHA;
                            break;
                    }
                }
            }

            foreach (StatsToAsign ActiveStatBoost in Background.ListStatBoosts)
            {
                foreach (CharacterStats ActiveStat in ActiveStatBoost.ArrayStatToChoose)
                {
                    switch (ActiveStat)
                    {
                        case CharacterStats.STR:
                            ++STR;
                            break;

                        case CharacterStats.DEX:
                            ++DEX;
                            break;

                        case CharacterStats.CON:
                            ++CON;
                            break;

                        case CharacterStats.INT:
                            ++INT;
                            break;

                        case CharacterStats.WIS:
                            ++WIS;
                            break;

                        case CharacterStats.CHA:
                            ++CHA;
                            break;
                    }
                }
            }

            foreach (StatsToAsign ActiveStatBoost in Class.ListStatBoosts)
            {
                foreach (CharacterStats ActiveStat in ActiveStatBoost.ArrayStatToChoose)
                {
                    switch (ActiveStat)
                    {
                        case CharacterStats.STR:
                            ++STR;
                            break;

                        case CharacterStats.DEX:
                            ++DEX;
                            break;

                        case CharacterStats.CON:
                            ++CON;
                            break;

                        case CharacterStats.INT:
                            ++INT;
                            break;

                        case CharacterStats.WIS:
                            ++WIS;
                            break;

                        case CharacterStats.CHA:
                            ++CHA;
                            break;
                    }
                }
            }

            int AncestryHP;
            if (Ancestry == null)
            {
                AncestryHP = 0;
            }
            else
            {
                AncestryHP = Ancestry.BaseHP;
            }
            int ClassHP;
            if (Class == null)
            {
                ClassHP = 0;
            }
            else
            {
                ClassHP = Class.BaseHP;
            }
            MaxHP = PracticeMath.LevelHitPoints(AncestryHP, ClassHP, CON, Level);

            foreach (KeyValuePair<string, ProficiencyLink> ActiveProficiency in Ancestry.DicProficiencyLevelByName)
            {
                DicProficiencyLevelByName.Add(ActiveProficiency.Key, ActiveProficiency.Value);
            }

            foreach (KeyValuePair<string, ProficiencyLink> ActiveProficiency in Background.DicProficiencyLevelByName)
            {
                DicProficiencyLevelByName.Add(ActiveProficiency.Key, ActiveProficiency.Value);
            }

            foreach (KeyValuePair<string, ProficiencyLink> ActiveProficiency in Class.DicProficiencyLevelByName)
            {
                DicProficiencyLevelByName.Add(ActiveProficiency.Key, ActiveProficiency.Value);
            }

            foreach (ProficiencyLink ActiveProficiency in DicProficiencyLevelByName.Values)
            {
                ActiveProficiency.ComputeStatBonuses(this);
            }
            if (StartingCombatLoadout != null)
            {
                StartingCombatLoadout.RefreshCasting(this);
            }
            WriteCombatScores();
        }

        public int GetInitiative(string ProficiencyType)
        {
            int FinalInitiative = 0;

            ProficiencyLink FoundProficiency;
            if (DicProficiencyLevelByName.TryGetValue(ProficiencyType, out FoundProficiency))
            {
                FinalInitiative = FoundProficiency.GetValue();
            }

            return FinalInitiative;
        }

        public void Update(GameTime gameTime)
        {
            if (DungeonMind != null)
            {
                return;
            }
        
            SleepingSeconds = 0d;
            if (gameTime != null)
            {
                BedRest.Advance(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Pickup.Advance(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                if (HandingItem)
                {
                    Handover.Advance(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                }
            }
        
            if (gameTime != null)
            {
                AdvanceMealRecovery(RecoveryHours(gameTime.ElapsedGameTime.TotalSeconds));
            }
        
            UpdateLife(gameTime);
            if (gameTime != null)
            {
                double Seconds = gameTime.ElapsedGameTime.TotalSeconds;
                AdvanceHealthRecovery(RecoveryHours(System.Math.Max(0d, Seconds - SleepingSeconds)), false);
            }
        }

        void UpdateLife(GameTime gameTime)
        {
            if (gameTime != null)
            {
                DungeonCombat.Tick(this, gameTime.ElapsedGameTime.TotalSeconds);
            }

            if (CurrentHP <= 0 && (MaxHP > 0 || Dying || KnockedOut))
            {
                ReleaseFurnitureReservations();
                EnterIncapacitated();
                return;
            }

            if (Life.Away.Busy)
            {
                ReleaseFurnitureReservations();
                return;
            }

            if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().Update(gameTime);
                return;
            }

            UpdatePerception(gameTime);

            if (HandingItem)
            {
                AdvanceNeeds(gameTime);
                return;
            }

            if (IsInCombat && TurnBased)
            {
                return;
            }

            WatchCommittedPlan(gameTime);
            DoorYield.Consider(this);
            AdvanceNeeds(gameTime);

            AIObjective Top = TopObjective();
            if (!AIControlled && (Top == null || !Top.IsPlayerOrder))
            {
                return;
            }
            if (!RespectFurniturePrivacy(Top, gameTime))
            {
                return;
            }

            if (Top != null && Top.ListRemainingStep.Count > 0)
            {
                if (Pickup.Active && !Pickup.Owns(Top.ListRemainingStep[0]))
                {
                    return;
                }
                if (BedRest.Active && BedRest.Waking && !BedRest.Owns(Top.ListRemainingStep[0]))
                {
                    return;
                }
                if (!PrepareFurniturePlan(Top, gameTime))
                {
                    return;
                }

                AdvanceObjectiveSteps(Top, gameTime);
            }
            else if (Top != null)
            {
                if (Top.IsStandingOrder && ListAIObjective.Count == 1)
                {
                    RefillStandingOrder(Top);
                }
                else
                {
                    PopTopObjective();
                }
            }

            if (AIControlled && ListAIObjective.Count == 0)
            {
                TryPickIdleGoal(gameTime);
            }

            Top = TopObjective();
            if (!DungeonPose && (Top == null || !IsLocomoting(Top.ListRemainingStep)))
            {
                string Clip = "Idle";
                if (Top != null && Top.ListRemainingStep.Count > 0)
                {
                    string Held = Top.ListRemainingStep[0].RestingClip();
                    if (Held != null)
                    {
                        Clip = Held;
                    }
                }

                if (Clip == "Idle" && (OnBike || CurrentPose == Pose.Sit))
                {
                    Clip = "Sitting Idle";
                }

                PlayClip(Clip);
                if (BodyModel != null)
                {
                    BodyModel.IsLooping = true;
                }
            }
        }

    }

}
