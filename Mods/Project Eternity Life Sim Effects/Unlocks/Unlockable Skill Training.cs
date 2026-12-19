using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The starting skills of a class: as many choices of one untrained skill as the base count plus the Intelligence modifier.
    public class UnlockableSkillTraining : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Skill Training";

        private string _ChoiceName = "";
        private byte _BaseTrainingCount;
        private string _SkillPaths = "";
        private string _ProficiencyCategories = "";

        public UnlockableSkillTraining()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter SkillOwner = Params.Owner;
            List<string> ListSkillPath = ProficiencyPathList.GetOfferedPaths(_SkillPaths, _ProficiencyCategories);
            int TrainingCount = Math.Clamp(_BaseTrainingCount + SkillOwner.INT, 0, ListSkillPath.Count);
            for (int T = 1; T <= TrainingCount; T++)
            {
                string TrainingChoiceName = _ChoiceName + " (" + T + ")";
                if (SkillOwner.IsLevelUpChoiceApplied(TrainingChoiceName))
                {
                    continue;
                }

                LevelUpChoice TrainingChoice = new LevelUpChoice(TrainingChoiceName);
                foreach (string SkillPath in ListSkillPath)
                {
                    if (!SkillOwner.DicProficiencyLevelByName.TryGetValue(SkillPath, out ProficiencyLink CurrentLink) || CurrentLink.ProficiencyRank == Proficiency.ProficiencyRanks.None)
                    {
                        TrainingChoice.ListOption.Add(new LevelUpChoiceOption(SkillPath, Path.GetFileName(SkillPath)));
                    }
                }

                SkillOwner.OfferLevelUpChoice(TrainingChoice);
                string Selection = SkillOwner.GetLevelUpSelection(TrainingChoiceName);
                if (TrainingChoice.Allows(Selection))
                {
                    SkillOwner.RaiseLevelUpProficiency(Selection, Proficiency.ProficiencyRanks.Trained);
                    SkillOwner.RecordAppliedLevelUpChoice(TrainingChoiceName);
                }
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_BaseTrainingCount);
            BW.Write(_SkillPaths);
            BW.Write(_ProficiencyCategories);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableSkillTraining { _ChoiceName = _ChoiceName, _BaseTrainingCount = _BaseTrainingCount, _SkillPaths = _SkillPaths, _ProficiencyCategories = _ProficiencyCategories };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableSkillTraining { _ChoiceName = BR.ReadString(), _BaseTrainingCount = BR.ReadByte(), _SkillPaths = BR.ReadString(), _ProficiencyCategories = BR.ReadString() };
        }

        #region Properties

        [Category("Skill Training")]
        [Description("Name shared by the numbered choices: each one is displayed and saved as this name followed by its number.")]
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

        [Category("Skill Training")]
        [Description("Number of skills to train before the Intelligence modifier of the character is added.")]
        [DefaultValue(typeof(byte), "0")]
        public byte BaseTrainingCount
        {
            get
            {
                return _BaseTrainingCount;
            }

            set
            {
                _BaseTrainingCount = value;
            }
        }

        [Category("Skill Training")]
        [Description("Proficiency paths of the skills that can be trained, separated by |. A skill the character is already trained in is not offered.")]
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

        [Category("Skill Training")]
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
