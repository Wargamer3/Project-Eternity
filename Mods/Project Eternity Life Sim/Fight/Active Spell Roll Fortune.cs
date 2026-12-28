namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A fortune an active spell gives the creatures it affects on their next roll of a kind: the creature rolls twice and keeps the better, or the fortune only cancels
    // a misfortune. The spell ends for the creature once it is used, unless its fortune lasts as long as it does.
    public sealed class ActiveSpellRollFortune
    {
        // The rolls it counts for, separated by commas (RollNames).
        public readonly string Rolls;
        public readonly bool OnlyCancelsMisfortune;

        public readonly bool Lasts;

        public ActiveSpellRollFortune(string Rolls, bool OnlyCancelsMisfortune, bool Lasts)
        {
            this.Lasts = Lasts;
            this.Rolls = Rolls;
            this.OnlyCancelsMisfortune = OnlyCancelsMisfortune;
        }
    }
}
