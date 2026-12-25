using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character uses the base weapon it chose with the rank of another proficiency, such as an advanced weapon as a martial one.
    public sealed class PassiveChosenWeaponTrainingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Chosen Weapon Training";

        private string _ChoiceName = "";
        private string _ProficiencySource = "Martial";

        public PassiveChosenWeaponTrainingEffect()
            : base(Name, false)
        {
        }

        public PassiveChosenWeaponTrainingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ChoiceName = BR.ReadString();
            _ProficiencySource = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_ProficiencySource);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Self.DicProficiencyLevelByName.ContainsKey(_ProficiencySource);
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter WeaponUser = Params.BattleContext.Self;
            string ChosenWeaponPath = WeaponUser.GetLevelUpSelection(_ChoiceName);
            if (string.IsNullOrEmpty(ChosenWeaponPath))
            {
                return "No weapon chosen";
            }

            List<Weapon.WeaponCategories> ListWeaponCategory = new List<Weapon.WeaponCategories>(Enum.GetValues<Weapon.WeaponCategories>());
            List<string> ListBaseWeaponPath = new List<string>();
            ListBaseWeaponPath.Add(ChosenWeaponPath);
            Proficiency.ProficiencyRanks SourceRank = WeaponUser.DicProficiencyLevelByName[_ProficiencySource].ProficiencyRank;
            WeaponUser.Combat.AddWeaponTraining(new WeaponTraining(ListWeaponCategory, new List<string>(), ListBaseWeaponPath, SourceRank));
            return "Chosen weapon training " + SourceRank;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveChosenWeaponTrainingEffect NewEffect = new PassiveChosenWeaponTrainingEffect(Params);
            NewEffect._ChoiceName = _ChoiceName;
            NewEffect._ProficiencySource = _ProficiencySource;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveChosenWeaponTrainingEffect CopyEffect = (PassiveChosenWeaponTrainingEffect)Copy;
            _ChoiceName = CopyEffect._ChoiceName;
            _ProficiencySource = CopyEffect._ProficiencySource;
        }

        #region Properties

        [Category("Weapon Training")]
        [Description("Name of the Weapon Choice that offers the weapons.")]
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

        [Category("Weapon Training")]
        [Description("Proficiency whose rank applies to the chosen weapon.")]
        [DefaultValue("Martial")]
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
