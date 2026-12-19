using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Mass, inertia, rotation limit, hull, hull friction and collision cylinder of the ship body.
    /// Inertia and hull sizes are given on the simulation axes: forward, right, up.
    /// The hull box bounds the ship's collision hulls, which need not be centered on the body's origin.
    /// The collision cylinder is the ship's collision component in the original game: it does not collide, but bots and barriers size themselves from it.
    /// The two weapon point pairs, each mirrored on both sides, are the original's weapon points: blasts can push the ship at them, off its center,
    /// and each flying magnet is drawn toward one of them. The first pair is set per ship type. On the racing types, the second pair sits at the right wing's bone
    /// along the nose and up, and a quarter of the hull's width to each side; the vampire's is set like the first.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class PhysicsConstants
    {
        private float _Mass = 52.3f;
        private float _RollInertia = 1600f;
        private float _PitchInertia = 2570f;
        private float _YawInertia = 4000f;
        private float _MaxAngularVelocity = 10f;
        private float _HullLength = 608.8f;
        private float _HullWidth = 379.1f;
        private float _HullHeight = 129.9f;
        private float _HullForwardOffset = -6f;
        private float _HullUpOffset = 17f;
        private float _CollisionRadius = 140f;
        private float _CollisionHalfHeight = 70f;
        private float _FirstWeaponPointForward = 130f;
        private float _FirstWeaponPointSide = 50f;
        private float _FirstWeaponPointUp = 0f;
        private float _SecondWeaponPointForward = -70f;
        private float _SecondWeaponPointSide = 94.775f;
        private float _SecondWeaponPointUp = 7f;
        private float _HullFriction = 0.3f;

        public PhysicsConstants()
        {
        }

        public PhysicsConstants(BinaryReader BR)
        {
            _Mass = BR.ReadSingle();
            _RollInertia = BR.ReadSingle();
            _PitchInertia = BR.ReadSingle();
            _YawInertia = BR.ReadSingle();
            _MaxAngularVelocity = BR.ReadSingle();
            _HullLength = BR.ReadSingle();
            _HullWidth = BR.ReadSingle();
            _HullHeight = BR.ReadSingle();
            _HullForwardOffset = BR.ReadSingle();
            _HullUpOffset = BR.ReadSingle();
            _CollisionRadius = BR.ReadSingle();
            _CollisionHalfHeight = BR.ReadSingle();
            _FirstWeaponPointForward = BR.ReadSingle();
            _FirstWeaponPointSide = BR.ReadSingle();
            _FirstWeaponPointUp = BR.ReadSingle();
            _SecondWeaponPointForward = BR.ReadSingle();
            _SecondWeaponPointSide = BR.ReadSingle();
            _SecondWeaponPointUp = BR.ReadSingle();
            _HullFriction = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Mass);
            BW.Write(_RollInertia);
            BW.Write(_PitchInertia);
            BW.Write(_YawInertia);
            BW.Write(_MaxAngularVelocity);
            BW.Write(_HullLength);
            BW.Write(_HullWidth);
            BW.Write(_HullHeight);
            BW.Write(_HullForwardOffset);
            BW.Write(_HullUpOffset);
            BW.Write(_CollisionRadius);
            BW.Write(_CollisionHalfHeight);
            BW.Write(_FirstWeaponPointForward);
            BW.Write(_FirstWeaponPointSide);
            BW.Write(_FirstWeaponPointUp);
            BW.Write(_SecondWeaponPointForward);
            BW.Write(_SecondWeaponPointSide);
            BW.Write(_SecondWeaponPointUp);
            BW.Write(_HullFriction);
        }

        #region Properties

        [Category("Physics"),
        Description("Mass of the ship. The hover forces scale with it; the engine, brake and steering do not."),
        DefaultValue(52.3f)]
        public float Mass
        {
            get
            {
                return _Mass;
            }
            set
            {
                _Mass = value;
            }
        }

        [Category("Physics"),
        Description("Inertia around the forward axis."),
        DefaultValue(1600f)]
        public float RollInertia
        {
            get
            {
                return _RollInertia;
            }
            set
            {
                _RollInertia = value;
            }
        }

        [Category("Physics"),
        Description("Inertia around the right axis."),
        DefaultValue(2570f)]
        public float PitchInertia
        {
            get
            {
                return _PitchInertia;
            }
            set
            {
                _PitchInertia = value;
            }
        }

        [Category("Physics"),
        Description("Inertia around the up axis. Steering and the yaw damping turn against it."),
        DefaultValue(4000f)]
        public float YawInertia
        {
            get
            {
                return _YawInertia;
            }
            set
            {
                _YawInertia = value;
            }
        }

        [Category("Physics"),
        Description("Highest rotation speed, in radians per second."),
        DefaultValue(10f)]
        public float MaxAngularVelocity
        {
            get
            {
                return _MaxAngularVelocity;
            }
            set
            {
                _MaxAngularVelocity = value;
            }
        }

        [Category("Physics"),
        Description("Full length of the hull box along the nose, in simulation units."),
        DefaultValue(608.8f)]
        public float HullLength
        {
            get
            {
                return _HullLength;
            }
            set
            {
                _HullLength = value;
            }
        }

        [Category("Physics"),
        Description("Full width of the hull box from wing to wing, in simulation units."),
        DefaultValue(379.1f)]
        public float HullWidth
        {
            get
            {
                return _HullWidth;
            }
            set
            {
                _HullWidth = value;
            }
        }

        [Category("Physics"),
        Description("Full height of the hull box, in simulation units."),
        DefaultValue(129.9f)]
        public float HullHeight
        {
            get
            {
                return _HullHeight;
            }
            set
            {
                _HullHeight = value;
            }
        }

        [Category("Physics"),
        Description("Distance from the body's origin to the hull box's center along the nose, in simulation units."),
        DefaultValue(-6f)]
        public float HullForwardOffset
        {
            get
            {
                return _HullForwardOffset;
            }
            set
            {
                _HullForwardOffset = value;
            }
        }

        [Category("Physics"),
        Description("Height of the hull box's center above the body's origin, in simulation units."),
        DefaultValue(17f)]
        public float HullUpOffset
        {
            get
            {
                return _HullUpOffset;
            }
            set
            {
                _HullUpOffset = value;
            }
        }

        [Category("Physics"),
        Description("Friction of the hull's contacts. A contact takes the product of the hull's friction and that of what it touches, as the original's physical materials combine theirs."),
        DefaultValue(0.3f)]
        public float HullFriction
        {
            get
            {
                return _HullFriction;
            }
            set
            {
                _HullFriction = value;
            }
        }

        [Category("Physics"),
        Description("Radius of the collision cylinder, in simulation units. Bots and barriers size themselves from it; it does not scale with the ship."),
        DefaultValue(140f)]
        public float CollisionRadius
        {
            get
            {
                return _CollisionRadius;
            }
            set
            {
                _CollisionRadius = value;
            }
        }

        [Category("Physics"),
        Description("Half height of the collision cylinder, in simulation units. Bots and barriers size themselves from it; it does not scale with the ship."),
        DefaultValue(70f)]
        public float CollisionHalfHeight
        {
            get
            {
                return _CollisionHalfHeight;
            }
            set
            {
                _CollisionHalfHeight = value;
            }
        }

        [Category("Weapon Points"),
        Description("Offset along the nose of the first pair of weapon points, in simulation units. A blast pushes at the body's center or at the closest weapon point; a flying magnet is drawn toward one of the four, picked at its launch."),
        DefaultValue(130f)]
        public float FirstWeaponPointForward
        {
            get
            {
                return _FirstWeaponPointForward;
            }
            set
            {
                _FirstWeaponPointForward = value;
            }
        }

        [Category("Weapon Points"),
        Description("Offset to each side of the first pair of weapon points, mirrored on both sides, in simulation units. A blast pushes at the body's center or at the closest weapon point; a flying magnet is drawn toward one of the four, picked at its launch."),
        DefaultValue(50f)]
        public float FirstWeaponPointSide
        {
            get
            {
                return _FirstWeaponPointSide;
            }
            set
            {
                _FirstWeaponPointSide = value;
            }
        }

        [Category("Weapon Points"),
        Description("Offset upward of the first pair of weapon points, in simulation units. A blast pushes at the body's center or at the closest weapon point; a flying magnet is drawn toward one of the four, picked at its launch."),
        DefaultValue(0f)]
        public float FirstWeaponPointUp
        {
            get
            {
                return _FirstWeaponPointUp;
            }
            set
            {
                _FirstWeaponPointUp = value;
            }
        }

        [Category("Weapon Points"),
        Description("Offset along the nose of the second pair of weapon points, in simulation units. A blast pushes at the body's center or at the closest weapon point; a flying magnet is drawn toward one of the four, picked at its launch."),
        DefaultValue(-70f)]
        public float SecondWeaponPointForward
        {
            get
            {
                return _SecondWeaponPointForward;
            }
            set
            {
                _SecondWeaponPointForward = value;
            }
        }

        [Category("Weapon Points"),
        Description("Offset to each side of the second pair of weapon points, mirrored on both sides, in simulation units. A blast pushes at the body's center or at the closest weapon point; a flying magnet is drawn toward one of the four, picked at its launch."),
        DefaultValue(94.775f)]
        public float SecondWeaponPointSide
        {
            get
            {
                return _SecondWeaponPointSide;
            }
            set
            {
                _SecondWeaponPointSide = value;
            }
        }

        [Category("Weapon Points"),
        Description("Offset upward of the second pair of weapon points, in simulation units. A blast pushes at the body's center or at the closest weapon point; a flying magnet is drawn toward one of the four, picked at its launch."),
        DefaultValue(7f)]
        public float SecondWeaponPointUp
        {
            get
            {
                return _SecondWeaponPointUp;
            }
            set
            {
                _SecondWeaponPointUp = value;
            }
        }

        #endregion
    }
}
