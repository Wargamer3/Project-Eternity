using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell that makes a creature use again the actions of its last turn, some of them or all, in the same order (LockedActions).
    public sealed class SpellActionLock
    {
        private readonly int CountAfterSuccess;
        private readonly int CountAfterFailure;
        private readonly int CountAfterCriticalFailure;
        // The turns the creature still takes as it likes before the one that is locked.
        private int TurnsToWait;
        // What happens for an action it can't use: it is free to use another one but is stupefied, or it loses the action.
        private readonly bool Stupefies;
        private readonly Dictionary<PlayerCharacter, StrikeDegree> DicDegreeByCreature;

        public SpellActionLock(int CountAfterSuccess, int CountAfterFailure, int CountAfterCriticalFailure, int TurnsToWait, bool Stupefies)
        {
            this.CountAfterSuccess = CountAfterSuccess;
            this.CountAfterFailure = CountAfterFailure;
            this.CountAfterCriticalFailure = CountAfterCriticalFailure;
            this.TurnsToWait = TurnsToWait;
            this.Stupefies = Stupefies;
            DicDegreeByCreature = new Dictionary<PlayerCharacter, StrikeDegree>();
        }

        public void NoteDegree(PlayerCharacter Creature, StrikeDegree Degree)
        {
            DicDegreeByCreature[Creature] = Degree;
        }

        // The turn of the creature starts: its actions are locked, unless it still has a free turn.
        public void StartTurn(PlayerCharacter Creature, ActiveSpell SourceSpell)
        {
            if (TurnsToWait > 0)
            {
                TurnsToWait--;
                return;
            }

            int Count = GetCount(Creature);
            if (Count > 0)
            {
                Creature.Combat.Locked = new LockedActions(SourceSpell, Creature.Combat.ListTurnAction, Count, Stupefies);
            }
        }

        private int GetCount(PlayerCharacter Creature)
        {
            StrikeDegree Degree;
            if (!DicDegreeByCreature.TryGetValue(Creature, out Degree))
            {
                return CountAfterFailure;
            }

            return GetCount(Degree);
        }

        // How many actions the creature has to use again after that result of its save.
        public int GetCount(StrikeDegree Degree)
        {
            switch (Degree)
            {
                case StrikeDegree.CriticalSuccess:
                    return 0;

                case StrikeDegree.Success:
                    return CountAfterSuccess;

                case StrikeDegree.CriticalFailure:
                    return CountAfterCriticalFailure;

                default:
                    return CountAfterFailure;
            }
        }
    }
}
