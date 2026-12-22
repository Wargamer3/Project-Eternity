using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The barrier of the spell is a bridge: a straight path that starts beneath the spell user's feet and that creatures walk on, as wide as the barrier is high. Added after the
    // Spell Barrier effect.
    public sealed class SpellBarrierBridgeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Barrier Bridge";

        private int _MaxTiltDegrees = 45;

        public SpellBarrierBridgeEffect()
            : base(Name, false)
        {
        }

        public SpellBarrierBridgeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaxTiltDegrees = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MaxTiltDegrees);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Barrier.Shape = SpellBarrierForm.Shapes.Bridge;
            Params.SpellCastContext.Barrier.MaxTiltDegrees = _MaxTiltDegrees;
            return "Barrier bridge";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBarrierBridgeEffect NewEffect = new SpellBarrierBridgeEffect(Params);

            NewEffect._MaxTiltDegrees = _MaxTiltDegrees;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBarrierBridgeEffect CopyEffect = (SpellBarrierBridgeEffect)Copy;

            _MaxTiltDegrees = CopyEffect._MaxTiltDegrees;
        }

        #region Properties

        [Category("Bridge")]
        [Description("The steepest the bridge can rise or fall, in degrees.")]
        [DefaultValue(45)]
        public int MaxTiltDegrees
        {
            get
            {
                return _MaxTiltDegrees;
            }
            set
            {
                _MaxTiltDegrees = value;
            }
        }

        #endregion
    }
}
