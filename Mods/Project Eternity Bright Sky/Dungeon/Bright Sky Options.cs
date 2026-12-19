using System;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Options screen's twelve settings (CSaveData::config, minimap_status and menu_cursor.reset_pos), in the screen's row order, kept in
    /// Options.txt beside the save files. Each value is the column chosen on its row: 0 is ON, NORMAL or STEREO, 1 OFF, SPEEDY or MONO; the
    /// map density is "1", "2", "3" or OFF (0 to 3). All start at 0 but the map density, at "2".
    /// </summary>
    public class BrightSkyOptions
    {
        public enum Rows { SaveCursorPosition, Vibration, MessageSpeed, Sound, ClockDisplay, TimeProgress, MapDensity, EnemyDamage, PlayerDamage,
            EnemyLife, Names, FarsideSoftFocus }

        public const int RowCount = 12;
        public const int DefaultMapDensity = 1;
        public const int MapHidden = 3;
        private const string FileName = "Options.txt";

        /// <summary>
        /// text_rate: letters a frame, NORMAL and SPEEDY.
        /// </summary>
        public const float NormalTextRate = 0.3f;
        public const float SpeedyTextRate = 0.6f;

        public readonly int[] ArrayValue;

        public BrightSkyOptions()
        {
            ArrayValue = new int[RowCount];
            SetDefaults(ArrayValue);
        }

        /// <summary>
        /// InitOptionFlag: every row at 0, the map density at "2".
        /// </summary>
        public static void SetDefaults(int[] ArrayValue)
        {
            for (int R = 0; R < ArrayValue.Length; ++R)
            {
                ArrayValue[R] = 0;
            }

            ArrayValue[(int)Rows.MapDensity] = DefaultMapDensity;
        }

        public int Get(Rows Row)
        {
            return ArrayValue[(int)Row];
        }

        public bool IsOn(Rows Row)
        {
            return ArrayValue[(int)Row] == 0;
        }

        /// <summary>
        /// The event windows' letters a frame (MESSAGE DSPLY SPEED).
        /// </summary>
        public float TextRate
        {
            get
            {
                if (IsOn(Rows.MessageSpeed))
                {
                    return NormalTextRate;
                }

                return SpeedyTextRate;
            }
        }

        /// <summary>
        /// TIME PROGRES: the town's time step is halved on NORMAL.
        /// </summary>
        public float TownTimeFactor
        {
            get
            {
                if (IsOn(Rows.TimeProgress))
                {
                    return 0.5f;
                }

                return 1f;
            }
        }

        public static string GetFilePath()
        {
            return Path.Combine(BrightSkySaveFile.GetFolder(), FileName);
        }

        /// <summary>
        /// The settings kept, or the defaults when there are none or they cannot be read.
        /// </summary>
        public void Load()
        {
            SetDefaults(ArrayValue);
            string FilePath = GetFilePath();
            if (!File.Exists(FilePath))
            {
                return;
            }

            try
            {
                string[] ArrayText = File.ReadAllText(FilePath).Split(',');
                for (int R = 0; R < RowCount && R < ArrayText.Length; ++R)
                {
                    int Value;
                    if (int.TryParse(ArrayText[R].Trim(), out Value) && Value >= 0 && Value <= GetMaximum(R))
                    {
                        ArrayValue[R] = Value;
                    }
                }
            }
            catch (IOException)
            {
                SetDefaults(ArrayValue);
            }
        }

        public bool Save()
        {
            try
            {
                Directory.CreateDirectory(BrightSkySaveFile.GetFolder());
                string[] ArrayText = new string[RowCount];
                for (int R = 0; R < RowCount; ++R)
                {
                    ArrayText[R] = ArrayValue[R].ToString();
                }

                File.WriteAllText(GetFilePath(), string.Join(",", ArrayText));
                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>
        /// The last column of a row: 3 for the map density, else 1.
        /// </summary>
        public static int GetMaximum(int Row)
        {
            if (Row == (int)Rows.MapDensity)
            {
                return MapHidden;
            }

            return 1;
        }
    }
}
