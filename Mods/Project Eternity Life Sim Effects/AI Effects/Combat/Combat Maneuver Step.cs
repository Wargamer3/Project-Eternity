namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Uses a maneuver the AI chose, such as a spell, on its target.
    /// </summary>
    public sealed class CombatManeuverStep : CombatTurnStep
    {
        private readonly CharacterCapability ManeuverCapability;
        private readonly EncounterManeuver Maneuver;
        private readonly PlayerCharacter Target;
        private readonly int ActionCost;

        public CombatManeuverStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability ManeuverCapability, EncounterManeuver Maneuver, PlayerCharacter Target, int ActionCost)
            : base("Maneuver", Owner, Encounter)
        {
            this.ManeuverCapability = ManeuverCapability;
            this.Maneuver = Maneuver;
            this.Target = Target;
            this.ActionCost = ActionCost;
        }

        protected override bool UseTurnAction()
        {
            return Encounter.UseManeuver(Owner, ManeuverCapability, Maneuver, Target, ActionCost);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatManeuverStep(Owner, Encounter, ManeuverCapability, Maneuver, Target, ActionCost);
        }
    }
}
