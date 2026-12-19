using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// How projectiles attached to this ship push and turn it, and how its brake boost shakes them off.
    /// An attached rocket pushes along its own direction, split between the ship's horizontal axes and the world's up, and turns the ship
    /// by the lever from the ship's center to the rocket, scaled on each of the ship's axes.
    /// Attached magnets weigh the ship down: one magnet weighs 1 and fifteen or more weigh the max magnet weight.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class AttachedProjectileConstants
    {
        private float _RocketPull = 200000f;
        private float _RocketForwardMultiplier = 1f;
        private float _RocketSideMultiplier = 2f;
        private float _RocketUpMultiplier = 0.3f;
        private float _RocketDownMultiplier = 2.7f;
        private float _RocketTorqueMultiplier = 2f;
        private float _RollTorqueScale = 5f;
        private float _PitchTorqueScale = 0.7f;
        private float _YawTorqueScale = 1f;
        private float _ProjectileWeightMultiplier = 200f;
        private float _BoostRocketForceMultiplier = 1.14f;
        private float _DetachAccelerationThreshold = 7000f;
        private float _DetachAccelerationStep = 3500f;
        private float _AIDetachRate = 40f;
        private float _MaxMagnetWeight = 4f;
        private float _MagnetWeightTorque = 80f;

        public AttachedProjectileConstants()
        {
        }

        public AttachedProjectileConstants(BinaryReader BR)
        {
            _RocketPull = BR.ReadSingle();
            _RocketForwardMultiplier = BR.ReadSingle();
            _RocketSideMultiplier = BR.ReadSingle();
            _RocketUpMultiplier = BR.ReadSingle();
            _RocketDownMultiplier = BR.ReadSingle();
            _RocketTorqueMultiplier = BR.ReadSingle();
            _RollTorqueScale = BR.ReadSingle();
            _PitchTorqueScale = BR.ReadSingle();
            _YawTorqueScale = BR.ReadSingle();
            _ProjectileWeightMultiplier = BR.ReadSingle();
            _BoostRocketForceMultiplier = BR.ReadSingle();
            _DetachAccelerationThreshold = BR.ReadSingle();
            _DetachAccelerationStep = BR.ReadSingle();
            _AIDetachRate = BR.ReadSingle();
            _MaxMagnetWeight = BR.ReadSingle();
            _MagnetWeightTorque = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_RocketPull);
            BW.Write(_RocketForwardMultiplier);
            BW.Write(_RocketSideMultiplier);
            BW.Write(_RocketUpMultiplier);
            BW.Write(_RocketDownMultiplier);
            BW.Write(_RocketTorqueMultiplier);
            BW.Write(_RollTorqueScale);
            BW.Write(_PitchTorqueScale);
            BW.Write(_YawTorqueScale);
            BW.Write(_ProjectileWeightMultiplier);
            BW.Write(_BoostRocketForceMultiplier);
            BW.Write(_DetachAccelerationThreshold);
            BW.Write(_DetachAccelerationStep);
            BW.Write(_AIDetachRate);
            BW.Write(_MaxMagnetWeight);
            BW.Write(_MagnetWeightTorque);
        }

        #region Properties

        [Category("Rocket"),
        Description("Force an attached rocket at full thrust pushes the ship with, in simulation units."),
        DefaultValue(200000f)]
        public float RocketPull
        {
            get
            {
                return _RocketPull;
            }
            set
            {
                _RocketPull = value;
            }
        }

        [Category("Rocket"),
        Description("Share of the rocket's push kept along the ship's horizontal nose."),
        DefaultValue(1f)]
        public float RocketForwardMultiplier
        {
            get
            {
                return _RocketForwardMultiplier;
            }
            set
            {
                _RocketForwardMultiplier = value;
            }
        }

        [Category("Rocket"),
        Description("Share of the rocket's push kept across the ship's horizontal nose."),
        DefaultValue(2f)]
        public float RocketSideMultiplier
        {
            get
            {
                return _RocketSideMultiplier;
            }
            set
            {
                _RocketSideMultiplier = value;
            }
        }

        [Category("Rocket"),
        Description("Share of the rocket's push kept upward when the rocket points up."),
        DefaultValue(0.3f)]
        public float RocketUpMultiplier
        {
            get
            {
                return _RocketUpMultiplier;
            }
            set
            {
                _RocketUpMultiplier = value;
            }
        }

        [Category("Rocket"),
        Description("Share of the rocket's push kept downward when the rocket points down."),
        DefaultValue(2.7f)]
        public float RocketDownMultiplier
        {
            get
            {
                return _RocketDownMultiplier;
            }
            set
            {
                _RocketDownMultiplier = value;
            }
        }

        [Category("Rocket"),
        Description("Scale of the rocket's direction in the lever torque it gives the ship."),
        DefaultValue(2f)]
        public float RocketTorqueMultiplier
        {
            get
            {
                return _RocketTorqueMultiplier;
            }
            set
            {
                _RocketTorqueMultiplier = value;
            }
        }

        [Category("Rocket"),
        Description("Scale of an attached projectile's torque around the ship's nose."),
        DefaultValue(5f)]
        public float RollTorqueScale
        {
            get
            {
                return _RollTorqueScale;
            }
            set
            {
                _RollTorqueScale = value;
            }
        }

        [Category("Rocket"),
        Description("Scale of an attached projectile's torque around the ship's side axis."),
        DefaultValue(0.7f)]
        public float PitchTorqueScale
        {
            get
            {
                return _PitchTorqueScale;
            }
            set
            {
                _PitchTorqueScale = value;
            }
        }

        [Category("Rocket"),
        Description("Scale of an attached projectile's torque around the ship's up axis."),
        DefaultValue(1f)]
        public float YawTorqueScale
        {
            get
            {
                return _YawTorqueScale;
            }
            set
            {
                _YawTorqueScale = value;
            }
        }

        [Category("Rocket"),
        Description("Overall scale of an attached projectile's torque."),
        DefaultValue(200f)]
        public float ProjectileWeightMultiplier
        {
            get
            {
                return _ProjectileWeightMultiplier;
            }
            set
            {
                _ProjectileWeightMultiplier = value;
            }
        }

        [Category("Rocket"),
        Description("Scale of the boost rocket's force on this ship, from the engine its rocket uses."),
        DefaultValue(1.14f)]
        public float BoostRocketForceMultiplier
        {
            get
            {
                return _BoostRocketForceMultiplier;
            }
            set
            {
                _BoostRocketForceMultiplier = value;
            }
        }

        [Category("Detach"),
        Description("Forward acceleration, in simulation units per second squared, past which a player's brake boost shakes off an attached projectile."),
        DefaultValue(7000f)]
        public float DetachAccelerationThreshold
        {
            get
            {
                return _DetachAccelerationThreshold;
            }
            set
            {
                _DetachAccelerationThreshold = value;
            }
        }

        [Category("Detach"),
        Description("Acceleration above the threshold each further projectile shaken off by a player's brake boost needs."),
        DefaultValue(3500f)]
        public float DetachAccelerationStep
        {
            get
            {
                return _DetachAccelerationStep;
            }
            set
            {
                _DetachAccelerationStep = value;
            }
        }

        [Category("Detach"),
        Description("Attached projectiles a bot's brake boost shakes off per second of boosting."),
        DefaultValue(40f)]
        public float AIDetachRate
        {
            get
            {
                return _AIDetachRate;
            }
            set
            {
                _AIDetachRate = value;
            }
        }

        [Category("Magnet"),
        Description("Weight of fifteen or more attached magnets, where one magnet weighs 1. Each unit of weight takes a fifth off the ship's hover."),
        DefaultValue(4f)]
        public float MaxMagnetWeight
        {
            get
            {
                return _MaxMagnetWeight;
            }
            set
            {
                _MaxMagnetWeight = value;
            }
        }

        [Category("Magnet"),
        Description("Scale of the roll torque the attached magnets' weight gives the ship through their sideways offset from its center."),
        DefaultValue(80f)]
        public float MagnetWeightTorque
        {
            get
            {
                return _MagnetWeightTorque;
            }
            set
            {
                _MagnetWeightTorque = value;
            }
        }

        #endregion
    }
}
