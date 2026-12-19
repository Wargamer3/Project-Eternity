using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// How this ship fires magnets: how many leave with each shot, and the yaw in degrees each one is turned by around the ship's up, in launch order.
    /// Also how many magnets its cluster bombs release.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class MagnetLauncherConstants
    {
        private int _BurstCount = 1;
        private float _FirstSpreadAngle = 0f;
        private float _SecondSpreadAngle = 0f;
        private float _ThirdSpreadAngle = 0f;
        private int _ClusterMagnetCount = 10;

        public MagnetLauncherConstants()
        {
        }

        public MagnetLauncherConstants(BinaryReader BR)
        {
            _BurstCount = BR.ReadInt32();
            _FirstSpreadAngle = BR.ReadSingle();
            _SecondSpreadAngle = BR.ReadSingle();
            _ThirdSpreadAngle = BR.ReadSingle();
            _ClusterMagnetCount = BR.ReadInt32();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_BurstCount);
            BW.Write(_FirstSpreadAngle);
            BW.Write(_SecondSpreadAngle);
            BW.Write(_ThirdSpreadAngle);
            BW.Write(_ClusterMagnetCount);
        }

        /// <summary>
        /// The spread angle of the magnet at this place in the burst. The original game holds three; later magnets leave straight.
        /// </summary>
        public float GetSpreadAngle(int MagnetIndex)
        {
            switch (MagnetIndex)
            {
                case 0:
                    return _FirstSpreadAngle;

                case 1:
                    return _SecondSpreadAngle;

                case 2:
                    return _ThirdSpreadAngle;

                default:
                    return 0f;
            }
        }

        #region Properties

        [Category("Magnet"),
        Description("Magnets each shot launches together."),
        DefaultValue(1)]
        public int BurstCount
        {
            get
            {
                return _BurstCount;
            }
            set
            {
                _BurstCount = value;
            }
        }

        [Category("Magnet"),
        Description("Yaw in degrees around the ship's up of the first magnet of a shot."),
        DefaultValue(0f)]
        public float FirstSpreadAngle
        {
            get
            {
                return _FirstSpreadAngle;
            }
            set
            {
                _FirstSpreadAngle = value;
            }
        }

        [Category("Magnet"),
        Description("Yaw in degrees around the ship's up of the second magnet of a shot."),
        DefaultValue(0f)]
        public float SecondSpreadAngle
        {
            get
            {
                return _SecondSpreadAngle;
            }
            set
            {
                _SecondSpreadAngle = value;
            }
        }

        [Category("Magnet"),
        Description("Yaw in degrees around the ship's up of the third magnet of a shot."),
        DefaultValue(0f)]
        public float ThirdSpreadAngle
        {
            get
            {
                return _ThirdSpreadAngle;
            }
            set
            {
                _ThirdSpreadAngle = value;
            }
        }

        [Category("Cluster"),
        Description("Magnets each cluster bomb of this ship releases when it explodes."),
        DefaultValue(10)]
        public int ClusterMagnetCount
        {
            get
            {
                return _ClusterMagnetCount;
            }
            set
            {
                _ClusterMagnetCount = value;
            }
        }

        #endregion
    }
}
