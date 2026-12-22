using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The cube area of the spell is made of several cubes side by side, the others behind the first one as the spell user sees it. Added before the Spell Zone effect.
    public sealed class SpellAreaCubesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Area Cubes";

        private int _Cubes = 2;

        public SpellAreaCubesEffect()
            : base(Name, false)
        {
        }

        public SpellAreaCubesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Cubes = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Cubes);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.AreaCubes = _Cubes;
            return "Area of " + _Cubes + " cubes";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAreaCubesEffect NewEffect = new SpellAreaCubesEffect(Params);

            NewEffect._Cubes = _Cubes;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAreaCubesEffect CopyEffect = (SpellAreaCubesEffect)Copy;

            _Cubes = CopyEffect._Cubes;
        }

        #region Properties

        [Category("Area")]
        [Description("How many cubes the area is made of.")]
        [DefaultValue(2)]
        public int Cubes
        {
            get
            {
                return _Cubes;
            }
            set
            {
                _Cubes = value;
            }
        }

        #endregion
    }
}
