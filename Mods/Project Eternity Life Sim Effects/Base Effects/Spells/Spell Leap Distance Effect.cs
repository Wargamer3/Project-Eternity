using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects go as far as it says each time they use the Leap action while it lasts.
    public sealed class SpellLeapDistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Leap Distance";

        private int _DistanceFeet = 30;

        public SpellLeapDistanceEffect()
            : base(Name, false)
        {
        }

        public SpellLeapDistanceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.LeapFeet = _DistanceFeet;

            return "Leaps " + _DistanceFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLeapDistanceEffect NewEffect = new SpellLeapDistanceEffect(Params);
            NewEffect._DistanceFeet = _DistanceFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLeapDistanceEffect CopyEffect = (SpellLeapDistanceEffect)Copy;
            _DistanceFeet = CopyEffect._DistanceFeet;
        }

        #region Properties

        [Category("Leap")]
        [Description("How far the creatures Leap in any direction, in feet.")]
        [DefaultValue(30)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }
            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
