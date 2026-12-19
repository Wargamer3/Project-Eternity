using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one of two mastered saving throws that becomes legendary: its critical failures become failures and its failures deal half damage.
    public class UnlockableSavingThrowLegend : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Saving Throw Legend";

        private string _ChoiceName = "";
        private string _FirstChoiceName = "";
        private string _SecondChoiceName = "";

        public UnlockableSavingThrowLegend()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter SaveOwner = Params.Owner;
            if (SaveOwner.IsLevelUpChoiceApplied(_ChoiceName))
            {
                return;
            }

            LevelUpChoice SaveChoice = new LevelUpChoice(_ChoiceName);
            if (SaveOwner.IsLevelUpChoiceApplied(_FirstChoiceName) && SaveOwner.IsLevelUpChoiceApplied(_SecondChoiceName))
            {
                string FirstSave = SaveOwner.GetLevelUpSelection(_FirstChoiceName);
                string SecondSave = SaveOwner.GetLevelUpSelection(_SecondChoiceName);
                SaveChoice.ListOption.Add(new LevelUpChoiceOption(FirstSave, FirstSave));
                SaveChoice.ListOption.Add(new LevelUpChoiceOption(SecondSave, SecondSave));
            }
            else
            {
                SaveChoice.Instruction = "Choose " + _FirstChoiceName + " and " + _SecondChoiceName + " first.";
            }

            SaveOwner.OfferLevelUpChoice(SaveChoice);
            string Selection = SaveOwner.GetLevelUpSelection(_ChoiceName);
            if (SaveChoice.Allows(Selection))
            {
                SaveOwner.RaiseLevelUpProficiency(Selection, Proficiency.ProficiencyRanks.Legendary);
                SaveOwner.Combat.SetSaveOutcome(Selection, StrikeDegree.CriticalFailure, StrikeDegree.Failure, 1);
                SaveOwner.Combat.SetSaveOutcome(Selection, StrikeDegree.Failure, StrikeDegree.Failure, 2);
                SaveOwner.RecordAppliedLevelUpChoice(_ChoiceName);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_FirstChoiceName);
            BW.Write(_SecondChoiceName);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableSavingThrowLegend { _ChoiceName = _ChoiceName, _FirstChoiceName = _FirstChoiceName, _SecondChoiceName = _SecondChoiceName };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableSavingThrowLegend { _ChoiceName = BR.ReadString(), _FirstChoiceName = BR.ReadString(), _SecondChoiceName = BR.ReadString() };
        }

        #region Properties

        [Category("Saving Throw Legend")]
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

        [Category("Saving Throw Legend")]
        [Description("Name of the first Saving Throw Mastery choice. Its saving throw is one of the two offered.")]
        [DefaultValue("")]
        public string FirstChoiceName
        {
            get
            {
                return _FirstChoiceName;
            }

            set
            {
                _FirstChoiceName = value;
            }
        }

        [Category("Saving Throw Legend")]
        [Description("Name of the second Saving Throw Mastery choice. Its saving throw is the other one offered.")]
        [DefaultValue("")]
        public string SecondChoiceName
        {
            get
            {
                return _SecondChoiceName;
            }

            set
            {
                _SecondChoiceName = value;
            }
        }

        #endregion
    }
}
