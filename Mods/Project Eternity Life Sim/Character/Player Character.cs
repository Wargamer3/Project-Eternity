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
        // An attribute flaw, such as an elf's Constitution: the attribute is lowered instead of boosted.
        public bool IsFlaw;
        // The modifier is raised by a whole 1 after every boost, even above +4, and is then at least the lowest one.
        public bool IsIncrease;
        public int LowestIncreasedModifier;
    }

    [FirstUpdateMethods(nameof(Update), nameof(UpdateLife))]
    public class PlayerCharacter : Object3D
    {
        public enum CharacterStats { STR, DEX, CON, INT, WIS, CHA, Free }
        public enum CharacterSexes { Male, Female }

        public enum SurfaceType { Normal, Ice, Mud }

        private sealed class LevelUpProficiency
        {
            public readonly ProficiencyLink Original;
            public ProficiencyLink Applied;

            public LevelUpProficiency(ProficiencyLink Original)
            {
                this.Original = Original;
            }
        }
        public ActionPanelHolderLifeSim ListActionMenuChoice;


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

        public CharacterCapability[] ArrayCapability;
        public string[] ArrayCapabilityPath;
        public BaseAutomaticSkill[] ArrayPassiveSkill;
        public BaseAutomaticSkill[] ArrayRelationshipBonus;
        public SkillLevels[] ArrayPilotSkillLevels;
        public string Tags;
        public TagSystem TeamTags;
        public EffectHolder Effects;

        public CharacterAncestry Ancestry;
        public CharacterBackground Background;
        public CharacterClass Class;
        // The arena class the character wears in an Outpost match, or null outside one.
        public ArenaClass Costume;
        public CharacterStats KeyAttribute { get; private set; } = CharacterStats.Free;
        public CharacterDeity Deity;
        public CharacterHeritage Heritage;
        // The heritages its feats give it besides its own.
        private readonly List<CharacterHeritage> ListGrantedHeritage;
        public int Age;
        public CharacterSexes CharacterSex;
        public List<Language> ListLanguage;
        // Those its feats let it learn, by path under Life Sim/Languages.
        public readonly List<string> ListLearnedLanguagePath;

        public string ID;
        public int Level;
        public long Exp;
        // What it lives and acts on: its own Hit Points, or those of the master it lives by.
        public CharacterVitality Vitality { get; private set; }
        public int CurrentHP
        {
            get
            {
                return Vitality.CurrentHP;
            }

            set
            {
                Vitality.CurrentHP = value;
            }
        }

        public int MaxHP
        {
            get
            {
                return Vitality.MaxHP;
            }

            set
            {
                Vitality.MaxHP = value;
            }
        }

        public int BonusHP;
        public int Mana;
        public int Hunger;
        public int Hygiene;
        public int Sleep;
        public int Social;
        public int Comfort;
        public int Bladder;
        public int Fun;
        public int STR;
        public int CON;
        public int DEX;
        public int INT;
        public int WIS;
        public int CHA;
        public Dictionary<string, ProficiencyLink> DicProficiencyLevelByName;
        private readonly Dictionary<string, int> DicProficiencyItemBonus;
        // The bonuses of its level under the rules of the world, which add to those of its items.
        public readonly AutomaticBonuses AutomaticBonuses;
        // What this character alone gains as it levels up, outside of its class and its feat slots, as the traits that make a hero unique.
        public readonly List<LevelGain> ListLevelGain;
        private readonly Dictionary<string, string> DicLevelUpSelection;
        private readonly Dictionary<string, LevelUpProficiency> DicLevelUpProficiency;
        // The feats the character has taken. Its level-up choices give them, so reading the traits from nothing gives them again.
        public readonly List<Feat> ListFeat;
        private readonly List<Trait> ListGrantedLevelUpTrait;
        // The traits whose feats its feat slots offer though it doesn't have them.
        private readonly List<FeatSlotTrait> ListFeatSlotTrait;
        private readonly List<LevelUpChoice> ListLevelUpChoice;
        private readonly List<string> ListAppliedLevelUpChoiceName;
        // An update checks what the character chose. It lists what a feat or a spell choice could be only for that choice or for every choice, when something asks for it:
        // each is among thousands.
        private string ListedLevelUpChoiceName = string.Empty;
        private bool ListsEveryLevelUpChoice;
        private bool AreLevelUpOptionsListed;
        private readonly List<CharacterCapability> ListTraitCapability;
        private readonly List<StatsToAsign> ListTraitStatBoost;
        // Attributes that received one boost at +4 or more: the next boost to the same attribute raises it.
        private readonly List<CharacterStats> ListPartialBoostAttribute;
        private readonly Dictionary<string, ProficiencyLink> DicTraitProficiencyByName;
        // Per reading of the unlockables: how many rules train each proficiency, and how many of them give way to a skill of the
        // character's choice when the proficiency is already trained by another source.
        private readonly Dictionary<string, int> DicTrainingSourceCountByPath;
        private readonly Dictionary<string, int> DicReplaceableTrainingCountByPath;
        // Whether the traits unlocked something since they were last read: a feat, a capability, a rank or a choice applied.
        private bool TraitUnlockGranted;
        public Dictionary<string, int> DicExtraStatByName;
        public Dictionary<string, CharacterSkill> DicSkillByName;


        public Dictionary<string, QuoteSet> DicAttackQuoteSet;

        public QuoteSet[] ArrayBaseQuoteSet;

        public List<string> ListQuoteSetVersusName;

        public readonly CharacterInventory Inventory;
        private KnowledgeContainer RootKnowledgeContainer;
        public ActionLogHolder Logs;
        // The line the character is saying out loud, or null.
        public SpeechBubble Speech;

        public readonly LifeSimCharacterParams SharedMapContex;

        public Camera3D Camera;

        public Color Color;

        public int Happiness => Motives.Happiness(this);

        public readonly LifeSheet Life;
        public double SimHour;
        public int DayAttackBonus;
        public int DayCraftBonus;
        public string PartyId = "";
        public Guid CharacterSaveId;
        public string TownPersonId = "";
        public int CityId = -1;

        public Dictionary<PlayerCharacter, CharacterRelationship> DicRelationshipByCharacter;

        public readonly CharacterRendering Rendering;
        // Set while a scene plays the character.
        public SceneHold SceneHold { get; internal set; }
        public readonly CharacterHealthRecovery HealthRecovery;
        public readonly CharacterCompanions Companions;
        public readonly DistantPace DistantPace;
        // What the character agreed to do for someone else.
        public readonly CharacterAgreement Agreement;
        public readonly SocialTraining SocialTraining;
        public readonly TheftTraining TheftTraining;
        public readonly StolenGoods StolenGoods;
        public readonly CharacterDisguise Disguise;
        public readonly CharacterLodging Lodging;
        public readonly CharacterSize CreatureSize;
        public readonly CharacterMasterStatistics MasterStatistics;
        // The choices its features let it make again each day.
        public readonly DailyChoices DailyChoices;
        // The actions this character takes as a minion on its master's turn without being commanded. Its traits give them.
        public readonly UncommandedActions Uncommanded;
        public readonly KnownSpells Spells;
        public readonly StudiedSpells StudiedSpells;
        // What it has under its number keys in an action fight, and on the wheel of its turn.
        public readonly ActionShortcuts Shortcuts;
        public readonly ActionShortcuts TurnShortcuts;
        public readonly CharacterStory Story;
        public readonly CharacterBattleForm BattleForm;
        public readonly CharacterUnarmedAttacks UnarmedAttacks;
        public readonly CharacterActiveSpells ActiveSpells;
        public readonly CharacterAfflictions Afflictions;
        public readonly CharacterWorldRounds WorldRounds;
        // What it spends minutes or hours on, as a Refocus.
        public readonly CharacterTimedActivity TimedActivity;
        public readonly List<NaturalAttack> ListNaturalAttack;
        public int ExtraHitPointsPerLevel;
        internal readonly CharacterFurniturePrivacy FurniturePrivacy;

        public readonly CharacterAI AI;
        public readonly CharacterOrders Orders;
        public readonly CharacterAISelection AISelection;
        public readonly CharacterNavigation Navigation;
        public readonly CharacterMovement Movement;
        public readonly CharacterAnimation Animation;
        public readonly CharacterCombat Combat;
        public readonly CharacterRealTimeAction RealTimeAction;

        public PlayerCharacter(NavMapGameManager MapManager, MapInfo CurrentMapInfo, Vector3 WorldPosition)
        {
            Vitality = new CharacterVitality(this);
            AI = new CharacterAI(this);
            Orders = new CharacterOrders(this);
            AISelection = new CharacterAISelection(this);
            Navigation = new CharacterNavigation(this);
            Movement = new CharacterMovement(this);
            Animation = new CharacterAnimation(this);
            Combat = new CharacterCombat(this);
            RealTimeAction = new CharacterRealTimeAction(this);
            Rendering = new CharacterRendering(this);
            HealthRecovery = new CharacterHealthRecovery(this);
            FurniturePrivacy = new CharacterFurniturePrivacy(this);
            Companions = new CharacterCompanions(this);
            DistantPace = new DistantPace(this);
            Agreement = new CharacterAgreement(this);
            SocialTraining = new SocialTraining();
            TheftTraining = new TheftTraining();
            StolenGoods = new StolenGoods();
            Disguise = new CharacterDisguise(this);
            Lodging = new CharacterLodging(this);
            CreatureSize = new CharacterSize(this);
            MasterStatistics = new CharacterMasterStatistics(this);
            DailyChoices = new DailyChoices(this);
            Uncommanded = new UncommandedActions();
            Spells = new KnownSpells();
            StudiedSpells = new StudiedSpells();
            Shortcuts = new ActionShortcuts();
            TurnShortcuts = new ActionShortcuts();
            Story = new CharacterStory();
            BattleForm = new CharacterBattleForm(this);
            ActiveSpells = new CharacterActiveSpells(this);
            UnarmedAttacks = new CharacterUnarmedAttacks(this);
            Afflictions = new CharacterAfflictions(this);
            WorldRounds = new CharacterWorldRounds(this);
            TimedActivity = new CharacterTimedActivity(this);
            ListNaturalAttack = new List<NaturalAttack>();
            DicRelationshipByCharacter = new Dictionary<PlayerCharacter, CharacterRelationship>();
            ArrayBaseQuoteSet = new QuoteSet[6];
            Life = new LifeSheet();
            SharedMapContex = new LifeSimCharacterParams(this, MapManager, CurrentMapInfo);
            Movement.SetPosition(WorldPosition);

            DicExtraStatByName = new Dictionary<string, int>();
            ListActionMenuChoice = new ActionPanelHolderLifeSim(MapManager);
            DicProficiencyLevelByName = new Dictionary<string, ProficiencyLink>();
            DicProficiencyItemBonus = new Dictionary<string, int>();
            AutomaticBonuses = new AutomaticBonuses();
            ListLevelGain = new List<LevelGain>();
            DicLevelUpSelection = new Dictionary<string, string>(StringComparer.Ordinal);
            ListPartialBoostAttribute = new List<CharacterStats>();
            DicLevelUpProficiency = new Dictionary<string, LevelUpProficiency>(StringComparer.Ordinal);
            DicTrainingSourceCountByPath = new Dictionary<string, int>(StringComparer.Ordinal);
            DicReplaceableTrainingCountByPath = new Dictionary<string, int>(StringComparer.Ordinal);
            ListFeat = new List<Feat>();
            ListLearnedLanguagePath = new List<string>();
            ListGrantedLevelUpTrait = new List<Trait>();
            ListGrantedHeritage = new List<CharacterHeritage>();
            ListFeatSlotTrait = new List<FeatSlotTrait>();
            ListLevelUpChoice = new List<LevelUpChoice>();
            ListAppliedLevelUpChoiceName = new List<string>();
            ListTraitCapability = new List<CharacterCapability>();
            ListTraitStatBoost = new List<StatsToAsign>();
            DicTraitProficiencyByName = new Dictionary<string, ProficiencyLink>();

            ArrayRelationshipBonus = new BaseAutomaticSkill[0];

            Inventory = new CharacterInventory(this);
            RootKnowledgeContainer = new KnowledgeContainer("Root");
            Logs = new ActionLogHolder();

            Ancestry = new CharacterAncestry();
            Background = new CharacterBackground();
            Class = new CharacterClass();
            Deity = new CharacterDeity();
        }

        // A creature of the bestiary loaded as a character: its strikes become its weapons and its abilities its feats.
        public PlayerCharacter(BestiaryEntry Creature, ContentManager Content, NavMapGameManager MapManager, MapInfo CurrentMapInfo)
            : this(MapManager, CurrentMapInfo, Vector3.Zero)
        {
            RelativePath = Creature.RelativePath;
            Name = Creature.Name;
            Description = Creature.Description;
            Model3DPath = Creature.ModelPath;
            Level = Creature.Level;
            Ancestry.Name = Creature.Name;
            Ancestry.Size = Creature.Size;
            Ancestry.Speed = Convert.ToByte(Creature.SpeedFeet);
            Combat.Creature = Creature;
            Combat.Side = SkirmishSide.Monster;
            Combat.CombatFactionId = Creature.FactionId;
            Combat.CreatureTrait = Creature.CreatureTrait;
            AI.AIProfilePath = Creature.AIProfilePath;
            if (Creature.AIProfilePath.Length > 0)
            {
                AI.AIProfile = new CharacterAIProfile(Creature.AIProfilePath);
                AI.AIProfile.LoadBehaviorSets();
            }

            TakeCombatStats(Creature);
            LoadAppearance(Creature.Name, Content);
        }

        // The character fights like the creature from now on, but keeps its name, its looks and its side, as a resident who becomes a guard.
        public void TakeStatBlock(BestiaryEntry Creature)
        {
            Combat.Creature = Creature;
            TakeCombatStats(Creature);
        }

        private void TakeCombatStats(BestiaryEntry Creature)
        {
            Combat.AddBestiaryDefenses(Creature);
            if (Creature.ListStrike.Count > 0)
            {
                Combat.Equip(Creature.ListStrike[0].CreateWeapon());
            }

            BestiaryStrike SecondStrike = Creature.GetSecondStrike(AI.AIProfile != null && AI.AIProfile.FightsFromAfar());
            if (SecondStrike != null)
            {
                Combat.Hold(SecondStrike.CreateWeapon());
            }

            foreach (string AbilityPath in Creature.GetAbilityPaths())
            {
                Combat.ListCombatTrait.Add(new Trait(AbilityPath));
            }

            UpdateCreatureStats();
            CurrentHP = MaxHP;
        }

        public PlayerCharacter(string CharacterPath, ContentManager Content, NavMapGameManager MapManager = null, MapInfo CurrentMapInfo = null)
        {
            Vitality = new CharacterVitality(this);
            AI = new CharacterAI(this);
            Orders = new CharacterOrders(this);
            AISelection = new CharacterAISelection(this);
            Navigation = new CharacterNavigation(this);
            Movement = new CharacterMovement(this);
            Animation = new CharacterAnimation(this);
            Combat = new CharacterCombat(this);
            RealTimeAction = new CharacterRealTimeAction(this);
            Rendering = new CharacterRendering(this);
            HealthRecovery = new CharacterHealthRecovery(this);
            FurniturePrivacy = new CharacterFurniturePrivacy(this);
            Companions = new CharacterCompanions(this);
            DistantPace = new DistantPace(this);
            Agreement = new CharacterAgreement(this);
            SocialTraining = new SocialTraining();
            TheftTraining = new TheftTraining();
            StolenGoods = new StolenGoods();
            Disguise = new CharacterDisguise(this);
            Lodging = new CharacterLodging(this);
            CreatureSize = new CharacterSize(this);
            MasterStatistics = new CharacterMasterStatistics(this);
            DailyChoices = new DailyChoices(this);
            Uncommanded = new UncommandedActions();
            Spells = new KnownSpells();
            StudiedSpells = new StudiedSpells();
            Shortcuts = new ActionShortcuts();
            TurnShortcuts = new ActionShortcuts();
            Story = new CharacterStory();
            BattleForm = new CharacterBattleForm(this);
            ActiveSpells = new CharacterActiveSpells(this);
            UnarmedAttacks = new CharacterUnarmedAttacks(this);
            Afflictions = new CharacterAfflictions(this);
            WorldRounds = new CharacterWorldRounds(this);
            TimedActivity = new CharacterTimedActivity(this);
            ListNaturalAttack = new List<NaturalAttack>();
            DicRelationshipByCharacter = new Dictionary<PlayerCharacter, CharacterRelationship>();
            ArrayBaseQuoteSet = new QuoteSet[6];
            Life = new LifeSheet();
            RelativePath = CharacterPath;
            SharedMapContex = new LifeSimCharacterParams(this, MapManager, CurrentMapInfo);
        
            DicExtraStatByName = new Dictionary<string, int>();
            ListActionMenuChoice = new ActionPanelHolderLifeSim(MapManager);
            DicProficiencyLevelByName = new Dictionary<string, ProficiencyLink>();
            DicProficiencyItemBonus = new Dictionary<string, int>();
            AutomaticBonuses = new AutomaticBonuses();
            ListLevelGain = new List<LevelGain>();
            DicLevelUpSelection = new Dictionary<string, string>(StringComparer.Ordinal);
            ListPartialBoostAttribute = new List<CharacterStats>();
            DicLevelUpProficiency = new Dictionary<string, LevelUpProficiency>(StringComparer.Ordinal);
            DicTrainingSourceCountByPath = new Dictionary<string, int>(StringComparer.Ordinal);
            DicReplaceableTrainingCountByPath = new Dictionary<string, int>(StringComparer.Ordinal);
            ListFeat = new List<Feat>();
            ListLearnedLanguagePath = new List<string>();
            ListGrantedLevelUpTrait = new List<Trait>();
            ListGrantedHeritage = new List<CharacterHeritage>();
            ListFeatSlotTrait = new List<FeatSlotTrait>();
            ListLevelUpChoice = new List<LevelUpChoice>();
            ListAppliedLevelUpChoiceName = new List<string>();
            ListTraitCapability = new List<CharacterCapability>();
            ListTraitStatBoost = new List<StatsToAsign>();
            DicTraitProficiencyByName = new Dictionary<string, ProficiencyLink>();
        
            ArrayRelationshipBonus = new BaseAutomaticSkill[0];
        
            Inventory = new CharacterInventory(this);
            RootKnowledgeContainer = new KnowledgeContainer("Root");
            Logs = new ActionLogHolder();
        
            string CharacterFilePath = Path.Combine("Content", "Life Sim", "Characters", CharacterPath + ".pec");
            Combat.CombatFactionId = CombatRelations.LoadCharacterFactionId(CharacterFilePath);
            FileStream FS = new FileStream(CharacterFilePath, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
        
            Name = BR.ReadString();
            Description = BR.ReadString();
            Combat.StartingCombatLoadout = CharacterCombatLoadout.Read(BR);
            ID = string.Empty;
        
            SpritPortraitPath = BR.ReadString();
            SpriteMapPath = BR.ReadString();
            Model3DPath = BR.ReadString();
            Tags = BR.ReadString();
        
            string AncestryPath = BR.ReadString();
            string HeritagePath = BR.ReadString();
            string BackgroundPath = BR.ReadString();
            string ClassPath = BR.ReadString();
            string DeityPath = BR.ReadString();
            Enum.TryParse(BR.ReadByte().ToString(), out CharacterStats SelectedKeyAttribute);
            Level = BR.ReadInt32();
            ReadLevelUpSelections(BR);
            LevelGain.ReadList(BR, ListLevelGain);
        
            if (string.IsNullOrEmpty(AncestryPath))
            {
                Ancestry = new CharacterAncestry();
            }
            else
            {
                Ancestry = new CharacterAncestry(AncestryPath, Content);
            }

            Heritage = null;
            if (!string.IsNullOrEmpty(HeritagePath))
            {
                Heritage = new CharacterHeritage(HeritagePath);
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
            SetKeyAttribute(SelectedKeyAttribute);
        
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
        
        
            AI.AIProfilePath = BR.ReadString();
            if (string.IsNullOrEmpty(AI.AIProfilePath))
            {
                AI.AIProfile = null;
            }
            else
            {
                AI.AIProfile = new CharacterAIProfile(AI.AIProfilePath);
            }
            if (AI.AIProfile != null)
            {
                AI.AIProfile.LoadBehaviorSets();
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
        
            LoadAppearance(CharacterPath, Content);
        }

        // The tags of a character file, read without loading the character, for the editor's folders.
        public static string ReadTemplateTags(string CharacterPath)
        {
            string CharacterFilePath = Path.Combine("Content", "Life Sim", "Characters", CharacterPath + ".pec");
            FileStream FS = new FileStream(CharacterFilePath, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            BR.ReadString();
            BR.ReadString();
            CharacterCombatLoadout.Read(BR);
            BR.ReadString();
            BR.ReadString();
            BR.ReadString();
            string Tags = BR.ReadString();
            FS.Close();
            BR.Close();
            return Tags;
        }

        internal void LoadAppearance(string DefaultSpritePath, ContentManager Content)
        {
            if (Content != null)
            {
                string FinalSpriteMapPath = "\\Map Sprites\\" + DefaultSpritePath;
                if (!string.IsNullOrEmpty(SpriteMapPath))
                {
                    FinalSpriteMapPath = "\\Map Sprites\\" + SpriteMapPath;
                }
        
        
                string FinalSpriteUnitPath = "\\Unit Sprites\\" + DefaultSpritePath;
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
                    Animation.LoadSelectedBodyModel(GameScreen.GraphicsDevice);
                    RotationMatrix = Matrix.CreateFromAxisAngle(Vector3.UnitY, 0);
                }
            }
        }

        public void Init()
        {
            RotationMatrix = Matrix.CreateFromAxisAngle(Vector3.UnitY, 0f);

            Class.Init(SharedMapContex);
            Deity.Init(SharedMapContex);


            if (ArrayCapability == null)
            {
                ArrayCapability = new CharacterCapability[0];
            }

            foreach (CharacterCapability ActiveCapability in ArrayCapability)
            {
                ActiveCapability.Init(SharedMapContex);
            }

            // The bestiary writes the armor class of its creatures. The one of a built character comes from its gear.
            Combat.PrintedArmor = Combat.Creature != null;
            UpdateStats();
            if (!Combat.StartingStateApplied)
            {
                if (Combat.StartingCombatLoadout != null)
                {
                    Combat.StartingCombatLoadout.Apply(this);
                }

                Combat.PrepareSpellSlots();
                Combat.StartingStateApplied = true;
            }
            if (CurrentHP == 0 && MaxHP > 0)
            {
                CurrentHP = MaxHP;
            }

            AI.InitAI();
        }

        public void GrantCapability(string CapabilityPath)
        {
            if (ArrayCapability == null)
            {
                ArrayCapability = new CharacterCapability[0];
            }

            foreach (CharacterCapability ActiveCapability in ArrayCapability)
            {
                if (ActiveCapability != null && ActiveCapability.RelativePath == CapabilityPath)
                {
                    return;
                }
            }

            CharacterCapability GrantedCapability = new CharacterCapability(CapabilityPath, null);
            Array.Resize(ref ArrayCapability, ArrayCapability.Length + 1);
            ArrayCapability[ArrayCapability.Length - 1] = GrantedCapability;
        }

        public void UpdateStats()
        {
            AreLevelUpOptionsListed = false;
            if (DicProficiencyLevelByName == null)
            {
                DicProficiencyLevelByName = new Dictionary<string, ProficiencyLink>();
            }

            DicProficiencyLevelByName.Clear();
            if (Combat.Creature != null)
            {
                UpdateCreatureStats();
                return;
            }
            // A requirement on an attribute, such as Charisma +2, reads the boosts of the previous pass,
            // so the unlockables are read again from nothing until the attributes stop changing.
            ApplyKeyAttribute();
            List<int> ListPreviousAttributeModifier;
            do
            {
                DicProficiencyLevelByName.Clear();
                MergeProficiencies(Class.DicProficiencyLevelByName);
                ApplyTraitUnlockables();
                ListPreviousAttributeModifier = GetAttributeModifiers();
                ApplyKeyAttribute();
                ApplyFixedStatBoosts(ListTraitStatBoost);
            }
            while (HasAttributeModifiersChanged(ListPreviousAttributeModifier));

            RefreshPassiveBonuses();

            int AncestryHP;
            if (Ancestry == null)
            {
                AncestryHP = 0;
            }
            else
            {
                AncestryHP = Ancestry.BaseHP;
            }

            AncestryHP += AutomaticBonuses.GetHitPointBonus();
            int ClassHP;
            if (Class == null)
            {
                ClassHP = 0;
            }
            else
            {
                ClassHP = Class.BaseHP;
            }
            if (!LivesByMaster())
            {
                MaxHP = PracticeMath.LevelHitPoints(AncestryHP, ClassHP, CON, Level) + Level * ExtraHitPointsPerLevel - Combat.DrainedHitPoints;
            }

            ComputeProficiencyScores();
            Combat.Focus.UpdateCapacity(Spells.CountSpellsOfType(Spell.SpellTypes.Focus));
            Companions.ComputeCreatureScores();
        }

        // The companion lives by its master's life from now on.
        public void ShareVitality(PlayerCharacter Master)
        {
            Vitality = Master.Vitality;
            Vitality.Sharer = this;
        }

        public bool LivesByMaster()
        {
            return Vitality.Holder != this;
        }

        // The values of the proficiencies and the combat scores, from the attributes, the level and the master's statistics, once those are known.
        public void ComputeProficiencyScores()
        {
            MasterStatistics.RaiseSharedSkillRanks();
            foreach (ProficiencyLink ActiveProficiency in DicProficiencyLevelByName.Values)
            {
                ActiveProficiency.ComputeStatBonuses(this);
            }

            Combat.WriteCombatScores();
        }

        // A bestiary creature takes its printed attributes, Hit Points, skills and combat scores; what its traits unlock, such as an action, and their passive bonuses still apply on top.
        void UpdateCreatureStats()
        {
            BestiaryEntry Creature = Combat.Creature;
            Level = Creature.Level;
            STR = Creature.Strength;
            DEX = Creature.Dexterity;
            CON = Creature.Constitution;
            INT = Creature.Intelligence;
            WIS = Creature.Wisdom;
            CHA = Creature.Charisma;
            ApplyTraitUnlockables();
            foreach (BestiarySkill PrintedSkill in Creature.ListSkill)
            {
                DicProficiencyLevelByName[PrintedSkill.SkillPath] = new ProficiencyLink(PrintedSkill);
            }

            RefreshPassiveBonuses();
            MaxHP = Creature.HitPoints - Combat.DrainedHitPoints;
            ComputeProficiencyScores();
            Combat.Focus.UpdateCapacity(Spells.CountSpellsOfType(Spell.SpellTypes.Focus));
            Companions.ComputeCreatureScores();
        }

        public void SetKeyAttribute(CharacterStats Attribute)
        {
            KeyAttribute = CharacterStats.Free;
            if (Class.ListKeyAttribute.Contains(Attribute))
            {
                KeyAttribute = Attribute;
            }
        }

        /// <summary>
        /// Gives the character what each of its capabilities grants, starting from nothing.
        /// </summary>
        private void EquipCapabilities()
        {
            Combat.ClearKnownStances();
            Combat.ClearSpellCapabilities();
            foreach (CharacterCapability EquippedCapability in GetEncounterCapabilities())
            {
                EquipCapability(EquippedCapability);
            }
        }

        public void EquipCapability(CharacterCapability EquippedCapability)
        {
            CharacterCapability PreviousActivatedAction = SharedMapContex.ActivationContext.ActivatedAction;
            SharedMapContex.ActivationContext.ActivatedAction = EquippedCapability;
            EquippedCapability.Init(SharedMapContex);
            foreach (ActionEffect EquippedEffect in EquippedCapability.ListActionEffect)
            {
                EquippedEffect.OnEquip();
            }

            SharedMapContex.ActivationContext.ActivatedAction = PreviousActivatedAction;
        }

        // The choices the traits of the character offered the last time its stats were updated. A feat or a spell choice has no option but the chosen one.
        public List<LevelUpChoice> GetOfferedLevelUpChoices()
        {
            return new List<LevelUpChoice>(ListLevelUpChoice);
        }

        // The choices with every option of each, from another update that lists them.
        public List<LevelUpChoice> GetLevelUpChoices()
        {
            if (!AreLevelUpOptionsListed)
            {
                ListsEveryLevelUpChoice = true;
                UpdateStats();
                Companions.ListCreatureOptions();
                ListsEveryLevelUpChoice = false;
                AreLevelUpOptionsListed = true;
            }

            return GetOfferedLevelUpChoices();
        }

        // The choice with every option of it, from another update that lists them. Null when the character has no such choice.
        public LevelUpChoice GetLevelUpChoice(string ChoiceName)
        {
            ListedLevelUpChoiceName = ChoiceName;
            UpdateStats();
            Companions.ListCreatureOptions();
            ListedLevelUpChoiceName = string.Empty;
            foreach (LevelUpChoice OfferedChoice in ListLevelUpChoice)
            {
                if (OfferedChoice.Name == ChoiceName)
                {
                    return OfferedChoice;
                }
            }

            return null;
        }

        // Whether the update under way lists every option of the choice.
        public bool ListsLevelUpOptions(string ChoiceName)
        {
            return ListsEveryLevelUpChoice || ListedLevelUpChoiceName == ChoiceName;
        }

        // A trait offers its choice each time it is read: the latest offer replaces the one of the same name.
        public void OfferLevelUpChoice(LevelUpChoice OfferedChoice)
        {
            for (int C = 0; C < ListLevelUpChoice.Count; C++)
            {
                if (ListLevelUpChoice[C].Name == OfferedChoice.Name)
                {
                    ListLevelUpChoice[C] = OfferedChoice;
                    return;
                }
            }

            ListLevelUpChoice.Add(OfferedChoice);
        }

        // Adds options to a choice already made, as those another feat gives, so it can be changed for one of them.
        public void AddLevelUpOptions(LevelUpChoice AddedChoice)
        {
            foreach (LevelUpChoice OfferedChoice in ListLevelUpChoice)
            {
                if (OfferedChoice.Name != AddedChoice.Name)
                {
                    continue;
                }

                foreach (LevelUpChoiceOption AddedOption in AddedChoice.ListOption)
                {
                    if (!OfferedChoice.Allows(AddedOption.Value))
                    {
                        OfferedChoice.ListOption.Add(AddedOption);
                    }
                }
            }
        }

        public string GetLevelUpSelection(string ChoiceName)
        {
            DicLevelUpSelection.TryGetValue(ChoiceName, out string Selection);
            return Selection;
        }

        // The selection counts once UpdateStats gave the character what it grants.
        public void SetLevelUpSelection(LevelUpChoice Choice, string Selection)
        {
            if (string.IsNullOrEmpty(Selection))
            {
                DicLevelUpSelection.Remove(Choice.Name);
            }
            else if (Choice.Allows(Selection))
            {
                DicLevelUpSelection[Choice.Name] = Selection;
            }
        }

        public void ClearLevelUpSelections()
        {
            DicLevelUpSelection.Clear();
        }

        public void CopyLevelUpSelections(Dictionary<string, string> DicSelectionCopy)
        {
            foreach (KeyValuePair<string, string> SourceSelection in DicLevelUpSelection)
            {
                DicSelectionCopy[SourceSelection.Key] = SourceSelection.Value;
            }
        }

        public void ReplaceLevelUpSelections(Dictionary<string, string> DicNewSelection)
        {
            DicLevelUpSelection.Clear();
            foreach (KeyValuePair<string, string> SourceSelection in DicNewSelection)
            {
                DicLevelUpSelection[SourceSelection.Key] = SourceSelection.Value;
            }
        }

        public void WriteLevelUpSelections(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(DicLevelUpSelection.Count));
            foreach (KeyValuePair<string, string> ActiveSelection in DicLevelUpSelection)
            {
                BW.Write(ActiveSelection.Key);
                BW.Write(ActiveSelection.Value);
            }
        }

        internal void ReadLevelUpSelections(BinaryReader BR)
        {
            byte SelectionCount = BR.ReadByte();
            for (int S = 0; S < SelectionCount; S++)
            {
                string ChoiceName = BR.ReadString();
                DicLevelUpSelection[ChoiceName] = BR.ReadString();
            }
        }

        public bool IsLevelUpChoiceApplied(string ChoiceName)
        {
            return ListAppliedLevelUpChoiceName.Contains(ChoiceName);
        }

        // An applied choice keeps what it offered: its trait leaves it alone when it is read again in the same update.
        public void RecordAppliedLevelUpChoice(string ChoiceName)
        {
            ListAppliedLevelUpChoiceName.Add(ChoiceName);
            TraitUnlockGranted = true;
        }

        /// <summary>
        /// Gives the character what its ancestry, heritage, background, class, traits and feats unlock, starting from nothing.
        /// A feat, a capability or a rank can open other unlocks, so they are read again until reading them grants nothing more.
        /// The selections are never changed here.
        /// </summary>
        public void ApplyTraitUnlockables()
        {
            RestoreLevelUpProficiencies();
            foreach (Trait GrantedTrait in ListGrantedLevelUpTrait)
            {
                Combat.ListCombatTrait.Remove(GrantedTrait);
            }

            ListGrantedLevelUpTrait.Clear();
            ListFeat.Clear();
            ListGrantedHeritage.Clear();
            ListLearnedLanguagePath.Clear();
            ListFeatSlotTrait.Clear();
            ListTraitCapability.Clear();
            ListLevelUpChoice.Clear();
            DailyChoices.Clear();
            ListAppliedLevelUpChoiceName.Clear();
            Uncommanded.Clear();
            EquipCapabilities();
            Combat.ClearSaveOutcomeChanges();
            Combat.ClearSpellcastingSources();
            Combat.ClearSpellSlots();
            Companions.ClearDefinitions();
            Spells.Clear();

            do
            {
                TraitUnlockGranted = false;
                ListTraitStatBoost.Clear();
                CreatureSize.ClearTraitSizes();
                MasterStatistics.ClearMasterStatistics();
                Combat.NaturalArmor = null;
                Combat.BodyArmor = null;
                ListNaturalAttack.Clear();
                UnarmedAttacks.ClearImprovements();
                ExtraHitPointsPerLevel = 0;
                AutomaticBonuses.Clear();
                DicTraitProficiencyByName.Clear();
                DicTrainingSourceCountByPath.Clear();
                DicReplaceableTrainingCountByPath.Clear();
                foreach (Unlockable ActiveUnlockable in GetCharacterOptionUnlockables())
                {
                    ActiveUnlockable.Init(SharedMapContex, ListTraitStatBoost, DicTraitProficiencyByName);
                    ActiveUnlockable.CheckUnlocks();
                }

                GiveLevelGains();

                foreach (Trait OwnedTrait in GetOwnedTraits())
                {
                    foreach (Unlockable ActiveUnlockable in OwnedTrait.ListUnlockable)
                    {
                        ActiveUnlockable.Init(SharedMapContex, ListTraitStatBoost, DicTraitProficiencyByName);
                        ActiveUnlockable.CheckUnlocks();
                    }
                }

                // A copy: reading the feats can grant other feats.
                List<Feat> ListOwnedFeat = new List<Feat>(ListFeat);
                foreach (Feat OwnedFeat in ListOwnedFeat)
                {
                    SharedMapContex.UnlockingFeatSubject = OwnedFeat.Subject;
                    foreach (Unlockable ActiveUnlockable in OwnedFeat.ListUnlockable)
                    {
                        ActiveUnlockable.Init(SharedMapContex, ListTraitStatBoost, DicTraitProficiencyByName);
                        ActiveUnlockable.CheckUnlocks();
                    }
                }

                SharedMapContex.UnlockingFeatSubject = string.Empty;
                StudiedSpells.LearnStudiedSpells(this);

                // A spell known from several sources gives what it gives once.
                List<string> ListReadSpellPath = new List<string>();
                foreach (KnownSpell OwnedSpell in Spells.GetSpells())
                {
                    if (ListReadSpellPath.Contains(OwnedSpell.LearnedSpell.RelativePath))
                    {
                        continue;
                    }

                    ListReadSpellPath.Add(OwnedSpell.LearnedSpell.RelativePath);
                    foreach (Unlockable ActiveUnlockable in OwnedSpell.LearnedSpell.ListUnlockable)
                    {
                        ActiveUnlockable.Init(SharedMapContex, ListTraitStatBoost, DicTraitProficiencyByName);
                        ActiveUnlockable.CheckUnlocks();
                    }
                }

                // A prepared spell gives what it gives, such as its capability, while it is prepared.
                foreach (Spell PreparedSpell in Combat.PreparedSlots.GetPreparedSpells())
                {
                    if (ListReadSpellPath.Contains(PreparedSpell.RelativePath))
                    {
                        continue;
                    }

                    ListReadSpellPath.Add(PreparedSpell.RelativePath);
                    foreach (Unlockable ActiveUnlockable in PreparedSpell.ListUnlockable)
                    {
                        ActiveUnlockable.Init(SharedMapContex, ListTraitStatBoost, DicTraitProficiencyByName);
                        ActiveUnlockable.CheckUnlocks();
                    }
                }

                OfferDuplicateTrainingReplacements();

                foreach (KeyValuePair<string, ProficiencyLink> UnlockedProficiency in DicTraitProficiencyByName)
                {
                    if (!DicProficiencyLevelByName.TryGetValue(UnlockedProficiency.Key, out ProficiencyLink CurrentProficiency)
                        || UnlockedProficiency.Value.ProficiencyRank > CurrentProficiency.ProficiencyRank)
                    {
                        TraitUnlockGranted = true;
                    }
                }

                MergeProficiencies(DicTraitProficiencyByName);
                if (Combat.HasSpellSlotChanges())
                {
                    TraitUnlockGranted = true;
                }

                Combat.CompleteSpellSlotPass();
                if (Companions.CompletePass())
                {
                    TraitUnlockGranted = true;
                }

                if (Spells.CompletePass())
                {
                    TraitUnlockGranted = true;
                }
            }
            while (TraitUnlockGranted);
            UnarmedAttacks.ImproveNaturalAttacks();
            Combat.WearBodyArmor();
            Companions.ReleaseUnclaimed();
        }

        // What the rules of the world and the character's own table give at its level. The rules give nothing to a bestiary creature, which keeps its printed numbers,
        // nor to what serves a master, which follows it.
        private void GiveLevelGains()
        {
            if (Combat.Creature == null && Combat.Owner == null)
            {
                GiveLevelGains(LifeSimCharacterParams.Rules.ListLevelGain);
            }

            GiveLevelGains(ListLevelGain);
        }

        private void GiveLevelGains(List<LevelGain> ListGivenGain)
        {
            foreach (LevelGain ActiveGain in ListGivenGain)
            {
                if (Level >= ActiveGain.Level)
                {
                    ActiveGain.Gain.Init(SharedMapContex, ListTraitStatBoost, DicTraitProficiencyByName);
                    ActiveGain.Gain.Unlock();
                }
            }
        }

        // A proficiency rank given by an unlockable, counted so a training that duplicates another source can be replaced.
        public void RecordProficiencyGrant(string ProficiencyPath, Proficiency.ProficiencyRanks Rank, bool ReplacedWhenAlreadyTrained)
        {
            if (Rank < Proficiency.ProficiencyRanks.Trained)
            {
                return;
            }

            int SourceCount;
            DicTrainingSourceCountByPath.TryGetValue(ProficiencyPath, out SourceCount);
            DicTrainingSourceCountByPath[ProficiencyPath] = SourceCount + 1;
            if (ReplacedWhenAlreadyTrained && Rank == Proficiency.ProficiencyRanks.Trained)
            {
                int ReplaceableCount;
                DicReplaceableTrainingCountByPath.TryGetValue(ProficiencyPath, out ReplaceableCount);
                DicReplaceableTrainingCountByPath[ProficiencyPath] = ReplaceableCount + 1;
            }
        }

        // When a rule would train a skill another source already trains, the character is trained in a skill of its choice instead.
        // Every source is counted once the unlockables are read, so the order they are read in does not matter.
        private void OfferDuplicateTrainingReplacements()
        {
            foreach (KeyValuePair<string, int> ReplaceableTraining in DicReplaceableTrainingCountByPath)
            {
                int ReplacementCount = Math.Min(ReplaceableTraining.Value, GetTrainingSourceCount(ReplaceableTraining.Key) - 1);
                for (int R = 1; R <= ReplacementCount; ++R)
                {
                    OfferTrainingReplacement(Path.GetFileName(ReplaceableTraining.Key) + " Training Replacement (" + R + ")");
                }
            }
        }

        // The unlockables counted in this reading, the class's own proficiencies and the skills trained by a level-up choice.
        private int GetTrainingSourceCount(string ProficiencyPath)
        {
            int SourceCount;
            DicTrainingSourceCountByPath.TryGetValue(ProficiencyPath, out SourceCount);
            if (Class != null && Class.DicProficiencyLevelByName.TryGetValue(ProficiencyPath, out ProficiencyLink ClassProficiency) && ClassProficiency.ProficiencyRank >= Proficiency.ProficiencyRanks.Trained)
            {
                ++SourceCount;
            }

            if (DicLevelUpProficiency.TryGetValue(ProficiencyPath, out LevelUpProficiency Progression) && Progression.Applied != null
                && Progression.Applied.ProficiencyRank >= Proficiency.ProficiencyRanks.Trained
                && (Progression.Original == null || Progression.Original.ProficiencyRank == Proficiency.ProficiencyRanks.None))
            {
                ++SourceCount;
            }

            return SourceCount;
        }

        private void OfferTrainingReplacement(string ChoiceName)
        {
            if (IsLevelUpChoiceApplied(ChoiceName))
            {
                return;
            }

            LevelUpChoice ReplacementChoice = new LevelUpChoice(ChoiceName);
            foreach (KeyValuePair<string, Proficiency> LoadedProficiency in LifeSimCharacterParams.DicProficiencyByPath)
            {
                bool IsSkill = LoadedProficiency.Value.Category == Proficiency.ProficiencyCategories.Skill || LoadedProficiency.Value.Category == Proficiency.ProficiencyCategories.Lore;
                if (IsSkill && !IsTrainedThisReading(LoadedProficiency.Key))
                {
                    ReplacementChoice.ListOption.Add(new LevelUpChoiceOption(LoadedProficiency.Key, Path.GetFileName(LoadedProficiency.Key)));
                }
            }

            OfferLevelUpChoice(ReplacementChoice);
            string Selection = GetLevelUpSelection(ChoiceName);
            if (ReplacementChoice.Allows(Selection))
            {
                RaiseLevelUpProficiency(Selection, Proficiency.ProficiencyRanks.Trained);
                RecordAppliedLevelUpChoice(ChoiceName);
            }
        }

        private bool IsTrainedThisReading(string ProficiencyPath)
        {
            if (DicProficiencyLevelByName.TryGetValue(ProficiencyPath, out ProficiencyLink CurrentLink) && CurrentLink.ProficiencyRank >= Proficiency.ProficiencyRanks.Trained)
            {
                return true;
            }

            return DicTraitProficiencyByName.TryGetValue(ProficiencyPath, out ProficiencyLink UnlockedLink) && UnlockedLink.ProficiencyRank >= Proficiency.ProficiencyRanks.Trained;
        }

        // Its own heritage and those its feats give it.
        public List<CharacterHeritage> GetHeritages()
        {
            List<CharacterHeritage> ListHeritage = new List<CharacterHeritage>();
            if (Heritage != null)
            {
                ListHeritage.Add(Heritage);
            }

            ListHeritage.AddRange(ListGrantedHeritage);
            return ListHeritage;
        }

        public bool HasHeritage(string HeritagePath)
        {
            foreach (CharacterHeritage OwnHeritage in GetHeritages())
            {
                if (string.Equals(OwnHeritage.RelativePath, HeritagePath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public void GrantHeritage(CharacterHeritage GrantedHeritage)
        {
            ListGrantedHeritage.Add(GrantedHeritage);
            TraitUnlockGranted = true;
        }

        // The unlockables of the ancestry, heritage, background, class and deity, such as the class advancement table.
        private List<Unlockable> GetCharacterOptionUnlockables()
        {
            List<Unlockable> ListCharacterOptionUnlockable = new List<Unlockable>();
            if (Ancestry != null)
            {
                ListCharacterOptionUnlockable.AddRange(Ancestry.ListUnlockable);
            }

            foreach (CharacterHeritage OwnHeritage in GetHeritages())
            {
                ListCharacterOptionUnlockable.AddRange(OwnHeritage.ListUnlockable);
            }

            if (Background != null)
            {
                ListCharacterOptionUnlockable.AddRange(Background.ListUnlockable);
            }

            if (Class != null)
            {
                ListCharacterOptionUnlockable.AddRange(Class.ListUnlockable);
            }

            ListCharacterOptionUnlockable.AddRange(Deity.DevoteeBenefits.ListUnlockable);

            return ListCharacterOptionUnlockable;
        }

        // The traits the character has now. The list is a copy: reading the traits can grant feats.
        private List<Trait> GetOwnedTraits()
        {
            List<Trait> ListOwnedTrait = new List<Trait>();
            if (Ancestry != null)
            {
                ListOwnedTrait.AddRange(Ancestry.ListTraits);
            }

            foreach (CharacterHeritage OwnHeritage in GetHeritages())
            {
                ListOwnedTrait.AddRange(OwnHeritage.ListTraits);
            }

            if (Background != null)
            {
                ListOwnedTrait.AddRange(Background.ListTraits);
            }

            if (Class != null)
            {
                ListOwnedTrait.AddRange(Class.ListTraits);
            }

            foreach (Trait OwnedCombatTrait in Combat.ListCombatTrait)
            {
                if (!ListOwnedTrait.Contains(OwnedCombatTrait))
                {
                    ListOwnedTrait.Add(OwnedCombatTrait);
                }
            }

            return ListOwnedTrait;
        }

        // Raises a rank for a level-up choice. The rank it replaced comes back when the traits are read from nothing again.
        public void RaiseLevelUpProficiency(string ProficiencyPath, Proficiency.ProficiencyRanks Rank)
        {
            if (!DicLevelUpProficiency.TryGetValue(ProficiencyPath, out LevelUpProficiency Progression))
            {
                DicProficiencyLevelByName.TryGetValue(ProficiencyPath, out ProficiencyLink Original);
                Progression = new LevelUpProficiency(Original);
                DicLevelUpProficiency.Add(ProficiencyPath, Progression);
            }

            RaiseProficiencyRank(ProficiencyPath, Rank);
            Progression.Applied = DicProficiencyLevelByName[ProficiencyPath];
        }

        private void RestoreLevelUpProficiencies()
        {
            foreach (KeyValuePair<string, LevelUpProficiency> ProgressionEntry in DicLevelUpProficiency)
            {
                if (!DicProficiencyLevelByName.TryGetValue(ProgressionEntry.Key, out ProficiencyLink Current) || Current != ProgressionEntry.Value.Applied)
                {
                    continue;
                }
                if (ProgressionEntry.Value.Original == null)
                {
                    DicProficiencyLevelByName.Remove(ProgressionEntry.Key);
                }
                else
                {
                    DicProficiencyLevelByName[ProgressionEntry.Key] = ProgressionEntry.Value.Original;
                }
            }
            DicLevelUpProficiency.Clear();
        }

        // A trait a level-up choice gives. It leaves the character when the traits are read from nothing again.
        public void GrantLevelUpTrait(Trait GrantedTrait)
        {
            foreach (Trait OwnedTrait in Combat.ListCombatTrait)
            {
                if (OwnedTrait == GrantedTrait || (!string.IsNullOrEmpty(GrantedTrait.AssetPath) && string.Equals(OwnedTrait.AssetPath, GrantedTrait.AssetPath, StringComparison.OrdinalIgnoreCase)))
                {
                    return;
                }
            }

            Combat.ListCombatTrait.Add(GrantedTrait);
            ListGrantedLevelUpTrait.Add(GrantedTrait);
            TraitUnlockGranted = true;
        }

        // The feat slots of the trait group offer the feats of the trait too, until the traits are read from nothing again.
        public void OpenFeatSlots(string TraitGroup, string TraitPath)
        {
            foreach (FeatSlotTrait OpenedTrait in ListFeatSlotTrait)
            {
                if (OpenedTrait.TraitGroup == TraitGroup && OpenedTrait.TraitPath == TraitPath)
                {
                    return;
                }
            }

            ListFeatSlotTrait.Add(new FeatSlotTrait(TraitGroup, TraitPath));
            TraitUnlockGranted = true;
        }

        // The traits whose feats a slot of the trait group offers: the character's own, then those it learned from others.
        public List<string> GetFeatSlotTraitPaths(string TraitGroup)
        {
            List<string> ListSlotTraitPath = GetCreatureTraitPathsInGroup(TraitGroup);
            foreach (FeatSlotTrait OpenedTrait in ListFeatSlotTrait)
            {
                if (OpenedTrait.TraitGroup == TraitGroup)
                {
                    ListSlotTraitPath.Add(OpenedTrait.TraitPath);
                }
            }

            return ListSlotTraitPath;
        }

        // An attack the character's ancestry or traits give its body. A second attack of the same name is ignored.
        public void GrantNaturalAttack(NaturalAttack GrantedAttack)
        {
            foreach (NaturalAttack OwnedAttack in ListNaturalAttack)
            {
                if (OwnedAttack.AttackName == GrantedAttack.AttackName)
                {
                    return;
                }
            }

            ListNaturalAttack.Add(GrantedAttack);
        }

        // A feat a level-up choice gives. It leaves the character when the traits are read from nothing again.
        public void GrantLevelUpFeat(Feat GrantedFeat)
        {
            if (HasFeat(GrantedFeat.RelativePath, GrantedFeat.Subject))
            {
                return;
            }

            ListFeat.Add(GrantedFeat);
            TraitUnlockGranted = true;
        }

        // FeatPath is the feat's path under Life Sim/Feats, without the extension.
        // True for a language of its ancestry, of its heritage or of its class, or one it learned.
        public bool SpeaksLanguage(string LanguagePath)
        {
            return GetLanguagePaths().Contains(LanguagePath);
        }

        public List<string> GetLanguagePaths()
        {
            List<string> ListLanguagePath = new List<string>();
            if (Ancestry != null)
            {
                ListLanguagePath.AddRange(Ancestry.ListLanguageRelativePath);
            }

            foreach (CharacterHeritage OwnHeritage in GetHeritages())
            {
                ListLanguagePath.AddRange(OwnHeritage.ListLanguageRelativePath);
            }

            if (Class != null)
            {
                ListLanguagePath.AddRange(Class.ListLanguageRelativePath);
            }

            ListLanguagePath.AddRange(ListLearnedLanguagePath);
            return ListLanguagePath;
        }

        public bool HasFeat(string FeatPath)
        {
            foreach (Feat OwnedFeat in ListFeat)
            {
                if (string.Equals(OwnedFeat.RelativePath, FeatPath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // The feat taken for this subject, such as Additional Lore for Elf Lore. An empty subject is the feat without subjects.
        // What the character took the feat for, each time it did.
        public List<string> GetFeatSubjects(string FeatPath)
        {
            List<string> ListSubject = new List<string>();
            foreach (Feat OwnedFeat in ListFeat)
            {
                if (string.Equals(OwnedFeat.RelativePath, FeatPath, StringComparison.OrdinalIgnoreCase) && OwnedFeat.Subject.Length > 0)
                {
                    ListSubject.Add(OwnedFeat.Subject);
                }
            }

            return ListSubject;
        }

        public bool HasFeat(string FeatPath, string Subject)
        {
            foreach (Feat OwnedFeat in ListFeat)
            {
                if (string.Equals(OwnedFeat.RelativePath, FeatPath, StringComparison.OrdinalIgnoreCase) && string.Equals(OwnedFeat.Subject, Subject, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // A capability a trait gives for as long as the character has the trait. It is not saved with the character: the trait gives it again.
        public void GrantTraitCapability(CharacterCapability GrantedCapability)
        {
            foreach (CharacterCapability OwnedCapability in GetEncounterCapabilities())
            {
                if (OwnedCapability == GrantedCapability || string.Equals(OwnedCapability.RelativePath, GrantedCapability.RelativePath, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            ListTraitCapability.Add(GrantedCapability);
            EquipCapability(GrantedCapability);
            TraitUnlockGranted = true;
        }

        // The capabilities of the character itself, then the ones its traits give, then the ones its lasting spells grant, as a breath of smoke after eating fire.
        public IEnumerable<CharacterCapability> GetEncounterCapabilities()
        {
            HashSet<string> CapabilityPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (ArrayCapability != null)
            {
                foreach (CharacterCapability ActiveCapability in ArrayCapability)
                {
                    if (ActiveCapability != null && (string.IsNullOrEmpty(ActiveCapability.RelativePath) || CapabilityPaths.Add(ActiveCapability.RelativePath)))
                    {
                        yield return ActiveCapability;
                    }
                }
            }

            foreach (CharacterCapability TraitCapability in ListTraitCapability)
            {
                if (CapabilityPaths.Add(TraitCapability.RelativePath))
                {
                    yield return TraitCapability;
                }
            }

            foreach (CharacterCapability SpellCapability in ActiveSpells.GetGrantedCapabilities())
            {
                if (CapabilityPaths.Add(SpellCapability.RelativePath))
                {
                    yield return SpellCapability;
                }
            }
        }

        public int GetAttributeModifier(CharacterStats Attribute)
        {
            switch (Attribute)
            {
                case CharacterStats.STR:
                    return STR;

                case CharacterStats.DEX:
                    return DEX;

                case CharacterStats.CON:
                    return CON;

                case CharacterStats.INT:
                    return INT;

                case CharacterStats.WIS:
                    return WIS;

                case CharacterStats.CHA:
                    return CHA;

                default:
                    return 0;
            }
        }

        // Every attribute modifier at 0, then the class's key attribute boost.
        private void ApplyKeyAttribute()
        {
            STR = 0;
            DEX = 0;
            CON = 0;
            INT = 0;
            WIS = 0;
            CHA = 0;
            ListPartialBoostAttribute.Clear();

            if (Class.ListKeyAttribute.Contains(KeyAttribute))
            {
                ApplyStatBoost(KeyAttribute);
            }
        }

        private List<int> GetAttributeModifiers()
        {
            List<int> ListAttributeModifier = new List<int>();
            ListAttributeModifier.Add(STR);
            ListAttributeModifier.Add(DEX);
            ListAttributeModifier.Add(CON);
            ListAttributeModifier.Add(INT);
            ListAttributeModifier.Add(WIS);
            ListAttributeModifier.Add(CHA);
            ListAttributeModifier.Add(ListPartialBoostAttribute.Count);
            return ListAttributeModifier;
        }

        private bool HasAttributeModifiersChanged(List<int> ListPreviousAttributeModifier)
        {
            List<int> ListAttributeModifier = GetAttributeModifiers();
            for (int A = 0; A < ListAttributeModifier.Count; ++A)
            {
                if (ListAttributeModifier[A] != ListPreviousAttributeModifier[A])
                {
                    return true;
                }
            }

            return false;
        }

        private void ApplyFixedStatBoosts(List<StatsToAsign> ListStatBoost)
        {
            foreach (StatsToAsign ActiveStatBoost in ListStatBoost)
            {
                if (ActiveStatBoost.PointsRemaning > 0)
                {
                    continue;
                }

                if (ActiveStatBoost.IsIncrease)
                {
                    continue;
                }

                foreach (CharacterStats ActiveStat in ActiveStatBoost.ArrayStatToChoose)
                {
                    if (ActiveStatBoost.IsFlaw)
                    {
                        ApplyStatFlaw(ActiveStat);
                    }
                    else
                    {
                        ApplyStatBoost(ActiveStat);
                    }
                }
            }

            foreach (StatsToAsign ActiveStatIncrease in ListStatBoost)
            {
                if (!ActiveStatIncrease.IsIncrease)
                {
                    continue;
                }

                foreach (CharacterStats ActiveStat in ActiveStatIncrease.ArrayStatToChoose)
                {
                    ApplyStatIncrease(ActiveStat, ActiveStatIncrease.LowestIncreasedModifier);
                }
            }
        }

        private void ApplyStatIncrease(CharacterStats Attribute, int LowestModifier)
        {
            int IncreasedModifier = Math.Max(GetAttributeModifier(Attribute) + 1, LowestModifier);
            while (GetAttributeModifier(Attribute) < IncreasedModifier)
            {
                RaiseStat(Attribute);
            }
        }

        // A boost raises an attribute modifier by one. From +4, each boost is partial and two of them raise it by one.
        private void ApplyStatBoost(CharacterStats Attribute)
        {
            if (GetAttributeModifier(Attribute) >= 4 && !ListPartialBoostAttribute.Remove(Attribute))
            {
                ListPartialBoostAttribute.Add(Attribute);
                return;
            }

            RaiseStat(Attribute);
        }

        private void RaiseStat(CharacterStats Attribute)
        {
            switch (Attribute)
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

        // A flaw lowers an attribute modifier by one.
        private void ApplyStatFlaw(CharacterStats Attribute)
        {
            switch (Attribute)
            {
                case CharacterStats.STR:
                    --STR;
                    break;

                case CharacterStats.DEX:
                    --DEX;
                    break;

                case CharacterStats.CON:
                    --CON;
                    break;

                case CharacterStats.INT:
                    --INT;
                    break;

                case CharacterStats.WIS:
                    --WIS;
                    break;

                case CharacterStats.CHA:
                    --CHA;
                    break;
            }
        }

        internal void MergeProficiencies(Dictionary<string, ProficiencyLink> DicSourceProficiency)
        {
            if (DicSourceProficiency == null)
            {
                return;
            }

            if (DicProficiencyLevelByName == null)
            {
                DicProficiencyLevelByName = new Dictionary<string, ProficiencyLink>();
            }

            foreach (KeyValuePair<string, ProficiencyLink> ActiveProficiency in DicSourceProficiency)
            {
                if (!DicProficiencyLevelByName.TryGetValue(ActiveProficiency.Key, out ProficiencyLink CurrentProficiency) ||
                    ActiveProficiency.Value.ProficiencyRank > CurrentProficiency.ProficiencyRank)
                {
                    DicProficiencyLevelByName[ActiveProficiency.Key] = ActiveProficiency.Value;
                }
            }
        }

        public bool HasCreatureTrait(string Path)
        {
            if (string.IsNullOrWhiteSpace(Path))
            {
                return false;
            }

            if (HasInnateCreatureTrait(Path))
            {
                return true;
            }

            foreach (Trait AppliedTrait in Combat.ListCombatTrait)
            {
                if (string.Equals(AppliedTrait.AssetPath, Path, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        // True when the character has a trait of that name, whatever its path.
        public bool HasCreatureTraitNamed(string TraitName)
        {
            foreach (Trait AppliedTrait in Combat.ListCombatTrait)
            {
                if (string.Equals(SaveEffect.GetTraitName(AppliedTrait.AssetPath), TraitName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            foreach (CharacterHeritage OwnHeritage in GetHeritages())
            {
                if (SaveEffect.HasTraitName(OwnHeritage.ListTraitsRelativePath, TraitName))
                {
                    return true;
                }
            }

            return (Ancestry != null && SaveEffect.HasTraitName(Ancestry.ListTraitsRelativePath, TraitName)) || (Class != null && SaveEffect.HasTraitName(Class.ListTraitsRelativePath, TraitName));
        }

        // A trait the ancestry, heritage, background or class lists in its own file, such as an ancestry's low-light vision, and not one an unlockable granted.
        public bool HasInnateCreatureTrait(string Path)
        {
            foreach (CharacterHeritage OwnHeritage in GetHeritages())
            {
                if (HasCreatureTraitPath(OwnHeritage.ListTraitsRelativePath, Path))
                {
                    return true;
                }
            }

            return Ancestry != null && HasCreatureTraitPath(Ancestry.ListTraitsRelativePath, Path)
                || Background != null && HasCreatureTraitPath(Background.ListTraitsRelativePath, Path)
                || Class != null && HasCreatureTraitPath(Class.ListTraitsRelativePath, Path);
        }

        // The character's traits that belong to the group, such as Elf and Nephilim in the Ancestry group.
        public List<string> GetCreatureTraitPathsInGroup(string Group)
        {
            List<string> ListGroupTraitPath = new List<string>();
            if (Ancestry != null)
            {
                AddTraitPathsInGroup(Ancestry.ListTraits, Group, ListGroupTraitPath);
            }

            foreach (CharacterHeritage OwnHeritage in GetHeritages())
            {
                AddTraitPathsInGroup(OwnHeritage.ListTraits, Group, ListGroupTraitPath);
            }

            if (Background != null)
            {
                AddTraitPathsInGroup(Background.ListTraits, Group, ListGroupTraitPath);
            }

            if (Class != null)
            {
                AddTraitPathsInGroup(Class.ListTraits, Group, ListGroupTraitPath);
            }

            AddTraitPathsInGroup(Combat.ListCombatTrait, Group, ListGroupTraitPath);
            return ListGroupTraitPath;
        }

        private static void AddTraitPathsInGroup(List<Trait> ListOwnedTrait, string Group, List<string> ListGroupTraitPath)
        {
            foreach (Trait OwnedTrait in ListOwnedTrait)
            {
                if (OwnedTrait.IsInGroup(Group) && !ListGroupTraitPath.Contains(OwnedTrait.AssetPath))
                {
                    ListGroupTraitPath.Add(OwnedTrait.AssetPath);
                }
            }
        }

        private static bool HasCreatureTraitPath(List<string> ListTraitPath, string Path)
        {
            foreach (string TraitPath in ListTraitPath)
            {
                if (string.Equals(TraitPath.Replace('\\', '/'), Path, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public void RefreshPassiveBonuses()
        {
            Inventory.ResetPassiveBonuses();
            DicProficiencyItemBonus.Clear();
            Combat.StatusSpeedBonusFeet = 0;
            Movement.ResetPassiveMovement();
            Combat.Hardness = 0;
            Combat.ClearSaveStatusBonuses();
            Combat.ClearConditionReliefs();
            Combat.ClearQuickenedActions();
            Combat.ClearFreeFirstActions();
            Combat.Focus.FullRefocusRecovery = false;
            Combat.Focus.GrantedPoints = 0;
            Combat.Focus.AmpRefocusPoints = 0;
            Combat.UnarmedAttack = null;
            Combat.LeapHorizontalBonusFeet = 0;
            Combat.LeapsTwiceAsFar = false;
            Combat.FarShot = false;
            Combat.SightTraining.Clear();
            Combat.AddedActionTraits.Clear();
            Combat.CheckTraits.Clear();
            Combat.ListCheckFortuneTraitPath.Clear();
            Combat.ListCheckWorth.Clear();
            Combat.ListManeuverAttackPenalty.Clear();
            Combat.WildSkills.Clear();
            Combat.IgnoredMoveCost = 0;
            Combat.IgnoresHazardousTerrain = false;
            Combat.SteadyCastingDifficulty = 0;
            Combat.LeapVerticalBonusFeet = 0;
            Combat.JumpDistanceBonusFeet = 0;
            Combat.JumpDifficultyReduction = 0;
            Combat.LongJumpBonusFeet = 0;
            Combat.FallWallAdjacencyFeet = 0;
            Combat.TemporaryStrideSupport = false;
            Combat.InitiativeStanceChoice = false;
            Combat.StartTurnStanceChoice = false;
            Combat.DeniesAdvantage = false;
            Combat.ListInitiativeSkill.Clear();
            Combat.FlanksFromAnySide = false;
            Combat.CannotFlank = false;
            Combat.ListPassiveSense.Clear();
            Combat.ListPersistentTolerance.Clear();
            Combat.ListTreatmentAid.Clear();
            Combat.ListPatientCare.Clear();
            Combat.TrueSight = null;
            Combat.AddedDyingLimit = 0;
            Combat.RecoveryDifficultyReduction = 0;
            Combat.RecoversSteadily = false;
            Combat.ListPassiveRollBonus.Clear();
            Combat.ListSeekBonus.Clear();
            Combat.ListRunningSpeed.Clear();
            Combat.ListCoverTerrain.Clear();
            Combat.SwimSpeedFeet = 0;
            Combat.FinnedLandSpeedFeet = 0;
            Combat.SwimSpeedBonusFeet = 0;
            Combat.SwimCheckBonusFeet = 0;
            Combat.OwnFlySpeedFeet = 0;
            Combat.FliesAtLandSpeed = false;
            Combat.BurrowSpeedFeet = 0;
            Combat.OwnLeapFeet = 0;
            Combat.JumpsWithoutRunUp = false;
            Combat.IgnoresArmorSpeedPenalty = false;
            Combat.SpeedPenaltyReliefFeet = 0;
            Combat.CrossesWaterSlowly = false;
            Combat.WoundedSpeedBonusFeet = 0;
            Combat.ListIgnoredTerrainTraitPath.Clear();
            Combat.SpaceSharing.Clear();
            Combat.StepsIntoDifficultTerrain = false;
            Combat.OwnInitiativeBonus = 0;
            Combat.WinsInitiativeTies = false;
            Combat.ClearConditionSoftenings();
            Combat.ClearRestRecoveries();
            Combat.ClearConditionDecreases();
            Afflictions.ListRecovery.Clear();
            HealthRecovery.SleepMultiplier = 1;
            HealthRecovery.SleepHitPointsPerLevel = 0;
            Combat.ListUnderstandingTraitPath.Clear();
            Combat.FlanksWithCompanions = false;
            Combat.PointedOutDifficulty = 0;
            Combat.FeintsWithThrownWeapons = false;
            Combat.MovesShortWithoutOpening = false;
            Combat.JumpsWithoutOpening = false;
            Combat.StridesOverAir = false;
            Combat.SneaksSurely = false;
            Combat.HidesInFog = false;
            Combat.HidesInPlainSight = false;
            Combat.SneakBonusFeet = 0;
            Combat.SneaksInOpen = false;
            Combat.SneaksInDimLight = false;
            Combat.HidesBehindAllies = false;
            Combat.HidesBehindLargerCreatures = false;
            Combat.ImprovesCreatureCover = false;
            Combat.UsesUntrainedActions = false;
            Combat.UntrainedActionBonus = 0;
            Combat.ListCheckImprovement.Clear();
            Combat.ListOpponentCheckChange.Clear();
            Combat.ListPassiveImmunity.Clear();
            Combat.ListSparedWoundName.Clear();
            Combat.BlendsWhenConcealed = false;
            Combat.BlendsInFog = false;
            Combat.CoversInDifficultTerrain = false;
            Combat.SeekerDazzleName = string.Empty;
            Combat.ShadowReactionName = string.Empty;
            Combat.SavesFirstInAreas = false;
            Combat.TakesLeastDamage = false;
            Combat.AllyJumpBoost = null;
            UnarmedAttacks.RecoverAttacks();
            Combat.ListHandlessManeuver.Clear();
            Combat.ArmorStealthReduction = 0;
            Combat.CrawlSpeedPercent = 0;
            Combat.GuardsWhileProne = false;
            Combat.SneaksAtFullSpeed = false;
            Combat.ClearEscapeAttackPenalties();
            Combat.LongJumpMultiplier = 1;
            Combat.HighJumpsAsFar = false;
            Combat.WallHolds.Clear();
            Combat.ClearWaterStride();
            Combat.LockTries = 1;
            Combat.AssuredChecks.Clear();
            Combat.KnowledgeTraining.Clear();
            SocialTraining.Clear();
            TheftTraining.Clear();
            Combat.ClearSkillSubstitutes();
            Combat.StudyMinutes = 0;
            Combat.ImprovesStudySuccess = false;
            Combat.StudyRetryDays = 0;
            Combat.InterferingReactionName = "";
            Combat.IsReadyToInterfere = false;
            Combat.DisarmsWithThievery = false;
            Combat.RecallKnowledgeBonus = 0;
            Combat.ListOpeningConditionName.Clear();
            Combat.ThrownRangeBonusFeet = 0;
            Combat.ThrownIncrementPenalty = PracticeMath.IncrementPenalty;
            Combat.AthleticsManeuverSizeLimit = 1;
            Combat.FirstStrikeFortuneFloor = 0;
            Combat.MovementReactionArmor = 0;
            Combat.RaisedShieldSavingThrows = string.Empty;
            Combat.ExtraReactions.BeginRefresh();
            Combat.GrantedReactions.BeginRefresh();
            Combat.ListCompanionCastShare.Clear();
            Combat.ListAnyCreatureKnowledgeSkillPath.Clear();
            if (!LivesByMaster())
            {
                Vitality.SparesWorst = false;
            }

            Combat.RangedReactionFeet = 0;
            Combat.ClearWeaponTrainings();
            Combat.ShieldHardnessBonus = 0;
            Combat.ListWeaponReach.Clear();
            Combat.TouchSpellReachFeet = 0;
            Combat.PassiveClumsiness = 0;
            Combat.SpellRecognitionPenalty = 0;
            CharacterAncestry.CharacterSizes PreviousPassiveSize = CreatureSize.GetLargestPassiveSize();
            CreatureSize.ClearPassiveGrowths();
            Combat.ReinforcedShieldHardness = 0;
            Combat.ManeuversWithoutFreeHand = false;
            Combat.ListManeuverSkill.Clear();
            Combat.OffGuardCheckBonus = 0;
            Combat.MonasticManeuversWithoutFreeHand = false;
            Combat.SpellSpecialties.Clear();
            Combat.ClearMeleeStrikeSubstitutions();
            Combat.ClearStanceDexterityCaps();
            Combat.ClearStanceBonuses();
            Combat.Vision = CreatureVision.Visions.Normal;
            EquipCapabilities();

            HashSet<Trait> AppliedTraits = new HashSet<Trait>();
            List<SpellTraitSwap> ListTraitSwap = ActiveSpells.GetTraitSwaps(null);
            HashSet<string> AppliedTraitPaths = GetReplacedTraitPaths(ListTraitSwap);
            if (Ancestry != null)
            {
                ApplyPassiveTraits(Ancestry.ListTraits, AppliedTraits, AppliedTraitPaths);
            }

            foreach (CharacterHeritage OwnHeritage in GetHeritages())
            {
                ApplyPassiveTraits(OwnHeritage.ListTraits, AppliedTraits, AppliedTraitPaths);
            }

            if (Background != null)
            {
                ApplyPassiveTraits(Background.ListTraits, AppliedTraits, AppliedTraitPaths);
            }
            if (Class != null)
            {
                ApplyPassiveTraits(Class.ListTraits, AppliedTraits, AppliedTraitPaths);
            }
            if (Costume != null)
            {
                ApplyPassiveTraits(Costume.ListTrait, AppliedTraits, AppliedTraitPaths);
            }
            ApplyPassiveTraits(Combat.ListCombatTrait, AppliedTraits, AppliedTraitPaths);
            List<Trait> ListWornTrait = new List<Trait>();
            Inventory.CopyWornTraits(ListWornTrait);
            ApplyPassiveTraits(ListWornTrait, AppliedTraits, AppliedTraitPaths);
            foreach (SpellTraitSwap ActiveSwap in ListTraitSwap)
            {
                ApplyPassiveSkills(ActiveSwap.GainedTrait.ListActiveSkill);
            }

            foreach (Feat OwnedFeat in ListFeat)
            {
                ApplyPassiveSkills(OwnedFeat.ListActiveSkill);
            }

            foreach (Feat GrantedFeat in ActiveSpells.GetGrantedFeats())
            {
                ApplyPassiveSkills(GrantedFeat.ListActiveSkill);
            }

            ActiveSpells.ApplyPassiveBonuses();
            Combat.ExtraReactions.EndRefresh();
            Combat.UpdateOwnFlight();
            if (CreatureSize.GetLargestPassiveSize() != PreviousPassiveSize)
            {
                Animation.RefreshBodySize();
            }
        }

        private void ApplyPassiveTraits(List<Trait> ListTraits, HashSet<Trait> AppliedTraits, HashSet<string> AppliedTraitPaths)
        {
            if (ListTraits == null)
            {
                return;
            }

            foreach (Trait ActiveTrait in ListTraits)
            {
                if (ActiveTrait == null || !AppliedTraits.Add(ActiveTrait))
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(ActiveTrait.AssetPath) && !AppliedTraitPaths.Add(ActiveTrait.AssetPath))
                {
                    continue;
                }

                ApplyPassiveSkills(ActiveTrait.ListActiveSkill);
            }
        }

        // The skills of one source give the character their bonuses, as those of a feat or of a spell that lasts on it.
        public void ApplyPassiveSkills(List<BaseAutomaticSkill> ListPassiveSkill)
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            foreach (BaseAutomaticSkill ActiveSkill in ListPassiveSkill)
            {
                // Written before each skill: an effect can refresh the bonuses of another character.
                BattleContext.Self = this;
                BattleContext.Opponent = null;
                BattleContext.Roll = null;
                ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.RefreshPassiveBonusesRequirementName);
            }
        }

        // The paths of the traits that no longer act for the character, which spells replace with others.
        private static HashSet<string> GetReplacedTraitPaths(List<SpellTraitSwap> ListTraitSwap)
        {
            HashSet<string> SetReplacedTraitPath = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (SpellTraitSwap ActiveSwap in ListTraitSwap)
            {
                SetReplacedTraitPath.UnionWith(ActiveSwap.ListReplacedTraitPath);
            }

            return SetReplacedTraitPath;
        }

        // The traits of its class and those it was granted that act for the character, with those spells give it instead of others. The ones other creatures share with it
        // aren't among them (CharacterActiveSpells.GetSharedTraits).
        public List<Trait> GetActingTraits()
        {
            return GetActingTraits(null);
        }

        // ActingSpell: a spell being cast or weighed whose trait counts already. Null for none.
        public List<Trait> GetActingTraits(ActiveSpell ActingSpell)
        {
            List<SpellTraitSwap> ListTraitSwap = ActiveSpells.GetTraitSwaps(ActingSpell);
            HashSet<string> SetReplacedTraitPath = GetReplacedTraitPaths(ListTraitSwap);
            List<Trait> ListActingTrait = new List<Trait>();
            AddActingTraits(Combat.ListCombatTrait, SetReplacedTraitPath, ListActingTrait);
            AddActingTraits(Class.ListTraits, SetReplacedTraitPath, ListActingTrait);
            foreach (SpellTraitSwap ActiveSwap in ListTraitSwap)
            {
                ListActingTrait.Add(ActiveSwap.GainedTrait);
            }

            return ListActingTrait;
        }

        private static void AddActingTraits(List<Trait> ListSourceTrait, HashSet<string> SetReplacedTraitPath, List<Trait> ListActingTrait)
        {
            foreach (Trait SourceTrait in ListSourceTrait)
            {
                if (SourceTrait != null && !SetReplacedTraitPath.Contains(SourceTrait.AssetPath))
                {
                    ListActingTrait.Add(SourceTrait);
                }
            }
        }

        // Every automatic skill the traits and feats of the character give it, with the feats spells grant it. A trait the character has from two sources counts once.
        public List<BaseAutomaticSkill> GetTraitSkills()
        {
            return GetTraitSkills(null);
        }

        // ActingSpell: a spell being cast whose trait counts already. Null for none.
        public List<BaseAutomaticSkill> GetTraitSkills(ActiveSpell ActingSpell)
        {
            List<BaseAutomaticSkill> ListTraitSkill = new List<BaseAutomaticSkill>();
            HashSet<Trait> AddedTraits = new HashSet<Trait>();
            List<SpellTraitSwap> ListTraitSwap = ActiveSpells.GetTraitSwaps(ActingSpell);
            HashSet<string> AddedTraitPaths = GetReplacedTraitPaths(ListTraitSwap);
            if (Ancestry != null)
            {
                AddTraitSkills(Ancestry.ListTraits, AddedTraits, AddedTraitPaths, ListTraitSkill);
            }

            foreach (CharacterHeritage OwnHeritage in GetHeritages())
            {
                AddTraitSkills(OwnHeritage.ListTraits, AddedTraits, AddedTraitPaths, ListTraitSkill);
            }

            if (Background != null)
            {
                AddTraitSkills(Background.ListTraits, AddedTraits, AddedTraitPaths, ListTraitSkill);
            }

            if (Class != null)
            {
                AddTraitSkills(Class.ListTraits, AddedTraits, AddedTraitPaths, ListTraitSkill);
            }

            if (Costume != null)
            {
                AddTraitSkills(Costume.ListTrait, AddedTraits, AddedTraitPaths, ListTraitSkill);
            }

            AddTraitSkills(Combat.ListCombatTrait, AddedTraits, AddedTraitPaths, ListTraitSkill);
            List<Trait> ListWornTrait = new List<Trait>();
            Inventory.CopyWornTraits(ListWornTrait);
            AddTraitSkills(ListWornTrait, AddedTraits, AddedTraitPaths, ListTraitSkill);
            foreach (SpellTraitSwap ActiveSwap in ListTraitSwap)
            {
                ListTraitSkill.AddRange(ActiveSwap.GainedTrait.ListActiveSkill);
            }

            AddTraitSkills(ActiveSpells.GetSharedTraits(), AddedTraits, AddedTraitPaths, ListTraitSkill);
            foreach (Feat OwnedFeat in ListFeat)
            {
                ListTraitSkill.AddRange(OwnedFeat.ListActiveSkill);
            }

            foreach (Feat GrantedFeat in ActiveSpells.GetGrantedFeats())
            {
                ListTraitSkill.AddRange(GrantedFeat.ListActiveSkill);
            }

            return ListTraitSkill;
        }

        // The spells the character has from its sources: those it knows, then those it prepared from a spell list without knowing them, as a cleric does.
        public List<Spell> GetKnownAndPreparedSpells()
        {
            List<Spell> ListOwnedSpell = new List<Spell>();
            foreach (KnownSpell OwnedSpell in Spells.GetSpells())
            {
                // One known in several ways counts once.
                if (Spells.GetKnownSpell(OwnedSpell.LearnedSpell.RelativePath) == OwnedSpell)
                {
                    ListOwnedSpell.Add(OwnedSpell.LearnedSpell);
                }
            }

            foreach (Spell PreparedSpell in Combat.PreparedSlots.GetPreparedSpells())
            {
                if (!Spells.Knows(PreparedSpell.RelativePath))
                {
                    ListOwnedSpell.Add(PreparedSpell);
                }
            }

            return ListOwnedSpell;
        }

        // The spells it casts as reactions, and the class actions its feats let it use as reactions.
        public List<Spell> GetReactionSpells()
        {
            List<Spell> ListReactionSpell = new List<Spell>(Combat.GrantedReactions.ListReaction);
            foreach (Spell OwnedSpell in GetKnownAndPreparedSpells())
            {
                if (OwnedSpell.CastingTime == Spell.CastingTimes.Reaction)
                {
                    ListReactionSpell.Add(OwnedSpell);
                }
            }

            return ListReactionSpell;
        }

        // The reactions the character can use: the skills its traits give it, those the lasting spells on it give it, and those of its reaction spells and actions.
        // An offer keeps the ones that act at its moment.
        public List<CharacterReaction> GetReactions()
        {
            List<CharacterReaction> ListReaction = new List<CharacterReaction>();
            foreach (BaseAutomaticSkill TraitSkill in GetTraitSkills())
            {
                ListReaction.Add(new CharacterReaction(this, TraitSkill, TraitSkill.Description, null));
            }

            ActiveSpells.AddReactions(ListReaction);

            foreach (Spell OfferedSpell in GetReactionSpells())
            {
                CastableSpell ReactionSpell = new CastableSpell(this, OfferedSpell);
                // A psi cantrip its user can amp is offered amped first, as the AI amps one while it has a Focus Point. A spell with options is offered once
                // per option, as a prediction of success or of failure.
                bool CanAmp = ReactionSpell.CanAmpAsReaction();
                List<string> ListCastChoice = ReactionSpell.GetReactionCastChoices();
                foreach (BaseAutomaticSkill SpellSkill in OfferedSpell.ListActiveSkill)
                {
                    if (CanAmp)
                    {
                        ListReaction.Add(new CharacterReaction(this, SpellSkill, OfferedSpell.Name + " (amped)", ReactionSpell.CreateAmped()));
                    }

                    foreach (string CastChoice in ListCastChoice)
                    {
                        ListReaction.Add(new CharacterReaction(this, SpellSkill, OfferedSpell.Name + " (" + CastChoice + ")", ReactionSpell.CreateWithChoice(CastChoice)));
                    }

                    if (ListCastChoice.Count == 0)
                    {
                        ListReaction.Add(new CharacterReaction(this, SpellSkill, OfferedSpell.Name, ReactionSpell));
                    }
                }
            }

            return ListReaction;
        }

        // True when the character has a reaction for the moment, from a trait or a reaction spell, whether or not its other requirements are met now.
        public bool HasReactionForMoment(string MomentRequirementName)
        {
            foreach (CharacterReaction OwnedReaction in GetReactions())
            {
                if (LifeSimRequirement.HasRequirement(OwnedReaction.ReactionSkill, MomentRequirementName))
                {
                    return true;
                }
            }

            return false;
        }

        private void AddTraitSkills(List<Trait> ListTraits, HashSet<Trait> AddedTraits, HashSet<string> AddedTraitPaths, List<BaseAutomaticSkill> ListTraitSkill)
        {
            if (ListTraits == null)
            {
                return;
            }

            foreach (Trait SourceTrait in ListTraits)
            {
                if (SourceTrait == null || !AddedTraits.Add(SourceTrait))
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(SourceTrait.AssetPath) && !AddedTraitPaths.Add(SourceTrait.AssetPath))
                {
                    continue;
                }

                ListTraitSkill.AddRange(SourceTrait.ListActiveSkill);
            }
        }

        public int GetProficiencyItemBonus(string ProficiencyPath)
        {
            DicProficiencyItemBonus.TryGetValue(ProficiencyPath, out int Bonus);
            if (MasterStatistics.SharesItemBonuses)
            {
                Bonus = Math.Max(Bonus, Combat.Owner.GetProficiencyItemBonus(ProficiencyPath));
            }

            return Bonus;
        }

        public void RaiseProficiencyRank(string ProficiencyPath, Proficiency.ProficiencyRanks Rank)
        {
            Proficiency ProficiencyDefinition;
            if (DicProficiencyLevelByName.TryGetValue(ProficiencyPath, out ProficiencyLink CurrentLink))
            {
                if (CurrentLink.ProficiencyRank >= Rank)
                {
                    return;
                }
                ProficiencyDefinition = CurrentLink.LinkedProficiency;
            }
            else
            {
                ProficiencyDefinition = new Proficiency(ProficiencyPath);
            }

            ProficiencyLink UpgradedLink = new ProficiencyLink(ProficiencyPath)
            {
                LinkedProficiency = ProficiencyDefinition,
                ProficiencyRank = Rank,
            };
            UpgradedLink.ComputeStatBonuses(this);
            DicProficiencyLevelByName[ProficiencyPath] = UpgradedLink;
        }

        public void RaiseProficiencyItemBonus(string ProficiencyPath, int Bonus)
        {
            if (!string.IsNullOrEmpty(ProficiencyPath) && Bonus > GetProficiencyItemBonus(ProficiencyPath))
            {
                DicProficiencyItemBonus[ProficiencyPath] = Bonus;
            }
        }

        public void Update(GameTime gameTime)
        {
            Animation.AdvanceBodyLoad();
            TimedActivity.Update();
            ActiveSpells.AdvanceWorldTime();
            if (SceneHold != null)
            {
                return;
            }

            Companions.UpdatePresence();
        
            HealthRecovery.SleepingSeconds = 0d;
            if (gameTime != null)
            {
                Movement.BedRest.Advance(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Movement.Pickup.Advance(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Movement.GroundMoves.Update(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                if (Movement.HandingItem)
                {
                    Movement.Handover.Advance(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                }
            }
        
            if (gameTime != null)
            {
                HealthRecovery.AdvanceMealRecovery(HealthRecovery.RecoveryHours(gameTime.ElapsedGameTime.TotalSeconds));
                Inventory.BurnLights(HealthRecovery.RecoveryHours(gameTime.ElapsedGameTime.TotalSeconds));
                Afflictions.AdvanceWorldTime(HealthRecovery.RecoveryHours(gameTime.ElapsedGameTime.TotalSeconds));
                WorldRounds.AdvanceWorldTime(HealthRecovery.RecoveryHours(gameTime.ElapsedGameTime.TotalSeconds));
                ConditionRules.EndConditionsWithoutAnchor(this);
                ActiveSpells.EndSpellsAboveHitPoints();
                ConditionRules.FollowSpellAnchors(this, false);
                ConditionRules.RefreshDrainedHitPoints(this);
            }
        
            UpdateLife(gameTime);
            if (gameTime != null)
            {
                double Seconds = gameTime.ElapsedGameTime.TotalSeconds;
                HealthRecovery.AdvanceHealthRecovery(HealthRecovery.RecoveryHours(System.Math.Max(0d, Seconds - HealthRecovery.SleepingSeconds)), false);
            }
        }

        void UpdateLife(GameTime gameTime)
        {
            if (gameTime != null)
            {
                RealTimeCombat.Tick(this, gameTime.ElapsedGameTime.TotalSeconds);
                HealthRecovery.AdvanceWaking(HealthRecovery.RecoveryHours(gameTime.ElapsedGameTime.TotalSeconds));
            }

            if (CurrentHP <= 0 && (MaxHP > 0 || Combat.Dying || Combat.KnockedOut))
            {
                Orders.ReleaseFurnitureReservations();
                Orders.EnterIncapacitated();
                return;
            }

            if (Life.Away.Busy)
            {
                Orders.ReleaseFurnitureReservations();
                return;
            }

            if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().Update(gameTime);
                return;
            }

            AI.UpdatePerception(gameTime);

            if (Movement.HandingItem)
            {
                AI.AdvanceNeeds(gameTime, WorldStream.DungeonPlaces.GetPlaceOf(this) != null);
                return;
            }

            if (Combat.IsInCombat && AI.TurnBased)
            {
                return;
            }

            if (Movement.GroundMoves.IsGettingUp())
            {
                AI.AdvanceNeeds(gameTime, WorldStream.DungeonPlaces.GetPlaceOf(this) != null);
                return;
            }

            Orders.WatchCommittedPlan(gameTime);
            DoorYield.Consider(this);
            AI.AdvanceNeeds(gameTime, WorldStream.DungeonPlaces.GetPlaceOf(this) != null);

            Orders.UpdateOrders(gameTime);
        }


        public void AddKnowledge(KnowledgeInfo KnowledgeToAdd)
        {
            KnowledgeContainer CurrentUnitContainer = RootKnowledgeContainer;

            CurrentUnitContainer.AddKnowledge(KnowledgeToAdd);

            foreach (string ActiveTag in KnowledgeToAdd.ArrayTags)
            {
                CurrentUnitContainer = RootKnowledgeContainer;

                CurrentUnitContainer.AddKnowledge(KnowledgeToAdd);

                string[] ArraySubFolders = ActiveTag.Split(new[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string ActiveFolder in ArraySubFolders)
                {
                    KnowledgeContainer NewContainer;
                    if (!CurrentUnitContainer.DicFolderByName.TryGetValue(ActiveFolder, out NewContainer))
                    {
                        NewContainer = new KnowledgeContainer(ActiveFolder);
                        CurrentUnitContainer.DicFolderByName.Add(ActiveFolder, NewContainer);
                        CurrentUnitContainer.ListFolder.Add(NewContainer);
                    }

                    CurrentUnitContainer = NewContainer;

                    CurrentUnitContainer.AddKnowledge(KnowledgeToAdd);
                }
            }
        }

        public bool HasKnowledge(string KnowledgeName)
        {
            return RootKnowledgeContainer.HasItem(KnowledgeName);
        }

        public bool HasKnowledgeInCategory(string KnowledgeCategory)
        {
            if (AI.Belief != null && AI.Belief.HasCategory(KnowledgeCategory))
            {
                return true;
            }

            return RootKnowledgeContainer.ContainsCategory(KnowledgeCategory);
        }

        public CharacterRelationship RelationshipWith(PlayerCharacter Other)
        {
            if (Other == null)
            {
                return null;
            }

            if (!DicRelationshipByCharacter.TryGetValue(Other, out CharacterRelationship Bond))
            {
                Bond = new CharacterRelationship(Other);
                DicRelationshipByCharacter.Add(Other, Bond);
            }

            return Bond;
        }

        public override void Draw(CustomSpriteBatch g, Matrix View)
        {
            throw new NotImplementedException();
        }

        public PlayerCharacter Copy()
        {
            PlayerCharacter Body = new PlayerCharacter(null, null, Vector3.Zero);
            Body.Name = Name;
            Body.Combat.Side = Combat.Side;
            Body.Combat.PrintedArmor = Combat.PrintedArmor;
            Body.Combat.Creature = Combat.Creature;
            Body.Combat.AC = Combat.AC;
            Body.Combat.Hardness = Combat.Hardness;
            Body.MaxHP = MaxHP;
            Body.CurrentHP = MaxHP;
            Body.Combat.SpeedFeet = Combat.SpeedFeet;
            Body.Combat.StatusSpeedBonusFeet = Combat.StatusSpeedBonusFeet;
            Body.Combat.Perception = Combat.Perception;
            Body.Combat.Fortitude = Combat.Fortitude;
            Body.Combat.Reflex = Combat.Reflex;
            Body.Combat.Will = Combat.Will;
            Body.Combat.Athletics = Combat.Athletics;
            Body.Combat.CreatureTrait = Combat.CreatureTrait;
            Body.Level = Level;
            Body.STR = STR;
            Body.DEX = DEX;
            Body.CON = CON;
            Body.INT = INT;
            Body.WIS = WIS;
            Body.CHA = CHA;
            Body.Combat.DexCap = Combat.DexCap;
            Body.Combat.ItemArmor = Combat.ItemArmor;
            Body.Combat.ArmorProficiency = Combat.ArmorProficiency;
            Body.AutomaticBonuses.CopyFrom(AutomaticBonuses);
            Body.ListLevelGain.AddRange(ListLevelGain);
            Body.DicProficiencyLevelByName = DicProficiencyLevelByName;
            Body.Ancestry = Ancestry;
            Body.Class = Class;
            Body.KeyAttribute = KeyAttribute;
            foreach (KeyValuePair<string, string> ActiveSelection in DicLevelUpSelection)
            {
                Body.DicLevelUpSelection.Add(ActiveSelection.Key, ActiveSelection.Value);
            }
            Body.Combat.CopySaveModifiers(Combat);
            Body.Combat.CopyConditionReliefs(Combat);
            Body.Combat.Weapon = FightRoll.CopyWeapon(Combat.Weapon);
            Body.Combat.OtherWeapon = FightRoll.CopyWeapon(Combat.OtherWeapon);
            Body.Combat.ListCombatTrait = new List<Trait>(Combat.ListCombatTrait);
            Body.ListGrantedLevelUpTrait.AddRange(ListGrantedLevelUpTrait);
            Body.ListFeat.AddRange(ListFeat);
            Body.ListTraitCapability.AddRange(ListTraitCapability);
            Body.Uncommanded.CopyFrom(Uncommanded);
            Body.Spells.CopyFrom(Spells);
            Body.StudiedSpells.CopyFrom(StudiedSpells);
            for (int C = 0; C < Combat.Conditions.Count; C++)
            {
                ActiveCondition Source = Combat.Conditions[C];
                ActiveCondition Copy = new ActiveCondition();
                Copy.Name = Source.Name;
                Copy.Value = Source.Value;
                Copy.Floor = Source.Floor;
                Copy.Status = Source.Status;
                Copy.StatusAmount = Source.StatusAmount;
                Copy.Circumstance = Source.Circumstance;
                Copy.CircumstanceValue = Source.CircumstanceValue;
                Copy.Actions = Source.Actions;
                Copy.FlatCheck = Source.FlatCheck;
                Copy.CastCheck = Source.CastCheck;
                Copy.SightCheck = Source.SightCheck;
                Copy.Clock = Source.Clock;
                Copy.Rounds = Source.Rounds;
                Copy.Flag = Source.Flag;
                Copy.Speed = Source.Speed;
                Copy.LosesReaction = Source.LosesReaction;
                Copy.ActionLossOverlap = Source.ActionLossOverlap;
                Copy.Help = Source.Help;
                Copy.Weight = Source.Weight;
                Copy.WeaknessTypes = Source.WeaknessTypes;
                Copy.InteractionsToEnd = Source.InteractionsToEnd;
                Copy.LastsWithCondition = Source.LastsWithCondition;
                Copy.NoHostileActionsAgainstSource = Source.NoHostileActionsAgainstSource;
                Copy.PenaltiesAgainstSourceOnly = Source.PenaltiesAgainstSourceOnly;
                Copy.RecoverySave = Source.RecoverySave;
                Copy.RecoveryDifficulty = Source.RecoveryDifficulty;
                Copy.RecoveryReducesRounds = Source.RecoveryReducesRounds;
                Copy.RecoveryIncapacitationRank = Source.RecoveryIncapacitationRank;
                Copy.RecoveryAtSourceTurnStart = Source.RecoveryAtSourceTurnStart;
                Copy.StatusPenaltyTraitPaths = Source.StatusPenaltyTraitPaths;
                Copy.SourceDifficulty = Source.SourceDifficulty;
                Copy.FloorNeedsSourceSight = Source.FloorNeedsSourceSight;
                Copy.InteractionCheck = Source.InteractionCheck;
                Copy.QuickenedActions = Source.QuickenedActions;
                Copy.Misfortune = Source.Misfortune;
                Copy.Source = Source.Source;
                Copy.OriginSpell = Source.OriginSpell;
                Copy.OriginCreature = Source.OriginCreature;
                Copy.Asset = Source.Asset;
                Body.Combat.Conditions.Add(Copy);
            }

            for (int D = 0; D < Combat.Defenses.Count; D++)
            {
                Body.Combat.Defenses.Add(Combat.Defenses[D].Copy());
            }

            Body.Combat.SpeedPenaltyFeet = Combat.SpeedPenaltyFeet;
            Body.Combat.SeesConcealed = Combat.SeesConcealed;
            Body.Combat.Vision = Combat.Vision;
            Body.Combat.DrainedHitPoints = Combat.DrainedHitPoints;
            return Body;
        }
    }

}
