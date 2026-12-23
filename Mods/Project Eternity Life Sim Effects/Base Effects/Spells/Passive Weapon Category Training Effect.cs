using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character uses the weapons of a category at the rank of another of its proficiencies, as martial weapons with its training in simple ones. Runs at the Refresh Passive
    // Bonuses moment.
    public sealed class PassiveWeaponCategoryTrainingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Weapon Category Training";

        private string _ProficiencySource = "";
        private Weapon.WeaponCategories _WeaponCategory = Weapon.WeaponCategories.Martial;

        public PassiveWeaponCategoryTrainingEffect()
            : base(Name, false)
        {
        }

        public PassiveWeaponCategoryTrainingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ProficiencySource = BR.ReadString();
            _WeaponCategory = (Weapon.WeaponCategories)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ProficiencySource);
            BW.Write((byte)_WeaponCategory);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TrainedCreature = Params.BattleContext.Self;
            ProficiencyLink SourceProficiency;
            if (!TrainedCreature.DicProficiencyLevelByName.TryGetValue(_ProficiencySource, out SourceProficiency))
            {
                return "Without the proficiency";
            }

            List<Weapon.WeaponCategories> ListWeaponCategory = new List<Weapon.WeaponCategories>();
            ListWeaponCategory.Add(_WeaponCategory);
            TrainedCreature.Combat.AddWeaponTraining(new WeaponTraining(ListWeaponCategory, new List<string>(), SourceProficiency.ProficiencyRank));
            return "Weapon category training";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveWeaponCategoryTrainingEffect NewEffect = new PassiveWeaponCategoryTrainingEffect(Params);
            NewEffect._ProficiencySource = _ProficiencySource;
            NewEffect._WeaponCategory = _WeaponCategory;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveWeaponCategoryTrainingEffect CopyEffect = (PassiveWeaponCategoryTrainingEffect)Copy;
            _ProficiencySource = CopyEffect._ProficiencySource;
            _WeaponCategory = CopyEffect._WeaponCategory;
        }

        #region Properties

        [Category("Weapon Training")]
        [Description("The proficiency whose rank counts for the weapons.")]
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
        [Description("The category of the weapons.")]
        [DefaultValue(Weapon.WeaponCategories.Martial)]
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
