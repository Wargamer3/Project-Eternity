using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One weapon another can be built up into (EnableBuildUpModel): it is open once the weapon, with what is set in it, reaches every value
    /// the target starts with. Mardan Eins and Mardan Twei ask for Mardan Garayan caught instead.
    /// </summary>
    public class WeaponBuildUp
    {
        private const string MardanEinsPath = "Toan/Mardan Eins";
        private const string MardanTweiPath = "Toan/Mardan Twei";
        private const int MardanEinsGarayanCount = 5;
        private const int MardanTweiGarayanCount = 15;

        public readonly Weapon Target;
        public readonly bool IsOpen;

        public WeaponBuildUp(OwnedWeapon BuiltWeapon, Weapon Target, int GarayanCount)
        {
            this.Target = Target;

            int NeededGarayanCount = GetNeededGarayanCount(BuiltWeapon.Definition);
            if (NeededGarayanCount > 0)
            {
                IsOpen = GarayanCount >= NeededGarayanCount;
            }
            else
            {
                IsOpen = ReachesTarget(BuiltWeapon, Target);
            }
        }

        /// <summary>
        /// The weapons the weapon's file names, in their order. A broken weapon has none; a missing file is left out.
        /// </summary>
        public static List<WeaponBuildUp> GetBuildUps(OwnedWeapon BuiltWeapon, int GarayanCount)
        {
            List<WeaponBuildUp> ListBuildUp = new List<WeaponBuildUp>();
            if (BuiltWeapon.IsBroken)
            {
                return ListBuildUp;
            }

            foreach (string TargetPath in BuiltWeapon.Definition.ListBuildUpWeaponPath)
            {
                if (File.Exists(Weapon.ContentPath + TargetPath + Weapon.FileExtension))
                {
                    ListBuildUp.Add(new WeaponBuildUp(BuiltWeapon, new Weapon(TargetPath), GarayanCount));
                }
            }

            return ListBuildUp;
        }

        /// <summary>
        /// The Mardan Garayan a weapon asks for before it is built up; 0 for the weapons that ask for values.
        /// </summary>
        public static int GetNeededGarayanCount(Weapon Definition)
        {
            switch (Definition.RelativePath)
            {
                case MardanEinsPath:
                    return MardanEinsGarayanCount;

                case MardanTweiPath:
                    return MardanTweiGarayanCount;

                default:
                    return 0;
            }
        }

        /// <summary>
        /// Attack, magic, the elements and the anti-monster values have to reach the target's. Endurance, speed and WHP don't count: the
        /// built up weapon keeps the better of the two.
        /// </summary>
        public static bool ReachesTarget(OwnedWeapon BuiltWeapon, Weapon Target)
        {
            if (BuiltWeapon.GetTotalAttack() < Target.Attack || BuiltWeapon.GetTotalMagic() < Target.Magic)
            {
                return false;
            }

            for (int A = 0; A < WeaponAttributes.AttributeCount; ++A)
            {
                if (BuiltWeapon.GetTotalAttribute(A) < Target.Attributes.GetValue(A))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// The sound of the build up: another one for a last weapon, which builds up into nothing more.
        /// </summary>
        public static int GetSpecialSound(Weapon Target)
        {
            if (Target.ListBuildUpWeaponPath.Count == 0)
            {
                return DungeonSoundNumbers.LastWeaponBuildUpSpecial;
            }

            return DungeonSoundNumbers.WeaponBuildUpSpecial;
        }
    }
}
