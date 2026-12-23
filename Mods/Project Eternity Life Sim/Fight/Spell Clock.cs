namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When something a spell gives for a time ends: at the start or the end of a creature's turns, once that many of them passed, or only with the spell.
    public sealed class SpellClock
    {
        // Creature: the one that has what the spell gives. In its own turn, the end of its next turn is the second one to come.
        public enum ClockEnds : byte { SpellEnd, CreatureTurnStart, CreatureTurnEnd, CreatureNextTurnEnd, SpellUserTurnStart, TurnInProgressEnd }

        // The creature whose turns count. Null for what ends only with the spell.
        private PlayerCharacter TurnCreature;
        private readonly bool EndsAtTurnStart;
        private int TurnsLeft;

        public SpellClock(ClockEnds ClockEnd, int TurnCount, PlayerCharacter Creature, PlayerCharacter SpellUser, Skirmish Fight)
        {
            TurnsLeft = TurnCount;
            switch (ClockEnd)
            {
                case ClockEnds.CreatureTurnStart:
                    TurnCreature = Creature;
                    EndsAtTurnStart = true;
                    break;

                case ClockEnds.CreatureTurnEnd:
                    TurnCreature = Creature;
                    break;

                case ClockEnds.CreatureNextTurnEnd:
                    TurnCreature = Creature;
                    if (Fight.Acting == Creature)
                    {
                        TurnsLeft++;
                    }

                    break;

                case ClockEnds.SpellUserTurnStart:
                    TurnCreature = SpellUser;
                    EndsAtTurnStart = true;
                    break;

                case ClockEnds.TurnInProgressEnd:
                    TurnCreature = Fight.Acting;
                    break;
            }
        }

        public bool EndsWithSpell()
        {
            return TurnCreature == null;
        }

        // Once a fight is over, what was timed by the turns of a combatant counts those of the creature that has it, which pass with the rounds of the world.
        public void CountOnTurnsOf(PlayerCharacter Creature)
        {
            if (TurnCreature != null)
            {
                TurnCreature = Creature;
            }
        }

        // The creature's turn starts or ends. True once the time is over.
        public bool AdvanceTurn(PlayerCharacter ActingCreature, bool AtTurnStart)
        {
            if (TurnCreature == null || TurnCreature != ActingCreature || AtTurnStart != EndsAtTurnStart)
            {
                return false;
            }

            TurnsLeft--;
            return TurnsLeft <= 0;
        }
    }
}
