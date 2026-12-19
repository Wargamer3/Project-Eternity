namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A flourish melee Strike with extra weapon damage dice that counts as two attacks for the multiple attack penalty.
    /// </summary>
    public sealed class ViciousSwingManeuver : EncounterManeuver
    {
        private readonly string ActivityName;
        private readonly int ActionsSpent;
        private readonly int ExtraWeaponDice;

        public ViciousSwingManeuver(string ActivityName, int ActionsSpent, int ExtraWeaponDice)
            : base(true)
        {
            this.ActivityName = ActivityName;
            this.ActionsSpent = ActionsSpent;
            this.ExtraWeaponDice = ExtraWeaponDice;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return !Character.Combat.FlourishUsed && WeaponStrikeEstimate.GetMeleeWeapon(Character) != null;
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            return Character.Combat.CombatEncounter.IsStrikeTarget(Character, Target, WeaponStrikeEstimate.GetMeleeWeapon(Character));
        }

        public int GetAverageDamage(PlayerCharacter Character)
        {
            return WeaponStrikeEstimate.GetAverageHitDamage(Character, WeaponStrikeEstimate.GetMeleeWeapon(Character), ExtraWeaponDice);
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            Character.Combat.FlourishUsed = true;
            StrikeAugmentation ExtraDice = new StrikeAugmentation(ExtraWeaponDice, ActionsSpent);
            EncounterStrike Swing = Fight.Strikes.StartSubordinateStrike(Character, Target, WeaponStrikeEstimate.GetMeleeWeapon(Character), Natural, ActivityName, ExtraDice, false, true);
            if (Swing != null)
            {
                // The Strike counts itself once it is made; it counts as two attacks.
                Character.Combat.StrikesThisTurn++;
            }
        }
    }
}
