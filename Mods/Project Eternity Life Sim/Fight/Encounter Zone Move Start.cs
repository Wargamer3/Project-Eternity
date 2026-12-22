using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature begins a move action in the zones of spells: those that act then, as a web, act on it before it moves (Spell Zone Move Start moment), and the move
    /// waits for its saves. It doesn't move once one of them holds it there.
    /// </summary>
    public sealed class EncounterZoneMoveStart : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Mover;
        private readonly List<EncounterSequence> ListStartedSequence;
        private bool HasStarted;
        private bool WasProne;
        public bool StopsMove;

        public EncounterZoneMoveStart(Skirmish Fight, PlayerCharacter Mover)
        {
            this.Fight = Fight;
            this.Mover = Mover;
            ListStartedSequence = new List<EncounterSequence>();
        }

        public override void PlayStages()
        {
            if (!HasStarted)
            {
                HasStarted = true;
                WasProne = Mover.Combat.Prone;
                Fight.ApplyMoveStartMoments(Mover, ListStartedSequence);
            }

            foreach (EncounterSequence StartedSequence in ListStartedSequence)
            {
                if (!StartedSequence.IsComplete)
                {
                    return;
                }
            }

            StopsMove = Mover.CurrentHP <= 0 || Mover.Combat.Immobilized || (Mover.Combat.Prone && !WasProne);
            IsComplete = true;
        }
    }
}
