using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Settings of a racing map: the scenery it draws, which of the scenery's race tracks it races on, and the race settings the tracks do not hold.
    /// The track's own settings, its laps and the bots' lap times among them, are kept in the scenery with the track.
    /// </summary>
    public class RacingTrackInfo
    {
        private string _SceneryPath;
        private int _TrackIndex;
        private float _WeaponDistributionTimer;

        public RacingTrackInfo()
        {
            _SceneryPath = string.Empty;
            _TrackIndex = 0;
            _WeaponDistributionTimer = 20f;
        }

        public RacingTrackInfo(BinaryReader BR)
        {
            _SceneryPath = BR.ReadString();
            _TrackIndex = BR.ReadInt32();
            _WeaponDistributionTimer = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_SceneryPath);
            BW.Write(_TrackIndex);
            BW.Write(_WeaponDistributionTimer);
        }

        #region Properties

        [Category("Scenery"),
        Description("The scenery the map draws: a glTF file of Content/Racing/Scenery, named without its folder and extension, or empty for none."),
        DefaultValue("")]
        public string SceneryPath
        {
            get
            {
                return _SceneryPath;
            }
            set
            {
                _SceneryPath = value;
            }
        }

        [Category("Scenery"),
        Description("Which of the scenery's race tracks the map races on, from 0 in the scenery's order. A map whose scenery has fewer tracks has no race."),
        DefaultValue(0)]
        public int TrackIndex
        {
            get
            {
                return _TrackIndex;
            }
            set
            {
                _TrackIndex = value;
            }
        }

        [Category("Weapons"),
        Description("Seconds of race before the depots give the intense weapons (air blast, EMP, time lapse) at their full weights."),
        DefaultValue(20f)]
        public float WeaponDistributionTimer
        {
            get
            {
                return _WeaponDistributionTimer;
            }
            set
            {
                _WeaponDistributionTimer = value;
            }
        }

        #endregion
    }
}
