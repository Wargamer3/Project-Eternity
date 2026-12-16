using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Graphics;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class QuoteSet
    {
        public List<QuoteSetMap> ListMapQuote;

        public QuoteSet()
        {
            ListMapQuote = new List<QuoteSetMap>();
            ListMapQuote.Add(new QuoteSetMap());//Any Map
        }

        public QuoteSet(BinaryReader BR)
        {
            int ListQuoteCount = BR.ReadByte();
            ListMapQuote = new List<QuoteSetMap>(ListQuoteCount);

            for (int I = 0; I < ListQuoteCount; I++)
            {
                ListMapQuote.Add(new QuoteSetMap(BR));
            }

            if (ListQuoteCount == 0)
            {
                ListMapQuote.Add(new QuoteSetMap());//Any Map
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write((byte)ListMapQuote.Count);
            for (int I = 0; I < ListMapQuote.Count; I++)
            {
                ListMapQuote[I].Write(BW);
            }
        }
    }

    public class QuoteSetMap
    {
        public List<QuoteSetVersus> ListQuoteVersus;

        public QuoteSetMap()
        {
            ListQuoteVersus = new List<QuoteSetVersus>();
            ListQuoteVersus.Add(new QuoteSetVersus());//Any Map
        }

        public QuoteSetMap(BinaryReader BR)
        {
            int ListQuoteCount = BR.ReadByte();
            ListQuoteVersus = new List<QuoteSetVersus>(ListQuoteCount);

            for (int I = 0; I < ListQuoteCount; I++)
            {
                ListQuoteVersus.Add(new QuoteSetVersus(BR));
            }

            if (ListQuoteCount == 0)
            {
                ListQuoteVersus.Add(new QuoteSetVersus());//Any Map
            }
        }

        internal void Write(BinaryWriter BW)
        {
            BW.Write((byte)ListQuoteVersus.Count);
            for (int I = 0; I < ListQuoteVersus.Count; I++)
            {
                ListQuoteVersus[I].Write(BW);
            }
        }
    }

    public class QuoteSetVersus
    {
        public readonly List<CharacterQuote> ListQuote;

        public QuoteSetVersus()
        {
            ListQuote = new List<CharacterQuote>();
        }

        public QuoteSetVersus(BinaryReader BR)
        {
            int QuoteCount = BR.ReadByte();
            ListQuote = new List<CharacterQuote>(QuoteCount);
            for (int Q = 0; Q < QuoteCount; Q++)
            {
                ListQuote.Add(new CharacterQuote(BR));
            }
        }

        internal void Write(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(ListQuote.Count));
            foreach (CharacterQuote SavedQuote in ListQuote)
            {
                SavedQuote.Write(BW);
            }
        }
    }

    public class PlayerCharacterInfo
    {
        public PlayerCharacter Character;
        public List<PlayerCharacterSkin> ListOwnedUnitSkin;
        public List<PlayerCharacterSkin> ListOwnedUnitAlt;

        public PlayerCharacterInfo(PlayerCharacter Pilot)
        {
            this.Character = Pilot;
            ListOwnedUnitSkin = new List<PlayerCharacterSkin>();
            ListOwnedUnitAlt = new List<PlayerCharacterSkin>();
        }
    }

    public class PlayerCharacterSkin
    {
        public string CharacterRelativePath;
        public string SkinRelativePath;
        public PlayerCharacter CharacterSkin;

        public PlayerCharacterSkin(string CharacterRelativePath, string SkinRelativePath, PlayerCharacter CharacterSkin)
        {
            this.CharacterRelativePath = CharacterRelativePath;
            this.SkinRelativePath = SkinRelativePath;
            this.CharacterSkin = CharacterSkin;
        }

        public override string ToString()
        {
            return SkinRelativePath;
        }
    }

    public class PlayerCharacterAIParameters
    {
        public byte InvasionAggressiveness;//Aggressive 1 - 9 Careful
        public byte InvasionElement;//Anywhere 1 - 9 Elemental-focused
        public byte DefenceElement;//Anywhere 1 - 9 Elemental-focused
        public byte SummonElement;//Anywhere 1 - 9 Elemental-focused
        public byte CreatureSummonCost;//Anywhere 1 - 9 Elemental-focused

        private int RiskTaker = RandomHelper.Next(10);
        public byte RemainingMagic;//Don't worry 1 - 9 Worry
        public byte SpellEffectiveness;//Don't worry 1 - 9 Worry
        public byte SpellDamage;//Don't worry 1 - 9 Worry
        public byte CardsInHand;//Don't worry 1 - 6 Worry
        public byte SpellsOnCepters;//Emotional 1 - 3 Calm
        public byte Symbols;//Don't worry 1 - 9 Worry
        public byte SymbolChainBuy;//Little 1 - 9 A lot
        public byte SymbolBuy;//Just a little 1 - 9 Lots
        public byte SymbolSell;//Just a little 1 - 9 Lots

        public byte CreatureCardsImportance;//Unimportant 1 - 9 Important
        public byte ItemCardsImportance;//Unimportant 1 - 9 Important
        public byte SpellCardsImportance;//Unimportant 1 - 9 Important
        public byte LevelingUpLand;//Just a little 1 - 9 Lots | level up from skills
        public byte LandLevelUpCommand;//Just a little 1 - 9 Lots || level up from menu
        public byte CreatureExchangeCommand;//Sometimes 1 - 9 All the time
        public byte CreatureMovement;//Sometimes 1 - 9 All the time
        public byte CreatureAbility;//Sometimes 1 - 9 All the time
        public byte ElementToStopOn;//Anywhere 1 - 9 Element-focused
        public byte AvoidExpensiveLand;//Don't worry 1 - 9 Avoid
        public byte PlayerAlliances;//Ignore 1 - 9 Take good care of

        public PlayerCharacterAIParameters(BinaryReader BR)
        {
            InvasionAggressiveness = BR.ReadByte();
            InvasionElement = BR.ReadByte();
            DefenceElement = BR.ReadByte();
            SummonElement = BR.ReadByte();
            CreatureSummonCost = BR.ReadByte();

            RemainingMagic = BR.ReadByte();
            SpellEffectiveness = BR.ReadByte();
            SpellDamage = BR.ReadByte();
            CardsInHand = BR.ReadByte();
            SpellsOnCepters = BR.ReadByte();
            Symbols = BR.ReadByte();
            SymbolChainBuy = BR.ReadByte();
            SymbolBuy = BR.ReadByte();
            SymbolSell = BR.ReadByte();

            CreatureCardsImportance = BR.ReadByte();
            ItemCardsImportance = BR.ReadByte();
            SpellCardsImportance = BR.ReadByte();
            LevelingUpLand = BR.ReadByte();
            LandLevelUpCommand = BR.ReadByte();
            CreatureExchangeCommand = BR.ReadByte();
            CreatureMovement = BR.ReadByte();
            CreatureAbility = BR.ReadByte();
            ElementToStopOn = BR.ReadByte();
            AvoidExpensiveLand = BR.ReadByte();
            PlayerAlliances = BR.ReadByte();
        }

        public int GetGoldReserve()
        {
            return Math.Clamp(RemainingMagic - 1, 0, 8) * 25;
        }

        public bool IsWillingToPurchase(int CurrentMagic, int AskingPrice)
        {
            if (CurrentMagic < AskingPrice)
            {
                return false;
            }

            if (RemainingMagic == 1)
            {
                return true;
            }

            int ExpectedRemainingMagic = CurrentMagic - AskingPrice;

            int Willingness = (ExpectedRemainingMagic / 100) - RemainingMagic; //100 magic = 1, 1000 magic = 10
            if (Willingness > 2)//Rich
            {
                return true;
            }
            else if (Willingness >= 0)//Modestly rich, take a risk
            {
                int Roll = RandomHelper.Next(20) + RiskTaker;
                return Roll > 8;
            }
            else if (Willingness > -1)//Modestly poor, take a risk
            {
                int Roll = RandomHelper.Next(20) + RiskTaker;
                return Roll > 15;
            }
            else if (Willingness > -3)//Poor, take a huge risk
            {
                int Roll = RandomHelper.Next(20) + RiskTaker;
                return Roll > 18;
            }
            else
            {
                return false;
            }
        }
    }

    public class PlayerCharacter
    {
        public string SpriteMapPath;
        public Texture2D SpriteMap;
        public string SpriteShopPath;
        public Texture2D SpriteShop;
        public string Model3DPath;
        public string GltfPath;
        public readonly float BoardScale;//Size of the model standing on a square, relative to its battle size
        // The portrait animation, Content relative, that dialogue shows for the character's lines in cinematics; empty for none.
        public string PortraitAnimationPath;
        public AnimatedModelTransparent Unit3DModel;
        public Animated3DModel GLTFModel;
#if !WINDOWS_UAP
        public FbxModel FbxModel;
#endif

        public string Tags;//Used to categorize Characters

        public string Name;
        public string CharacterPath;
        public string Description;
        public int Price;

        public List<string> ListWhitelist;
        public List<string> ListBlacklist;
        public List<string> ListAIBook;

        public PlayerCharacterAIParameters PlayerCharacterAIParameter;

        public ManualSkill[] ArraySpell;
        public BaseAutomaticSkill[] ArraySkill;
        public BaseAutomaticSkill[] ArrayRelationshipBonus;

        #region Quotes

        public QuoteSet[] ArrayBaseQuoteSet;
        public List<string> ListQuoteSetMapName;
        public List<string> ListQuoteSetVersusName;

        #endregion

        public PlayerCharacter(PlayerCharacter Clone)
        {
            this.SpriteMapPath = Clone.SpriteMapPath;
            this.SpriteMap = Clone.SpriteMap;
            this.SpriteShopPath = Clone.SpriteShopPath;
            this.SpriteShop = Clone.SpriteShop;
            this.Model3DPath = Clone.Model3DPath;
            this.GltfPath = Clone.GltfPath;
            this.BoardScale = Clone.BoardScale;
            this.PortraitAnimationPath = Clone.PortraitAnimationPath;
            this.Unit3DModel = Clone.Unit3DModel;
            this.GLTFModel = Clone.GLTFModel;
#if !WINDOWS_UAP
            this.FbxModel = Clone.FbxModel;
#endif

            this.Tags = Clone.Tags;

            this.Name = Clone.Name;
            this.CharacterPath = Clone.CharacterPath;
            this.Description = Clone.Description;
            this.Price = Clone.Price;

            this.ListWhitelist = new List<string>(Clone.ListWhitelist);
            this.ListBlacklist = new List<string>(Clone.ListBlacklist);
            this.ListAIBook = new List<string>(Clone.ListAIBook);

            this.ArraySpell = (ManualSkill[])Clone.ArraySpell.Clone();
            this.ArraySkill = (BaseAutomaticSkill[])Clone.ArraySkill.Clone();
            this.ArrayRelationshipBonus = (BaseAutomaticSkill[])Clone.ArrayRelationshipBonus.Clone();

            this.ArrayBaseQuoteSet = (QuoteSet[])Clone.ArrayBaseQuoteSet.Clone();

            this.ListQuoteSetVersusName = new List<string>(Clone.ListQuoteSetVersusName);
        }

        public PlayerCharacter(string CharacterPath, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
            : this(CharacterPath, Content, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget, true)
        {
        }

        internal PlayerCharacter(string CharacterPath, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget, bool LoadModel)
        {
            this.CharacterPath = CharacterPath;
            FileStream FS = new FileStream(ContentPaths.GetReadPath("Content/Sorcerer Street/Characters/" + CharacterPath + ".pec"), FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            BR.BaseStream.Seek(0, SeekOrigin.Begin);
            //Init variables.
            Name = BR.ReadString();
            Description = BR.ReadString();
            Price = BR.ReadInt32();
            SpriteShopPath = BR.ReadString();
            SpriteMapPath = BR.ReadString();
            Model3DPath = BR.ReadString();
            Tags = BR.ReadString();
            byte ArraySpellCount = BR.ReadByte();
            ArraySpell = new ManualSkill[ArraySpellCount];
            for (int S = 0; S < ArraySpellCount; ++S)
            {
                ArraySpell[S] = new ManualSkill("Content/Characters/Spirits/" + BR.ReadString() + ".pecs", DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
                ArraySpell[S].ActivationCost = BR.ReadInt32();
            }

            byte ArraySkillCount = BR.ReadByte();
            ArraySkill = new BaseAutomaticSkill[ArraySkillCount];
            for (int S = 0; S < ArraySkillCount; ++S)
            {
                string RelativePath = BR.ReadString();
                ArraySkill[S] = new BaseAutomaticSkill("Content/Characters/Skills/" + RelativePath + ".pecs", RelativePath, DicRequirement, DicEffect, DicAutomaticSkillTarget);
            }

            byte ListWhitelistCount = BR.ReadByte();
            ListWhitelist = new List<string>(ListWhitelistCount);
            for (int S = 0; S < ListWhitelistCount; ++S)
            {
                ListWhitelist.Add(BR.ReadString());
            }

            byte ListBlacklistCount = BR.ReadByte();
            ListBlacklist = new List<string>(ListBlacklistCount);
            for (int S = 0; S < ListBlacklistCount; ++S)
            {
                ListBlacklist.Add(BR.ReadString());
            }

            byte ListAIBookCount = BR.ReadByte();
            ListAIBook = new List<string>(ListAIBookCount);
            for (int S = 0; S < ListAIBookCount; ++S)
            {
                ListAIBook.Add(BR.ReadString());
            }

            byte RelationshipBonusCount = BR.ReadByte();
            ArrayRelationshipBonus = new BaseAutomaticSkill[RelationshipBonusCount];
            for (int S = 0; S < RelationshipBonusCount; ++S)
            {
                string RelationshipBonusName = BR.ReadString();
                int RelationshipLevel = BR.ReadInt32();
                ArrayRelationshipBonus[S] = new BaseAutomaticSkill("Content/Characters/Relationships/" + RelationshipBonusName + ".pecr", RelationshipBonusName, DicRequirement, DicEffect, DicAutomaticSkillTarget);
                ArrayRelationshipBonus[S].CurrentLevel = RelationshipLevel;
                for (int L = 0; L < ArrayRelationshipBonus[S].ListSkillLevel.Count; ++L)
                {
                    BaseSkillRequirement NewSkillRequirement = BaseSkillRequirement.LoadCopy(BR, DicRequirement);
                    ArrayRelationshipBonus[S].ListSkillLevel[L].ListActivation[0].ListRequirement.Add(NewSkillRequirement);
                }
            }

            PlayerCharacterAIParameter = new PlayerCharacterAIParameters(BR);
        #region Quotes
            int ListQuoteSetMapNameCount = BR.ReadInt32();
            ListQuoteSetMapName = new List<string>(ListQuoteSetMapNameCount);
            for (int Q = 0; Q < ListQuoteSetMapNameCount; Q++)
            {
                ListQuoteSetMapName.Add(BR.ReadString());
            }

            int ListQuoteSetVersusNameCount = BR.ReadInt32();
            ListQuoteSetVersusName = new List<string>(ListQuoteSetVersusNameCount);
            for (int Q = 0; Q < ListQuoteSetVersusNameCount; Q++)
            {
                ListQuoteSetVersusName.Add(BR.ReadString());
            }

            byte ArrayBaseQuoteSetCount = BR.ReadByte();
            ArrayBaseQuoteSet = new QuoteSet[ArrayBaseQuoteSetCount];
            //Base quotes
            for (int I = 0; I < ArrayBaseQuoteSetCount; I++)
            {
                ArrayBaseQuoteSet[I] = new QuoteSet(BR);
            }

        #endregion
            BoardScale = BR.ReadSingle();
            PortraitAnimationPath = BR.ReadString();
            FS.Close();
            BR.Close();
            if (Content != null)
            {
                string FinalSpriteMapPath = "/Map Sprites/" + CharacterPath;
                if (!string.IsNullOrEmpty(SpriteMapPath))
                {
                    FinalSpriteMapPath = "/Map Sprites/" + SpriteMapPath;
                }

                string FinalSpriteUnitPath = "/Shop Sprites/Characters/" + CharacterPath;
                if (!string.IsNullOrEmpty(SpriteShopPath))
                {
                    FinalSpriteUnitPath = "/Shop Sprites/Characters/" + SpriteShopPath;
                }

                string UnitDirectory = Path.GetDirectoryName("Content/Sorcerer Street/");
                string XNADirectory = UnitDirectory.Substring(8);
                if (File.Exists(ContentPaths.GetReadPath(UnitDirectory + FinalSpriteMapPath + ".xnb")))
                {
                    SpriteMap = Content.Load<Texture2D>(XNADirectory + FinalSpriteMapPath);
                }
                else
                {
                    SpriteMap = Content.Load<Texture2D>("Deathmatch/Units/Default");
                }

                if (File.Exists(ContentPaths.GetReadPath(UnitDirectory + FinalSpriteUnitPath + ".xnb")))
                {
                    SpriteShop = Content.Load<Texture2D>(XNADirectory + FinalSpriteUnitPath);
                }
                else
                {
                    SpriteShop = Content.Load<Texture2D>("Deathmatch/Units/Default");
                }

                if (LoadModel)
                {
                    LoadCharacterModel(Content);
                }
            }
        }

        internal void LoadCharacterModel(ContentManager Content)
        {
            if (GLTFModel != null || Unit3DModel != null || string.IsNullOrEmpty(Model3DPath))
            {
                return;
            }

            string[] ArrayModelFolder = Model3DPath.Split(new string[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
            string ModelFolder = Model3DPath.Substring(0, Model3DPath.Length - ArrayModelFolder[ArrayModelFolder.Length - 1].Length);
            string FolderName = new DirectoryInfo(Path.GetDirectoryName("Sorcerer Street/Models/Characters/" + Model3DPath)).Name;
            string ModelDirectory = Path.Combine("Content/Sorcerer Street/Models/Characters/", ModelFolder);
            string GlbPath = ContentPaths.GetReadPath(Path.Combine(ModelDirectory, FolderName) + ".glb");
            if (File.Exists(GlbPath))
            {
                GltfPath = GlbPath;
                GLTFModel = new Animated3DModel(SpriteMap.GraphicsDevice, Content, GlbPath, null, SorcererStreetModelLighting.Default);
                GLTFModel.Lighting = SorcererStreetModelLighting.CharacterSelection;
                SpriteMap.Disposing += UnloadCharacterModel;
                GLTFModel.IsLooping = true;
                if (GLTFModel.AnimationNames.Count > 0)
                {
                    GLTFModel.PlayAnimation(0);
                }
            }
            else
            {
                Unit3DModel = AnimatedModelTransparent.Load(Content, "Sorcerer Street/Models/Characters/" + Model3DPath);
                Unit3DModel.ModelToDraw.AddAnimation("Sorcerer Street/Models/Characters/" + ModelFolder + "Walking", "Walking", Content);
                Unit3DModel.ModelToDraw.AddAnimation("Sorcerer Street/Models/Characters/" + ModelFolder + "Idle", "Idle", Content);
                Unit3DModel.DisableLights();
#if !WINDOWS_UAP
                string RuntimeFbx = FindRuntimeFbx(ModelDirectory);
                if (RuntimeFbx != null)
                {
                    FbxModel = new FbxModel(GameScreen.GraphicsDevice, Content, RuntimeFbx);
                    FbxModel.Light = new ModelLight
                    {
                        Ambient = new Microsoft.Xna.Framework.Vector3(.45f, .47f, .5f),
                        Direction = new Microsoft.Xna.Framework.Vector4(.3f, .9f, .3f, 0),
                        Color = new Microsoft.Xna.Framework.Vector3(1.05f, 1.02f, .94f),
                        FillDirection = new Microsoft.Xna.Framework.Vector3(-.7f, .15f, -.55f),
                        FillColor = new Microsoft.Xna.Framework.Vector3(.38f, .4f, .45f),
                        Emissive = new Microsoft.Xna.Framework.Vector3(.06f),
                    };
                }
#endif
            }
        }

        private void UnloadCharacterModel(object Sender, EventArgs e)
        {
            GLTFModel.Dispose();
        }

        public QuoteSet Introduction => ArrayBaseQuoteSet[0];
        public QuoteSet AllianceIntroduction => ArrayBaseQuoteSet[1];
        public QuoteSet Banter => ArrayBaseQuoteSet[2];
        public QuoteSet AllianceBanter => ArrayBaseQuoteSet[3];
        public QuoteSet WinningBanter => ArrayBaseQuoteSet[4];
        public QuoteSet WinningAllianceBanter => ArrayBaseQuoteSet[5];
        public QuoteSet LosingBanter => ArrayBaseQuoteSet[6];
        public QuoteSet MajorLosingBanter => ArrayBaseQuoteSet[7];
        public QuoteSet LosingAllianceBanter => ArrayBaseQuoteSet[8];
        public QuoteSet TerritoryClaim => ArrayBaseQuoteSet[9];
        public QuoteSet ChainSmall => ArrayBaseQuoteSet[10];
        public QuoteSet ChainBig => ArrayBaseQuoteSet[11];
        public QuoteSet TerritoryLevelUp => ArrayBaseQuoteSet[12];
        public QuoteSet TerritoryLevelUpBig => ArrayBaseQuoteSet[13];
        public QuoteSet SuccessfulInvasion => ArrayBaseQuoteSet[14];
        public QuoteSet FailedInvasion => ArrayBaseQuoteSet[15];
        public QuoteSet SuccessfulDefense => ArrayBaseQuoteSet[16];
        public QuoteSet FailedDefense => ArrayBaseQuoteSet[17];
        public QuoteSet SmallMoneyLoss => ArrayBaseQuoteSet[18];
        public QuoteSet MediumMoneyLoss => ArrayBaseQuoteSet[19];
        public QuoteSet LargeMoneyLoss => ArrayBaseQuoteSet[20];
        public QuoteSet SmallMoneyGains => ArrayBaseQuoteSet[21];
        public QuoteSet BigMoneyGains => ArrayBaseQuoteSet[22];
        public QuoteSet OpponentAchieveObjective => ArrayBaseQuoteSet[23];
        public QuoteSet OpponentAchieveObjectiveAlliance => ArrayBaseQuoteSet[24];
        public QuoteSet AchieveObjective => ArrayBaseQuoteSet[25];
        public QuoteSet AchieveObjectiveAlliance => ArrayBaseQuoteSet[26];
        public QuoteSet WonMatch => ArrayBaseQuoteSet[27];
        public QuoteSet WonAllianceMatch => ArrayBaseQuoteSet[28];
        public QuoteSet MediumMoneyGains => ArrayBaseQuoteSet[29];

#if !WINDOWS_UAP
        private static string FindRuntimeFbx(string ModelDirectory)
        {
            if (!Directory.Exists(ModelDirectory))
            {
                return null;
            }

            string Chosen = null;
            DateTime ChosenTime = DateTime.MinValue;
            foreach (string FilePath in Directory.GetFiles(ModelDirectory, "*.fbx"))
            {
                string FileName = Path.GetFileName(FilePath);
                if (FileName.Equals("Default.fbx", StringComparison.OrdinalIgnoreCase) || FileName.Equals("Idle.fbx", StringComparison.OrdinalIgnoreCase)
                    || FileName.Equals("Walking.fbx", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                DateTime Written = File.GetLastWriteTimeUtc(FilePath);
                if (Chosen == null || Written > ChosenTime)
                {
                    Chosen = FilePath;
                    ChosenTime = Written;
                }
            }

            return Chosen;
        }
#endif
    }
}
