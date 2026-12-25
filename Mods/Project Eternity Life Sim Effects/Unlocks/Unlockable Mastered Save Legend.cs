using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of a saving throw the character is a master in, whatever made it one, that becomes legendary: its critical failures become failures and its failures deal
    // half damage.
    public class UnlockableMasteredSaveLegend : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Mastered Save Legend";
        private const string Fortitude = "Fortitude";
        private const string Reflex = "Reflex";
        private const string Will = "Will";

        private string _ChoiceName = "";

        public UnlockableMasteredSaveLegend()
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
            AddMasteredSave(SaveChoice, SaveOwner, Fortitude);
            AddMasteredSave(SaveChoice, SaveOwner, Reflex);
            AddMasteredSave(SaveChoice, SaveOwner, Will);
            if (SaveChoice.ListOption.Count == 0)
            {
                SaveChoice.Instruction = "Become a master in a saving throw first.";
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

        private static void AddMasteredSave(LevelUpChoice SaveChoice, PlayerCharacter SaveOwner, string SavingThrow)
        {
            ProficiencyLink SaveProficiency;
            if (SaveOwner.DicProficiencyLevelByName.TryGetValue(SavingThrow, out SaveProficiency) && SaveProficiency.ProficiencyRank == Proficiency.ProficiencyRanks.Master)
            {
                SaveChoice.ListOption.Add(new LevelUpChoiceOption(SavingThrow, SavingThrow));
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableMasteredSaveLegend NewUnlockable = new UnlockableMasteredSaveLegend();
            NewUnlockable._ChoiceName = _ChoiceName;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableMasteredSaveLegend NewUnlockable = new UnlockableMasteredSaveLegend();
            NewUnlockable._ChoiceName = BR.ReadString();
            return NewUnlockable;
        }

        #region Properties

        [Category("Mastered Save Legend")]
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

        #endregion
    }
}
