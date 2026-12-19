using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one feat among a short list written on the trait or feat itself.
    public class UnlockableFeatChoice : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Feat Choice";

        private string _ChoiceName = "";
        private string _FeatPaths = "";
        private readonly List<Feat> ListOfferedFeat;
        // The selected feat, loaded for its subject: the offered feats have none.
        private Feat GrantedFeat;

        public UnlockableFeatChoice()
            : base(UnlockableTypeName)
        {
            ListOfferedFeat = new List<Feat>();
        }

        public override void Unlock()
        {
            PlayerCharacter FeatOwner = Params.Owner;
            if (FeatOwner.IsLevelUpChoiceApplied(_ChoiceName))
            {
                return;
            }

            if (ListOfferedFeat.Count == 0)
            {
                foreach (string FeatPath in _FeatPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    ListOfferedFeat.Add(new Feat(FeatPath));
                }
            }

            LevelUpChoice FeatChoice = new LevelUpChoice(_ChoiceName);
            string Selection = FeatOwner.GetLevelUpSelection(_ChoiceName);
            Feat SelectedFeat = null;
            foreach (Feat OfferedFeat in ListOfferedFeat)
            {
                if (!FeatSubjectChoice.CanTakeFeat(FeatOwner, OfferedFeat, OfferedFeat.GetSubjects()))
                {
                    continue;
                }

                string Label = OfferedFeat.Name;
                if (OfferedFeat.ListActiveSkill.Count == 0 && OfferedFeat.ListUnlockable.Count == 0)
                {
                    Label += " (placeholder)";
                }

                FeatChoice.ListOption.Add(new LevelUpChoiceOption(OfferedFeat.RelativePath, Label));
                if (OfferedFeat.RelativePath == Selection)
                {
                    SelectedFeat = OfferedFeat;
                }
            }

            FeatOwner.OfferLevelUpChoice(FeatChoice);
            if (SelectedFeat == null)
            {
                return;
            }

            string SelectedSubject = string.Empty;
            if (SelectedFeat.HasSubjects() && !FeatSubjectChoice.OfferSubjectChoice(FeatOwner, SelectedFeat, SelectedFeat.GetSubjects(), _ChoiceName + " Subject", out SelectedSubject))
            {
                return;
            }

            if (GrantedFeat == null || GrantedFeat.RelativePath != SelectedFeat.RelativePath || GrantedFeat.Subject != SelectedSubject)
            {
                GrantedFeat = new Feat(SelectedFeat.RelativePath, SelectedSubject);
            }

            FeatOwner.GrantLevelUpFeat(GrantedFeat);
            FeatOwner.RecordAppliedLevelUpChoice(_ChoiceName);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_FeatPaths);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableFeatChoice { _ChoiceName = _ChoiceName, _FeatPaths = _FeatPaths };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableFeatChoice { _ChoiceName = BR.ReadString(), _FeatPaths = BR.ReadString() };
        }

        #region Properties

        [Category("Feat Choice")]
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

        [Category("Feat Choice")]
        [Description("Paths of the offered feats relative to Life Sim/Feats, without the file extension, separated by |. A feat the character already has is not offered, unless it is repeatable with a subject not taken yet.")]
        [DefaultValue("")]
        public string FeatPaths
        {
            get
            {
                return _FeatPaths;
            }

            set
            {
                _FeatPaths = value;
                ListOfferedFeat.Clear();
            }
        }

        #endregion
    }
}
