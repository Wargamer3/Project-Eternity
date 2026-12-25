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
                ReachFeet = Math.Max(ReachFeet, Math.Max(Attack.FarRange / PracticeMath.FeetToMeters, Attacker.ActiveSpells.GetMinimumReachFeet()));
            }

            return ReachFeet + Attacker.ActiveSpells.GetReachBonusFeet(Attack) + Attacker.Combat.GetWeaponReachFeet(Attack);
        }

        // The melee attack of a basic Strike when it reaches the target, or its ranged weapon when the reactor can react with one this close; otherwise the first of its
        // unarmed attacks that reaches it. Null for none.
        public static Weapon GetReactionWeapon(PlayerCharacter Reactor, PlayerCharacter Target)
        {
            return GetReactionWeapon(Reactor, Target, 0, Reactor.Combat.RangedReactionFeet);
        }

        // ReachBonusFeet: how much farther than usual the reaction reaches with a melee weapon it holds. RangedReactionFeet: how close the target must be for its ranged
        // weapon, 0 when it can't react with one.
        public static Weapon GetReactionWeapon(PlayerCharacter Reactor, PlayerCharacter Target, int ReachBonusFeet, int RangedReactionFeet)
        {
            OverworldEncounter Encounter = Reactor.Combat.CombatEncounter;
            Weapon Attack = OverworldEncounter.GetEncounterStrikeWeapon(Reactor);
            if (Attack != null && Attack.WeaponType == Weapon.WeaponTypes.Melee && Encounter.IsStrikeTarget(Reactor, Target, Attack))
            {
                return Attack;
            }

            if (Attack != null && Attack.WeaponType == Weapon.WeaponTypes.Range && RangedReactionFeet > 0 && Attack.Load.IsReady()
                && OverworldEncounter.IsWithinRange(Reactor, Target, RangedReactionFeet) && Encounter.IsStrikeTarget(Reactor, Target, Attack))
            {
                return Attack;
            }

            foreach (Weapon UnarmedAttack in Reactor.UnarmedAttacks.GetReactionWeapons())
            {
                if (Encounter.IsStrikeTarget(Reactor, Target, UnarmedAttack))
                {
                    return UnarmedAttack;
                }
            }

            if (ReachBonusFeet > 0 && Reactor.Combat.IsHoldingWeapon(Attack) && Attack.WeaponType == Weapon.WeaponTypes.Melee
                && Encounter.IsStrikeTargetWithin(Reactor, Target, Attack, false, OverworldEncounter.GetReachUnits(Reactor, Target, GetFeet(Reactor, Attack) + ReachBonusFeet)))
            {
                return Attack;
            }

            return null;
        }
    }
}
