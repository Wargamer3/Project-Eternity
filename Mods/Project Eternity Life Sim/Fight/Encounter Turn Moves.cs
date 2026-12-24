namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The moves a lasting spell has its creatures make as the turn of its user starts or ends, as one that teleports it each time. The spell ends when one it needs isn't
    /// made.
    /// </summary>
    public sealed class EncounterTurnMoves : EncounterSequence
    {
        private readonly ActiveSpell MovingSpell;
        private readonly EncounterGrantedMoves Moves;

        public EncounterTurnMoves(ActiveSpell MovingSpell, EncounterGrantedMoves Moves)
        {
            this.MovingSpell = MovingSpell;
            this.Moves = Moves;
        }

        public override void PlayStages()
        {
            Moves.PlayStages();
            if (!Moves.IsComplete)
            {
                return;
            }

            Moves.EndFlights();
            Moves.EndSpellWithoutNeededMove(MovingSpell);
            IsComplete = true;
        }
    }
}
