namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell's zone is for one creature, as the result of its save against it decided: ground that slows only the creatures that failed, or a web that lets go
    // of one for the rest of the turn.
    public sealed class SpellZoneCreatureState
    {
        // The extra feet the creature spends for each foot it moves in the zone, in the place of those of the zone. Read while HasStrideCost.
        public bool HasStrideCost;
        public int StrideCost;
        public bool StrideCostEndsWithTurn;
        // The creature can't move into the zone.
        public bool IsBarred;
        // It can't come closer to the user of the spell while it is in the zone.
        public bool IsRepelled;
        // It failed to get out of the zone: it goes back where it last stood in it, and its move ends.
        public bool IsHeld;
        // The creature doesn't get what the spell gives in its zone until the end of its turn.
        public bool IsSparedUntilTurnEnd;
        // The round and the turn during which the zone doesn't act on the creature again. -1 for none.
        public int IgnoredRound = -1;
        public int IgnoredTurn = -1;
        // The move action of the creature (CharacterCombat.MoveActionsStarted) during which it clears the squares of the zone it leaves. -1 for none.
        public int ClearingMoveAction = -1;

        public void EndTurn()
        {
            IsSparedUntilTurnEnd = false;
            if (StrideCostEndsWithTurn)
            {
                HasStrideCost = false;
                StrideCostEndsWithTurn = false;
            }
        }
    }
}
