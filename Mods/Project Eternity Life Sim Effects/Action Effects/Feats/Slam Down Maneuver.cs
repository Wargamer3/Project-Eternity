namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A flourish melee Strike followed by a Trip of the same target when it hits and deals damage. A two-handed weapon needs no free hand for the Trip.
    /// </summary>
    public sealed class SlamDownManeuver : EncounterManeuver
    {
        private readonly string ActivityName;
        private readonly bool AutomaticCriticalTrip;

        public SlamDownManeuver(string ActivityName, bool AutomaticCriticalTrip)
            : base(true)
        {
            this.ActivityName = ActivityName;
            this.AutomaticCriticalTrip = AutomaticCriticalTrip;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return !Character.Combat.FlourishUsed && !Character.Combat.IsRestrained() && WeaponStrikeEstimate.GetMeleeWeapon(Character) != null;
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            Weapon SlamWeapon = WeaponStrikeEstimate.GetMeleeWeapon(Character);
            if (SlamWeapon.HandType != Weapon.HandTypes.TwoHands && !AthleticsManeuverRules.HasFreeHand(Fight, Character))
            {
                return false;
            }

            return Character.Combat.CombatEncounter.IsStrikeTarget(Character, Target, SlamWeapon);
        }

        // The Strike, and the d6 or the weapon die of a critical Trip from Crashing Slam.
        public int GetAverageDamage(PlayerCharacter Character)
        {
            Weapon SlamWeapon = WeaponStrikeEstimate.GetMeleeWeapon(Character);
            int AverageDamage = WeaponStrikeEstimate.GetAverageHitDamage(Character, SlamWeapon, 0);
            if (AutomaticCriticalTrip)
            {
                AverageDamage += 3;
            }

            return AverageDamage;
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            Character.Combat.FlourishUsed = true;
            EncounterStrike SlamStrike = Fight.Strikes.StartSubordinateStrike(Character, Target, WeaponStrikeEstimate.GetMeleeWeapon(Character), Natural, ActivityName, null, false, true);
            if (SlamStrike != null)
            {
                Fight.StartSequence(new SlamDownTrip(Fight, SlamStrike, AutomaticCriticalTrip), Character);
            }
        }
    }
}
