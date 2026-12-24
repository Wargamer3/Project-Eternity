using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell lasts only while its user holds what it needs, as two melee weapons for a parry made with both. Added at the Spell Cast moment.
    public sealed class SpellNeedsHeldWeaponsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Needs Held Weapons";

        private WeaponGrip.HeldWeapons _NeededWeapons = WeaponGrip.HeldWeapons.MeleePair;

        public SpellNeedsHeldWeaponsEffect()
            : base(Name, false)
        {
        }

        public SpellNeedsHeldWeaponsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _NeededWeapons = (WeaponGrip.HeldWeapons)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_NeededWeapons);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.NeededWeapons = _NeededWeapons;
            return "Needs " + _NeededWeapons;
        }

        protected override BaseEffect DoCopy()
        {
            SpellNeedsHeldWeaponsEffect NewEffect = new SpellNeedsHeldWeaponsEffect(Params);
            NewEffect._NeededWeapons = _NeededWeapons;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellNeedsHeldWeaponsEffect CopyEffect = (SpellNeedsHeldWeaponsEffect)Copy;
            _NeededWeapons = CopyEffect._NeededWeapons;
        }

        #region Properties

        [Category("Weapon")]
        [Description("What the user of the spell must hold.")]
        [DefaultValue(WeaponGrip.HeldWeapons.MeleePair)]
        public WeaponGrip.HeldWeapons NeededWeapons
        {
            get
            {
                return _NeededWeapons;
            }
            set
            {
                _NeededWeapons = value;
            }
        }

        #endregion
    }
}
