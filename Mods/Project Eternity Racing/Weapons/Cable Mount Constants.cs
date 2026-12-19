using System.IO;
using System.Numerics;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Where a cable leaves this ship, on the simulation axes from the body's origin. The fire launches the spear from the front point;
    /// the owner keeps the other end at the back point, from which the alternate fire also launches.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class CableMountConstants
    {
        private float _FrontOffsetX = 520f;
        private float _FrontOffsetY = 0f;
        private float _FrontOffsetZ = -100f;
        private float _BackOffsetX = 0f;
        private float _BackOffsetY = 0f;
        private float _BackOffsetZ = -100f;

        public CableMountConstants()
        {
        }

        public CableMountConstants(BinaryReader BR)
        {
            _FrontOffsetX = BR.ReadSingle();
            _FrontOffsetY = BR.ReadSingle();
            _FrontOffsetZ = BR.ReadSingle();
            _BackOffsetX = BR.ReadSingle();
            _BackOffsetY = BR.ReadSingle();
            _BackOffsetZ = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_FrontOffsetX);
            BW.Write(_FrontOffsetY);
            BW.Write(_FrontOffsetZ);
            BW.Write(_BackOffsetX);
            BW.Write(_BackOffsetY);
            BW.Write(_BackOffsetZ);
        }

        public Vector3 GetFrontOffset()
        {
            return new Vector3(_FrontOffsetX, _FrontOffsetY, _FrontOffsetZ);
        }

        public Vector3 GetBackOffset()
        {
            return new Vector3(_BackOffsetX, _BackOffsetY, _BackOffsetZ);
        }

        #region Properties

        [Category("Cable"),
        Description("Distance along the nose from the body's origin to where the fire launches the cable's spear, in simulation units."),
        DefaultValue(520f)]
        public float FrontOffsetX
        {
            get
            {
                return _FrontOffsetX;
            }
            set
            {
                _FrontOffsetX = value;
            }
        }

        [Category("Cable"),
        Description("Sideways distance from the body's origin to where the fire launches the cable's spear, on the simulation's Y axis, in simulation units."),
        DefaultValue(0f)]
        public float FrontOffsetY
        {
            get
            {
                return _FrontOffsetY;
            }
            set
            {
                _FrontOffsetY = value;
            }
        }

        [Category("Cable"),
        Description("Height above the body's origin where the fire launches the cable's spear, in simulation units."),
        DefaultValue(-100f)]
        public float FrontOffsetZ
        {
            get
            {
                return _FrontOffsetZ;
            }
            set
            {
                _FrontOffsetZ = value;
            }
        }

        [Category("Cable"),
        Description("Distance along the nose from the body's origin to the owner's end of the cable and where the alternate fire launches its spear, in simulation units."),
        DefaultValue(0f)]
        public float BackOffsetX
        {
            get
            {
                return _BackOffsetX;
            }
            set
            {
                _BackOffsetX = value;
            }
        }

        [Category("Cable"),
        Description("Sideways distance from the body's origin to the owner's end of the cable, on the simulation's Y axis, in simulation units."),
        DefaultValue(0f)]
        public float BackOffsetY
        {
            get
            {
                return _BackOffsetY;
            }
            set
            {
                _BackOffsetY = value;
            }
        }

        [Category("Cable"),
        Description("Height above the body's origin of the owner's end of the cable, in simulation units."),
        DefaultValue(-100f)]
        public float BackOffsetZ
        {
            get
            {
                return _BackOffsetZ;
            }
            set
            {
                _BackOffsetZ = value;
            }
        }

        #endregion
    }
}
