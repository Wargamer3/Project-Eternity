using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one skill the character gets a bonus with without any item, among those whose automatic bonus is a given one, such as a skill at +1 raised to +2.
    public class UnlockableAutomaticSkillBonus : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Automatic Skill Bonus";

        private string _ChoiceName = "";
        private string _ProficiencyCategories = "Skill";
        private int _PreviousAmount = 0;
        private int _Amount = 1;

        public UnlockableAutomaticSkillBonus()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter SkillOwner = Params.Owner;
            LevelUpChoice SkillChoice = new LevelUpChoice(_ChoiceName);
            foreach (string SkillPath in ProficiencyPathList.GetOfferedPaths(string.Empty, _ProficiencyCategories))
            {
                if (SkillOwner.AutomaticBonuses.GetProficiencyBonus(SkillPath) == _PreviousAmount)
                {
                    SkillChoice.ListOption.Add(new LevelUpChoiceOption(SkillPath, Path.GetFileName(SkillPath) + " (+" + _Amount + ")"));
                }
            }

            SkillOwner.OfferLevelUpChoice(SkillChoice);
            string Selection = SkillOwner.GetLevelUpSelection(_ChoiceName);
            if (!SkillChoice.Allows(Selection))
            {
                return;
            }

            // The bonus is given again each time the unlockables are read, but the choice counts as a new unlock only once.
            SkillOwner.AutomaticBonuses.RaiseProficiency(Selection, _Amount);
            if (!SkillOwner.IsLevelUpChoiceApplied(_ChoiceName))
            {
                SkillOwner.RecordAppliedLevelUpChoice(_ChoiceName);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_ProficiencyCategories);
            BW.Write(_PreviousAmount);
            BW.Write(_Amount);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableAutomaticSkillBonus NewUnlockable = new UnlockableAutomaticSkillBonus();
            NewUnlockable._ChoiceName = _ChoiceName;
            NewUnlockable._ProficiencyCategories = _ProficiencyCategories;
            NewUnlockable._PreviousAmount = _PreviousAmount;
            NewUnlockable._Amount = _Amount;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableAutomaticSkillBonus NewUnlockable = new UnlockableAutomaticSkillBonus();
            NewUnlockable._ChoiceName = BR.ReadString();
            NewUnlockable._ProficiencyCategories = BR.ReadString();
            NewUnlockable._PreviousAmount = BR.ReadInt32();
            NewUnlockable._Amount = BR.ReadInt32();
            return NewUnlockable;
        }

        #region Properties

        [Category("Automatic Skill Bonus")]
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

        [Category("Automatic Skill Bonus")]
        [Description("Proficiency categories separated by |, such as Skill|Lore. Every proficiency of these categories is offered.")]
        [DefaultValue("Skill")]
        public string ProficiencyCategories
        {
            get
            {
                return _ProficiencyCategories;
            }

            set
            {
                _ProficiencyCategories = value;
            }
        }

        [Category("Automatic Skill Bonus")]
        [Description("Only the skills with this automatic bonus are offered: 0 to give a new skill its first bonus, 1 to raise a skill that is at +1.")]
        [DefaultValue(0)]
        public int PreviousAmount
        {
            get
            {
                return _PreviousAmount;
            }

            set
            {
                _PreviousAmount = value;
            }
        }

        [Category("Automatic Skill Bonus")]
        [Description("The whole bonus of the chosen skill from now on.")]
        [DefaultValue(1)]
        public int Amount
        {
            get
            {
                return _Amount;
            }

            set
            {
                _Amount = value;
            }
        }

        #endregion
    }
}
