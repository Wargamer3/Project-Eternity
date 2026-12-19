using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one saving throw that becomes master: its successes become critical successes.
    public class UnlockableSavingThrowMastery : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Saving Throw Mastery";

        private string _ChoiceName = "";
        private string _ExcludedChoiceName = "";

        public UnlockableSavingThrowMastery()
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
            if (string.IsNullOrEmpty(_ExcludedChoiceName))
            {
                SaveChoice.ListOption.Add(new LevelUpChoiceOption("Fortitude", "Fortitude"));
                SaveChoice.ListOption.Add(new LevelUpChoiceOption("Reflex", "Reflex"));
                SaveChoice.ListOption.Add(new LevelUpChoiceOption("Will", "Will"));
            }
            else if (SaveOwner.IsLevelUpChoiceApplied(_ExcludedChoiceName))
            {
                string ExcludedSave = SaveOwner.GetLevelUpSelection(_ExcludedChoiceName);
                AddOtherSave(SaveChoice, "Fortitude", ExcludedSave);
                AddOtherSave(SaveChoice, "Reflex", ExcludedSave);
                AddOtherSave(SaveChoice, "Will", ExcludedSave);
            }
            else
            {
                SaveChoice.Instruction = "Choose " + _ExcludedChoiceName + " first.";
            }

            SaveOwner.OfferLevelUpChoice(SaveChoice);
            string Selection = SaveOwner.GetLevelUpSelection(_ChoiceName);
            if (SaveChoice.Allows(Selection))
            {
                SaveOwner.RaiseLevelUpProficiency(Selection, Proficiency.ProficiencyRanks.Master);
                SaveOwner.Combat.SetSaveOutcome(Selection, StrikeDegree.Success, StrikeDegree.CriticalSuccess, 1);
                SaveOwner.RecordAppliedLevelUpChoice(_ChoiceName);
            }
        }

        private static void AddOtherSave(LevelUpChoice SaveChoice, string SavingThrow, string ExcludedSave)
        {
            if (SavingThrow != ExcludedSave)
            {
                SaveChoice.ListOption.Add(new LevelUpChoiceOption(SavingThrow, SavingThrow));
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_ExcludedChoiceName);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableSavingThrowMastery { _ChoiceName = _ChoiceName, _ExcludedChoiceName = _ExcludedChoiceName };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableSavingThrowMastery { _ChoiceName = BR.ReadString(), _ExcludedChoiceName = BR.ReadString() };
        }

        #region Properties

        [Category("Saving Throw Mastery")]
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

        [Category("Saving Throw Mastery")]
        [Description("Name of an earlier saving throw choice. This choice waits for it and cannot select the same saving throw. Leave empty for a first choice.")]
        [DefaultValue("")]
        public string ExcludedChoiceName
        {
            get
            {
                return _ExcludedChoiceName;
            }

            set
            {
                _ExcludedChoiceName = value;
            }
        }

        #endregion
    }
}
