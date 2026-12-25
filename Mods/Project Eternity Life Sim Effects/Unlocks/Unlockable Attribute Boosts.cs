using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One set of attribute boosts, such as an ancestry's, a background's or the four boosts of a level. Every boost of the set goes to a different attribute.
    // The fixed boosts and flaws are given; the restricted boost is picked among a few attributes, then the free boosts among all of them.
    // An ancestry can offer two free boosts instead of its listed boosts and flaws.
    public class UnlockableAttributeBoosts : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Attribute Boosts";
        private const string ListedBoostsOption = "Listed";
        private const string TwoFreeBoostsOption = "Two Free";

        private string _ChoiceName = "";
        private string _FixedAttributeNames = "";
        private string _FlawAttributeNames = "";
        private string _RestrictedAttributeNames = "";
        private byte _FreeBoostCount = 0;
        private bool _OffersTwoFreeBoostsInstead = false;

        public UnlockableAttributeBoosts()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter BoostOwner = Params.Owner;
            List<PlayerCharacter.CharacterStats> ListBoostedAttribute = new List<PlayerCharacter.CharacterStats>();
            if (_OffersTwoFreeBoostsInstead && IsTwoFreeBoostsSelected(BoostOwner))
            {
                OfferBoost(BoostOwner, _ChoiceName + " (1)", GetAllAttributes(), ListBoostedAttribute);
                OfferBoost(BoostOwner, _ChoiceName + " (2)", GetAllAttributes(), ListBoostedAttribute);
                return;
            }

            foreach (PlayerCharacter.CharacterStats FixedAttribute in GetAttributes(_FixedAttributeNames))
            {
                AddAttributeChange(FixedAttribute, false);
                ListBoostedAttribute.Add(FixedAttribute);
            }

            foreach (PlayerCharacter.CharacterStats FlawAttribute in GetAttributes(_FlawAttributeNames))
            {
                AddAttributeChange(FlawAttribute, true);
            }

            int BoostNumber = 1;
            List<PlayerCharacter.CharacterStats> ListRestrictedAttribute = GetAttributes(_RestrictedAttributeNames);
            if (ListRestrictedAttribute.Count > 0)
            {
                OfferBoost(BoostOwner, _ChoiceName + " (" + BoostNumber + ")", ListRestrictedAttribute, ListBoostedAttribute);
                ++BoostNumber;
            }

            for (int F = 0; F < _FreeBoostCount; ++F)
            {
                OfferBoost(BoostOwner, _ChoiceName + " (" + BoostNumber + ")", GetAllAttributes(), ListBoostedAttribute);
                ++BoostNumber;
            }
        }

        // The Remaster rule for every ancestry: two free boosts instead of the listed boosts and flaws.
        private bool IsTwoFreeBoostsSelected(PlayerCharacter BoostOwner)
        {
            string OptionChoiceName = _ChoiceName + " Option";
            LevelUpChoice OptionChoice = new LevelUpChoice(OptionChoiceName);
            OptionChoice.ListOption.Add(new LevelUpChoiceOption(ListedBoostsOption, "Listed boosts and flaws"));
            OptionChoice.ListOption.Add(new LevelUpChoiceOption(TwoFreeBoostsOption, "Two free boosts"));
            BoostOwner.OfferLevelUpChoice(OptionChoice);
            string Selection = BoostOwner.GetLevelUpSelection(OptionChoiceName);
            if (!OptionChoice.Allows(Selection))
            {
                return false;
            }

            if (!BoostOwner.IsLevelUpChoiceApplied(OptionChoiceName))
            {
                BoostOwner.RecordAppliedLevelUpChoice(OptionChoiceName);
            }

            return Selection == TwoFreeBoostsOption;
        }

        // The boost is given again each time the traits are read, but the choice counts as a new unlock only once.
        private void OfferBoost(PlayerCharacter BoostOwner, string BoostChoiceName, List<PlayerCharacter.CharacterStats> ListAllowedAttribute, List<PlayerCharacter.CharacterStats> ListBoostedAttribute)
        {
            LevelUpChoice BoostChoice = new LevelUpChoice(BoostChoiceName);
            foreach (PlayerCharacter.CharacterStats AllowedAttribute in ListAllowedAttribute)
            {
                if (!ListBoostedAttribute.Contains(AllowedAttribute))
                {
                    BoostChoice.ListOption.Add(new LevelUpChoiceOption(AllowedAttribute.ToString(), LifeSimCharacterParams.Rules.AttributeNames.GetAbbreviation(AllowedAttribute)));
                }
            }

            BoostOwner.OfferLevelUpChoice(BoostChoice);
            string Selection = BoostOwner.GetLevelUpSelection(BoostChoiceName);
            if (!BoostChoice.Allows(Selection))
            {
                return;
            }

            PlayerCharacter.CharacterStats ChosenAttribute = Enum.Parse<PlayerCharacter.CharacterStats>(Selection);
            AddAttributeChange(ChosenAttribute, false);
            ListBoostedAttribute.Add(ChosenAttribute);
            if (!BoostOwner.IsLevelUpChoiceApplied(BoostChoiceName))
            {
                BoostOwner.RecordAppliedLevelUpChoice(BoostChoiceName);
            }
        }

        private void AddAttributeChange(PlayerCharacter.CharacterStats Attribute, bool IsFlaw)
        {
            StatsToAsign AttributeChange = new StatsToAsign();
            AttributeChange.ArrayStatToChoose = new PlayerCharacter.CharacterStats[] { Attribute };
            AttributeChange.IsFlaw = IsFlaw;
            ListSourceStatBoost.Add(AttributeChange);
        }

        private static List<PlayerCharacter.CharacterStats> GetAttributes(string AttributeNames)
        {
            List<PlayerCharacter.CharacterStats> ListAttribute = new List<PlayerCharacter.CharacterStats>();
            foreach (string AttributeName in AttributeNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                ListAttribute.Add(Enum.Parse<PlayerCharacter.CharacterStats>(AttributeName));
            }

            return ListAttribute;
        }

        private static List<PlayerCharacter.CharacterStats> GetAllAttributes()
        {
            List<PlayerCharacter.CharacterStats> ListAttribute = new List<PlayerCharacter.CharacterStats>();
            foreach (PlayerCharacter.CharacterStats ActiveAttribute in Enum.GetValues<PlayerCharacter.CharacterStats>())
            {
                if (ActiveAttribute != PlayerCharacter.CharacterStats.Free)
                {
                    ListAttribute.Add(ActiveAttribute);
                }
            }

            return ListAttribute;
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_FixedAttributeNames);
            BW.Write(_FlawAttributeNames);
            BW.Write(_RestrictedAttributeNames);
            BW.Write(_FreeBoostCount);
            BW.Write(_OffersTwoFreeBoostsInstead);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableAttributeBoosts NewUnlockable = new UnlockableAttributeBoosts();
            NewUnlockable._ChoiceName = _ChoiceName;
            NewUnlockable._FixedAttributeNames = _FixedAttributeNames;
            NewUnlockable._FlawAttributeNames = _FlawAttributeNames;
            NewUnlockable._RestrictedAttributeNames = _RestrictedAttributeNames;
            NewUnlockable._FreeBoostCount = _FreeBoostCount;
            NewUnlockable._OffersTwoFreeBoostsInstead = _OffersTwoFreeBoostsInstead;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableAttributeBoosts NewUnlockable = new UnlockableAttributeBoosts();
            NewUnlockable._ChoiceName = BR.ReadString();
            NewUnlockable._FixedAttributeNames = BR.ReadString();
            NewUnlockable._FlawAttributeNames = BR.ReadString();
            NewUnlockable._RestrictedAttributeNames = BR.ReadString();
            NewUnlockable._FreeBoostCount = BR.ReadByte();
            NewUnlockable._OffersTwoFreeBoostsInstead = BR.ReadBoolean();
            return NewUnlockable;
        }

        #region Properties

        [Category("Attribute Boosts")]
        [Description("Name shared by the boost choices: each one is displayed and saved as this name followed by its number. The two free boosts option is saved as this name followed by Option.")]
        [DefaultValue("")]
        public string ChoiceName
        {
            get
            {
                return _ChoiceName;
            }

            set
            {
                _ChoiceName = value;
            }
        }

        [Category("Attribute Boosts")]
        [Description("Attributes boosted without a choice, such as DEX|INT for an elf, separated by |. The other boosts of the set cannot go to them.")]
        [DefaultValue("")]
        public string FixedAttributeNames
        {
            get
            {
                return _FixedAttributeNames;
            }

            set
            {
                _FixedAttributeNames = value;
            }
        }

        [Category("Attribute Boosts")]
        [Description("Attributes lowered by one, such as CON for an elf, separated by |.")]
        [DefaultValue("")]
        public string FlawAttributeNames
        {
            get
            {
                return _FlawAttributeNames;
            }

            set
            {
                _FlawAttributeNames = value;
            }
        }

        [Category("Attribute Boosts")]
        [Description("Attributes one boost is picked among, such as INT|WIS for a background, separated by |. Empty gives no restricted boost.")]
        [DefaultValue("")]
        public string RestrictedAttributeNames
        {
            get
            {
                return _RestrictedAttributeNames;
            }

            set
            {
                _RestrictedAttributeNames = value;
            }
        }

        [Category("Attribute Boosts")]
        [Description("Number of boosts picked among all six attributes, after the restricted boost.")]
        [DefaultValue(typeof(byte), "0")]
        public byte FreeBoostCount
        {
            get
            {
                return _FreeBoostCount;
            }

            set
            {
                _FreeBoostCount = value;
            }
        }

        [Category("Attribute Boosts")]
        [Description("Lets the character take two free boosts instead of the fixed boosts, the flaws, the restricted boost and the free boosts, as an ancestry allows.")]
        [DefaultValue(false)]
        public bool OffersTwoFreeBoostsInstead
        {
            get
            {
                return _OffersTwoFreeBoostsInstead;
            }

            set
            {
                _OffersTwoFreeBoostsInstead = value;
            }
        }

        #endregion
    }
}
