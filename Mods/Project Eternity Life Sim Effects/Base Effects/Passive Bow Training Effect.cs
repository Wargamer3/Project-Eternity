using System.Collections.Generic;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Training with the simple and martial bows of a feat such as Monastic Archer Stance.
    // The bows start at Trained and follow a proficiency of the character up to Master.
    public sealed class PassiveBowTrainingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Bow Training";

        private string _StandardBowTraitPath = "";
        private string _AdditionalBowTraitPath = "";
        private string _ProficiencySource = "";

        public PassiveBowTrainingEffect()
            : base(Name, false)
        {
        }

        public PassiveBowTrainingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _StandardBowTraitPath = BR.ReadString();
            _AdditionalBowTraitPath = BR.ReadString();
            _ProficiencySource = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_StandardBowTraitPath);
            BW.Write(_AdditionalBowTraitPath);
            BW.Write(_ProficiencySource);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            Proficiency.ProficiencyRanks TrainingRank = Proficiency.ProficiencyRanks.Trained;
            if (TraitOwner.DicProficiencyLevelByName.TryGetValue(_ProficiencySource, out ProficiencyLink SourceProficiency))
            {
                if (SourceProficiency.ProficiencyRank >= Proficiency.ProficiencyRanks.Master)
                {
                    TrainingRank = Proficiency.ProficiencyRanks.Master;
                }
                else if (SourceProficiency.ProficiencyRank == Proficiency.ProficiencyRanks.Expert)
                {
                    TrainingRank = Proficiency.ProficiencyRanks.Expert;
                }
            }

            List<Weapon.WeaponCategories> ListWeaponCategory = new List<Weapon.WeaponCategories>();
            ListWeaponCategory.Add(Weapon.WeaponCategories.Simple);
            ListWeaponCategory.Add(Weapon.WeaponCategories.Martial);
            List<string> ListBowTraitPath = new List<string>();
            ListBowTraitPath.Add(_StandardBowTraitPath);
            ListBowTraitPath.Add(_AdditionalBowTraitPath);
            TraitOwner.Combat.AddWeaponTraining(new WeaponTraining(ListWeaponCategory, Weapon.WeaponGroups.Bow, ListBowTraitPath, TrainingRank));

            return "Bow training " + TrainingRank;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveBowTrainingEffect NewEffect = new PassiveBowTrainingEffect(Params);

            NewEffect._StandardBowTraitPath = _StandardBowTraitPath;
            NewEffect._AdditionalBowTraitPath = _AdditionalBowTraitPath;
            NewEffect._ProficiencySource = _ProficiencySource;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveBowTrainingEffect CopyEffect = (PassiveBowTrainingEffect)Copy;

            _StandardBowTraitPath = CopyEffect._StandardBowTraitPath;
            _AdditionalBowTraitPath = CopyEffect._AdditionalBowTraitPath;
            _ProficiencySource = CopyEffect._ProficiencySource;
        }

        #region Properties

        [Category("Weapon Training")]
        [Description("Trait asset path identifying standard eligible bow families, relative to Life Sim/Traits and without the extension.")]
        [DefaultValue("")]
        public string StandardBowTraitPath
        {
            get
            {
                return _StandardBowTraitPath;
            }
            set
            {
                _StandardBowTraitPath = value;
            }
        }

        [Category("Weapon Training")]
        [Description("Trait asset path for additional eligible weapons in the Bow group, relative to Life Sim/Traits and without the extension.")]
        [DefaultValue("")]
        public string AdditionalBowTraitPath
        {
            get
            {
                return _AdditionalBowTraitPath;
            }
            set
            {
                _AdditionalBowTraitPath = value;
            }
        }

        [Category("Weapon Training")]
        [Description("Proficiency used to raise training in eligible bows up to Master. Eligible bows start at Trained.")]
        [DefaultValue("")]
        public string ProficiencySource
        {
            get
            {
                return _ProficiencySource;
            }
            set
            {
                _ProficiencySource = value;
            }
        }

        #endregion
    }
}
