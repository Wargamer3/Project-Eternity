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

    public class PlayerCharacter : Object3D
    {
        public enum CharacterStats { STR, DEX, CON, INT, WIS, CHA, Free }
        public enum CharacterSexes { Male, Female }

        public enum SurfaceType { Normal, Ice, Mud }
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
        public CharacterDeity Deity;
        public CharacterHeritage Heritage;
        public int Age;
        public CharacterSexes CharacterSex;
        public List<Language> ListLanguage;

        public string ID;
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
        public int STR;
        public int CON;
        public int DEX;
        public int INT;
        public int WIS;
        public int CHA;
        public Dictionary<string, ProficiencyLink> DicProficiencyLevelByName;
        public Dictionary<string, int> DicExtraStatByName;
        public Dictionary<string, CharacterSkill> DicSkillByName;


        public Dictionary<string, QuoteSet> DicAttackQuoteSet;

        public QuoteSet[] ArrayBaseQuoteSet;

        public List<string> ListQuoteSetVersusName;

        public readonly CharacterInventory Inventory;
        private KnowledgeContainer RootKnowledgeContainer;
        public ActionLogHolder Logs;

        public readonly LifeSimCharacterParams SharedMapContex;

        public Camera3D Camera;

        public Color Color;

        public int Happiness => Motives.Happiness(this);

        public readonly LifeSheet Life;
        public double SwingRemaining;
        public double SimHour;
        public int DayAttackBonus;
        public int DayCraftBonus;
        public string PartyId = "";
        public string TownPersonId = "";
        public int CityId = -1;

        public Dictionary<PlayerCharacter, CharacterRelationship> DicRelationshipByCharacter;

        public readonly CharacterRendering Rendering;
        public DungeonCharacterMind DungeonMind { get; internal set; }
        public readonly CharacterHealthRecovery HealthRecovery;
        internal readonly CharacterFurniturePrivacy FurniturePrivacy;

        public readonly CharacterAI AI;
        public readonly CharacterOrders Orders;
        public readonly CharacterAISelection AISelection;
        public readonly CharacterNavigation Navigation;
        public readonly CharacterMovement Movement;
        public readonly CharacterAnimation Animation;
        public readonly CharacterCombat Combat;

        public PlayerCharacter(NavMapGameManager MapManager, MapInfo CurrentMapInfo, Vector3 WorldPosition)
        {
            AI = new CharacterAI(this);
            Orders = new CharacterOrders(this);
            AISelection = new CharacterAISelection(this);
            Navigation = new CharacterNavigation(this);
            Movement = new CharacterMovement(this);
            Animation = new CharacterAnimation(this);
            Combat = new CharacterCombat(this);
            Rendering = new CharacterRendering(this);
            HealthRecovery = new CharacterHealthRecovery(this);
            FurniturePrivacy = new CharacterFurniturePrivacy(this);
            DicRelationshipByCharacter = new Dictionary<PlayerCharacter, CharacterRelationship>();
            ArrayBaseQuoteSet = new QuoteSet[6];
            Life = new LifeSheet();
            SharedMapContex = new LifeSimCharacterParams(this, MapManager, CurrentMapInfo);
            Movement.SetPosition(WorldPosition);

            DicExtraStatByName = new Dictionary<string, int>();
            ListActionMenuChoice = new ActionPanelHolderLifeSim(MapManager);
            DicProficiencyLevelByName = new Dictionary<string, ProficiencyLink>();

            ArrayRelationshipBonus = new BaseAutomaticSkill[0];

            Inventory = new CharacterInventory();
            RootKnowledgeContainer = new KnowledgeContainer("Root");
            Logs = new ActionLogHolder();

            Ancestry = new CharacterAncestry();
            Background = new CharacterBackground();
            Class = new CharacterClass();
            Deity = new CharacterDeity();
        }

        public PlayerCharacter(string CharacterPath, ContentManager Content, NavMapGameManager MapManager = null, MapInfo CurrentMapInfo = null)
        {
            AI = new CharacterAI(this);
            Orders = new CharacterOrders(this);
            AISelection = new CharacterAISelection(this);
            Navigation = new CharacterNavigation(this);
            Movement = new CharacterMovement(this);
            Animation = new CharacterAnimation(this);
            Combat = new CharacterCombat(this);
            Rendering = new CharacterRendering(this);
            HealthRecovery = new CharacterHealthRecovery(this);
            FurniturePrivacy = new CharacterFurniturePrivacy(this);
            DicRelationshipByCharacter = new Dictionary<PlayerCharacter, CharacterRelationship>();
            ArrayBaseQuoteSet = new QuoteSet[6];
            Life = new LifeSheet();
            RelativePath = CharacterPath;
            SharedMapContex = new LifeSimCharacterParams(this, MapManager, CurrentMapInfo);
        
            DicExtraStatByName = new Dictionary<string, int>();
            ListActionMenuChoice = new ActionPanelHolderLifeSim(MapManager);
            DicProficiencyLevelByName = new Dictionary<string, ProficiencyLink>();
        
            ArrayRelationshipBonus = new BaseAutomaticSkill[0];
        
            Inventory = new CharacterInventory();
            RootKnowledgeContainer = new KnowledgeContainer("Root");
            Logs = new ActionLogHolder();
        
            string CharacterFilePath = Path.Combine("Content", "Life Sim", "Characters", CharacterPath + ".pec");
            Combat.CombatFactionId = CombatRelations.LoadCharacterFactionId(CharacterFilePath);
            Combat.CombatSpellLoadout = SpellLoadout.Load(CharacterFilePath);
            Combat.StartingCombatLoadout = CharacterCombatLoadout.Load(CharacterFilePath);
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
                    Animation.WearSelectedBodyModel(GameScreen.GraphicsDevice);
                    RotationMatrix = Matrix.CreateFromAxisAngle(Vector3.UnitY, 0);
                }
            }
        
        
            BR.Close();
            FS.Close();
        }

        public void Init()
        {
            RotationMatrix = Matrix.CreateFromAxisAngle(Vector3.UnitY, 0f);

            Ancestry.Init(SharedMapContex);
            Background.Init(SharedMapContex);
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

            if (Level < 1 && Combat.StartingCombatLoadout != null && Combat.StartingCombatLoadout.Level > 0)
            {
                Level = Combat.StartingCombatLoadout.Level;
            }

            Combat.PrintedArmor = false;
            UpdateStats();
            if (Combat.StartingCombatLoadout != null && !Combat.StartingCombatLoadoutApplied)
            {
                Combat.StartingCombatLoadout.Apply(this);
                Combat.StartingCombatLoadoutApplied = true;
            }
            if (CurrentHP == 0 && MaxHP > 0)
            {
                CurrentHP = MaxHP;
            }

            AI.InitAI();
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
            if (Combat.StartingCombatLoadout != null)
            {
                Combat.StartingCombatLoadout.RefreshCasting(this);
            }
            Combat.WriteCombatScores();
        }

        public void Update(GameTime gameTime)
        {
            if (DungeonMind != null)
            {
                return;
            }
        
            HealthRecovery.SleepingSeconds = 0d;
            if (gameTime != null)
            {
                Movement.BedRest.Advance(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                Movement.Pickup.Advance(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                if (Movement.HandingItem)
                {
                    Movement.Handover.Advance(this, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                }
            }
        
            if (gameTime != null)
            {
                HealthRecovery.AdvanceMealRecovery(HealthRecovery.RecoveryHours(gameTime.ElapsedGameTime.TotalSeconds));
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
                DungeonCombat.Tick(this, gameTime.ElapsedGameTime.TotalSeconds);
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
                AI.AdvanceNeeds(gameTime);
                return;
            }

            if (Combat.IsInCombat && AI.TurnBased)
            {
                return;
            }

            Orders.WatchCommittedPlan(gameTime);
            DoorYield.Consider(this);
            AI.AdvanceNeeds(gameTime);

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
            Body.Combat.AC = Combat.AC;
            Body.MaxHP = MaxHP;
            Body.CurrentHP = MaxHP;
            Body.Combat.SpeedFeet = Combat.SpeedFeet;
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
            Body.DicProficiencyLevelByName = DicProficiencyLevelByName;
            Body.Ancestry = Ancestry;
            Body.Class = Class;
            Body.Combat.Weapon = FightRoll.CopyWeapon(Combat.Weapon);
            Body.Combat.OtherWeapon = FightRoll.CopyWeapon(Combat.OtherWeapon);
            Body.Combat.Feats = Combat.Feats;
            for (int C = 0; C < Combat.Conditions.Count; C++)
            {
                ActiveCondition Source = Combat.Conditions[C];
                ActiveCondition Copy = new ActiveCondition();
                Copy.Name = Source.Name;
                Copy.Value = Source.Value;
                Copy.Floor = Source.Floor;
                Copy.Status = Source.Status;
                Copy.Circumstance = Source.Circumstance;
                Copy.CircumstanceValue = Source.CircumstanceValue;
                Copy.Actions = Source.Actions;
                Copy.FlatCheck = Source.FlatCheck;
                Copy.CastCheck = Source.CastCheck;
                Copy.Clock = Source.Clock;
                Copy.Rounds = Source.Rounds;
                Copy.Flag = Source.Flag;
                Copy.Speed = Source.Speed;
                Copy.LosesReaction = Source.LosesReaction;
                Copy.Help = Source.Help;
                Copy.Weight = Source.Weight;
                Copy.Source = Source.Source;
                Body.Combat.Conditions.Add(Copy);
            }

            for (int D = 0; D < Combat.Defenses.Count; D++)
            {
                TypedDefense Source = Combat.Defenses[D];
                Body.Combat.Defenses.Add(new TypedDefense { Type = Source.Type, Resistance = Source.Resistance, Weakness = Source.Weakness, Immune = Source.Immune });
            }

            Body.Combat.SpeedPenaltyFeet = Combat.SpeedPenaltyFeet;
            Body.Combat.SeesConcealed = Combat.SeesConcealed;
            return Body;
        }
    }

}
