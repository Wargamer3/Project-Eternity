using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell's damage ignores the target's Hardness when it has no more than this, as a jet of water that pierces wood.
    public sealed class SpellIgnoresHardnessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ignores Hardness";

        private int _Hardness = 4;
        private int _HardnessPerHeighten = 0;

        public SpellIgnoresHardnessEffect()
            : base(Name, false)
        {
        }

        public SpellIgnoresHardnessEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Hardness = BR.ReadInt32();
            _HardnessPerHeighten = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Hardness);
            BW.Write(_HardnessPerHeighten);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.IgnoredHardness = _Hardness + _HardnessPerHeighten * Params.SpellCastContext.HeightenSteps;

            return "Ignores Hardness";
        }

        protected override BaseEffect DoCopy()
        {
            SpellIgnoresHardnessEffect NewEffect = new SpellIgnoresHardnessEffect(Params);

            NewEffect._Hardness = _Hardness;
            NewEffect._HardnessPerHeighten = _HardnessPerHeighten;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellIgnoresHardnessEffect CopyEffect = (SpellIgnoresHardnessEffect)Copy;

            _Hardness = CopyEffect._Hardness;
            _HardnessPerHeighten = CopyEffect._HardnessPerHeighten;
        }

        #region Properties

        [Category("Hardness")]
        [Description("The highest Hardness ignored.")]
        [DefaultValue(4)]
        public int Hardness
        {
            get
            {
                return _Hardness;
            }
            set
            {
                _Hardness = value;
            }
        }

        [Category("Hardness")]
        [Description("Added to it for each heightening step of the spell.")]
        [DefaultValue(0)]
        public int HardnessPerHeighten
        {
            get
            {
                return _HardnessPerHeighten;
            }
            set
            {
                _HardnessPerHeighten = value;
            }
        }

        #endregion
    }
}
