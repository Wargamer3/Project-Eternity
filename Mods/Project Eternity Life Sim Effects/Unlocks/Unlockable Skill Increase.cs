using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one skill to raise by one rank. With UsesFeatSubject, the only skill is the subject of the feat that has the increase,
    // such as the Lore of Additional Lore, and the choice name carries the subject.
    public class UnlockableSkillIncrease : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Skill Increase";

        private string _ChoiceName = "";
        private string _SkillPaths = "";
        private Proficiency.ProficiencyRanks _MaximumRank = Proficiency.ProficiencyRanks.Expert;
        private bool _UsesFeatSubject = false;
        private string _ProficiencyCategories = "";

        public UnlockableSkillIncrease()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter SkillOwner = Params.Owner;
            string IncreaseChoiceName = _ChoiceName;
            List<string> ListIncreaseSkillPath;
            if (_UsesFeatSubject)
            {
                IncreaseChoiceName = _ChoiceName + " (" + Path.GetFileName(Params.UnlockingFeatSubject) + ")";
                ListIncreaseSkillPath = new List<string>();
                ListIncreaseSkillPath.Add(Params.UnlockingFeatSubject);
            }
            else
            {
                ListIncreaseSkillPath = ProficiencyPathList.GetOfferedPaths(_SkillPaths, _ProficiencyCategories);
            }

            if (SkillOwner.IsLevelUpChoiceApplied(IncreaseChoiceName))
            {
                return;
            }

            LevelUpChoice SkillChoice = new LevelUpChoice(IncreaseChoiceName);
            string Selection = SkillOwner.GetLevelUpSelection(IncreaseChoiceName);
            bool SelectionOffered = false;
            Proficiency.ProficiencyRanks SelectedRank = Proficiency.ProficiencyRanks.None;
            foreach (string SkillPath in ListIncreaseSkillPath)
            {
                Proficiency.ProficiencyRanks CurrentRank = Proficiency.ProficiencyRanks.None;
                if (SkillOwner.DicProficiencyLevelByName.TryGetValue(SkillPath, out ProficiencyLink CurrentLink))
                {
                    CurrentRank = CurrentLink.ProficiencyRank;
                }

                if (CurrentRank >= _MaximumRank)
                {
                    continue;
                }

                Proficiency.ProficiencyRanks RaisedRank = GetNextRank(CurrentRank);
                SkillChoice.ListOption.Add(new LevelUpChoiceOption(SkillPath, Path.GetFileName(SkillPath) + " (" + RaisedRank + ")"));
                if (SkillPath == Selection)
                {
                    SelectionOffered = true;
                    SelectedRank = RaisedRank;
                }
            }

            SkillOwner.OfferLevelUpChoice(SkillChoice);
            if (SelectionOffered)
            {
                SkillOwner.RaiseLevelUpProficiency(Selection, SelectedRank);
                SkillOwner.RecordAppliedLevelUpChoice(IncreaseChoiceName);
            }
        }

        private static Proficiency.ProficiencyRanks GetNextRank(Proficiency.ProficiencyRanks CurrentRank)
        {
            switch (CurrentRank)
            {
                case Proficiency.ProficiencyRanks.None:
                    return Proficiency.ProficiencyRanks.Trained;

                case Proficiency.ProficiencyRanks.Trained:
                    return Proficiency.ProficiencyRanks.Expert;

                case Proficiency.ProficiencyRanks.Expert:
                    return Proficiency.ProficiencyRanks.Master;

                default:
                    return Proficiency.ProficiencyRanks.Legendary;
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_SkillPaths);
            BW.Write((byte)_MaximumRank);
            BW.Write(_UsesFeatSubject);
            BW.Write(_ProficiencyCategories);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableSkillIncrease { _ChoiceName = _ChoiceName, _SkillPaths = _SkillPaths, _MaximumRank = _MaximumRank, _UsesFeatSubject = _UsesFeatSubject, _ProficiencyCategories = _ProficiencyCategories };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableSkillIncrease { _ChoiceName = BR.ReadString(), _SkillPaths = BR.ReadString(), _MaximumRank = (Proficiency.ProficiencyRanks)BR.ReadByte(), _UsesFeatSubject = BR.ReadBoolean(), _ProficiencyCategories = BR.ReadString() };
        }

        #region Properties

        [Category("Skill Increase")]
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

        [Category("Skill Increase")]
        [Description("Proficiency paths of the skills the increase can raise, separated by |.")]
        [DefaultValue("")]
        public string SkillPaths
        {
            get
            {
                return _SkillPaths;
            }

            set
            {
                _SkillPaths = value;
            }
        }

        [Category("Skill Increase")]
        [Description("Highest rank the increase can raise a skill to. A skill already at this rank is not offered.")]
        [DefaultValue(Proficiency.ProficiencyRanks.Expert)]
        public Proficiency.ProficiencyRanks MaximumRank
        {
            get
            {
                return _MaximumRank;
            }

            set
            {
                _MaximumRank = value;
            }
        }

        [Category("Skill Increase")]
        [Description("Raises the subject of the feat that has this increase instead of SkillPaths, such as the Lore of Additional Lore. The choice name is followed by the subject.")]
        [DefaultValue(false)]
        public bool UsesFeatSubject
        {
            get
            {
                return _UsesFeatSubject;
            }

            set
            {
                _UsesFeatSubject = value;
            }
        }

        [Category("Skill Increase")]
        [Description("Proficiency categories separated by |, such as Skill|Lore. Every proficiency of these categories is offered after the listed paths.")]
        [DefaultValue("")]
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

        #endregion
    }
}
