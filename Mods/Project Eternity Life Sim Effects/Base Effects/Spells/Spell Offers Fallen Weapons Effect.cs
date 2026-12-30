using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapons on the ground within the range are the options of the cast, for the spell to call one (Spell Calls Weapon).
    public sealed class SpellOffersFallenWeaponsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Offers Fallen Weapons";

        private int _RangeFeet = 0;
        private float _MaximumBulk = 0.1f;

        public SpellOffersFallenWeaponsEffect()
            : base(Name, false)
        {
        }

        public SpellOffersFallenWeaponsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RangeFeet = BR.ReadInt32();
            _MaximumBulk = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RangeFeet);
            BW.Write(_MaximumBulk);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int RangeFeet = _RangeFeet;
            if (RangeFeet <= 0)
            {
                RangeFeet = SpellCastContext.RangeFeet;
            }

            foreach (EncounterWeaponTarget FallenWeapon in SpellItemChoices.GetFallenWeapons(SpellCastContext.LastingSpell.SpellUser, RangeFeet, Convert.ToInt64(_MaximumBulk * 10f)))
            {
                SpellItemChoices.AddName(SpellCastContext.ListCastChoice, FallenWeapon.Weapon.Name);
            }

            return "Offers what lies there";
        }

        protected override BaseEffect DoCopy()
        {
            SpellOffersFallenWeaponsEffect NewEffect = new SpellOffersFallenWeaponsEffect(Params);
            NewEffect._RangeFeet = _RangeFeet;
            NewEffect._MaximumBulk = _MaximumBulk;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellOffersFallenWeaponsEffect CopyEffect = (SpellOffersFallenWeaponsEffect)Copy;
            _RangeFeet = CopyEffect._RangeFeet;
            _MaximumBulk = CopyEffect._MaximumBulk;
        }

        #region Properties

        [Category("Item")]
        [Description("How far they can lie, in feet. 0 for the range of the spell.")]
        [DefaultValue(0)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }

            set
            {
                _RangeFeet = value;
            }
        }

        [Category("Item")]
        [Description("The most Bulk a thing can have: 0.1 for a light one.")]
        [DefaultValue(0.1f)]
        public float MaximumBulk
        {
            get
            {
                return _MaximumBulk;
            }

            set
            {
                _MaximumBulk = value;
            }
        }

        #endregion
    }
}
