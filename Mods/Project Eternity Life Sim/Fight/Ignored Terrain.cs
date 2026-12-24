using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The difficult terrain that doesn't slow a creature, from its own training, the spells that last on it and the move it was granted.
    public static class IgnoredTerrain
    {
        // The extra feet per foot moved it doesn't pay: 1 for difficult terrain, with greater difficult terrain left as difficult terrain, 2 for both.
        public static int GetMoveCost(PlayerCharacter Mover)
        {
            int MoveCost = Math.Max(Mover.Combat.IgnoredMoveCost, Mover.ActiveSpells.GetIgnoredMoveCost());
            GrantedMove Move = GrantedMoveQueue.GetMoveOf(Mover);
            if (Move != null)
            {
                MoveCost = Math.Max(MoveCost, Move.Rules.IgnoredMoveCost);
            }

            return MoveCost;
        }

        // True when the ground that hurts those who cross it, as burning embers, doesn't hurt the creature.
        public static bool IgnoresHazards(PlayerCharacter Mover)
        {
            GrantedMove Move = GrantedMoveQueue.GetMoveOf(Mover);
            return Mover.Combat.IgnoresHazardousTerrain || (Move != null && Move.Rules.IgnoresHazards);
        }
    }
}
