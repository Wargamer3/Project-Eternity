namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Step a reaction lets a creature take outside its turn, once the reaction is used, as a spell that lets it Step away from an attacker that missed.
    // The player chooses where the creature steps, or not to step; the AI steps away from the threat.
    public sealed class ReactionStepChoice
    {
        public readonly PlayerCharacter Stepper;
        public readonly PlayerCharacter Threat;
        public readonly string ReactionName;
        public readonly EncounterStep Step;
        public bool Stepping;
        // Set once the creature has stepped or won't.
        public bool Completed;

        public ReactionStepChoice(PlayerCharacter Stepper, PlayerCharacter Threat, string ReactionName, EncounterStep Step)
        {
            this.Stepper = Stepper;
            this.Threat = Threat;
            this.ReactionName = ReactionName;
            this.Step = Step;
        }
    }
}
