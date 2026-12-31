using System;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Options screen's twelve settings (CSaveData::config, minimap_status and menu_cursor.reset_pos), in the screen's row order, then the six
    /// additions of the fan patch Dark Cloud Enhanced, then six of Bright Sky's own, each of which can be turned off to play the game as it was. They are kept in
    /// Options.txt beside the save files. Each value is the column chosen on its row: 0 is ON, NORMAL or STEREO, 1 OFF, SPEEDY or MONO; the
    /// map density is "1", "2", "3" or OFF (0 to 3). All start at 0 but the map density, at "2", and those that change the game's balance or its look too much, OFF.
    /// </summary>
    public class BrightSkyOptions
    {
        public enum Rows { SaveCursorPosition, Vibration, MessageSpeed, Sound, ClockDisplay, TimeProgress, MapDensity, EnemyDamage, PlayerDamage,
            EnemyLife, Names, FarsideSoftFocus, ElementChange, Champions, WeaponPowers, VillagerQuests, DailyGoods, TownAllies,
            DistantMonsters, LightHalos, LastingWeapons, StrongMonsters, NewGamePlus, AutoSave }

        public const int RowCount = 24;

        /// <summary>
        /// The first of the patch's rows.
        /// </summary>
        public const int FirstAddedRow = (int)Rows.ElementChange;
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
        /// InitOptionFlag: every row at 0, the map density at "2". The blur of a town's far side starts OFF, where the game has it ON: a larger picture only
        /// shows it as dirty. Scenes keep theirs whatever it is.
        /// </summary>
        public static void SetDefaults(int[] ArrayValue)
        {
            for (int R = 0; R < ArrayValue.Length; ++R)
            {
                ArrayValue[R] = 0;
            }

            ArrayValue[(int)Rows.MapDensity] = DefaultMapDensity;
            ArrayValue[(int)Rows.FarsideSoftFocus] = 1;
            ArrayValue[(int)Rows.LastingWeapons] = 1;
            ArrayValue[(int)Rows.StrongMonsters] = 1;
            ArrayValue[(int)Rows.NewGamePlus] = 1;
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
                if (ArrayText.Length > (int)Rows.FarsideSoftFocus && ArrayText.Length <= (int)Rows.ElementChange)
                {
                    // Kept when the blur's row did nothing yet: it was never chosen.
                    ArrayText[(int)Rows.FarsideSoftFocus] = ArrayValue[(int)Rows.FarsideSoftFocus].ToString();
                }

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
