using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What keeps the user of a spell from making the moves the spell needs before it does anything, told before the spell is cast.
    public static class SpellMoveChecks
    {
        // Empty when the spell user can make them, and for a spell that needs none.
        public static string GetMoveError(PlayerCharacter SpellUser, LifeSimSpellCastContext SpellCastContext)
        {
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            if (Encounter == null)
            {
                return string.Empty;
            }

            foreach (GrantedMoveRules NeededMoveRules in SpellCastContext.ListGrantedMove)
            {
                if (!NeededMoveRules.IsNeeded || !NeededMoveRules.ComesBeforeEffects || NeededMoveRules.Mover != GrantedMoveRules.Movers.SpellUser)
                {
                    continue;
                }

                GrantedMove NeededMove = new GrantedMove(SpellUser, SpellCastContext.LastingSpell, null, null, null, null, NeededMoveRules);
                if (!CanMove(Encounter, NeededMove))
                {
                    return "You can't move that way now.";
                }

                float SpeedUnits = NeededMoveRules.GetDistanceUnits(Math.Max(PracticeMath.LandSpeedFeet(SpellUser), OverworldEncounter.GetFlySpeedFeet(SpellUser)));
                if (!GrantedMoveEnding.HasEnemyWithin(Encounter, NeededMove, SpeedUnits))
                {
                    return "No enemy is close enough.";
                }
            }

            return string.Empty;
        }

        private static bool CanMove(OverworldEncounter Encounter, GrantedMove Move)
        {
            // The flight the spell gives comes with the move.
            if (Move.Rules.GivesFlight && Move.Rules.Allows(GrantedMoveRules.Moves.Fly) && Move.Mover.Combat.Flight == null)
            {
                return OverworldEncounter.CanLeaveGround(Move.Mover);
            }

            return GrantedMoveStart.GetPossibleMoves(Encounter, Move).Count > 0;
        }
    }
}
