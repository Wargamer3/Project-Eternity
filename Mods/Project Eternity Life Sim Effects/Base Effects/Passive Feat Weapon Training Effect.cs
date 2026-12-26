using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character is trained in the base weapons it took a feat for, as an advanced weapon.
    public sealed class PassiveFeatWeaponTrainingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Feat Weapon Training";

        private string _FeatPath = "";
        private Proficiency.ProficiencyRanks _Rank = Proficiency.ProficiencyRanks.Trained;
        private string _OtherForms = "";

        public PassiveFeatWeaponTrainingEffect()
            : base(Name, false)
        {
        }

        public PassiveFeatWeaponTrainingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _FeatPath = BR.ReadString();
            _Rank = (Proficiency.ProficiencyRanks)BR.ReadByte();
            _OtherForms = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_FeatPath);
            BW.Write((byte)_Rank);
            BW.Write(_OtherForms);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter WeaponUser = Params.BattleContext.Self;
            List<string> ListBaseWeaponPath = new List<string>();
            foreach (Feat OwnedFeat in WeaponUser.ListFeat)
            {
                if (OwnedFeat.RelativePath == _FeatPath)
                {
                    ListBaseWeaponPath.Add(OwnedFeat.Subject);
                }
            }

            foreach (string OtherForm in _OtherForms.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                string[] ArrayPath = OtherForm.Split('=');
                if (ListBaseWeaponPath.Contains(ArrayPath[1]))
                {
                    ListBaseWeaponPath.Add(ArrayPath[0]);
                }
            }

            List<Weapon.WeaponCategories> ListWeaponCategory = new List<Weapon.WeaponCategories>(Enum.GetValues<Weapon.WeaponCategories>());
            WeaponUser.Combat.AddWeaponTraining(new WeaponTraining(ListWeaponCategory, new List<string>(), ListBaseWeaponPath, _Rank));
            return "Weapon training " + _Rank;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveFeatWeaponTrainingEffect NewEffect = new PassiveFeatWeaponTrainingEffect(Params);
            NewEffect._FeatPath = _FeatPath;
            NewEffect._Rank = _Rank;
            NewEffect._OtherForms = _OtherForms;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveFeatWeaponTrainingEffect CopyEffect = (PassiveFeatWeaponTrainingEffect)Copy;
            _FeatPath = CopyEffect._FeatPath;
            _Rank = CopyEffect._Rank;
            _OtherForms = CopyEffect._OtherForms;
        }

        #region Properties

        [Category("Weapon Training")]
        [Description("Path of the feat under Life Sim/Feats, without the extension. Its subjects are paths under Life Sim/Weapons.")]
        [DefaultValue("")]
        public string FeatPath
        {
            get
            {
                return _FeatPath;
            }

            set
            {
                _FeatPath = value;
            }
        }

        [Category("Weapon Training")]
        [Description("The rank of the character with those weapons.")]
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

        [Category("Weapon Training")]
        [Description("Weapons that come with a chosen one, each as its path=the path of the chosen one, separated by |, as the ranged use of a combination weapon.")]
        [DefaultValue("")]
        public string OtherForms
        {
            get
            {
                return _OtherForms;
            }

            set
            {
                _OtherForms = value;
            }
        }

        #endregion
    }
}
