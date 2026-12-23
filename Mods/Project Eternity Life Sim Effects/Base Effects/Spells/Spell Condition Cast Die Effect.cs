using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last condition the spell got is given only when a die rolled once for the whole cast shows one of its numbers, as the color of a splash of paint. The die is rolled
    // as the conditions are given. Added after the Spell Condition effect.
    public sealed class SpellConditionCastDieEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Condition Cast Die";

        private int _DieFaces = 4;
        private int _Minimum = 1;
        private int _Maximum = 1;

        public SpellConditionCastDieEffect()
            : base(Name, false)
        {
        }

        public SpellConditionCastDieEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DieFaces = BR.ReadInt32();
            _Minimum = BR.ReadInt32();
            _Maximum = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DieFaces);
            BW.Write(_Minimum);
            BW.Write(_Maximum);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            if (SpellCastContext.ListCondition.Count > 0)
            {
                RollCondition DrawnCondition = SpellCastContext.ListCondition[SpellCastContext.ListCondition.Count - 1];
                DrawnCondition.CastDieFaces = _DieFaces;
                DrawnCondition.CastDieMinimum = _Minimum;
                DrawnCondition.CastDieMaximum = _Maximum;
            }

            return "On " + _Minimum + " to " + _Maximum + " of 1d" + _DieFaces;
        }

        protected override BaseEffect DoCopy()
        {
            SpellConditionCastDieEffect NewEffect = new SpellConditionCastDieEffect(Params);
            NewEffect._DieFaces = _DieFaces;
            NewEffect._Minimum = _Minimum;
            NewEffect._Maximum = _Maximum;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellConditionCastDieEffect CopyEffect = (SpellConditionCastDieEffect)Copy;
            _DieFaces = CopyEffect._DieFaces;
            _Minimum = CopyEffect._Minimum;
            _Maximum = CopyEffect._Maximum;
        }

        #region Properties

        [Category("Die")]
        [Description("The faces of the die. The same for every condition of the spell.")]
        [DefaultValue(4)]
        public int DieFaces
        {
            get
            {
                return _DieFaces;
            }
            set
            {
                _DieFaces = value;
            }
        }

        [Category("Die")]
        [Description("The lowest number that gives the condition.")]
        [DefaultValue(1)]
        public int Minimum
        {
            get
            {
                return _Minimum;
            }
            set
            {
                _Minimum = value;
            }
        }

        [Category("Die")]
        [Description("The highest number that gives the condition.")]
        [DefaultValue(1)]
        public int Maximum
        {
            get
            {
                return _Maximum;
            }
            set
            {
                _Maximum = value;
            }
        }

        #endregion
    }
}
