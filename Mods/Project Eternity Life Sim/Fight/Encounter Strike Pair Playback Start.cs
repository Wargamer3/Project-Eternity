namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hands two Strikes made as one action to the animation that times their contacts, once the start of that action is over.
    public sealed class EncounterStrikePairPlaybackStart : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Attacker;
        private readonly string ActionName;
        private readonly EncounterStrikePair Strikes;
        private readonly UnarmedStrikePairPlayback Playback;

        public EncounterStrikePairPlaybackStart(OverworldEncounter Encounter, PlayerCharacter Attacker, string ActionName, EncounterStrikePair Strikes, UnarmedStrikePairPlayback Playback)
        {
            this.Encounter = Encounter;
            this.Attacker = Attacker;
            this.ActionName = ActionName;
            this.Strikes = Strikes;
            this.Playback = Playback;
        }

        public override void PlayStages()
        {
            Encounter.Fight.Report(new CombatLogLine().AddCombatant(Attacker).AddText(" used ").AddAction(ActionName).AddText("."));
            Encounter.StartStrikePairPlayback(Playback, Strikes);
            IsComplete = true;
        }
    }
}
