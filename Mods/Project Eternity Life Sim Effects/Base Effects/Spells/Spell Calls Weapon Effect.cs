using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon on the ground the user of the spell chose (Spell Offers Fallen Weapons) appears in its hand, or at its feet when it has none free.
    public sealed class SpellCallsWeaponEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Calls Weapon";

        private int _RangeFeet = 0;

        public SpellCallsWeaponEffect()
            : base(Name, false)
        {
        }

        public SpellCallsWeaponEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RangeFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RangeFeet);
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

            SpellCastContext.ListFollowUp.Add(new SpellWeaponCallFollowUp(RangeFeet));
            return "Calls a weapon";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCallsWeaponEffect NewEffect = new SpellCallsWeaponEffect(Params);
            NewEffect._RangeFeet = _RangeFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCallsWeaponEffect CopyEffect = (SpellCallsWeaponEffect)Copy;
            _RangeFeet = CopyEffect._RangeFeet;
        }

        #region Properties

        [Category("Item")]
        [Description("How far it can lie, in feet. 0 for the range of the spell.")]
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

        #endregion
    }
}
