using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character is familiar with some weapons, as those of its people: for its proficiency, the martial ones are simple weapons and the advanced ones are martial weapons.
    // Goes with the requirement Life Sim Strike Weapon Familiar for their critical specialization effects.
    public sealed class PassiveWeaponFamiliarityEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Weapon Familiarity";

        private string _WeaponTraits = "";
        private string _BaseWeapons = "";
        private string _WeaponGroups = "";
        private string _FeatPath = "";
        private string _ChoiceName = "";
        private int _SpecializationLevel = 5;
        private bool _CountAsSimple = false;

        public PassiveWeaponFamiliarityEffect()
            : base(Name, false)
        {
        }

        public PassiveWeaponFamiliarityEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaponTraits = BR.ReadString();
            _BaseWeapons = BR.ReadString();
            _WeaponGroups = BR.ReadString();
            _FeatPath = BR.ReadString();
            _ChoiceName = BR.ReadString();
            _SpecializationLevel = BR.ReadInt32();
            _CountAsSimple = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_WeaponTraits);
            BW.Write(_BaseWeapons);
            BW.Write(_WeaponGroups);
            BW.Write(_FeatPath);
            BW.Write(_ChoiceName);
            BW.Write(_SpecializationLevel);
            BW.Write(_CountAsSimple);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter WeaponUser = Params.BattleContext.Self;
            List<string> ListBaseWeaponPath = GetPaths(_BaseWeapons);
            ListBaseWeaponPath.AddRange(WeaponUser.GetFeatSubjects(_FeatPath));
            foreach (string WeaponChoiceName in GetPaths(_ChoiceName))
            {
                string ChosenWeaponPath = WeaponUser.GetLevelUpSelection(WeaponChoiceName);
                if (!string.IsNullOrEmpty(ChosenWeaponPath))
                {
                    ListBaseWeaponPath.Add(ChosenWeaponPath);
                }
            }

            List<Weapon.WeaponGroups> ListWeaponGroup = WeaponFamiliarity.ReadGroups(_WeaponGroups);
            WeaponUser.Combat.AddWeaponFamiliarity(new WeaponFamiliarity(GetPaths(_WeaponTraits), ListBaseWeaponPath, ListWeaponGroup, _SpecializationLevel, _CountAsSimple));
            return "Familiar with weapons";
        }

        private static List<string> GetPaths(string Paths)
        {
            return new List<string>(Paths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        }

        protected override BaseEffect DoCopy()
        {
            PassiveWeaponFamiliarityEffect NewEffect = new PassiveWeaponFamiliarityEffect(Params);
            NewEffect._WeaponTraits = _WeaponTraits;
            NewEffect._BaseWeapons = _BaseWeapons;
            NewEffect._WeaponGroups = _WeaponGroups;
            NewEffect._FeatPath = _FeatPath;
            NewEffect._ChoiceName = _ChoiceName;
            NewEffect._SpecializationLevel = _SpecializationLevel;
            NewEffect._CountAsSimple = _CountAsSimple;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveWeaponFamiliarityEffect CopyEffect = (PassiveWeaponFamiliarityEffect)Copy;
            _WeaponTraits = CopyEffect._WeaponTraits;
            _BaseWeapons = CopyEffect._BaseWeapons;
            _WeaponGroups = CopyEffect._WeaponGroups;
            _FeatPath = CopyEffect._FeatPath;
            _ChoiceName = CopyEffect._ChoiceName;
            _SpecializationLevel = CopyEffect._SpecializationLevel;
            _CountAsSimple = CopyEffect._CountAsSimple;
        }

        #region Properties

        [Category("Weapon")]
        [Description("Paths of the weapon traits, under Life Sim/Traits, separated by |, as that of the weapons of a people.")]
        [DefaultValue("")]
        public string WeaponTraits
        {
            get
            {
                return _WeaponTraits;
            }

            set
            {
                _WeaponTraits = value;
            }
        }

        [Category("Weapon")]
        [Description("Paths of the base weapons, under Life Sim/Weapons, separated by |.")]
        [DefaultValue("")]
        public string BaseWeapons
        {
            get
            {
                return _BaseWeapons;
            }

            set
            {
                _BaseWeapons = value;
            }
        }

        [Category("Weapon")]
        [Description("Whole groups of weapons, separated by |, as Bomb|Firearm.")]
        [DefaultValue("")]
        public string WeaponGroups
        {
            get
            {
                return _WeaponGroups;
            }

            set
            {
                _WeaponGroups = value;
            }
        }

        [Category("Weapon")]
        [Description("Path of a feat whose subjects are base weapons too, under Life Sim/Feats. Empty for none.")]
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

        [Category("Weapon")]
        [Description("The names of choices of a base weapon, separated by |, whose weapons count too. Empty for none.")]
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

        [Category("Weapon")]
        [Description("From this level, the critical hits with these weapons have their critical specialization effect. 0 for never.")]
        [DefaultValue(5)]
        public int SpecializationLevel
        {
            get
            {
                return _SpecializationLevel;
            }

            set
            {
                _SpecializationLevel = value;
            }
        }

        [Category("Weapon")]
        [Description("All of them count as simple weapons, the advanced ones too.")]
        [DefaultValue(false)]
        public bool CountAsSimple
        {
            get
            {
                return _CountAsSimple;
            }

            set
            {
                _CountAsSimple = value;
            }
        }

        #endregion
    }
}
