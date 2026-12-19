using System.Globalization;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The settings of one weapon type, read from its section of the racing weapons ini.
    /// The firing rates are shots per second: the maximum rate gives the minimum fire delay and the auto rate the delay after each shot.
    /// An intense weapon is given less often until the race has run for the track's weapon distribution time.
    /// The original weapons have a start ammo for each game type; only the magnet race's differs from the race's, and only for the magnet.
    /// The HUD icon is the weapon class's m_IconUV: the left, top, width and height of its icon in the weapon icons picture, in shares of the picture.
    /// </summary>
    public class WeaponSettings
    {
        public readonly float MinFireDelay;
        public readonly float AutoFireDelay;
        /// <summary>
        /// The ammo the weapon is given with, in the race mode the settings were read for.
        /// </summary>
        public readonly int StartAmmo;
        public readonly bool IsIntense;
        public readonly Vector4 HudIconCoordinates;
        /// <summary>
        /// Cues of Content/Racing/Sounds, named by their path without extension, each shot plays: alternate fire plays AltFireSound when it has one.
        /// The shooter's player hears it from their own ship, the others where it was fired. Empty plays nothing.
        /// </summary>
        public readonly string FireSound;
        public readonly string AltFireSound;

        public WeaponSettings(Dictionary<string, string> DicValueByField, RacingMap.RaceModes RaceMode)
        {
            MinFireDelay = 1f / float.Parse(DicValueByField["MaxFiringRate"], CultureInfo.InvariantCulture);
            AutoFireDelay = 1f / float.Parse(DicValueByField["AutoFiringRate"], CultureInfo.InvariantCulture);
            StartAmmo = int.Parse(DicValueByField[GetStartAmmoField(RaceMode)], CultureInfo.InvariantCulture);
            IsIntense = bool.Parse(DicValueByField["IsIntense"]);
            HudIconCoordinates = new Vector4(ReadSingle(DicValueByField, "HudIconU"), ReadSingle(DicValueByField, "HudIconV"), ReadSingle(DicValueByField, "HudIconWidth"), ReadSingle(DicValueByField, "HudIconHeight"));
            FireSound = DicValueByField["FireSound"];
            AltFireSound = DicValueByField["AltFireSound"];
        }

        public string GetFireSound(bool IsAltFire)
        {
            if (IsAltFire && AltFireSound.Length > 0)
            {
                return AltFireSound;
            }

            return FireSound;
        }

        private static float ReadSingle(Dictionary<string, string> DicValueByField, string FieldName)
        {
            return float.Parse(DicValueByField[FieldName], CultureInfo.InvariantCulture);
        }

        private static string GetStartAmmoField(RacingMap.RaceModes RaceMode)
        {
            if (RaceMode == RacingMap.RaceModes.Magnet)
            {
                return "MagnetStartAmmo";
            }

            return "RaceStartAmmo";
        }
    }
}
