namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attacks a lasting spell makes by itself, whose multiple attack penalty is apart from that of its user, as those of a weapon that strikes alone. It starts again
    // with each turn.
    public sealed class SpellOwnAttacks
    {
        private int CountedRound;
        private int CountedTurn;
        private int AttackCount;

        public SpellOwnAttacks()
        {
            CountedRound = -1;
            CountedTurn = -1;
        }

        // How many it made in the turn in progress.
        public int GetCount(Skirmish Fight)
        {
            if (CountedRound != Fight.Round || CountedTurn != Fight.Turn)
            {
                return 0;
            }

            return AttackCount;
        }

        public void Count(Skirmish Fight)
        {
            AttackCount = GetCount(Fight) + 1;
            CountedRound = Fight.Round;
            CountedTurn = Fight.Turn;
        }
    }
}
