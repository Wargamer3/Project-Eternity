using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How far a creature reaches with its melee attacks, for what is made within its melee reach without being a Strike, as a spike of force.
    public static class MeleeReach
    {
        // The longest reach of its unarmed attack, the melee weapon it holds and the attacks of its stance or its battle form.
        public static float GetFeet(PlayerCharacter Attacker)
        {
            float ReachFeet = 5f;
            foreach (Weapon FormWeapon in Attacker.BattleForm.GetWeapons())
            {
                ReachFeet = Math.Max(ReachFeet, GetWeaponFeet(FormWeapon));
            }

            if (!Attacker.BattleForm.HasForm())
            {
                ReachFeet = Math.Max(ReachFeet, GetWeaponFeet(Attacker.Combat.CurrentWeapon()));
                foreach (Weapon StanceWeapon in Attacker.Combat.GetStanceWeapons())
                {
                    ReachFeet = Math.Max(ReachFeet, GetWeaponFeet(StanceWeapon));
                }
            }

            return ReachFeet + Attacker.Combat.ReachBonusFeet;
        }

        private static float GetWeaponFeet(Weapon Attack)
        {
            if (Attack == null || Attack.WeaponType != Weapon.WeaponTypes.Melee)
            {
                return 0f;
            }

            return Attack.FarRange / PracticeMath.FeetToMeters;
        }
    }
}
