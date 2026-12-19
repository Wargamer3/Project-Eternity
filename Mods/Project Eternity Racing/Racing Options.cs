using System.IO;
using System.Text;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The player's options, the options array of the original's player profile (FIPlayerProfile, EOP_ order) with its defaults (0x82cc9624 in
    /// default.xex), saved in the player's profiles folder like the race records. The volumes are steps from 0 to 10, a tenth of the full volume each,
    /// as FISeqAct_SetSoundValue gives them to the audio device (0x82c7ad88). The heads-up display reads the others as the original's widgets read
    /// the profile: the radar map draws only when it is on, the user names draw the ranks, or the ranks and the names, the speed display shows km/h
    /// or mph, and the alerts hide when they are off.
    /// </summary>
    public class RacingOptions
    {
        public enum SpeedUnits { KilometersPerHour, MilesPerHour }

        public enum OpponentLabels { Off, Rank, NameAndRank }

        public enum CameraPositions { Trailing, Near, Hood }

        public const int MaxVolumeStep = 10;
        public const float VolumePerStep = 0.1f;
        private const string OptionsFolder = "User data/Profiles/Racing/";
        private const string OptionsFileName = "Racing Options.bin";

        public int EffectsVolumeStep = 5;
        public int MusicVolumeStep = 5;
        public int ControlSetIndex = 0;
        /// <summary>
        /// The pitch control's Normal choice pushes the nose down with the pitch up input; Reverse swaps them.
        /// </summary>
        public bool IsPitchReversed = false;
        public bool IsVibrationOn = true;
        public bool IsMiniMapOn = true;
        public bool IsAlertsOn = true;
        public SpeedUnits SpeedUnit = SpeedUnits.KilometersPerHour;
        public OpponentLabels OpponentLabel = OpponentLabels.NameAndRank;
        public CameraPositions CameraPosition = CameraPositions.Trailing;

        public void LoadOptions()
        {
            string OptionsPath = ContentPaths.GetUserPath(OptionsFolder + OptionsFileName);
            if (!File.Exists(OptionsPath))
            {
                return;
            }

            FileStream FS = new FileStream(OptionsPath, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            EffectsVolumeStep = BR.ReadInt32();
            MusicVolumeStep = BR.ReadInt32();
            ControlSetIndex = BR.ReadInt32();
            IsPitchReversed = BR.ReadBoolean();
            IsVibrationOn = BR.ReadBoolean();
            IsMiniMapOn = BR.ReadBoolean();
            IsAlertsOn = BR.ReadBoolean();
            SpeedUnit = (SpeedUnits)BR.ReadByte();
            OpponentLabel = (OpponentLabels)BR.ReadByte();
            CameraPosition = (CameraPositions)BR.ReadByte();

            BR.Close();
            FS.Close();
        }

        public void SaveOptions()
        {
            Directory.CreateDirectory(ContentPaths.GetUserPath(OptionsFolder));
            FileStream FS = new FileStream(ContentPaths.GetUserPath(OptionsFolder + OptionsFileName), FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            BW.Write(EffectsVolumeStep);
            BW.Write(MusicVolumeStep);
            BW.Write(ControlSetIndex);
            BW.Write(IsPitchReversed);
            BW.Write(IsVibrationOn);
            BW.Write(IsMiniMapOn);
            BW.Write(IsAlertsOn);
            BW.Write((byte)SpeedUnit);
            BW.Write((byte)OpponentLabel);
            BW.Write((byte)CameraPosition);

            BW.Close();
            FS.Close();
        }

        /// <summary>
        /// Takes every option of the source, as a new profile's defaults replace the options when the profile is reset.
        /// </summary>
        public void CopyOptions(RacingOptions SourceOptions)
        {
            EffectsVolumeStep = SourceOptions.EffectsVolumeStep;
            MusicVolumeStep = SourceOptions.MusicVolumeStep;
            ControlSetIndex = SourceOptions.ControlSetIndex;
            IsPitchReversed = SourceOptions.IsPitchReversed;
            IsVibrationOn = SourceOptions.IsVibrationOn;
            IsMiniMapOn = SourceOptions.IsMiniMapOn;
            IsAlertsOn = SourceOptions.IsAlertsOn;
            SpeedUnit = SourceOptions.SpeedUnit;
            OpponentLabel = SourceOptions.OpponentLabel;
            CameraPosition = SourceOptions.CameraPosition;
        }

        public float GetEffectsVolume()
        {
            return EffectsVolumeStep * VolumePerStep;
        }

        public float GetMusicVolume()
        {
            return MusicVolumeStep * VolumePerStep;
        }
    }
}
