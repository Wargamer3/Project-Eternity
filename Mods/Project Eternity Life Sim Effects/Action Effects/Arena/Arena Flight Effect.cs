using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Flies a little, as a Fairy does: for a few seconds the character steers in the air, rises while the jump is held and
    // sinks slowly otherwise.
    public sealed class ArenaFlightEffect : ActionEffect
    {
        private float _Seconds;
        private float _RiseMetersPerSecond;
        private float _SinkMetersPerSecond;

        public ArenaFlightEffect()
            : this(3f, 4f, 1f)
        {
        }

        private ArenaFlightEffect(float Seconds, float RiseMetersPerSecond, float SinkMetersPerSecond)
            : base("Arena Flight")
        {
            _Seconds = Seconds;
            _RiseMetersPerSecond = RiseMetersPerSecond;
            _SinkMetersPerSecond = SinkMetersPerSecond;
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Flyer = Params.Owner;
            return !Flyer.Combat.Incapacitated && !Flyer.Movement.Flight.Active;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            Params.Owner.Movement.Flight.Begin(_Seconds, _RiseMetersPerSecond * PracticeMath.UnitsPerMeter, _SinkMetersPerSecond * PracticeMath.UnitsPerMeter);
        }

        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Seconds);
            BW.Write(_RiseMetersPerSecond);
            BW.Write(_SinkMetersPerSecond);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new ArenaFlightEffect(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
        }

        #region Properties

        [Category("Flight")]
        [Description("How long the flight lasts, in seconds.")]
        [DefaultValue(3f)]
        public float Seconds
        {
            get
            {
                return _Seconds;
            }

            set
            {
                _Seconds = value;
            }
        }

        [Category("Flight")]
        [Description("How fast the character rises while the jump is held, in meters per second.")]
        [DefaultValue(4f)]
        public float RiseMetersPerSecond
        {
            get
            {
                return _RiseMetersPerSecond;
            }

            set
            {
                _RiseMetersPerSecond = value;
            }
        }

        [Category("Flight")]
        [Description("How fast the character sinks while the jump is not held, in meters per second.")]
        [DefaultValue(1f)]
        public float SinkMetersPerSecond
        {
            get
            {
                return _SinkMetersPerSecond;
            }

            set
            {
                _SinkMetersPerSecond = value;
            }
        }

        #endregion
    }
}
