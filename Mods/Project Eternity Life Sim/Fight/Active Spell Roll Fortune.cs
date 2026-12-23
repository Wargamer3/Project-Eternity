namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A fortune an active spell gives the creatures it affects on their next roll of a kind: the creature rolls twice and keeps the better, or the fortune only cancels
    // a misfortune. The spell ends for the creature once it is used.
    public sealed class ActiveSpellRollFortune
    {
        // The rolls it counts for, separated by commas (RollNames).
        public readonly string Rolls;
        public readonly bool OnlyCancelsMisfortune;

        public ActiveSpellRollFortune(string Rolls, bool OnlyCancelsMisfortune)
        {
            this.Rolls = Rolls;
            this.OnlyCancelsMisfortune = OnlyCancelsMisfortune;
        }
    }
}
