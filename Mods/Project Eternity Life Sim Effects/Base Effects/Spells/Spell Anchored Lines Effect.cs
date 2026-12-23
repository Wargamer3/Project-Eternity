using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The area of the cast is made of lines its user draws one at a time, from itself or from a creature or an object already connected to another one, as a constellation.
    // The lines follow the creatures they connect, and one that becomes too long breaks. Added before the Spell Zone effect.
    public sealed class SpellAnchoredLinesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Anchored Lines";

        private int _Lines = 5;
        private int _LineFeet = 30;

        public SpellAnchoredLinesEffect()
            : base(Name, false)
        {
        }

        public SpellAnchoredLinesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Lines = BR.ReadInt32();
            _LineFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Lines);
            BW.Write(_LineFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.AnchorLineCount = _Lines;
            SpellCastContext.AnchorLineFeet = _LineFeet;
            return _Lines + " lines";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAnchoredLinesEffect NewEffect = new SpellAnchoredLinesEffect(Params);

            NewEffect._Lines = _Lines;
            NewEffect._LineFeet = _LineFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAnchoredLinesEffect CopyEffect = (SpellAnchoredLinesEffect)Copy;

            _Lines = CopyEffect._Lines;
            _LineFeet = CopyEffect._LineFeet;
        }

        #region Properties

        [Category("Area")]
        [Description("The most lines the cast draws.")]
        [DefaultValue(5)]
        public int Lines
        {
            get
            {
                return _Lines;
            }
            set
            {
                _Lines = value;
            }
        }

        [Category("Area")]
        [Description("How long each line can be, in feet.")]
        [DefaultValue(30)]
        public int LineFeet
        {
            get
            {
                return _LineFeet;
            }
            set
            {
                _LineFeet = value;
            }
        }

        #endregion
    }
}
