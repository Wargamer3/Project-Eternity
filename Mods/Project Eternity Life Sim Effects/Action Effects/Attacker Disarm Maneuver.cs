using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Disarm of a creature that just struck, made as a reaction to its Strike: with a free hand, or with a weapon that has the trait for it, at the weapon it struck with.
    public sealed class AttackerDisarmManeuver : EncounterManeuver
    {
        private readonly string DisarmTraitPath;
        // Null when the maneuver isn't a reaction to a Strike.
        private readonly Weapon StrikeWeapon;

        public AttackerDisarmManeuver(string DisarmTraitPath, ReactionTrigger Trigger)
            : base(true, false, false, false, ManeuverMotion.Disarm)
        {
            this.DisarmTraitPath = DisarmTraitPath;
            if (Trigger != null)
            {
                StrikeWeapon = Trigger.StrikeWeapon;
            }
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return !Character.Combat.IsRestrained();
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            if (!AthleticsManeuverRules.IsWithinDisarmSizeLimit(Character, Target) || StrikeWeapon == null || !Target.Combat.IsHoldingWeapon(StrikeWeapon) || WeaponGrip.IsWorn(StrikeWeapon))
            {
                return false;
            }

            return DisarmManeuver.GetDisarmWeapon(Character, Target, DisarmTraitPath) != null
                || (AthleticsManeuverRules.HasManeuverHand(Fight, Character) && CombatFrame.Distance(Character, Target) <= OverworldEncounter.GetMeleeReachUnits(Character, Target, null));
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            Weapon DisarmWeapon = DisarmManeuver.GetDisarmWeapon(Character, Target, DisarmTraitPath);
            if (DisarmWeapon == null)
            {
                AthleticsManeuverRules.FreeManeuverHand(Character);
            }

            DisarmManeuver.Disarm(Character.Combat.CombatEncounter, Character, Target, StrikeWeapon, DisarmWeapon, Natural);
        }
    }
}
