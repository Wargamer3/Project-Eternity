using System;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Grapple, with a free hand or with a weapon that has the trait for it.
    public sealed class GrappleManeuver : EncounterManeuver
    {
        private readonly string WeaponTraitPath;
        private readonly EncounterGrappleEffect.SuccessDamageModes SuccessDamageMode;

        public GrappleManeuver(string WeaponTraitPath, EncounterGrappleEffect.SuccessDamageModes SuccessDamageMode)
            : base(true, false, false, false, ManeuverNames.Grapple)
        {
            this.WeaponTraitPath = WeaponTraitPath;
            this.SuccessDamageMode = SuccessDamageMode;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return !Character.Combat.IsRestrained();
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            if (!AthleticsManeuverRules.IsWithinSizeLimit(Character, Target))
            {
                return false;
            }
            if (Target.Combat.IsHeldBy(Character) || GetGrappleWeapon(Character, Target) != null)
            {
                return true;
            }
            return AthleticsManeuverRules.HasManeuverHand(Fight, Character) && CombatFrame.Distance(Character, Target) <= OverworldEncounter.GetMeleeReachUnits(Character, Target, null);
        }

        public override int GetAIWeakening(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            Weapon GripWeapon = GetGrappleWeapon(Character, Target);
            if (Target.Combat.StaysHeldAfterTurnOf(Character) || (GripWeapon == null && !AthleticsManeuverRules.HasHandForAI(Character)))
            {
                return 0;
            }

            int SuccessDamage = 0;
            if (SuccessDamageMode != EncounterGrappleEffect.SuccessDamageModes.None)
            {
                SuccessDamage = Math.Max(0, Character.STR);
            }

            AIDegreeOdds Odds = AthleticsManeuverRules.GetAIGrappleOdds(Character, Target, GripWeapon);
            ManeuverHarm GrabHarm = new ManeuverHarm("Grabbed", SuccessDamage);
            int Weakening = ManeuverWeakeningAI.GetAIWeakening(Fight, Character, Target, Odds, GrabHarm, new ManeuverHarm("Restrained", SuccessDamage));
            return Weakening + Character.Combat.GetAICheckWorth(RollNames.Grapple, Odds);
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            Weapon GripWeapon = GetGrappleWeapon(Character, Target);
            int Penalty = AthleticsManeuverRules.GetMultipleAttackPenalty(Character, GripWeapon);
            StrikeDegree Degree = AthleticsManeuverRules.Grapple(Character, Target, GripWeapon, Natural, Penalty);
            Character.Combat.CountAttack(Target);
            if ((Degree == StrikeDegree.CriticalSuccess || Degree == StrikeDegree.Success) && SuccessDamageMode != EncounterGrappleEffect.SuccessDamageModes.None)
            {
                LifeSimCombatOperations.ApplyDamage(Target, "Bludgeoning", Math.Max(0, Character.STR), SuccessDamageMode == EncounterGrappleEffect.SuccessDamageModes.Nonlethal);
            }
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Grapple").AddText(" on ").AddCombatant(Target).AddText(": ").AddDegree(Degree).AddText("."));
            AthleticsManeuverRules.OfferGrapple(Fight, Character, Target, GripWeapon, Degree);
        }

        private Weapon GetGrappleWeapon(PlayerCharacter Character, PlayerCharacter Target)
        {
            foreach (Weapon GrapplingAttack in AthleticsManeuverRules.GetManeuverWeapons(Character))
            {
                if (CanGrappleUsing(Character, Target, GrapplingAttack))
                {
                    return GrapplingAttack;
                }
            }

            return null;
        }

        private bool CanGrappleUsing(PlayerCharacter Character, PlayerCharacter Target, Weapon GrapplingAttack)
        {
            if (GrapplingAttack.WeaponType != Weapon.WeaponTypes.Melee || !GrapplingAttack.HasTraitAsset(WeaponTraitPath)
                || CombatFrame.Distance(Character, Target) > OverworldEncounter.GetMeleeReachUnits(Character, Target, GrapplingAttack))
            {
                return false;
            }
            GrapplingAttack.EnsureTraits();
            return true;
        }
    }
}
