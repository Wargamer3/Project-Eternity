using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A player's barrel roll: two quick full rolls to the same side spin the ship around its nose.
    /// The spin torque is the vehicle's rolling torque times the weight, for the first part of the roll.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class BarrelRollConstants
    {
        private float _Weight = 2.5f;
        private float _Duration = 0.2f;
        private float _AngularVelocityMultiplier = 4f;
        private float _TriggerTime = 0.25f;

        public BarrelRollConstants()
        {
        }

        public BarrelRollConstants(BinaryReader BR)
        {
            _Weight = BR.ReadSingle();
            _Duration = BR.ReadSingle();
            _AngularVelocityMultiplier = BR.ReadSingle();
            _TriggerTime = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Weight);
            BW.Write(_Duration);
            BW.Write(_AngularVelocityMultiplier);
            BW.Write(_TriggerTime);
        }

        #region Properties

        [Category("Barrel Roll"),
        Description("Multiple of the rolling torque that spins the ship."),
        DefaultValue(2.5f)]
        public float Weight
        {
            get
            {
                return _Weight;
            }
            set
            {
                _Weight = value;
            }
        }

        [Category("Barrel Roll"),
        Description("Seconds the spin torque lasts."),
        DefaultValue(0.2f)]
        public float Duration
        {
            get
            {
                return _Duration;
            }
            set
            {
                _Duration = value;
            }
        }

        [Category("Barrel Roll"),
        Description("Multiple of the highest rotation speed allowed during the roll."),
        DefaultValue(4f)]
        public float AngularVelocityMultiplier
        {
            get
            {
                return _AngularVelocityMultiplier;
            }
            set
            {
                _AngularVelocityMultiplier = value;
            }
        }

        [Category("Barrel Roll"),
        Description("Most seconds between the two taps of the roll input."),
        DefaultValue(0.25f)]
        public float TriggerTime
        {
            get
            {
                return _TriggerTime;
            }
            set
            {
                _TriggerTime = value;
            }
        }

        #endregion
    }
}
