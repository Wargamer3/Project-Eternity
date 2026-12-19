using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The area of the spell as it is cast, in place of the one the spell names, such as a cone that grows with the actions spent: put it in an activation that requires
    // those actions or that rank. A later activation sets it again.
    public sealed class SpellAreaEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Area";

        private Spell.Areas _Area = Spell.Areas.Cone;
        private int _AreaFeet = 15;

        public SpellAreaEffect()
            : base(Name, false)
        {
        }

        public SpellAreaEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Area = (Spell.Areas)BR.ReadByte();
            _AreaFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Area);
            BW.Write(_AreaFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Area = _Area;
            Params.SpellCastContext.AreaFeet = _AreaFeet;
            return _Area + " " + _AreaFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAreaEffect NewEffect = new SpellAreaEffect(Params);
            NewEffect._Area = _Area;
            NewEffect._AreaFeet = _AreaFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAreaEffect CopyEffect = (SpellAreaEffect)Copy;
            _Area = CopyEffect._Area;
            _AreaFeet = CopyEffect._AreaFeet;
        }

        #region Properties

        [Category("Area")]
        [Description("The shape of the area: None for a spell that targets creatures, Burst, Emanation, Cone, Line, Cylinder, Cube or Square.")]
        [DefaultValue(Spell.Areas.Cone)]
        public Spell.Areas Area
        {
            get
            {
                return _Area;
            }
            set
            {
                _Area = value;
            }
        }

        [Category("Area")]
        [Description("The size of the area, in feet: the radius of a burst or an emanation, the length of a cone or a line, the side of a cube or a square.")]
        [DefaultValue(15)]
        public int AreaFeet
        {
            get
            {
                return _AreaFeet;
            }
            set
            {
                _AreaFeet = value;
            }
        }

        #endregion
    }
}
