using System.Globalization;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The race's own sounds, read from the racing sounds ini and shared by every map: each is a cue of Content/Racing/Sounds named by its path without extension,
    /// and an empty name plays nothing. The Race section holds what a player hears during the race and the world volume's fades,
    /// the Results section the sting and music each finish plays on the results, and the Pause section the pause menu's sounds.
    /// </summary>
    public class RaceSoundSettings
    {
        private const string SoundsIniPath = "Content/Racing/Racing Sounds.ini";

        /// <summary>
        /// Played to a player as they pass a checkpoint, the lap line, or the lap line that starts their last lap. The first gate ahead of the start plays nothing.
        /// </summary>
        public readonly string CheckpointSound;
        public readonly string LapSound;
        public readonly string LastLapSound;
        /// <summary>
        /// Played to a player as a weapon depot gives them a weapon.
        /// </summary>
        public readonly string WeaponGateSound;
        /// <summary>
        /// Played to the players as the countdown shows each number, then as the race starts.
        /// </summary>
        public readonly string CountdownTickSound;
        public readonly string CountdownStartSound;
        /// <summary>
        /// Played where a track mine explodes.
        /// </summary>
        public readonly string TrackMineExplosionSound;
        /// <summary>
        /// Loop a player hears while they trail in a knockout race, started at each low of the warning's pulse and stopped at each high.
        /// </summary>
        public readonly string KnockoutWarningSound;
        /// <summary>
        /// Played to the players as ships are knocked out: the first when a player's ship is among them, the other otherwise.
        /// </summary>
        public readonly string KnockoutEliminatedPlayerSound;
        public readonly string KnockoutEliminatedOtherSound;
        /// <summary>
        /// Played to a player as their ship explodes.
        /// </summary>
        public readonly string ExplodedSound;
        /// <summary>
        /// The world's effects and music fade in over these times from the start of the map. Once every player has finished,
        /// the effects fade out over EffectsFadeOutTime and the scenery's music over MusicFadeOutTime.
        /// </summary>
        public readonly float EffectsFadeInTime;
        public readonly float MusicFadeInTime;
        public readonly float EffectsFadeOutTime;
        public readonly float MusicFadeOutTime;
        /// <summary>
        /// Seconds after the results show before their sounds play.
        /// </summary>
        public readonly float ResultsSoundDelay;
        /// <summary>
        /// The sting and music of a finish in first, second or third place, of any other finish, and of a player knocked out.
        /// </summary>
        public readonly string FirstPlaceSound;
        public readonly string FirstPlaceMusic;
        public readonly string SecondPlaceSound;
        public readonly string SecondPlaceMusic;
        public readonly string ThirdPlaceSound;
        public readonly string ThirdPlaceMusic;
        public readonly string FinishSound;
        public readonly string FinishMusic;
        public readonly string EliminatedSound;
        public readonly string EliminatedMusic;
        /// <summary>
        /// Played to the player as the pause menu opens and closes, as its selection moves up or down, and as a choice is confirmed, the interface's
        /// Popup_Open, Popup_Close, Popup_Selection_Up and Down, and Clicked sounds of the original's skin. They play while the race's other sounds are paused.
        /// </summary>
        public readonly string PauseSound;
        public readonly string UnpauseSound;
        public readonly string SelectionUpSound;
        public readonly string SelectionDownSound;
        public readonly string ConfirmSound;
        /// <summary>
        /// Played to the player who forfeits the race from the pause menu, as their ship explodes.
        /// </summary>
        public readonly string ForfeitSound;

        public RaceSoundSettings()
        {
            IniFile SoundsIni = IniFile.ReadFromFile(SoundsIniPath);
            Dictionary<string, string> DicRaceValueByField = SoundsIni.ReadHeader("Race");
            CheckpointSound = DicRaceValueByField["CheckpointSound"];
            LapSound = DicRaceValueByField["LapSound"];
            LastLapSound = DicRaceValueByField["LastLapSound"];
            WeaponGateSound = DicRaceValueByField["WeaponGateSound"];
            CountdownTickSound = DicRaceValueByField["CountdownTickSound"];
            CountdownStartSound = DicRaceValueByField["CountdownStartSound"];
            TrackMineExplosionSound = DicRaceValueByField["TrackMineExplosionSound"];
            KnockoutWarningSound = DicRaceValueByField["KnockoutWarningSound"];
            KnockoutEliminatedPlayerSound = DicRaceValueByField["KnockoutEliminatedPlayerSound"];
            KnockoutEliminatedOtherSound = DicRaceValueByField["KnockoutEliminatedOtherSound"];
            ExplodedSound = DicRaceValueByField["ExplodedSound"];
            EffectsFadeInTime = ReadFloat(DicRaceValueByField, "EffectsFadeInTime");
            MusicFadeInTime = ReadFloat(DicRaceValueByField, "MusicFadeInTime");
            EffectsFadeOutTime = ReadFloat(DicRaceValueByField, "EffectsFadeOutTime");
            MusicFadeOutTime = ReadFloat(DicRaceValueByField, "MusicFadeOutTime");

            Dictionary<string, string> DicResultsValueByField = SoundsIni.ReadHeader("Results");
            ResultsSoundDelay = ReadFloat(DicResultsValueByField, "ResultsSoundDelay");
            FirstPlaceSound = DicResultsValueByField["FirstPlaceSound"];
            FirstPlaceMusic = DicResultsValueByField["FirstPlaceMusic"];
            SecondPlaceSound = DicResultsValueByField["SecondPlaceSound"];
            SecondPlaceMusic = DicResultsValueByField["SecondPlaceMusic"];
            ThirdPlaceSound = DicResultsValueByField["ThirdPlaceSound"];
            ThirdPlaceMusic = DicResultsValueByField["ThirdPlaceMusic"];
            FinishSound = DicResultsValueByField["FinishSound"];
            FinishMusic = DicResultsValueByField["FinishMusic"];
            EliminatedSound = DicResultsValueByField["EliminatedSound"];
            EliminatedMusic = DicResultsValueByField["EliminatedMusic"];

            Dictionary<string, string> DicPauseValueByField = SoundsIni.ReadHeader("Pause");
            PauseSound = DicPauseValueByField["PauseSound"];
            UnpauseSound = DicPauseValueByField["UnpauseSound"];
            SelectionUpSound = DicPauseValueByField["SelectionUpSound"];
            SelectionDownSound = DicPauseValueByField["SelectionDownSound"];
            ConfirmSound = DicPauseValueByField["ConfirmSound"];
            ForfeitSound = DicPauseValueByField["ForfeitSound"];
        }

        private static float ReadFloat(Dictionary<string, string> DicValueByField, string FieldName)
        {
            return float.Parse(DicValueByField[FieldName], CultureInfo.InvariantCulture);
        }
    }
}
