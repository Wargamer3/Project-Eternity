using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How often a jumper can hold onto a wall between two jumps, and how often it did this turn.
    public sealed class WallHolds
    {
        private int HoldsPerTurn;
        private int HoldsThisTurn;
        // It holds onto larger creatures as if they were walls.
        public bool HoldsOntoCreatures;
        // The creature it holds onto, and the last one it jumped off this turn. Null for none.
        private PlayerCharacter HeldCreature;
        public PlayerCharacter SprungCreature;

        // Before the traits and feats of the creature say again what it can do. What it did this turn still counts.
        public void Clear()
        {
            HoldsPerTurn = 0;
            HoldsOntoCreatures = false;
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

        // HeldCreature: null for a wall.
        public void NoteHold(PlayerCharacter HeldCreature)
        {
            HoldsThisTurn++;
            this.HeldCreature = HeldCreature;
        }

        // It jumps from where it held.
        public void SpringOff()
        {
            SprungCreature = HeldCreature;
            HeldCreature = null;
        }

        public void StartTurn()
        {
            HoldsThisTurn = 0;
            HeldCreature = null;
            SprungCreature = null;
        }
    }
}
