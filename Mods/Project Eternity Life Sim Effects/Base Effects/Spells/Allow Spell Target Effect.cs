using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lets the spell affect the creature being checked. A spell with skills for the Spell Target Check moment affects a creature only once one of them runs this effect.
    // A spell for willing creatures or allies can target a hostile creature only when the effect that allows it says so, as a heal on an undead foe.
    public sealed class AllowSpellTargetEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Allow Spell Target";

        private bool _AllowsHostile = false;

        public AllowSpellTargetEffect()
            : base(Name, false)
        {
        }

        public AllowSpellTargetEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AllowsHostile = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AllowsHostile);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.TargetAllowed = true;
            if (_AllowsHostile)
            {
                Params.SpellCastContext.HostileTargetAllowed = true;
            }

            return Name;
        }

        protected override BaseEffect DoCopy()
        {
            AllowSpellTargetEffect NewEffect = new AllowSpellTargetEffect(Params);
            NewEffect._AllowsHostile = _AllowsHostile;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            AllowSpellTargetEffect CopyEffect = (AllowSpellTargetEffect)Copy;
            _AllowsHostile = CopyEffect._AllowsHostile;
        }

        #region Properties

        [Category("Target")]
        [Description("True when a spell for willing creatures or allies can target the creature even if it is hostile, as a heal on an undead foe.")]
        [DefaultValue(false)]
        public bool AllowsHostile
        {
            get
            {
                return _AllowsHostile;
            }
            set
            {
                _AllowsHostile = value;
            }
        }

        #endregion
    }
}
