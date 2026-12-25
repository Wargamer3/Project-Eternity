using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell reaches farther, and one its user must touch its target with reaches as far as a few steps. A spell without a range stays so. Runs at the Spell Cast or the
    // Shapes Spell moment.
    public sealed class SpellRangeIncreaseEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Range Increase";

        private int _Feet = 30;
        private int _TouchFeet = 30;

        public SpellRangeIncreaseEffect()
            : base(Name, false)
        {
        }

        public SpellRangeIncreaseEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
            _TouchFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Feet);
            BW.Write(_TouchFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            float ReachFeet = MeleeReach.GetFeet(SpellCastContext.LastingSpell.SpellUser, null);
            if (SpellCastContext.RangeFeet > ReachFeet)
            {
                SpellCastContext.RangeFeet += _Feet;
            }
            else if (_TouchFeet > 0 && SpellCastContext.RangeFeet > 0)
            {
                SpellCastContext.RangeFeet = Math.Max(SpellCastContext.RangeFeet, _TouchFeet);
            }

            return "Range " + SpellCastContext.RangeFeet;
        }

        protected override BaseEffect DoCopy()
        {
            SpellRangeIncreaseEffect NewEffect = new SpellRangeIncreaseEffect(Params);
            NewEffect._Feet = _Feet;
            NewEffect._TouchFeet = _TouchFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRangeIncreaseEffect CopyEffect = (SpellRangeIncreaseEffect)Copy;
            _Feet = CopyEffect._Feet;
            _TouchFeet = CopyEffect._TouchFeet;
        }

        #region Properties

        [Category("Range")]
        [Description("What the range of the spell gains, in feet.")]
        [DefaultValue(30)]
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
        [Description("The range a spell with a range of touch gets, in feet. 0 to leave it alone.")]
        [DefaultValue(30)]
        public int TouchFeet
        {
            get
            {
                return _TouchFeet;
            }

            set
            {
                _TouchFeet = value;
            }
        }

        #endregion
    }
}
