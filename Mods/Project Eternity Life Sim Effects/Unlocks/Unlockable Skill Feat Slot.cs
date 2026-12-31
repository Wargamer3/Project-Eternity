using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one feat among those for some skills, up to the slot's level, whose prerequisites the character meets, as a trick of the style it fights with. A feat whose
    // skill is its subject, as Assurance, is offered for these skills only.
    public sealed class UnlockableSkillFeatSlot : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Skill Feat Slot";

        private string _ChoiceName = "";
        private string _TraitPath = "";
        private string _SkillPaths = "";
        private byte _MaximumFeatLevel = 1;
        // The selected feat, loaded for this character: the feats of the list are shared by every character.
        private Feat GrantedFeat;

        public UnlockableSkillFeatSlot()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter FeatOwner = Params.Owner;
            if (FeatOwner.IsLevelUpChoiceApplied(_ChoiceName))
            {
                return;
            }

            LevelUpChoice FeatChoice = new LevelUpChoice(_ChoiceName);
            Feat SelectedFeat = LifeSimCharacterParams.FeatCatalog.GetFeat(FeatOwner.GetLevelUpSelection(_ChoiceName));
            if (SelectedFeat != null && !IsOffered(FeatOwner, SelectedFeat))
            {
                SelectedFeat = null;
            }

            if (FeatOwner.ListsLevelUpOptions(_ChoiceName))
            {
                foreach (Feat OfferedFeat in LifeSimCharacterParams.FeatCatalog.GetFeats())
                {
                    if (IsOffered(FeatOwner, OfferedFeat))
                    {
                        FeatChoice.ListOption.Add(new LevelUpChoiceOption(OfferedFeat.RelativePath, FeatOptionLabel.GetLabel(OfferedFeat)));
                    }
                }
            }
            else if (SelectedFeat != null)
            {
                FeatChoice.ListOption.Add(new LevelUpChoiceOption(SelectedFeat.RelativePath, FeatOptionLabel.GetLabel(SelectedFeat)));
            }

            FeatOwner.OfferLevelUpChoice(FeatChoice);
            if (SelectedFeat == null)
            {
                return;
            }

            string SelectedSubject = string.Empty;
            if (SelectedFeat.HasSubjects()
                && !FeatSubjectChoice.OfferSubjectChoice(FeatOwner, SelectedFeat, GetOfferedSubjects(SelectedFeat), _ChoiceName + " Subject", out SelectedSubject))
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

        private bool IsOffered(PlayerCharacter FeatOwner, Feat OfferedFeat)
        {
            if (OfferedFeat.Level > _MaximumFeatLevel || !HasSlotTrait(OfferedFeat) || !IsForSkill(OfferedFeat))
            {
                return false;
            }

            return FeatSubjectChoice.CanTakeFeat(FeatOwner, OfferedFeat, GetOfferedSubjects(OfferedFeat)) && ArePrerequisitesMet(OfferedFeat);
        }

        private bool HasSlotTrait(Feat OfferedFeat)
        {
            foreach (string FeatTraitPath in OfferedFeat.ListTraitsRelativePath)
            {
                if (string.Equals(FeatTraitPath, _TraitPath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // A feat without a skill of its own fits when one of the skills can be its subject.
        private bool IsForSkill(Feat OfferedFeat)
        {
            List<string> ListFeatSkillPath = OfferedFeat.GetSkillPaths();
            if (ListFeatSkillPath.Count == 0)
            {
                return OfferedFeat.HasSubjects() && GetOfferedSubjects(OfferedFeat).Count > 0;
            }

            foreach (string FeatSkillPath in ListFeatSkillPath)
            {
                if (IsSlotSkill(FeatSkillPath))
                {
                    return true;
                }
            }

            return false;
        }

        private List<string> GetOfferedSubjects(Feat OfferedFeat)
        {
            List<string> ListFeatSubject = OfferedFeat.GetSubjects();
            if (OfferedFeat.GetSkillPaths().Count > 0)
            {
                return ListFeatSubject;
            }

            List<string> ListOfferedSubject = new List<string>();
            foreach (string FeatSubject in ListFeatSubject)
            {
                if (IsSlotSkill(FeatSubject))
                {
                    ListOfferedSubject.Add(FeatSubject);
                }
            }

            return ListOfferedSubject;
        }

        private bool IsSlotSkill(string SkillPath)
        {
            foreach (string SlotSkillPath in _SkillPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.Equals(SlotSkillPath, SkillPath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private bool ArePrerequisitesMet(Feat OfferedFeat)
        {
            foreach (UnlockRequirementEvaluator ActivePrerequisite in OfferedFeat.ListPrerequisite)
            {
                ActivePrerequisite.Init(Params);
                if (!ActivePrerequisite.CanBeUnlocked())
                {
                    return false;
                }
            }

            return true;
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_TraitPath);
            BW.Write(_SkillPaths);
            BW.Write(_MaximumFeatLevel);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableSkillFeatSlot NewUnlockable = new UnlockableSkillFeatSlot();
            NewUnlockable._ChoiceName = _ChoiceName;
            NewUnlockable._TraitPath = _TraitPath;
            NewUnlockable._SkillPaths = _SkillPaths;
            NewUnlockable._MaximumFeatLevel = _MaximumFeatLevel;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableSkillFeatSlot NewUnlockable = new UnlockableSkillFeatSlot();
            NewUnlockable._ChoiceName = BR.ReadString();
            NewUnlockable._TraitPath = BR.ReadString();
            NewUnlockable._SkillPaths = BR.ReadString();
            NewUnlockable._MaximumFeatLevel = BR.ReadByte();
            return NewUnlockable;
        }

        #region Properties

        [Category("Feat Slot")]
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

        [Category("Feat Slot")]
        [Description("The trait the feats must have, by its path under Life Sim/Traits, as the skill trait.")]
        [DefaultValue("")]
        public string TraitPath
        {
            get
            {
                return _TraitPath;
            }

            set
            {
                _TraitPath = value;
            }
        }

        [Category("Feat Slot")]
        [Description("The proficiency paths of the skills, separated by |: a feat for one of them fits, and one whose subject is one of them.")]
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

        [Category("Feat Slot")]
        [Description("Highest feat level the slot accepts. A feat above this level is not offered.")]
        [DefaultValue(typeof(byte), "1")]
        public byte MaximumFeatLevel
        {
            get
            {
                return _MaximumFeatLevel;
            }

            set
            {
                _MaximumFeatLevel = value;
            }
        }

        #endregion
    }
}
