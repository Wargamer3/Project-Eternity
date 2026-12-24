using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How close the spell can be aimed, as for a volley that needs room to fall. Runs at the Spell Cast moment.
    public sealed class SpellMinimumRangeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Minimum Range";

        private int _Feet = 0;
        private string _WeaponTraitPath = "";

        public SpellMinimumRangeEffect()
            : base(Name, false)
        {
        }

        public SpellMinimumRangeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
            _WeaponTraitPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Feet);
            BW.Write(_WeaponTraitPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            foreach (Weapon HeldWeapon in Params.BattleContext.Self.Combat.GetHeldWeapons())
            {
                if (HeldWeapon.HasTraitAsset(_WeaponTraitPath))
                {
                    Params.SpellCastContext.MinimumRangeFeet = Math.Max(Params.SpellCastContext.MinimumRangeFeet, _Feet);
                    return "From " + _Feet + " feet";
                }
            }

            if (_WeaponTraitPath.Length == 0)
            {
                Params.SpellCastContext.MinimumRangeFeet = Math.Max(Params.SpellCastContext.MinimumRangeFeet, _Feet);
            }

            return "From " + Params.SpellCastContext.MinimumRangeFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMinimumRangeEffect NewEffect = new SpellMinimumRangeEffect(Params);
            NewEffect._Feet = _Feet;
            NewEffect._WeaponTraitPath = _WeaponTraitPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMinimumRangeEffect CopyEffect = (SpellMinimumRangeEffect)Copy;
            _Feet = CopyEffect._Feet;
            _WeaponTraitPath = CopyEffect._WeaponTraitPath;
        }

        #region Properties

        [Category("Range")]
        [Description("The distance, in feet, from which the spell can be aimed.")]
        [DefaultValue(0)]
        public int Feet
        {
            get
            {
                return _Feet;
            }
            set
            {
                _Feet = value;
            }
        }

        [Category("Range")]
        [Description("Path under Life Sim/Traits of the trait a weapon held must have for it to count. Empty for any spell user.")]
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

        #endregion
    }
}
