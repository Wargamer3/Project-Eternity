using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Disarm made with a weapon that has the trait for it, against the weapon the target holds, from farther than the weapon reaches when its user lunges.
    public sealed class WeaponDisarmManeuver : EncounterManeuver
    {
        private readonly string DisarmTraitPath;
        private readonly int ReachBonusFeet;

        public WeaponDisarmManeuver(string DisarmTraitPath, int ReachBonusFeet)
            : base(true, false, false, false, ManeuverMotion.Disarm)
        {
            this.DisarmTraitPath = DisarmTraitPath;
            this.ReachBonusFeet = ReachBonusFeet;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return !Character.Combat.IsRestrained();
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            return AthleticsManeuverRules.IsWithinDisarmSizeLimit(Character, Target) && DisarmManeuver.GetLooseWeapon(Target) != null
                && DisarmManeuver.GetDisarmWeapon(Character, Target, DisarmTraitPath, ReachBonusFeet) != null;
        }

        public override int GetAIWeakening(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            return DisarmManeuver.GetAIWeakening(Fight, Character, Target, DisarmManeuver.GetLooseWeapon(Target),
                DisarmManeuver.GetDisarmWeapon(Character, Target, DisarmTraitPath, ReachBonusFeet));
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            Weapon DisarmWeapon = DisarmManeuver.GetDisarmWeapon(Character, Target, DisarmTraitPath, ReachBonusFeet);
            DisarmManeuver.Disarm(Character.Combat.CombatEncounter, Character, Target, DisarmManeuver.GetLooseWeapon(Target), DisarmWeapon, Natural);
        }
    }
}
