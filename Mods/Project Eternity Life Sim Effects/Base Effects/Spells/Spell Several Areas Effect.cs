using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The cast places several areas, each at a point its user chooses, as two bursts of coral. They don't overlap, and a creature is affected once. Added before the
    // Spell Zone effect.
    public sealed class SpellSeveralAreasEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Several Areas";

        private int _Areas = 2;
        private int _AreasPerHeighten = 0;
        private int _UnderwaterAreas = 0;

        public SpellSeveralAreasEffect()
            : base(Name, false)
        {
        }

        public SpellSeveralAreasEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Areas = BR.ReadInt32();
            _AreasPerHeighten = BR.ReadInt32();
            _UnderwaterAreas = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Areas);
            BW.Write(_AreasPerHeighten);
            BW.Write(_UnderwaterAreas);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.AreaCount = _Areas + _AreasPerHeighten * SpellCastContext.HeightenSteps;
            SpellCastContext.UnderwaterAreaCount = _UnderwaterAreas;
            return SpellCastContext.AreaCount + " areas";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSeveralAreasEffect NewEffect = new SpellSeveralAreasEffect(Params);

            NewEffect._Areas = _Areas;
            NewEffect._AreasPerHeighten = _AreasPerHeighten;
            NewEffect._UnderwaterAreas = _UnderwaterAreas;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSeveralAreasEffect CopyEffect = (SpellSeveralAreasEffect)Copy;

            _Areas = CopyEffect._Areas;
            _AreasPerHeighten = CopyEffect._AreasPerHeighten;
            _UnderwaterAreas = CopyEffect._UnderwaterAreas;
        }

        #region Properties

        [Category("Area")]
        [Description("How many areas the cast places.")]
        [DefaultValue(2)]
        public int Areas
        {
            get
            {
                return _Areas;
            }
            set
            {
                _Areas = value;
            }
        }

        [Category("Area")]
        [Description("How many more areas it places for each heightening step of the spell.")]
        [DefaultValue(0)]
        public int AreasPerHeighten
        {
            get
            {
                return _AreasPerHeighten;
            }
            set
            {
                _AreasPerHeighten = value;
            }
        }

        [Category("Area")]
        [Description("How many more areas it places when the center of every one is under water.")]
        [DefaultValue(0)]
        public int UnderwaterAreas
        {
            get
            {
                return _UnderwaterAreas;
            }
            set
            {
                _UnderwaterAreas = value;
            }
        }

        #endregion
    }
}
