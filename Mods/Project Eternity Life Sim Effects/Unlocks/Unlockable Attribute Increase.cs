using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one attribute modifier to raise by a whole 1, even above +4 where a boost only counts for half, or to a given modifier when that is higher.
    public class UnlockableAttributeIncrease : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Attribute Increase";

        private string _ChoiceName = "";
        private int _LowestModifier = 4;

        public UnlockableAttributeIncrease()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter AttributeOwner = Params.Owner;
            LevelUpChoice AttributeChoice = new LevelUpChoice(_ChoiceName);
            foreach (PlayerCharacter.CharacterStats OfferedAttribute in Enum.GetValues<PlayerCharacter.CharacterStats>())
            {
                if (OfferedAttribute != PlayerCharacter.CharacterStats.Free)
                {
                    AttributeChoice.ListOption.Add(new LevelUpChoiceOption(OfferedAttribute.ToString(), LifeSimCharacterParams.Rules.AttributeNames.GetAbbreviation(OfferedAttribute)));
                }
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
            UnlockableAttributeIncrease NewUnlockable = new UnlockableAttributeIncrease();
            NewUnlockable._ChoiceName = _ChoiceName;
            NewUnlockable._LowestModifier = _LowestModifier;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableAttributeIncrease NewUnlockable = new UnlockableAttributeIncrease();
            NewUnlockable._ChoiceName = BR.ReadString();
            NewUnlockable._LowestModifier = BR.ReadInt32();
            return NewUnlockable;
        }

        #region Properties

        [Category("Attribute Increase")]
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

        [Category("Attribute Increase")]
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
