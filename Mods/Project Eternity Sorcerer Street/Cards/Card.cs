using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Graphics;
using static ProjectEternity.Core.Operators;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;
using static ProjectEternity.GameScreens.SorcererStreetScreen.ActionPanelBattleAttackDamagePhase;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CardAbilities
    {

        public bool AttackFirst;
        public bool AttackLast;
        public bool AttackTwice;
        public bool CriticalHit;
        public float DamageMultiplier;
        public int DamageModifier;
        public int SelfDamageAfterHitPercent;
        public Enchant SelfDamageAfterHitSource;

        public bool IsDefensive;//Can't move
        public bool MovementLimit;//Cannot be moved by its owner.
        public bool ExchangeLimit;//Cannot be replaced with the creature exchange territory command.
        public bool BattleItemLimit;//No item can be used in a battle on the creature's land.
        public int MoveDistance;//Number of lands target creature can cross with the creature movement territory command.
        public bool FreeTravel;
        public bool TargetEnchantProtection;
        public List<string> ListFreeTravelTerrainType;//Target creature can travel to any vacant land within the area when moving.
        public bool TravelsToMismatchedCreatures;//Can move to any enemy land whose creature does not match the element of the land.

        public bool SupportCreature;//Can use other creatures as items
        public List<ElementalAffinity> ListSupportElement;//Can use the creatures of these elements as items
        public List<ItemCard.ItemTypes> ListItemTypeLimit;//Types of items that cannot be used while the ability lasts, on top of the ones of the card
        public bool ItemCreature;//Can be used as an item
        public bool UsesSupportAbilities;//Gains the abilities of the creature it uses as an item
        public bool Vigorous;//The creature never becomes fatigued.
        public bool Immediate;//Allow all territory command after taking a land (either vacant or after a battle)
        public bool ForceStop;//Forces any Player that steps onto target territory to stop.
        public bool ForceStopOnce;
        public bool Regenerate;//Regain max HP after battle

        public bool ItemProtection;//Immune to Destroy Item and Steal Item effects.
        public bool TargetProtection;//Cannot be targeted by spells or territory abilities.
        public bool InvasionProtection;//Target territory cannot be invaded.
        public bool MovedInvaderProtection;//Target territory cannot be invaded by a creature that moves from another land.

        public bool HPProtection;//HP & MHP cannot be altered by spells or territory abilities.
        public bool DamageProtection;//HP cannot be lowered by damage from spells or territory abilities.
        public bool BattleDamageProtection;//HP cannot be lowered by attacks. The creature can still be destroyed.
        public bool LapRegenerationLimit;//Disable Lap Regeneration

        public int TollOverride;
        public List<ValueModifier> ListTollModifier;

        public bool EnchantParalysis;
        public bool EffectLimit;//No effects or abilities can be used during battle
        public bool LandEffectLimit;//Target creature cannot receive land effect.
        public bool LandEffectNoLimit;//Target creature always receive land effect.
        public bool AdjacentSupportLimit;//No creature receives ST from adjacent creatures in battles on the creature's land.
        public bool LandLevelLock;//Cannot change the level of a land.
        public bool LandLevelDowngradeLock;//Territory level cannot be lowered.
        public bool LandElementLock;//Spells cannot change the element of the territory.
        public ManualSkill GrantedTerritoryAbility;//Territory ability of a creature that has none of its own
        public SpellAnimationSettings GrantedAbilityAnimation;
        public int TerrainChangePrice;//Price of the terrain change territory command on the territory, -1 for the usual price.

        public string ReplacementSubtype;//Takes the place of the creature's subtype when it is not empty.
        public ElementalAffinity[] ArrayElementAffinity;
        public ElementalAffinity[] ArrayPenetrateAffinity;

        public bool AttackDamageDisabled;
        public bool AttackBonusLimit;//The abilities that follow a successful attack do not activate.
        public bool IgnoresAttackProtection;//Neutralizations and reflections do not stop this creature's attacks, except its scrolls.
        public bool ScrollAttack;//HP from Land Bonus is negated, attack with scroll, can't be reflected or negated
        public bool ScrollCriticalHit;
        public byte ScrollValue;

        public List<DamageNeutralization> ListNeutralization;

        public List<DamageReflection> ListReflection;

        public CardAbilities()
        {
            ListFreeTravelTerrainType = new List<string>();
            ListTollModifier = new List<ValueModifier>();
            ListSupportElement = new List<ElementalAffinity>();
            ListItemTypeLimit = new List<ItemCard.ItemTypes>();
            AttackFirst = false;
            AttackLast = false;
            AttackTwice = false;
            CriticalHit = false;
            DamageMultiplier = 1f;
            DamageModifier = -1;

            IsDefensive = false;
            MovementLimit = false;
            BattleItemLimit = false;
            MoveDistance = 1;
            FreeTravel = false;

            SupportCreature = false;
            ItemCreature = false;
            UsesSupportAbilities = false;
            Vigorous = false;
            Immediate = false;
            ForceStop = false;
            ForceStopOnce = false;
            Regenerate = false;

            ItemProtection = false;
            TargetProtection = false;
            InvasionProtection = false;

            HPProtection = false;
            DamageProtection = false;
            BattleDamageProtection = false;
            LapRegenerationLimit = false;

            TollOverride = -1;

            EnchantParalysis = false;
            EffectLimit = false;
            LandEffectLimit = false;
            LandEffectNoLimit = false;
            AdjacentSupportLimit = false;
            LandLevelLock = false;
            LandLevelDowngradeLock = false;
            TerrainChangePrice = -1;

            ReplacementSubtype = string.Empty;
            ArrayElementAffinity = new ElementalAffinity[0];

            AttackDamageDisabled = false;
            IgnoresAttackProtection = false;
            ScrollAttack = false;
            ScrollCriticalHit = false;
            ScrollValue = 0;

            ListNeutralization = new List<DamageNeutralization>();

            ListReflection = new List<DamageReflection>();
        }

        public CardAbilities(CardAbilities Other)
        {
            AttackFirst = Other.AttackFirst;
            AttackLast = Other.AttackLast;
            AttackTwice = Other.AttackTwice;
            CriticalHit = Other.CriticalHit;
            DamageMultiplier = Other.DamageMultiplier;
            DamageModifier = Other.DamageModifier;
            SelfDamageAfterHitPercent = Other.SelfDamageAfterHitPercent;
            SelfDamageAfterHitSource = Other.SelfDamageAfterHitSource;

            IsDefensive = Other.IsDefensive;
            MovementLimit = Other.MovementLimit;
            ExchangeLimit = Other.ExchangeLimit;
            BattleItemLimit = Other.BattleItemLimit;
            MoveDistance = Other.MoveDistance;
            FreeTravel = Other.FreeTravel;
            TargetEnchantProtection = Other.TargetEnchantProtection;
            ListFreeTravelTerrainType = new List<string>(Other.ListFreeTravelTerrainType);
            TravelsToMismatchedCreatures = Other.TravelsToMismatchedCreatures;

            SupportCreature = Other.SupportCreature;
            ListSupportElement = new List<ElementalAffinity>(Other.ListSupportElement);
            ListItemTypeLimit = new List<ItemCard.ItemTypes>(Other.ListItemTypeLimit);
            ItemCreature = Other.ItemCreature;
            UsesSupportAbilities = Other.UsesSupportAbilities;
            Vigorous = Other.Vigorous;
            Immediate = Other.Immediate;
            ForceStop = Other.ForceStop;
            ForceStopOnce = Other.ForceStopOnce;
            Regenerate = Other.Regenerate;

            ItemProtection = Other.ItemProtection;
            TargetProtection = Other.TargetProtection;
            InvasionProtection = Other.InvasionProtection;
            MovedInvaderProtection = Other.MovedInvaderProtection;

            HPProtection = Other.HPProtection;
            DamageProtection = Other.DamageProtection;
            BattleDamageProtection = Other.BattleDamageProtection;
            LapRegenerationLimit = Other.LapRegenerationLimit;

            TollOverride = Other.TollOverride;
            ListTollModifier = new List<ValueModifier>(Other.ListTollModifier);

            EnchantParalysis = Other.EnchantParalysis;
            EffectLimit = Other.EffectLimit;
            LandEffectLimit = Other.LandEffectLimit;
            LandEffectNoLimit = Other.LandEffectNoLimit;
            AdjacentSupportLimit = Other.AdjacentSupportLimit;
            LandLevelLock = Other.LandLevelLock;
            LandLevelDowngradeLock = Other.LandLevelDowngradeLock;
            LandElementLock = Other.LandElementLock;
            GrantedTerritoryAbility = Other.GrantedTerritoryAbility;
            GrantedAbilityAnimation = Other.GrantedAbilityAnimation;
            TerrainChangePrice = Other.TerrainChangePrice;

            if (Other.ArrayPenetrateAffinity != null)
            {
                ArrayPenetrateAffinity = (ElementalAffinity[])Other.ArrayPenetrateAffinity.Clone();
            }
            ReplacementSubtype = Other.ReplacementSubtype;
            ArrayElementAffinity = (ElementalAffinity[])Other.ArrayElementAffinity.Clone();

            AttackDamageDisabled = Other.AttackDamageDisabled;
            AttackBonusLimit = Other.AttackBonusLimit;
            IgnoresAttackProtection = Other.IgnoresAttackProtection;
            ScrollAttack = Other.ScrollAttack;
            ScrollCriticalHit = Other.ScrollCriticalHit;
            ScrollValue = Other.ScrollValue;

            ListNeutralization = new List<DamageNeutralization>(Other.ListNeutralization);

            ListReflection = new List<DamageReflection>(Other.ListReflection);
        }

        public bool CanMove()
        {
            return !IsDefensive && !MovementLimit;
        }

        public bool NeutralizesAttackType(AttackTypes AttackType)
        {
            foreach (DamageNeutralization ActiveNeutralization in ListNeutralization)
            {
                if (Array.IndexOf(ActiveNeutralization.ArrayNeutralizeType, AttackType) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        public bool ReflectsAttack(CardAbilities AttackerAbilities)
        {
            foreach (DamageReflection ActiveReflection in ListReflection)
            {
                if (ActiveReflection.AppliesTo(AttackerAbilities))
                {
                    return true;
                }
            }

            return false;
        }

        public void AddReflection(DamageReflection NewReflection)
        {
            foreach (DamageReflection ExistingReflection in ListReflection)
            {
                if (ExistingReflection.IsSameReflection(NewReflection))
                {
                    return;
                }
            }

            ListReflection.Add(NewReflection);
        }
    }

    public class CardSymbols
    {
        public Texture2D sprRarityE;
        public Texture2D sprRarityN;
        public Texture2D sprRarityR;
        public Texture2D sprRarityS;

        public Texture2D sprMenuG;
        public Texture2D sprMenuTG;
        public Texture2D sprMenuST;
        public Texture2D sprMenuHP;
        public Texture2D sprMenuMHP;

        public Texture2D sprElementAir;
        public Texture2D sprElementEarth;
        public Texture2D sprElementFire;
        public Texture2D sprElementWater;
        public Texture2D sprElementNeutral;
        public Texture2D sprElementMulti;

        public Texture2D sprItemsWeapon;
        public Texture2D sprItemsArmor;
        public Texture2D sprItemsTool;
        public Texture2D sprItemsScroll;

        public Texture2D sprSpellsSingle;
        public Texture2D sprSpellsMultiple;

        public Texture2D sprEnchantSingle;
        public Texture2D sprEnchantMultiple;

        public Texture2D sprCreature;
        public Texture2D sprDiscardedCard;

        public readonly Dictionary<string, Texture2D> DicIconByName;

        public static CardSymbols Symbols;

        public CardSymbols()
        {
            DicIconByName = new Dictionary<string, Texture2D>();
        }

        public Texture2D GetRarityIcon(Card.CardRarities Rarity)
        {
            switch (Rarity)
            {
                case Card.CardRarities.Normal:
                    return sprRarityN;

                case Card.CardRarities.Strange:
                    return sprRarityS;

                case Card.CardRarities.Rare:
                    return sprRarityR;

                default:
                    return sprRarityE;
            }
        }

        public static void Load(ContentManager Content)
        {
            Symbols = new CardSymbols();

            Symbols.sprElementAir = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Elements/Air");
            Symbols.sprElementEarth = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Elements/Earth");
            Symbols.sprElementFire = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Elements/Fire");
            Symbols.sprElementWater = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Elements/Water");
            Symbols.sprElementNeutral = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Elements/Neutral");
            Symbols.sprElementMulti = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Elements/Multi");

            Symbols.sprMenuG = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Text/G");
            Symbols.sprMenuTG = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Text/TG");
            Symbols.sprMenuST = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Text/ST");
            Symbols.sprMenuHP = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Text/HP");
            Symbols.sprMenuMHP = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Text/MHP");

            Symbols.sprRarityE = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Rarity/Extra");
            Symbols.sprRarityN = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Rarity/Normal");
            Symbols.sprRarityR = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Rarity/Rare");
            Symbols.sprRarityS = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Rarity/Strange");

            Symbols.sprItemsWeapon = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Weapon");
            Symbols.sprItemsArmor = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Armor");
            Symbols.sprItemsTool = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Tool");
            Symbols.sprItemsScroll = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Scroll");

            Symbols.sprSpellsSingle = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Spell single");
            Symbols.sprSpellsMultiple = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Spell Multiple");

            Symbols.sprDiscardedCard = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Card Icon");

            Symbols.sprEnchantSingle = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Enchant Single");
            Symbols.sprEnchantMultiple = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Enchant Multiple");

            Symbols.sprCreature = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Creature");

            Symbols.DicIconByName.Add("rarityE", Symbols.sprRarityE);
            Symbols.DicIconByName.Add("rarityN", Symbols.sprRarityN);
            Symbols.DicIconByName.Add("rarityR", Symbols.sprRarityR);
            Symbols.DicIconByName.Add("rarityS", Symbols.sprRarityS);

            Symbols.DicIconByName.Add("MenuG", Symbols.sprMenuG);
            Symbols.DicIconByName.Add("MenuTG", Symbols.sprMenuTG);
            Symbols.DicIconByName.Add("MenuST", Symbols.sprMenuST);
            Symbols.DicIconByName.Add("MenuHP", Symbols.sprMenuHP);
            Symbols.DicIconByName.Add("MenuMHP", Symbols.sprMenuMHP);

            Symbols.DicIconByName.Add("water", Symbols.sprElementWater);
            Symbols.DicIconByName.Add("fire", Symbols.sprElementFire);
            Symbols.DicIconByName.Add("earth", Symbols.sprElementEarth);
            Symbols.DicIconByName.Add("air", Symbols.sprElementAir);
            Symbols.DicIconByName.Add("neutral", Symbols.sprElementNeutral);
            Symbols.DicIconByName.Add("multi", Symbols.sprElementMulti);

            Symbols.DicIconByName.Add("weapon", Symbols.sprItemsWeapon);
            Symbols.DicIconByName.Add("armor", Symbols.sprItemsArmor);
            Symbols.DicIconByName.Add("tool", Symbols.sprItemsTool);
            Symbols.DicIconByName.Add("scroll", Symbols.sprItemsScroll);

            Symbols.DicIconByName.Add("spellsingle", Symbols.sprSpellsSingle);
            Symbols.DicIconByName.Add("spellmultiple", Symbols.sprSpellsMultiple);

            Symbols.DicIconByName.Add("enchantsingle", Symbols.sprEnchantSingle);
            Symbols.DicIconByName.Add("enchantmultiple", Symbols.sprEnchantMultiple);

            Symbols.DicIconByName.Add("creature", Symbols.sprCreature);
        }
    }

    public class CardInfo
    {
        public Card Card;
        public Card CardSkin;
        public byte QuantityOwned;
        public bool IsNewlyAcquired;
        public int SelectedSkinIndex;//if higher than ListOwnedCardSkin, use ListOwnedCardAlt
        public List<CardSkinInfo> ListOwnedCardSkin;
        public List<CardAltInfo> ListOwnedCardAlt;//Alts have different stats

        public CardInfo(Card Card, byte QuantityOwned)
        {
            this.Card = Card;
            this.CardSkin = Card;
            this.QuantityOwned = QuantityOwned;
            ListOwnedCardSkin = new List<CardSkinInfo>();
            ListOwnedCardAlt = new List<CardAltInfo>();
            SelectedSkinIndex = -1;
        }

        public CardInfo(BinaryReader BR, Card LoadedCard)
        {
            QuantityOwned = BR.ReadByte();
            IsNewlyAcquired = BR.ReadBoolean();

            byte ListOwnedCardSkinCount = BR.ReadByte();
            ListOwnedCardSkin = new List<CardSkinInfo>(ListOwnedCardSkinCount);
            for (int S = 0; S < ListOwnedCardSkinCount; S++)
            {
                string ReplacementName = BR.ReadString();
                string TextureRelativePath = BR.ReadString();
                string ModelRelativePath = BR.ReadString();
                bool UserCreated = BR.ReadBoolean();
                ListOwnedCardSkin.Add(new CardSkinInfo(ReplacementName, TextureRelativePath, ModelRelativePath, null, UserCreated));
            }

            byte ListOwnedCardAltCount = BR.ReadByte();
            ListOwnedCardAlt = new List<CardAltInfo>(ListOwnedCardAltCount);
            for (int A = 0; A < ListOwnedCardAltCount; A++)
            {
                string CardRelativePath = BR.ReadString();
                string SkinRelativePath = BR.ReadString();
                ListOwnedCardAlt.Add(new CardAltInfo(CardRelativePath, SkinRelativePath, null));
            }

            Card = LoadedCard;
            CardSkin = LoadedCard;
            SelectedSkinIndex = -1;
        }

        public bool HasSkins()
        {
            return ListOwnedCardSkin.Count > 0 || ListOwnedCardAlt.Count > 0;
        }

        public void ChangeSkin(int Offset)
        {
            int SkinCount = ListOwnedCardSkin.Count + ListOwnedCardAlt.Count;
            SelectedSkinIndex += Offset;
            if (SelectedSkinIndex >= SkinCount)
            {
                SelectedSkinIndex = -1;
            }
            else if (SelectedSkinIndex < -1)
            {
                SelectedSkinIndex = SkinCount - 1;
            }

            if (SelectedSkinIndex < 0)
            {
                CardSkin = Card;
            }
            else if (SelectedSkinIndex < ListOwnedCardSkin.Count)
            {
                CardSkin = ListOwnedCardSkin[SelectedSkinIndex].CardSkin;
            }
            else
            {
                CardSkin = ListOwnedCardAlt[SelectedSkinIndex - ListOwnedCardSkin.Count].CardSkin;
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(Card.CardType);
            BW.Write(Card.Path);
            BW.Write(QuantityOwned);
            BW.Write(IsNewlyAcquired);

            BW.Write((byte)ListOwnedCardSkin.Count);
            foreach (CardSkinInfo ActiveSkin in ListOwnedCardSkin)
            {
                BW.Write(ActiveSkin.ReplacementName);
                BW.Write(ActiveSkin.TextureRelativePath);
                BW.Write(ActiveSkin.ModelRelativePath);
                BW.Write(ActiveSkin.UserCreated);
            }

            BW.Write((byte)ListOwnedCardAlt.Count);
            foreach (CardAltInfo ActiveAlt in ListOwnedCardAlt)
            {
                BW.Write(ActiveAlt.CardRelativePath);
                BW.Write(ActiveAlt.SkinRelativePath);
            }
        }
    }

    public class CardSkinInfo
    {
        public string ReplacementName;
        public string TextureRelativePath;
        public string ModelRelativePath;
        public readonly bool UserCreated;//Allow deletion of user created content
        public Card CardSkin;

        public CardSkinInfo(string ReplacementName, string TextureRelativePath, string ModelRelativePath, Card CardSkin, bool UserCreated)
        {
            this.ReplacementName = ReplacementName;
            this.TextureRelativePath = TextureRelativePath;
            this.ModelRelativePath = ModelRelativePath;
            this.UserCreated = UserCreated;
            this.CardSkin = CardSkin;
        }

        public override string ToString()
        {
            return ReplacementName;
        }
    }

    public class CardAltInfo
    {
        public string CardRelativePath;
        public string SkinRelativePath;
        public Card CardSkin;

        public CardAltInfo(string CardRelativePath, string SkinRelativePath, Card CardSkin)
        {
            this.CardRelativePath = CardRelativePath;
            this.SkinRelativePath = SkinRelativePath;
            this.CardSkin = CardSkin;
        }

        public override string ToString()
        {
            return SkinRelativePath;
        }
    }

    public abstract class Card
    {
        public enum CardRarities { Normal, Strange, Rare, Extra }

        private static readonly Dictionary<string, Dictionary<string, Card>> DicCardsByType = new Dictionary<string, Dictionary<string, Card>>();

        public Texture2D sprCard;

        public readonly string Path;
        public readonly string AssetPath;//Its file, its picture and its voice in the Content folder, without extension
        public readonly string CardType;
        public readonly RaisedCreature RaisedCreature;//null for a card that its owner did not raise.
        public readonly string Category = string.Empty;//The series of the card, the first folder of its path
        public string Name;
        public string Description;
        public static DynamicText TextParser;
        public DynamicText DescriptionText;
        public string FlavorText = string.Empty;
        public CardRarities Rarity;
        public int MagicCost;
        public bool IsHidden;//Shown face down to the other players while it is in a hand.

        public string Tags = string.Empty;//Used to categorize Characters
        public TagSystem TeamTags;
        public EffectHolder Effects;
        public string SkillChainName;
        public List<BaseAutomaticSkill> ListActiveSkill;//Passive abilities
        public List<string> ListSpellName;
        public List<string> ListSpellActivationAnimationPath;
        public List<ManualSkill> ListSpell;

        // The card window, measured on a screen 720 pixels high.
        public const int InfoWindowX = 698;
        public const int InfoWindowY = 52;
        public const int InfoWindowWidth = 470;
        public const int InfoWindowHeight = 437;
        public const int InfoTextWidth = 390;
        public const int InfoDescriptionY = 168;
        public const int InfoTypeIconY = 59;
        public const int InfoIconX = 402;
        private const int InfoConditionX = 129;
        private const int InfoConditionY = 131;
        private const int InfoConditionWidth = 36;

        public Card()
            : this("None", "None")
        {
        }

        protected Card(string Path, string CardType)
            : this(Path, CardType, GetAssetPath(CardType, Path), null)
        {
        }

        protected Card(string Path, string CardType, string AssetPath, RaisedCreature RaisedCreature)
        {
            this.Path = Path;
            this.CardType = CardType;
            this.AssetPath = AssetPath;
            this.RaisedCreature = RaisedCreature;
            string[] ArrayPathSection = Path.Split('/');
            if (ArrayPathSection.Length > 1)
            {
                Category = ArrayPathSection[0];
            }

            TeamTags = new TagSystem();
            Effects = new EffectHolder();
            ListActiveSkill = new List<BaseAutomaticSkill>();
            ListSpell = new List<ManualSkill>();
            ListSpellName = new List<string>();
            ListSpellActivationAnimationPath = new List<string>();

            if (TextParser != null)
            {
                DescriptionText = TextParser.Copy();
            }
        }

        public static string GetAssetPath(string CardType, string Path)
        {
            return "Sorcerer Street/" + CardType + " Cards/" + Path;
        }

        public static void Init()
        {
            DicCardsByType.TryAdd(CreatureCard.CreatureCardType, new Dictionary<string, Card>());
            DicCardsByType.TryAdd(ItemCard.ItemCardType, new Dictionary<string, Card>());
            DicCardsByType.TryAdd(SpellCard.SpellCardType, new Dictionary<string, Card>());
        }

        /// <summary>
        /// A raised creature has no card file. Its path gives this card from now on, in place of the one it gave before the creature changed.
        /// </summary>
        public static void SetRaisedCreatureCard(CreatureCard RaisedCreatureCard)
        {
            DicCardsByType[CreatureCard.CreatureCardType][RaisedCreatureCard.Path] = RaisedCreatureCard;
        }

        public static Card LoadCard(string Path)
        {
            return LoadCard(Path, null, null, null, null, null);
        }

        public static Card LoadCard(string Path, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            string[] ArrayCardPathSection = Path.Split(new[] { "/", "\\" }, StringSplitOptions.None);

            return FromType(ArrayCardPathSection[0], Path.Remove(0, ArrayCardPathSection[0].Length + 1), Content, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
        }

        public static Card FromType(string CardType, string Path, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffects,
            Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            Card CardTemplate = null;

            switch (CardType)
            {
                case "Creature":
                case "Creature Cards":
                    if (!DicCardsByType[CreatureCard.CreatureCardType].TryGetValue(Path, out CardTemplate))
                    {
                        CardTemplate = new CreatureCard(Path, null, DicRequirement, DicEffects, DicAutomaticSkillTarget, DicManualSkillTarget);
                        DicCardsByType[CreatureCard.CreatureCardType].Add(Path, CardTemplate);
                    }
                    break;

                case "Item":
                case "Item Cards":
                    if (!DicCardsByType[ItemCard.ItemCardType].TryGetValue(Path, out CardTemplate))
                    {
                        CardTemplate = new ItemCard(Path, null, DicRequirement, DicEffects, DicAutomaticSkillTarget, DicManualSkillTarget);
                        DicCardsByType[ItemCard.ItemCardType].Add(Path, CardTemplate);
                    }
                    break;

                case "Spell Cards":
                case SpellCard.SpellCardType:
                    if (!DicCardsByType[SpellCard.SpellCardType].TryGetValue(Path, out CardTemplate))
                    {
                        CardTemplate = new SpellCard(Path, null, DicRequirement, DicEffects, DicAutomaticSkillTarget, DicManualSkillTarget);
                        DicCardsByType[SpellCard.SpellCardType].Add(Path, CardTemplate);
                    }
                    break;
            }

            Card LoadedCard = CardTemplate.Copy(DicRequirement, DicEffects, DicAutomaticSkillTarget, DicManualSkillTarget);
            if (Content != null)
            {
                LoadedCard.LoadCardAssets(Content);
            }

            return LoadedCard;
        }

        public static void InitTextParser(ContentManager Content, CardSymbols Symbols, SpriteFont fntMenuText, Color TextColor)
        {
            Card.TextParser = CreateTextParser(Content, Symbols, fntMenuText, TextColor, InfoTextWidth * Constants.Height / 720f);
        }

        public static DynamicText CreateTextParser(ContentManager Content, CardSymbols Symbols, SpriteFont fntMenuText, Color TextColor, float TextWidth)
        {
            DynamicText NewTextParser = new DynamicText();
            NewTextParser.TextMaxWidthInPixel = TextWidth;
            NewTextParser.LineHeight = fntMenuText.LineSpacing;
            NewTextParser.TextColor = TextColor;
            NewTextParser.ListProcessor.Add(new RegularTextProcessor(NewTextParser, fntMenuText));
            IconProcessor IconParser = new IconProcessor(NewTextParser);
            NewTextParser.ListProcessor.Add(IconParser);
            NewTextParser.ListProcessor.Add(new DefaultTextProcessor(NewTextParser, fntMenuText));
            NewTextParser.SetDefaultProcessor(new DefaultTextProcessor(NewTextParser, fntMenuText));
            NewTextParser.Load(Content);
            PreloadIcons(IconParser, Symbols);

            return NewTextParser;
        }

        public static void PreloadIcons(IconProcessor IconParser, CardSymbols Symbols)
        {
            foreach (KeyValuePair<string, Texture2D> NamedIcon in Symbols.DicIconByName)
            {
                IconParser.PreloadImage(NamedIcon.Key, NamedIcon.Value);
            }
        }

        public Card Copy(Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffects, Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget,
            Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            Card NewCopy = DoCopy(DicRequirement, DicEffects, DicAutomaticSkillTarget, DicManualSkillTarget);

            NewCopy.Description = Description;
            NewCopy.Rarity = Rarity;
            NewCopy.MagicCost = MagicCost;
            NewCopy.IsHidden = IsHidden;

            return NewCopy;
        }

        public abstract Card DoCopy(Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffects, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget);

        public abstract void LoadCardAssets(ContentManager Content);

        /// <summary>
        /// For a copy of a card that was read without its illustration.
        /// </summary>
        public void LoadMissingCardAssets(ContentManager Content)
        {
            if (sprCard == null)
            {
                LoadCardAssets(Content);
            }
        }

        public abstract Texture2D LoadIllustration(ContentManager Content);

        public bool HasActivationForRequirement(string RequirementName)
        {
            foreach (BaseAutomaticSkill CardSkill in ListActiveSkill)
            {
                foreach (BaseSkillActivation CardActivation in CardSkill.CurrentSkillLevel.ListActivation)
                {
                    foreach (BaseSkillRequirement ActivationRequirement in CardActivation.ListRequirement)
                    {
                        if (ActivationRequirement.SkillRequirementName == RequirementName)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        public Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> GetAvailableActivation(string RequirementName)
        {
            Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation = new Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>>();

            foreach (BaseAutomaticSkill ActiveSkill in ListActiveSkill)
            {
                List<BaseSkillActivation> ListAvailableActivation = ActiveSkill.GetAvailableActivation(RequirementName);
                if (ListAvailableActivation != null && ListAvailableActivation.Count > 0)
                {
                    DicSkillActivation.Add(ActiveSkill, ListAvailableActivation);
                }
            }

            return DicSkillActivation;
        }

        public void DrawCard(CustomSpriteBatch g)
        {
            DrawPresentedCard(g, sprCard);
        }

        public static void DrawPresentedCard(CustomSpriteBatch g, Texture2D sprCard)
        {
            float Ratio = Constants.Height / 720f;
            //Draw Card on left
            g.Draw(sprCard, new Vector2(300, 140f / 3) * Ratio, new Rectangle(0, 0, sprCard.Width, sprCard.Height), Color.White, 0f, new Vector2(sprCard.Width / 2, 0), Ratio, SpriteEffects.None, 0f);
        }

        public abstract List<Texture2D> GetIcons(CardSymbols Symbols);

        public abstract BoardCardReward.RewardCategories GetRewardCategory();

        public virtual void DrawCardInfo(CustomSpriteBatch g, CardSymbols Symbols, SpriteFont fntCardInfo, Player ActivePlayer, float OffsetX, float OffsetY, SorcererStreetMap Map = null)
        {
            float Ratio = Constants.Height / 720f;
            float WindowX = InfoWindowX * Ratio + OffsetX;
            float WindowY = InfoWindowY * Ratio + OffsetY;

            MenuHelper.DrawNamedBox(g, CardType, new Vector2(WindowX, WindowY), Convert.ToInt32(InfoWindowWidth * Ratio), Convert.ToInt32(InfoWindowHeight * Ratio));

            g.DrawString(fntCardInfo, Name, new Vector2(WindowX + 40 * Ratio, WindowY + 24 * Ratio), SorcererStreetMap.TextColor);
            g.DrawString(fntCardInfo, AddSeries(CardType), new Vector2(WindowX + 40 * Ratio, WindowY + 60 * Ratio), SorcererStreetMap.TextColor);

            MenuHelper.DrawIcon(g, Symbols.GetRarityIcon(Rarity), new Vector2(WindowX + InfoIconX * Ratio, WindowY + 23 * Ratio));

            DrawInfoValue(g, fntCardInfo, Symbols.sprMenuG, ActivePlayer.GetFinalCardCost(this, Map), new Vector2(WindowX + 39 * Ratio, WindowY + 131 * Ratio));

            if (!DescriptionText.IsInit)
            {
                DescriptionText.ParseText(Description);
            }

            DescriptionText.Draw(g, new Vector2(WindowX + 40 * Ratio, WindowY + InfoDescriptionY * Ratio));
        }

        public string GetNameWithSeries()
        {
            return AddSeries(Name);
        }

        private string AddSeries(string CardText)
        {
            if (Category.Length == 0)
            {
                return CardText;
            }

            return CardText + " (" + Category + ")";
        }

        protected static void DrawInfoValue(CustomSpriteBatch g, SpriteFont fntCardInfo, Texture2D sprIcon, int Value, Vector2 Position)
        {
            float Ratio = Constants.Height / 720f;
            MenuHelper.DrawIcon(g, sprIcon, Position);
            g.DrawStringVerticallyAligned(fntCardInfo, Value.ToString(), Position + new Vector2(21, 18) * Ratio, SorcererStreetMap.TextColor);
        }

        /// <summary>
        /// What using the card needs besides its cost, drawn after it.
        /// </summary>
        protected static void DrawConditionIcons(CustomSpriteBatch g, List<Texture2D> ListConditionIcon, float OffsetX, float OffsetY)
        {
            float Ratio = Constants.Height / 720f;
            for (int I = 0; I < ListConditionIcon.Count; ++I)
            {
                MenuHelper.DrawIcon(g, ListConditionIcon[I], new Vector2((InfoWindowX + InfoConditionX + InfoConditionWidth * I) * Ratio + OffsetX, (InfoWindowY + InfoConditionY) * Ratio + OffsetY));
            }
        }

        protected static void DrawTypeIcon(CustomSpriteBatch g, Texture2D sprIcon, float OffsetX, float OffsetY)
        {
            float Ratio = Constants.Height / 720f;
            MenuHelper.DrawIcon(g, sprIcon, new Vector2((InfoWindowX + InfoIconX) * Ratio + OffsetX, (InfoWindowY + InfoTypeIconY) * Ratio + OffsetY));
        }

        public static void DrawCardMiniature(CustomSpriteBatch g, Texture2D sprCardFront, Texture2D sprCardBack, Color CardFrontColor, float X, float Y, float ScaleX, float ScaleY, bool IsFaceDown)
        {
            int FinalCardWidth = (int)(Constants.Width / 4.70588255);
            int FinalCardHeight = (int)(Constants.Height / 2.11764717);
            DrawCard(g, sprCardFront, sprCardBack, CardFrontColor, X, Y, FinalCardWidth, FinalCardHeight, ScaleX, ScaleY, IsFaceDown);
        }

        public static void DrawCard(CustomSpriteBatch g, Texture2D sprCardFront, Texture2D sprCardBack, Color CardFrontColor, float X, float Y, int CardWidth, int CardHeight, float ScaleX, float ScaleY,
            bool IsFaceDown)
        {
            if (IsFaceDown)
            {
                g.Draw(sprCardBack, new Rectangle((int)X, (int)Y, (int)(CardWidth * ScaleX), (int)(CardHeight * ScaleY)), new Rectangle(0, 0, sprCardBack.Width, sprCardBack.Height), CardFrontColor, 0, new Vector2(sprCardBack.Width / 2, 0), SpriteEffects.None, 0f);
            }
            else
            {
                g.Draw(sprCardFront, new Rectangle((int)X, (int)Y, (int)(CardWidth * -ScaleX), (int)(CardHeight * ScaleY)), new Rectangle(0, 0, sprCardFront.Width, sprCardFront.Height), CardFrontColor, 0, new Vector2(sprCardFront.Width / 2, 0), SpriteEffects.None, 0f);
            }
        }

        public static int MiniatureWidth
        {
            get
            {
                return (int)(Constants.Width / 4.70588255);
            }
        }

        public static int MiniatureHeight
        {
            get
            {
                return (int)(Constants.Height / 2.11764717);
            }
        }

        public static void DrawCardMiniatureCentered(CustomSpriteBatch g, Texture2D sprCardFront, Texture2D sprCardBack, Color CardFrontColor, float X, float Y, float ScaleX, float ScaleY,
            bool IsFaceDown)
        {
            int FinalCardWidth = MiniatureWidth;
            int FinalCardHeight = MiniatureHeight;

            if (IsFaceDown)
            {
                g.Draw(sprCardBack, new Rectangle((int)X, (int)Y, (int)(FinalCardWidth * ScaleX), (int)(FinalCardHeight * ScaleY)), new Rectangle(0, 0, sprCardBack.Width, sprCardBack.Height), CardFrontColor, 0, new Vector2(sprCardBack.Width / 2, sprCardBack.Height / 2), SpriteEffects.None, 0f);
            }
            else
            {
                g.Draw(sprCardFront, new Rectangle((int)X, (int)Y, (int)(FinalCardWidth * -ScaleX), (int)(FinalCardHeight * ScaleY)), new Rectangle(0, 0, sprCardFront.Width, sprCardFront.Height), CardFrontColor, 0, new Vector2(sprCardFront.Width / 2, sprCardFront.Height / 2), SpriteEffects.None,
                    0f);
            }
        }

        public virtual ActionPanelSorcererStreet ActivateOnMap(SorcererStreetMap Map, int ActivePlayerIndex)
        {
            return null;
        }

        /// <summary>
        /// Whether discarding the right kind of card makes this one stronger.
        /// </summary>
        public virtual bool HasSynthesis()
        {
            return false;
        }

        public virtual bool HasElement(ElementalAffinity Element)
        {
            return false;
        }

        public virtual bool IsItemOfType(ItemCard.ItemTypes ItemType)
        {
            return false;
        }

        public virtual bool IsSpellOfType(SpellCard.SpellTypes SpellType)
        {
            return false;
        }

        public virtual bool IsEquipmentRestricted(CreatureCard Creature)
        {
            return true;
        }

        public virtual bool KeepsAbilitiesWhenEquipped()
        {
            return true;
        }

        public virtual ActionPanelSorcererStreet ActivateInBattle(SorcererStreetMap Map, int ActivePlayerIndex)
        {
            return null;
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
