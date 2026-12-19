using System.Collections.Generic;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character uses the weapons of the category with the trait at the rank of the proficiency source.
    public sealed class PassiveWeaponTraitTrainingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Weapon Trait Training";

        private string _WeaponTrait = "";
        private string _ProficiencySource = "";
        private Weapon.WeaponCategories _WeaponCategory = Weapon.WeaponCategories.Advanced;

        public PassiveWeaponTraitTrainingEffect()
            : base(Name, false)
        {
        }

        public PassiveWeaponTraitTrainingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaponTrait = BR.ReadString();
            _ProficiencySource = BR.ReadString();
            _WeaponCategory = (Weapon.WeaponCategories)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_WeaponTrait);
            BW.Write(_ProficiencySource);
            BW.Write((byte)_WeaponCategory);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Self.DicProficiencyLevelByName.ContainsKey(_ProficiencySource);
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            ProficiencyLink SourceProficiency = TraitOwner.DicProficiencyLevelByName[_ProficiencySource];
            List<Weapon.WeaponCategories> ListWeaponCategory = new List<Weapon.WeaponCategories>();
            ListWeaponCategory.Add(_WeaponCategory);
            List<string> ListWeaponTraitPath = new List<string>();
            ListWeaponTraitPath.Add(_WeaponTrait);
            TraitOwner.Combat.AddWeaponTraining(new WeaponTraining(ListWeaponCategory, ListWeaponTraitPath, SourceProficiency.ProficiencyRank));

            return "Weapon trait training " + SourceProficiency.ProficiencyRank;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveWeaponTraitTrainingEffect NewEffect = new PassiveWeaponTraitTrainingEffect(Params);

            NewEffect._WeaponTrait = _WeaponTrait;
            NewEffect._ProficiencySource = _ProficiencySource;
            NewEffect._WeaponCategory = _WeaponCategory;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveWeaponTraitTrainingEffect CopyEffect = (PassiveWeaponTraitTrainingEffect)Copy;

            _WeaponTrait = CopyEffect._WeaponTrait;
            _ProficiencySource = CopyEffect._ProficiencySource;
            _WeaponCategory = CopyEffect._WeaponCategory;
        }

        #region Properties

        [Category("Weapon Training")]
        [Description("Weapon trait asset path qualifying for this proficiency.")]
        [DefaultValue("")]
        public string WeaponTrait
        {
            get
            {
                return _WeaponTrait;
            }
            set
            {
                _WeaponTrait = value;
            }
        }

        [Category("Weapon Training")]
        [Description("Proficiency whose rank applies to the qualifying weapon.")]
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

        [Category("Weapon Training")]
        [Description("Weapon category eligible for the alternate proficiency.")]
        [DefaultValue(Weapon.WeaponCategories.Advanced)]
        public Weapon.WeaponCategories WeaponCategory
        {
            get
            {
                return _WeaponCategory;
            }
            set
            {
                _WeaponCategory = value;
            }
        }

        #endregion
    }
}
