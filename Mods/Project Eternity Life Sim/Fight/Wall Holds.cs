using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How often a jumper can hold onto a wall between two jumps, and how often it did this turn.
    public sealed class WallHolds
    {
        private int HoldsPerTurn;
        private int HoldsThisTurn;

        // Before the traits and feats of the creature say again what it can do. What it did this turn still counts.
        public void Clear()
        {
            HoldsPerTurn = 0;
        }

        // AllowedHolds: 0 for any number.
        public void Allow(int AllowedHolds)
        {
            if (AllowedHolds == 0)
            {
                HoldsPerTurn = int.MaxValue;
            }
            else
            {
                HoldsPerTurn = Math.Max(HoldsPerTurn, AllowedHolds);
            }
        }

        public bool CanHold()
        {
            return HoldsThisTurn < HoldsPerTurn;
        }

        public void NoteHold()
        {
            HoldsThisTurn++;
        }

        public void StartTurn()
        {
            HoldsThisTurn = 0;
        }
    }
}
