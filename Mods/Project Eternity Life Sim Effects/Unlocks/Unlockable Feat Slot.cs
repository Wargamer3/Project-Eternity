using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one feat among the feats of Life Sim/Feats that carry one of the slot's traits, up to the slot's level,
    // whose prerequisites the character meets. The slot's traits are its listed traits and the character's own traits in its owner trait groups,
    // so an Ancestry group offers each character the feats of its ancestry and versatile heritage.
    // A slot with required traits offers only the feats that also carry every one of them, such as the impulse feats of the kineticist's elements.
    // A slot with skill attributes, such as the Skillful Lessons of the investigator, offers only the feats for a skill keyed to one of them,
    // and the subjects keyed to one of them for a feat whose skill is its subject, such as Assurance.
    public class UnlockableFeatSlot : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Feat Slot";

        private string _ChoiceName = "";
        private string _TraitPaths = "";
        private byte _MaximumFeatLevel = 1;
        private string _OwnerTraitGroups = "";
        private string _SkillAttributes = "";
        private string _RequiredTraitPaths = "";
        // The selected feat, loaded for this character: the feats of the list are shared by every character.
        private Feat GrantedFeat;

        public UnlockableFeatSlot()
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

            List<string> ListSlotTraitPath = new List<string>(_TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            foreach (string OwnerTraitGroup in _OwnerTraitGroups.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                ListSlotTraitPath.AddRange(FeatOwner.GetCreatureTraitPathsInGroup(OwnerTraitGroup));
            }

            List<PlayerCharacter.CharacterStats> ListSkillAttribute = new List<PlayerCharacter.CharacterStats>();
            foreach (string AttributeName in _SkillAttributes.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                ListSkillAttribute.Add(Enum.Parse<PlayerCharacter.CharacterStats>(AttributeName));
            }

            LevelUpChoice FeatChoice = new LevelUpChoice(_ChoiceName);
            Feat SelectedFeat = LifeSimCharacterParams.FeatCatalog.GetFeat(FeatOwner.GetLevelUpSelection(_ChoiceName));
            if (SelectedFeat != null && !IsOffered(FeatOwner, SelectedFeat, ListSlotTraitPath, ListSkillAttribute))
            {
                SelectedFeat = null;
            }

            if (FeatOwner.ListsLevelUpOptions(_ChoiceName))
            {
                foreach (Feat OfferedFeat in LifeSimCharacterParams.FeatCatalog.GetFeats())
                {
                    if (IsOffered(FeatOwner, OfferedFeat, ListSlotTraitPath, ListSkillAttribute))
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
            if (SelectedFeat.HasSubjects() && !FeatSubjectChoice.OfferSubjectChoice(FeatOwner, SelectedFeat, GetOfferedSubjects(SelectedFeat, ListSkillAttribute), _ChoiceName + " Subject", out SelectedSubject))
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

        private bool IsOffered(PlayerCharacter FeatOwner, Feat OfferedFeat, List<string> ListSlotTraitPath, List<PlayerCharacter.CharacterStats> ListSkillAttribute)
        {
            if (OfferedFeat.Level > _MaximumFeatLevel || !HasSlotTrait(OfferedFeat, ListSlotTraitPath) || !HasRequiredTraits(OfferedFeat) || !IsForSkillAttribute(OfferedFeat, ListSkillAttribute))
            {
                return false;
            }

            return FeatSubjectChoice.CanTakeFeat(FeatOwner, OfferedFeat, GetOfferedSubjects(OfferedFeat, ListSkillAttribute)) && ArePrerequisitesMet(OfferedFeat);
        }

        // Without skill attributes every feat fits. Otherwise a feat fits when one of its skills is keyed to one of them,
        // or when it has no skill of its own and its subjects are skills, as Assurance does.
        private static bool IsForSkillAttribute(Feat OfferedFeat, List<PlayerCharacter.CharacterStats> ListSkillAttribute)
        {
            if (ListSkillAttribute.Count == 0)
            {
                return true;
            }

            List<string> ListFeatSkillPath = OfferedFeat.GetSkillPaths();
            if (ListFeatSkillPath.Count == 0)
            {
                return OfferedFeat.HasSubjects();
            }

            foreach (string FeatSkillPath in ListFeatSkillPath)
            {
                if (IsKeyedToSkillAttribute(FeatSkillPath, ListSkillAttribute))
                {
                    return true;
                }
            }

            return false;
        }

        // The subjects a feat whose skill is its subject can be taken for: the ones keyed to the skill attributes when the slot has some.
        private static List<string> GetOfferedSubjects(Feat OfferedFeat, List<PlayerCharacter.CharacterStats> ListSkillAttribute)
        {
            List<string> ListFeatSubject = OfferedFeat.GetSubjects();
            if (ListSkillAttribute.Count == 0 || OfferedFeat.GetSkillPaths().Count > 0)
            {
                return ListFeatSubject;
            }

            List<string> ListKeyedSubject = new List<string>();
            foreach (string FeatSubject in ListFeatSubject)
            {
                if (IsKeyedToSkillAttribute(FeatSubject, ListSkillAttribute))
                {
                    ListKeyedSubject.Add(FeatSubject);
                }
            }

            return ListKeyedSubject;
        }

        private static bool IsKeyedToSkillAttribute(string ProficiencyPath, List<PlayerCharacter.CharacterStats> ListSkillAttribute)
        {
            if (!LifeSimCharacterParams.DicProficiencyByPath.TryGetValue(ProficiencyPath, out Proficiency SkillProficiency))
            {
                return false;
            }

            foreach (PlayerCharacter.CharacterStats SkillAttribute in SkillProficiency.ListStatModifier)
            {
                if (ListSkillAttribute.Contains(SkillAttribute))
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasRequiredTraits(Feat OfferedFeat)
        {
            foreach (string RequiredTraitPath in _RequiredTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                bool HasRequiredTrait = false;
                foreach (string FeatTraitPath in OfferedFeat.ListTraitsRelativePath)
                {
                    if (string.Equals(FeatTraitPath, RequiredTraitPath, StringComparison.OrdinalIgnoreCase))
                    {
                        HasRequiredTrait = true;
                    }
                }

                if (!HasRequiredTrait)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool HasSlotTrait(Feat OfferedFeat, List<string> ListSlotTraitPath)
        {
            foreach (string FeatTraitPath in OfferedFeat.ListTraitsRelativePath)
            {
                foreach (string SlotTraitPath in ListSlotTraitPath)
                {
                    if (string.Equals(FeatTraitPath, SlotTraitPath, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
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
            BW.Write(_TraitPaths);
            BW.Write(_MaximumFeatLevel);
            BW.Write(_OwnerTraitGroups);
            BW.Write(_SkillAttributes);
            BW.Write(_RequiredTraitPaths);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableFeatSlot { _ChoiceName = _ChoiceName, _TraitPaths = _TraitPaths, _MaximumFeatLevel = _MaximumFeatLevel, _OwnerTraitGroups = _OwnerTraitGroups, _SkillAttributes = _SkillAttributes, _RequiredTraitPaths = _RequiredTraitPaths };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableFeatSlot { _ChoiceName = BR.ReadString(), _TraitPaths = BR.ReadString(), _MaximumFeatLevel = BR.ReadByte(), _OwnerTraitGroups = BR.ReadString(), _SkillAttributes = BR.ReadString(), _RequiredTraitPaths = BR.ReadString() };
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
        [Description("Trait paths relative to Life Sim/Traits, without the file extension, separated by |. The slot offers the feats that carry one of them, such as Monk for a monk class feat.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }

            set
            {
                _TraitPaths = value;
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

        [Category("Feat Slot")]
        [Description("Trait groups separated by |. The character's own traits in these groups count as slot traits, such as Ancestry for an ancestry feat.")]
        [DefaultValue("")]
        public string OwnerTraitGroups
        {
            get
            {
                return _OwnerTraitGroups;
            }

            set
            {
                _OwnerTraitGroups = value;
            }
        }

        [Category("Feat Slot")]
        [Description("Attributes separated by commas, such as INT, WIS, CHA. When set, only feats for a skill keyed to one of them are offered, and for a feat whose skill is its subject, only those subjects.")]
        [DefaultValue("")]
        public string SkillAttributes
        {
            get
            {
                return _SkillAttributes;
            }

            set
            {
                _SkillAttributes = value;
            }
        }

        [Category("Feat Slot")]
        [Description("Traits separated by |. When set, only feats that carry every one of them are offered, such as Impulse for the impulse feats of the character's elements.")]
        [DefaultValue("")]
        public string RequiredTraitPaths
        {
            get
            {
                return _RequiredTraitPaths;
            }

            set
            {
                _RequiredTraitPaths = value;
            }
        }

        #endregion
    }
}
