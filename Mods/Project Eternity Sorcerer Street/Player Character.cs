using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core;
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
        public enum Settings
        {
            InvasionAggressiveness,
            InvasionElement,
            DefenceElement,
            SummonElement,
            CreatureSummonCost,
            RemainingMagic,
            SpellEffectiveness,
            SpellDamage,
            CardsInHand,
            SpellsOnCepters,
            Symbols,
            SymbolChainBuy,
            SymbolBuy,
            SymbolSell,
            CreatureCardsImportance,
            ItemCardsImportance,
            SpellCardsImportance,
            LevelingUpLand,
            LandLevelUpCommand,
            TerrainChangeCommand,
            CreatureExchangeCommand,
            CreatureMovement,
            CreatureAbility,
            ElementToStopOn,
            AvoidExpensiveLand,
            PlayerAlliances
        }

        private const int SmallHandSkipPercent = 50;
        private const int MinimumHandForSpells = 3;
        private const int SymbolSaleGoldReserveMultiplier = 20;
        private const int CardPurchaseGoldPercent = 20;
        private const int CardPurchasePercentByImportance = 5;
        private static readonly int[] ArraySymbolPurchaseMinimumGold = new int[] { 1100, 1000, 900, 800, 700, 600, 500, 0 };
        private static readonly int[] ArraySymbolPurchasePercent = new int[] { 25, 25, 50, 50, 75, 75, 100, 100 };
        private static readonly int[] ArraySymbolPurchaseCount = new int[] { 10, 15, 20, 25, 30, 35, 40, 45, 50 };
        private static readonly int[] ArraySymbolSaleCount = new int[] { 10, 25, 20, 25, 30, 35, 40, 45 };
        private static readonly int[] ArrayTerritoryCommandPercent = new int[] { 20, 30, 40, 50, 60, 70, 80, 100 };

        public byte InvasionAggressiveness;//Aggressive 1 - 9 Careful
        public byte InvasionElement;//Anywhere 1 - 9 Elemental-focused
        public byte DefenceElement;//Anywhere 1 - 9 Elemental-focused
        public byte SummonElement;//Anywhere 1 - 9 Elemental-focused
        public byte CreatureSummonCost;//Anywhere 1 - 9 Elemental-focused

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
        public byte TerrainChangeCommand;//Sometimes 1 - 9 All the time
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
            TerrainChangeCommand = BR.ReadByte();
            CreatureExchangeCommand = BR.ReadByte();
            CreatureMovement = BR.ReadByte();
            CreatureAbility = BR.ReadByte();
            ElementToStopOn = BR.ReadByte();
            AvoidExpensiveLand = BR.ReadByte();
            PlayerAlliances = BR.ReadByte();
        }

        public PlayerCharacterAIParameters(PlayerCharacterAIParameters Clone)
        {
            InvasionAggressiveness = Clone.InvasionAggressiveness;
            InvasionElement = Clone.InvasionElement;
            DefenceElement = Clone.DefenceElement;
            SummonElement = Clone.SummonElement;
            CreatureSummonCost = Clone.CreatureSummonCost;

            RemainingMagic = Clone.RemainingMagic;
            SpellEffectiveness = Clone.SpellEffectiveness;
            SpellDamage = Clone.SpellDamage;
            CardsInHand = Clone.CardsInHand;
            SpellsOnCepters = Clone.SpellsOnCepters;
            Symbols = Clone.Symbols;
            SymbolChainBuy = Clone.SymbolChainBuy;
            SymbolBuy = Clone.SymbolBuy;
            SymbolSell = Clone.SymbolSell;

            CreatureCardsImportance = Clone.CreatureCardsImportance;
            ItemCardsImportance = Clone.ItemCardsImportance;
            SpellCardsImportance = Clone.SpellCardsImportance;
            LevelingUpLand = Clone.LevelingUpLand;
            LandLevelUpCommand = Clone.LandLevelUpCommand;
            TerrainChangeCommand = Clone.TerrainChangeCommand;
            CreatureExchangeCommand = Clone.CreatureExchangeCommand;
            CreatureMovement = Clone.CreatureMovement;
            CreatureAbility = Clone.CreatureAbility;
            ElementToStopOn = Clone.ElementToStopOn;
            AvoidExpensiveLand = Clone.AvoidExpensiveLand;
            PlayerAlliances = Clone.PlayerAlliances;
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(InvasionAggressiveness);
            BW.Write(InvasionElement);
            BW.Write(DefenceElement);
            BW.Write(SummonElement);
            BW.Write(CreatureSummonCost);

            BW.Write(RemainingMagic);
            BW.Write(SpellEffectiveness);
            BW.Write(SpellDamage);
            BW.Write(CardsInHand);
            BW.Write(SpellsOnCepters);
            BW.Write(Symbols);
            BW.Write(SymbolChainBuy);
            BW.Write(SymbolBuy);
            BW.Write(SymbolSell);

            BW.Write(CreatureCardsImportance);
            BW.Write(ItemCardsImportance);
            BW.Write(SpellCardsImportance);
            BW.Write(LevelingUpLand);
            BW.Write(LandLevelUpCommand);
            BW.Write(TerrainChangeCommand);
            BW.Write(CreatureExchangeCommand);
            BW.Write(CreatureMovement);
            BW.Write(CreatureAbility);
            BW.Write(ElementToStopOn);
            BW.Write(AvoidExpensiveLand);
            BW.Write(PlayerAlliances);
        }

        public byte GetSetting(Settings Setting)
        {
            switch (Setting)
            {
                case Settings.InvasionAggressiveness:
                    return InvasionAggressiveness;

                case Settings.InvasionElement:
                    return InvasionElement;

                case Settings.DefenceElement:
                    return DefenceElement;

                case Settings.SummonElement:
                    return SummonElement;

                case Settings.CreatureSummonCost:
                    return CreatureSummonCost;

                case Settings.RemainingMagic:
                    return RemainingMagic;

                case Settings.SpellEffectiveness:
                    return SpellEffectiveness;

                case Settings.SpellDamage:
                    return SpellDamage;

                case Settings.CardsInHand:
                    return CardsInHand;

                case Settings.SpellsOnCepters:
                    return SpellsOnCepters;

                case Settings.Symbols:
                    return Symbols;

                case Settings.SymbolChainBuy:
                    return SymbolChainBuy;

                case Settings.SymbolBuy:
                    return SymbolBuy;

                case Settings.SymbolSell:
                    return SymbolSell;

                case Settings.CreatureCardsImportance:
                    return CreatureCardsImportance;

                case Settings.ItemCardsImportance:
                    return ItemCardsImportance;

                case Settings.SpellCardsImportance:
                    return SpellCardsImportance;

                case Settings.LevelingUpLand:
                    return LevelingUpLand;

                case Settings.LandLevelUpCommand:
                    return LandLevelUpCommand;

                case Settings.TerrainChangeCommand:
                    return TerrainChangeCommand;

                case Settings.CreatureExchangeCommand:
                    return CreatureExchangeCommand;

                case Settings.CreatureMovement:
                    return CreatureMovement;

                case Settings.CreatureAbility:
                    return CreatureAbility;

                case Settings.ElementToStopOn:
                    return ElementToStopOn;

                case Settings.AvoidExpensiveLand:
                    return AvoidExpensiveLand;

                default:
                    return PlayerAlliances;
            }
        }

        public void SetSetting(Settings Setting, byte Value)
        {
            switch (Setting)
            {
                case Settings.InvasionAggressiveness:
                    InvasionAggressiveness = Value;
                    break;

                case Settings.InvasionElement:
                    InvasionElement = Value;
                    break;

                case Settings.DefenceElement:
                    DefenceElement = Value;
                    break;

                case Settings.SummonElement:
                    SummonElement = Value;
                    break;

                case Settings.CreatureSummonCost:
                    CreatureSummonCost = Value;
                    break;

                case Settings.RemainingMagic:
                    RemainingMagic = Value;
                    break;

                case Settings.SpellEffectiveness:
                    SpellEffectiveness = Value;
                    break;

                case Settings.SpellDamage:
                    SpellDamage = Value;
                    break;

                case Settings.CardsInHand:
                    CardsInHand = Value;
                    break;

                case Settings.SpellsOnCepters:
                    SpellsOnCepters = Value;
                    break;

                case Settings.Symbols:
                    Symbols = Value;
                    break;

                case Settings.SymbolChainBuy:
                    SymbolChainBuy = Value;
                    break;

                case Settings.SymbolBuy:
                    SymbolBuy = Value;
                    break;

                case Settings.SymbolSell:
                    SymbolSell = Value;
                    break;

                case Settings.CreatureCardsImportance:
                    CreatureCardsImportance = Value;
                    break;

                case Settings.ItemCardsImportance:
                    ItemCardsImportance = Value;
                    break;

                case Settings.SpellCardsImportance:
                    SpellCardsImportance = Value;
                    break;

                case Settings.LevelingUpLand:
                    LevelingUpLand = Value;
                    break;

                case Settings.LandLevelUpCommand:
                    LandLevelUpCommand = Value;
                    break;

                case Settings.TerrainChangeCommand:
                    TerrainChangeCommand = Value;
                    break;

                case Settings.CreatureExchangeCommand:
                    CreatureExchangeCommand = Value;
                    break;

                case Settings.CreatureMovement:
                    CreatureMovement = Value;
                    break;

                case Settings.CreatureAbility:
                    CreatureAbility = Value;
                    break;

                case Settings.ElementToStopOn:
                    ElementToStopOn = Value;
                    break;

                case Settings.AvoidExpensiveLand:
                    AvoidExpensiveLand = Value;
                    break;

                default:
                    PlayerAlliances = Value;
                    break;
            }
        }

        public int GetGoldReserve()
        {
            return Math.Clamp(RemainingMagic - 1, 0, 8) * 25;
        }

        public bool IsWillingToCastSpell(int HandCount)
        {
            switch (CardsInHand)
            {
                case 2:
                    return HandCount > CardsInHand || RandomHelper.Next(100) >= SmallHandSkipPercent;

                case 3:
                case 4:
                case 5:
                    if (HandCount < MinimumHandForSpells)
                    {
                        return false;
                    }

                    return HandCount > CardsInHand || RandomHelper.Next(100) >= SmallHandSkipPercent;

                case 6:
                    return HandCount >= CardsInHand;

                default:
                    return true;
            }
        }

        public bool IsWillingToBuySymbols(int Gold)
        {
            if (Symbols < 2)
            {
                return false;
            }

            int SettingIndex = Symbols - 2;
            return Gold >= ArraySymbolPurchaseMinimumGold[SettingIndex] && Gold > GetGoldReserve() && RandomHelper.Next(100) < ArraySymbolPurchasePercent[SettingIndex];
        }

        public int GetSymbolPurchaseCount()
        {
            return ArraySymbolPurchaseCount[SymbolBuy - 1];
        }

        public bool IsWillingToSellSymbols(int Gold)
        {
            return SymbolSell >= 2 && Gold <= GetGoldReserve() * SymbolSaleGoldReserveMultiplier;
        }

        public int GetSymbolSaleCount()
        {
            return ArraySymbolSaleCount[SymbolSell - 2];
        }

        public bool IsWillingToBuyCard(Card SoldCard, int Gold)
        {
            if (SoldCard.MagicCost > Gold * CardPurchaseGoldPercent / 100 || Gold - SoldCard.MagicCost < GetGoldReserve())
            {
                return false;
            }

            return RandomHelper.Next(100) < GetCardImportance(SoldCard.CardType) * CardPurchasePercentByImportance;
        }

        private int GetCardImportance(string CardType)
        {
            switch (CardType)
            {
                case CreatureCard.CreatureCardType:
                    return CreatureCardsImportance;

                case ItemCard.ItemCardType:
                    return ItemCardsImportance;

                default:
                    return SpellCardsImportance;
            }
        }

        public int GetTerritoryCommandWeight(byte CommandSetting)
        {
            if (CommandSetting < 2)
            {
                return 0;
            }

            return CommandSetting - 1;
        }

        public bool IsWillingToUseTerritoryCommand(byte CommandSetting)
        {
            return RandomHelper.Next(100) < ArrayTerritoryCommandPercent[CommandSetting - 2];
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
        public readonly float BoardScale;
        public string PortraitAnimationPath;
        public Animated3DModel GLTFModel;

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
            this.GLTFModel = Clone.GLTFModel;

            this.Tags = Clone.Tags;

            this.Name = Clone.Name;
            this.CharacterPath = Clone.CharacterPath;
            this.Description = Clone.Description;
            this.Price = Clone.Price;

            this.ListWhitelist = new List<string>(Clone.ListWhitelist);
            this.ListBlacklist = new List<string>(Clone.ListBlacklist);
            this.ListAIBook = new List<string>(Clone.ListAIBook);
            this.PlayerCharacterAIParameter = new PlayerCharacterAIParameters(Clone.PlayerCharacterAIParameter);

            this.ArraySpell = (ManualSkill[])Clone.ArraySpell.Clone();
            this.ArraySkill = (BaseAutomaticSkill[])Clone.ArraySkill.Clone();
            this.ArrayRelationshipBonus = (BaseAutomaticSkill[])Clone.ArrayRelationshipBonus.Clone();

            this.ArrayBaseQuoteSet = (QuoteSet[])Clone.ArrayBaseQuoteSet.Clone();

            this.ListQuoteSetMapName = new List<string>(Clone.ListQuoteSetMapName);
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
            if (GLTFModel != null || string.IsNullOrEmpty(Model3DPath))
            {
                return;
            }

            string[] ArrayModelFolder = Model3DPath.Split(new string[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
            string ModelFolder = Model3DPath.Substring(0, Model3DPath.Length - ArrayModelFolder[ArrayModelFolder.Length - 1].Length);
            string FolderName = new DirectoryInfo(Path.GetDirectoryName("Sorcerer Street/Models/Characters/" + Model3DPath)).Name;
            string ModelDirectory = Path.Combine("Content/Sorcerer Street/Models/Characters/", ModelFolder);
            GltfPath = ContentPaths.GetReadPath(Path.Combine(ModelDirectory, FolderName) + ".glb");
            GLTFModel = new Animated3DModel(SpriteMap.GraphicsDevice, Content, GltfPath, null, SorcererStreetModelLighting.Default);
            GLTFModel.Lighting = SorcererStreetModelLighting.CharacterSelection;
            SpriteMap.Disposing += UnloadCharacterModel;
            GLTFModel.IsLooping = true;
            if (GLTFModel.AnimationNames.Count > 0)
            {
                GLTFModel.PlayAnimation(0);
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
    }
}
