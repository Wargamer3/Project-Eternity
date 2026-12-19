using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One shape of a ship's model, as the vehicle file keeps it. Its center and half sizes are shares of the hull box's length, width and height,
    /// along the nose, to the left and up from the hull's center, so the model follows the hull when the hull is resized.
    /// A mirrored part is placed a second time on the other side. A nozzle part has the engine flame at the center of its back.
    /// A decal part takes the paint's decal, as the original's front piece.
    /// The cylinder and the cone lie along the nose; the cone points forward.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class ShipPartLayout
    {
        public enum Shapes { Box, Cylinder, Cone, Sphere }

        private Shapes _Shape = Shapes.Box;
        private ShipModelPart.Paints _Paint = ShipModelPart.Paints.Body;
        private float _CenterForward = 0f;
        private float _CenterSide = 0f;
        private float _CenterUp = 0f;
        private float _HalfLength = 0.1f;
        private float _HalfWidth = 0.1f;
        private float _HalfHeight = 0.1f;
        private bool _IsMirrored = false;
        private bool _HasNozzle = false;
        private bool _HasDecal = false;

        public ShipPartLayout()
        {
        }

        public ShipPartLayout(Shapes Shape, ShipModelPart.Paints Paint, float CenterForward, float CenterSide, float CenterUp, float HalfLength, float HalfWidth, float HalfHeight, bool IsMirrored, bool HasNozzle, bool HasDecal)
        {
            _Shape = Shape;
            _Paint = Paint;
            _CenterForward = CenterForward;
            _CenterSide = CenterSide;
            _CenterUp = CenterUp;
            _HalfLength = HalfLength;
            _HalfWidth = HalfWidth;
            _HalfHeight = HalfHeight;
            _IsMirrored = IsMirrored;
            _HasNozzle = HasNozzle;
            _HasDecal = HasDecal;
        }

        public ShipPartLayout(BinaryReader BR)
        {
            _Shape = (Shapes)BR.ReadInt32();
            _Paint = (ShipModelPart.Paints)BR.ReadInt32();
            _CenterForward = BR.ReadSingle();
            _CenterSide = BR.ReadSingle();
            _CenterUp = BR.ReadSingle();
            _HalfLength = BR.ReadSingle();
            _HalfWidth = BR.ReadSingle();
            _HalfHeight = BR.ReadSingle();
            _IsMirrored = BR.ReadBoolean();
            _HasNozzle = BR.ReadBoolean();
            _HasDecal = BR.ReadBoolean();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write((int)_Shape);
            BW.Write((int)_Paint);
            BW.Write(_CenterForward);
            BW.Write(_CenterSide);
            BW.Write(_CenterUp);
            BW.Write(_HalfLength);
            BW.Write(_HalfWidth);
            BW.Write(_HalfHeight);
            BW.Write(_IsMirrored);
            BW.Write(_HasNozzle);
            BW.Write(_HasDecal);
        }

        /// <summary>
        /// Names the part in the editor's part list.
        /// </summary>
        public override string ToString()
        {
            string PartName = _Paint + " " + _Shape;
            if (_IsMirrored)
            {
                PartName += " (mirrored)";
            }

            if (_HasNozzle)
            {
                PartName += " (nozzle)";
            }

            if (_HasDecal)
            {
                PartName += " (decal)";
            }

            return PartName;
        }

        #region Properties

        [Category("Part"),
        Description("Unit shape the part is sized from. The cylinder and the cone lie along the nose, and the cone points forward."),
        DefaultValue(Shapes.Box)]
        public Shapes Shape
        {
            get
            {
                return _Shape;
            }
            set
            {
                _Shape = value;
            }
        }

        [Category("Part"),
        Description("Which of the ship's paints colors the part: the ship's color, a lighter trim, the dark canopy or the darker nacelles."),
        DefaultValue(ShipModelPart.Paints.Body)]
        public ShipModelPart.Paints Paint
        {
            get
            {
                return _Paint;
            }
            set
            {
                _Paint = value;
            }
        }

        [Category("Placement"),
        Description("How far ahead of the hull's center the part is centered, as a share of the hull's length."),
        DefaultValue(0f)]
        public float CenterForward
        {
            get
            {
                return _CenterForward;
            }
            set
            {
                _CenterForward = value;
            }
        }

        [Category("Placement"),
        Description("How far left of the hull's center the part is centered, as a share of the hull's width. A mirrored part is also placed as far to the right."),
        DefaultValue(0f)]
        public float CenterSide
        {
            get
            {
                return _CenterSide;
            }
            set
            {
                _CenterSide = value;
            }
        }

        [Category("Placement"),
        Description("How far above the hull's center the part is centered, as a share of the hull's height."),
        DefaultValue(0f)]
        public float CenterUp
        {
            get
            {
                return _CenterUp;
            }
            set
            {
                _CenterUp = value;
            }
        }

        [Category("Size"),
        Description("Half of the part's length along the nose, as a share of the hull's length."),
        DefaultValue(0.1f)]
        public float HalfLength
        {
            get
            {
                return _HalfLength;
            }
            set
            {
                _HalfLength = value;
            }
        }

        [Category("Size"),
        Description("Half of the part's width across the ship, as a share of the hull's width."),
        DefaultValue(0.1f)]
        public float HalfWidth
        {
            get
            {
                return _HalfWidth;
            }
            set
            {
                _HalfWidth = value;
            }
        }

        [Category("Size"),
        Description("Half of the part's height, as a share of the hull's height."),
        DefaultValue(0.1f)]
        public float HalfHeight
        {
            get
            {
                return _HalfHeight;
            }
            set
            {
                _HalfHeight = value;
            }
        }

        [Category("Part"),
        Description("Whether the part is placed a second time on the other side of the ship, its side center negated."),
        DefaultValue(false)]
        public bool IsMirrored
        {
            get
            {
                return _IsMirrored;
            }
            set
            {
                _IsMirrored = value;
            }
        }

        [Category("Part"),
        Description("Whether the engine flame comes out of the center of the part's back, and out of its mirror's."),
        DefaultValue(false)]
        public bool HasNozzle
        {
            get
            {
                return _HasNozzle;
            }
            set
            {
                _HasNozzle = value;
            }
        }

        [Category("Part"),
        Description("Whether the paint's decal is drawn over the part, and over its mirror."),
        DefaultValue(false)]
        public bool HasDecal
        {
            get
            {
                return _HasDecal;
            }
            set
            {
                _HasDecal = value;
            }
        }

        #endregion
    }
}
