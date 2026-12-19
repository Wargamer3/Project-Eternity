using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The settings of every weapon type, one section per type named after it, shared by every map. The start ammo is the race mode's.
    /// </summary>
    public class RacingWeaponSettings
    {
        private const string WeaponsIniPath = "Content/Racing/Racing Weapons.ini";

        private readonly Dictionary<RacingWeapon.WeaponTypes, WeaponSettings> DicSettingsByWeaponType;
        /// <summary>
        /// The spear and rope settings, from the cable's section.
        /// </summary>
        public readonly CableSettings Cable;
        /// <summary>
        /// The full retract and conversion settings, from the vampire cable's section.
        /// </summary>
        public readonly VampireCableSettings VampireCable;
        /// <summary>
        /// The blast settings, from the air blast's section.
        /// </summary>
        public readonly AirBlastSettings AirBlast;
        /// <summary>
        /// The cannon ball settings, from the cannon ball's section. The air blast's forward fire uses them too.
        /// </summary>
        public readonly CannonBallSettings CannonBall;
        /// <summary>
        /// The rocket and boost rocket settings, from the rockets' section. The big rockets use them too.
        /// </summary>
        public readonly RocketSettings Rocket;
        /// <summary>
        /// The magnet settings, from the magnet's section. The big magnet uses them too.
        /// </summary>
        public readonly MagnetSettings Magnet;
        /// <summary>
        /// The cluster bomb settings, from the cluster's section. The big cluster uses them too.
        /// </summary>
        public readonly ClusterBombSettings ClusterBomb;
        /// <summary>
        /// The smoke bomb settings, from the smoke screen's section.
        /// </summary>
        public readonly SmokeScreenSettings SmokeScreen;
        /// <summary>
        /// The EMP blast settings, from the EMP's section.
        /// </summary>
        public readonly EMPSettings EMP;
        /// <summary>
        /// The time lapse settings, from the time lapse's section.
        /// </summary>
        public readonly TimeLapseSettings TimeLapse;
        /// <summary>
        /// The force shield settings, from the barrier's section.
        /// </summary>
        public readonly BarrierSettings Barrier;

        public RacingWeaponSettings(RacingMap.RaceModes RaceMode)
        {
            DicSettingsByWeaponType = new Dictionary<RacingWeapon.WeaponTypes, WeaponSettings>();

            IniFile WeaponsIni = IniFile.ReadFromFile(WeaponsIniPath);
            Cable = new CableSettings(WeaponsIni.ReadHeader(RacingWeapon.WeaponTypes.Cable.ToString()));
            VampireCable = new VampireCableSettings(WeaponsIni.ReadHeader(RacingWeapon.WeaponTypes.CableVampire.ToString()));
            AirBlast = new AirBlastSettings(WeaponsIni.ReadHeader(RacingWeapon.WeaponTypes.AirBlast.ToString()));
            CannonBall = new CannonBallSettings(WeaponsIni.ReadHeader(RacingWeapon.WeaponTypes.CannonBall.ToString()));
            Rocket = new RocketSettings(WeaponsIni.ReadHeader(RacingWeapon.WeaponTypes.Rockets.ToString()));
            Magnet = new MagnetSettings(WeaponsIni.ReadHeader(RacingWeapon.WeaponTypes.Magnet.ToString()));
            ClusterBomb = new ClusterBombSettings(WeaponsIni.ReadHeader(RacingWeapon.WeaponTypes.Cluster.ToString()));
            SmokeScreen = new SmokeScreenSettings(WeaponsIni.ReadHeader(RacingWeapon.WeaponTypes.SmokeScreen.ToString()));
            EMP = new EMPSettings(WeaponsIni.ReadHeader(RacingWeapon.WeaponTypes.EMP.ToString()));
            TimeLapse = new TimeLapseSettings(WeaponsIni.ReadHeader(RacingWeapon.WeaponTypes.TimeLapse.ToString()));
            Barrier = new BarrierSettings(WeaponsIni.ReadHeader(RacingWeapon.WeaponTypes.Barrier.ToString()));

            foreach (string WeaponName in WeaponsIni.ReadAllKeys())
            {
                RacingWeapon.WeaponTypes WeaponType = Enum.Parse<RacingWeapon.WeaponTypes>(WeaponName);
                DicSettingsByWeaponType.Add(WeaponType, new WeaponSettings(WeaponsIni.ReadHeader(WeaponName), RaceMode));
            }
        }

        public WeaponSettings GetSettings(RacingWeapon.WeaponTypes WeaponType)
        {
            return DicSettingsByWeaponType[WeaponType];
        }

        /// <summary>
        /// The settings of every weapon type of the ini.
        /// </summary>
        public List<WeaponSettings> GetListSettings()
        {
            return new List<WeaponSettings>(DicSettingsByWeaponType.Values);
        }
    }
}
