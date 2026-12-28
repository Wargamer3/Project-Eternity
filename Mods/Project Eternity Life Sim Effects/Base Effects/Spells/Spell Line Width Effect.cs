using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The line of the spell is wider than 5 feet, as a gale that catches the creatures beside it. Added at the Spell Cast moment.
    public sealed class SpellLineWidthEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Line Width";

        private int _WidthFeet = 10;

        public SpellLineWidthEffect()
            : base(Name, false)
        {
        }

        public SpellLineWidthEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WidthFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_WidthFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LineWidthFeet = _WidthFeet;
            return "Line " + _WidthFeet + " feet wide";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLineWidthEffect NewEffect = new SpellLineWidthEffect(Params);
            NewEffect._WidthFeet = _WidthFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLineWidthEffect CopyEffect = (SpellLineWidthEffect)Copy;
            _WidthFeet = CopyEffect._WidthFeet;
        }

        #region Properties

        [Category("Area")]
        [Description("The width of the line in feet.")]
        [DefaultValue(10)]
        public int WidthFeet
        {
            get
            {
                return _WidthFeet;
            }

            set
            {
                _WidthFeet = value;
            }
        }

        #endregion
    }
}
