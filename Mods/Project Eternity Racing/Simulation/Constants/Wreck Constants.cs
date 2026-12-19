using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The wreck the ship leaves when it splodes: a loose box that tumbles on from where the ship exploded, bounding the original's broken body convexes of the ship type.
    /// Sizes and offsets are in simulation units, along the nose, across and up, the offsets from the ship's body center.
    /// The mass is the convexes' volume in world units times the density of their physical material, ten.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class WreckConstants
    {
        private bool _HasWreck = true;
        private float _Length = 356.4f;
        private float _Width = 113.1f;
        private float _Height = 99.7f;
        private float _ForwardOffset = 21.5f;
        private float _UpOffset = 9.75f;
        private float _Mass = 117.6f;

        public WreckConstants()
        {
        }

        public WreckConstants(BinaryReader BR)
        {
            _HasWreck = BR.ReadBoolean();
            _Length = BR.ReadSingle();
            _Width = BR.ReadSingle();
            _Height = BR.ReadSingle();
            _ForwardOffset = BR.ReadSingle();
            _UpOffset = BR.ReadSingle();
            _Mass = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_HasWreck);
            BW.Write(_Length);
            BW.Write(_Width);
            BW.Write(_Height);
            BW.Write(_ForwardOffset);
            BW.Write(_UpOffset);
            BW.Write(_Mass);
        }

        #region Properties

        [Category("Wreck"),
        Description("Whether the ship leaves a wreck when it splodes. The original's vampire has no broken body mesh and leaves none."),
        DefaultValue(true)]
        public bool HasWreck
        {
            get
            {
                return _HasWreck;
            }
            set
            {
                _HasWreck = value;
            }
        }

        [Category("Wreck"),
        Description("Length of the wreck's box along the ship's nose, in simulation units."),
        DefaultValue(356.4f)]
        public float Length
        {
            get
            {
                return _Length;
            }
            set
            {
                _Length = value;
            }
        }

        [Category("Wreck"),
        Description("Width of the wreck's box across the ship, in simulation units."),
        DefaultValue(113.1f)]
        public float Width
        {
            get
            {
                return _Width;
            }
            set
            {
                _Width = value;
            }
        }

        [Category("Wreck"),
        Description("Height of the wreck's box along the ship's up, in simulation units."),
        DefaultValue(99.7f)]
        public float Height
        {
            get
            {
                return _Height;
            }
            set
            {
                _Height = value;
            }
        }

        [Category("Wreck"),
        Description("How far ahead of the ship's body center the wreck's box is centered, in simulation units."),
        DefaultValue(21.5f)]
        public float ForwardOffset
        {
            get
            {
                return _ForwardOffset;
            }
            set
            {
                _ForwardOffset = value;
            }
        }

        [Category("Wreck"),
        Description("How far above the ship's body center the wreck's box is centered, in simulation units."),
        DefaultValue(9.75f)]
        public float UpOffset
        {
            get
            {
                return _UpOffset;
            }
            set
            {
                _UpOffset = value;
            }
        }

        [Category("Wreck"),
        Description("Mass of the wreck, in the same units as the ship's mass."),
        DefaultValue(117.6f)]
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

        #endregion
    }
}
