using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How far a creature reaches with its melee attacks or its bare hands, with what its spells add.
    public static class MeleeReach
    {
        // The longest reach of its bare hands, the melee weapon it holds, the attacks of its stance or its battle form, and its other unarmed attacks, for what is made
        // within its melee reach without being a Strike, as a spike of force.
        public static float GetFeet(PlayerCharacter Attacker)
        {
            float ReachFeet = GetFeet(Attacker, null);
            foreach (Weapon FormWeapon in Attacker.BattleForm.GetWeapons())
            {
                ReachFeet = Math.Max(ReachFeet, GetFeet(Attacker, FormWeapon));
            }

            if (!Attacker.BattleForm.HasForm())
            {
                ReachFeet = Math.Max(ReachFeet, GetFeet(Attacker, Attacker.Combat.CurrentWeapon()));
                foreach (Weapon StanceWeapon in Attacker.Combat.GetStanceWeapons())
                {
                    ReachFeet = Math.Max(ReachFeet, GetFeet(Attacker, StanceWeapon));
                }

                foreach (Weapon UnarmedAttack in Attacker.UnarmedAttacks.GetWeapons())
                {
                    ReachFeet = Math.Max(ReachFeet, GetFeet(Attacker, UnarmedAttack));
                }
            }

            return ReachFeet;
        }

        // How far it reaches with the melee attack, or with its bare hands for a null one, as for a Grapple or a spell that touches.
        public static float GetFeet(PlayerCharacter Attacker, Weapon Attack)
        {
            float ReachFeet = 5f;
            if (Attack != null && Attack.WeaponType == Weapon.WeaponTypes.Melee)
            {
                ReachFeet = Math.Max(ReachFeet, Attack.FarRange / PracticeMath.FeetToMeters);
            }

            return ReachFeet + Attacker.ActiveSpells.GetReachBonusFeet(Attack);
        }
    }
}
