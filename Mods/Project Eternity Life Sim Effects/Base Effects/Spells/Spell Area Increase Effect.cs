using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The area of the spell is larger. Runs at the Spell Cast or the Shapes Spell moment.
    public sealed class SpellAreaIncreaseEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Area Increase";

        private int _Feet = 5;

        public SpellAreaIncreaseEffect()
            : base(Name, false)
        {
        }

        public SpellAreaIncreaseEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Feet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.AreaFeet += _Feet;
            return "Area " + Params.SpellCastContext.AreaFeet;
        }

        protected override BaseEffect DoCopy()
        {
            SpellAreaIncreaseEffect NewEffect = new SpellAreaIncreaseEffect(Params);
            NewEffect._Feet = _Feet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAreaIncreaseEffect CopyEffect = (SpellAreaIncreaseEffect)Copy;
            _Feet = CopyEffect._Feet;
        }

        #region Properties

        [Category("Area")]
        [Description("What the radius or the length of the area gains, in feet.")]
        [DefaultValue(5)]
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

        #endregion
    }
}
