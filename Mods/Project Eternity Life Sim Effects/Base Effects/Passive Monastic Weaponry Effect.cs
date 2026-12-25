using System;
using System.Collections.Generic;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Melee weapons with the trait stand in for the unarmed attack an ability asks for, and the character is trained with the simple and martial weapons with the trait.
    // The training starts at Trained and follows the proficiency source up to Master. Base weapons that lack the trait can count as if they had it, as in a stance.
    public sealed class PassiveMonasticWeaponryEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Monastic Weaponry";

        private string _WeaponTraitPath = "";
        private string _ProficiencySource = "";
        private string _BaseWeaponPaths = "";

        public PassiveMonasticWeaponryEffect()
            : base(Name, false)
        {
        }

        public PassiveMonasticWeaponryEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaponTraitPath = BR.ReadString();
            _ProficiencySource = BR.ReadString();
            _BaseWeaponPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_WeaponTraitPath);
            BW.Write(_ProficiencySource);
            BW.Write(_BaseWeaponPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            List<string> ListBaseWeaponPath = new List<string>(_BaseWeaponPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            TraitOwner.Combat.AllowMeleeStrikeSubstitution(_WeaponTraitPath, ListBaseWeaponPath);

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
            List<string> ListWeaponTraitPath = new List<string>();
            ListWeaponTraitPath.Add(_WeaponTraitPath);
            TraitOwner.Combat.AddWeaponTraining(new WeaponTraining(ListWeaponCategory, ListWeaponTraitPath, ListBaseWeaponPath, TrainingRank));

            return "Monastic weapon training " + TrainingRank;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveMonasticWeaponryEffect NewEffect = new PassiveMonasticWeaponryEffect(Params);

            NewEffect._WeaponTraitPath = _WeaponTraitPath;
            NewEffect._ProficiencySource = _ProficiencySource;
            NewEffect._BaseWeaponPaths = _BaseWeaponPaths;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveMonasticWeaponryEffect CopyEffect = (PassiveMonasticWeaponryEffect)Copy;

            _WeaponTraitPath = CopyEffect._WeaponTraitPath;
            _ProficiencySource = CopyEffect._ProficiencySource;
            _BaseWeaponPaths = CopyEffect._BaseWeaponPaths;
        }

        #region Properties

        [Category("Weapon Training")]
        [Description("Trait asset path that qualifies a weapon, relative to Life Sim/Traits and without the extension.")]
        [DefaultValue("")]
        public string WeaponTraitPath
        {
            get
            {
                return _WeaponTraitPath;
            }

            set
            {
                _WeaponTraitPath = value;
            }
        }

        [Category("Weapon Training")]
        [Description("Proficiency that raises the rank of eligible simple and martial weapons from Trained up to Master.")]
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
        [Description("Paths under Life Sim/Weapons of base weapons that count as if they had the trait, separated by |.")]
        [DefaultValue("")]
        public string BaseWeaponPaths
        {
            get
            {
                return _BaseWeaponPaths;
            }

            set
            {
                _BaseWeaponPaths = value;
            }
        }

        #endregion
    }
}
