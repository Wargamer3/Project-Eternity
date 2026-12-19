using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One proficiency the character picks among a list and raises straight to a rank, such as the weapon group of a fighter's mastery.
    public class UnlockableProficiencyChoice : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Proficiency Choice";

        private string _ChoiceName = "";
        private string _ProficiencyPaths = "";
        private Proficiency.ProficiencyRanks _Rank = Proficiency.ProficiencyRanks.Trained;
        private string _ProficiencyCategories = "";

        public UnlockableProficiencyChoice()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter ProficiencyOwner = Params.Owner;
            if (ProficiencyOwner.IsLevelUpChoiceApplied(_ChoiceName))
            {
                return;
            }

            LevelUpChoice ProficiencyChoice = new LevelUpChoice(_ChoiceName);
            foreach (string ProficiencyPath in ProficiencyPathList.GetOfferedPaths(_ProficiencyPaths, _ProficiencyCategories))
            {
                if (!ProficiencyOwner.DicProficiencyLevelByName.TryGetValue(ProficiencyPath, out ProficiencyLink CurrentLink) || CurrentLink.ProficiencyRank < _Rank)
                {
                    ProficiencyChoice.ListOption.Add(new LevelUpChoiceOption(ProficiencyPath, Path.GetFileName(ProficiencyPath) + " (" + _Rank + ")"));
                }
            }

            ProficiencyOwner.OfferLevelUpChoice(ProficiencyChoice);
            string Selection = ProficiencyOwner.GetLevelUpSelection(_ChoiceName);
            if (ProficiencyChoice.Allows(Selection))
            {
                ProficiencyOwner.RaiseLevelUpProficiency(Selection, _Rank);
                ProficiencyOwner.RecordAppliedLevelUpChoice(_ChoiceName);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_ProficiencyPaths);
            BW.Write((byte)_Rank);
            BW.Write(_ProficiencyCategories);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableProficiencyChoice { _ChoiceName = _ChoiceName, _ProficiencyPaths = _ProficiencyPaths, _Rank = _Rank, _ProficiencyCategories = _ProficiencyCategories };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableProficiencyChoice { _ChoiceName = BR.ReadString(), _ProficiencyPaths = BR.ReadString(), _Rank = (Proficiency.ProficiencyRanks)BR.ReadByte(), _ProficiencyCategories = BR.ReadString() };
        }

        #region Properties

        [Category("Proficiency Choice")]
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

        [Category("Proficiency Choice")]
        [Description("Proficiency paths that can be picked, separated by |. A proficiency already at the rank or above is not offered.")]
        [DefaultValue("")]
        public string ProficiencyPaths
        {
            get
            {
                return _ProficiencyPaths;
            }

            set
            {
                _ProficiencyPaths = value;
            }
        }

        [Category("Proficiency Choice")]
        [Description("Rank the picked proficiency is raised to.")]
        [DefaultValue(Proficiency.ProficiencyRanks.Trained)]
        public Proficiency.ProficiencyRanks Rank
        {
            get
            {
                return _Rank;
            }

            set
            {
                _Rank = value;
            }
        }

        [Category("Proficiency Choice")]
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
