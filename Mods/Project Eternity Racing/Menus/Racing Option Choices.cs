using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The values each option's choice box shows, the original's FIMenuList lists for the options (99_Options_Toggle, _Speed, _Camera, _Opponents,
    /// _SoundVolume and _YAxis), and how a box's value reads and writes the player's options. The pitch control lists Reverse before Normal.
    /// </summary>
    public static class RacingOptionChoices
    {
        public enum Settings { MiniMap, Alerts, Speedometer, Camera, OpponentLabels, MusicVolume, EffectsVolume, PitchControl, Vibration }

        public static List<string> GetListValue(Settings Setting)
        {
            List<string> ListValue = new List<string>();
            switch (Setting)
            {
                case Settings.Speedometer:
                    ListValue.Add("KPH");
                    ListValue.Add("MPH");
                    return ListValue;

                case Settings.Camera:
                    ListValue.Add("Trailing");
                    ListValue.Add("Near");
                    ListValue.Add("Hood");
                    return ListValue;

                case Settings.OpponentLabels:
                    ListValue.Add("Off");
                    ListValue.Add("Ranks");
                    ListValue.Add("All");
                    return ListValue;

                case Settings.MusicVolume:
                case Settings.EffectsVolume:
                    ListValue.Add("Off");
                    for (int V = 1; V < RacingOptions.MaxVolumeStep; ++V)
                    {
                        ListValue.Add(V.ToString());
                    }

                    ListValue.Add("Max");
                    return ListValue;

                case Settings.PitchControl:
                    ListValue.Add("Reverse");
                    ListValue.Add("Normal");
                    return ListValue;

                default:
                    ListValue.Add("Off");
                    ListValue.Add("On");
                    return ListValue;
            }
        }

        public static int GetValueIndex(RacingOptions Options, Settings Setting)
        {
            switch (Setting)
            {
                case Settings.MiniMap:
                    return GetSwitchIndex(Options.IsMiniMapOn);

                case Settings.Alerts:
                    return GetSwitchIndex(Options.IsAlertsOn);

                case Settings.Speedometer:
                    return (int)Options.SpeedUnit;

                case Settings.Camera:
                    return (int)Options.CameraPosition;

                case Settings.OpponentLabels:
                    return (int)Options.OpponentLabel;

                case Settings.MusicVolume:
                    return Options.MusicVolumeStep;

                case Settings.EffectsVolume:
                    return Options.EffectsVolumeStep;

                case Settings.PitchControl:
                    return GetSwitchIndex(!Options.IsPitchReversed);

                default:
                    return GetSwitchIndex(Options.IsVibrationOn);
            }
        }

        public static void SetValueIndex(RacingOptions Options, Settings Setting, int ValueIndex)
        {
            switch (Setting)
            {
                case Settings.MiniMap:
                    Options.IsMiniMapOn = ValueIndex == 1;
                    break;

                case Settings.Alerts:
                    Options.IsAlertsOn = ValueIndex == 1;
                    break;

                case Settings.Speedometer:
                    Options.SpeedUnit = (RacingOptions.SpeedUnits)ValueIndex;
                    break;

                case Settings.Camera:
                    Options.CameraPosition = (RacingOptions.CameraPositions)ValueIndex;
                    break;

                case Settings.OpponentLabels:
                    Options.OpponentLabel = (RacingOptions.OpponentLabels)ValueIndex;
                    break;

                case Settings.MusicVolume:
                    Options.MusicVolumeStep = ValueIndex;
                    break;

                case Settings.EffectsVolume:
                    Options.EffectsVolumeStep = ValueIndex;
                    break;

                case Settings.PitchControl:
                    Options.IsPitchReversed = ValueIndex == 0;
                    break;

                case Settings.Vibration:
                    Options.IsVibrationOn = ValueIndex == 1;
                    break;
            }
        }

        public static bool IsVolume(Settings Setting)
        {
            return Setting == Settings.MusicVolume || Setting == Settings.EffectsVolume;
        }

        private static int GetSwitchIndex(bool IsOn)
        {
            if (IsOn)
            {
                return 1;
            }

            return 0;
        }
    }
}
