using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapons in the hands of the user of the spell, or the things it carries, are the options of the cast, for the spell to act on one.
    public sealed class SpellOffersOwnItemsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Offers Own Items";

        private bool _OffersHeldWeapons = true;
        private bool _OffersCarriedItems = false;
        private float _MaximumBulk = 0.1f;

        public SpellOffersOwnItemsEffect()
            : base(Name, false)
        {
        }

        public SpellOffersOwnItemsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _OffersHeldWeapons = BR.ReadBoolean();
            _OffersCarriedItems = BR.ReadBoolean();
            _MaximumBulk = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_OffersHeldWeapons);
            BW.Write(_OffersCarriedItems);
            BW.Write(_MaximumBulk);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            if (_OffersHeldWeapons)
            {
                foreach (Weapon HeldWeapon in SpellItemChoices.GetHeldWeapons(SpellUser, Convert.ToInt64(_MaximumBulk * 10f)))
                {
                    SpellItemChoices.AddName(SpellCastContext.ListCastChoice, HeldWeapon.Name);
                }
            }

            if (_OffersCarriedItems)
            {
                foreach (Item CarriedItem in SpellItemChoices.GetCarriedItems(SpellUser, Convert.ToInt64(_MaximumBulk * 10f)))
                {
                    SpellItemChoices.AddName(SpellCastContext.ListCastChoice, CarriedItem.Name);
                }
            }

            return "Offers what it has";
        }

        protected override BaseEffect DoCopy()
        {
            SpellOffersOwnItemsEffect NewEffect = new SpellOffersOwnItemsEffect(Params);
            NewEffect._OffersHeldWeapons = _OffersHeldWeapons;
            NewEffect._OffersCarriedItems = _OffersCarriedItems;
            NewEffect._MaximumBulk = _MaximumBulk;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellOffersOwnItemsEffect CopyEffect = (SpellOffersOwnItemsEffect)Copy;
            _OffersHeldWeapons = CopyEffect._OffersHeldWeapons;
            _OffersCarriedItems = CopyEffect._OffersCarriedItems;
            _MaximumBulk = CopyEffect._MaximumBulk;
        }

        #region Properties

        [Category("Item")]
        [Description("True for the weapons in its hands.")]
        [DefaultValue(true)]
        public bool OffersHeldWeapons
        {
            get
            {
                return _OffersHeldWeapons;
            }

            set
            {
                _OffersHeldWeapons = value;
            }
        }

        [Category("Item")]
        [Description("True for the things it carries that can be used, as a potion.")]
        [DefaultValue(false)]
        public bool OffersCarriedItems
        {
            get
            {
                return _OffersCarriedItems;
            }

            set
            {
                _OffersCarriedItems = value;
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
