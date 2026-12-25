using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one of the attributes the character's deity favors, whose modifier is increased, as one the power poured into an item raises.
    public class UnlockableDeityAttributeIncrease : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Deity Attribute Increase";

        private string _ChoiceName = "";
        private int _LowestModifier = 4;

        public UnlockableDeityAttributeIncrease()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter AttributeOwner = Params.Owner;
            LevelUpChoice AttributeChoice = new LevelUpChoice(_ChoiceName);
            foreach (string AttributeName in AttributeOwner.Deity.DevoteeBenefits.DivineAttributeRelativePath.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                PlayerCharacter.CharacterStats OfferedAttribute = Enum.Parse<PlayerCharacter.CharacterStats>(AttributeName);
                AttributeChoice.ListOption.Add(new LevelUpChoiceOption(OfferedAttribute.ToString(), LifeSimCharacterParams.Rules.AttributeNames.GetAbbreviation(OfferedAttribute)));
            }

            AttributeOwner.OfferLevelUpChoice(AttributeChoice);
            string Selection = AttributeOwner.GetLevelUpSelection(_ChoiceName);
            if (!AttributeChoice.Allows(Selection))
            {
                return;
            }

            StatsToAsign AttributeChange = new StatsToAsign();
            AttributeChange.ArrayStatToChoose = new PlayerCharacter.CharacterStats[] { Enum.Parse<PlayerCharacter.CharacterStats>(Selection) };
            AttributeChange.IsIncrease = true;
            AttributeChange.LowestIncreasedModifier = _LowestModifier;
            ListSourceStatBoost.Add(AttributeChange);

            // The increase is given again each time the unlockables are read, but the choice counts as a new unlock only once.
            if (!AttributeOwner.IsLevelUpChoiceApplied(_ChoiceName))
            {
                AttributeOwner.RecordAppliedLevelUpChoice(_ChoiceName);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_LowestModifier);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableDeityAttributeIncrease NewUnlockable = new UnlockableDeityAttributeIncrease();
            NewUnlockable._ChoiceName = _ChoiceName;
            NewUnlockable._LowestModifier = _LowestModifier;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableDeityAttributeIncrease NewUnlockable = new UnlockableDeityAttributeIncrease();
            NewUnlockable._ChoiceName = BR.ReadString();
            NewUnlockable._LowestModifier = BR.ReadInt32();
            return NewUnlockable;
        }

        #region Properties

        [Category("Deity Attribute Increase")]
        [Description("Name that displays this choice and saves its selection with the character. It must be unique on the character.")]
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

        [Category("Deity Attribute Increase")]
        [Description("The increased modifier is at least this one.")]
        [DefaultValue(4)]
        public int LowestModifier
        {
            get
            {
                return _LowestModifier;
            }

            set
            {
                _LowestModifier = value;
            }
        }

        #endregion
    }
}
