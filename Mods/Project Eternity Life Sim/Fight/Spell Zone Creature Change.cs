namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the zones of the spell become for a creature on a result against it (SpellZoneCreatureState), as squares that are difficult terrain only for the creatures
    // that didn't save, or a web that lets go of one that broke through it.
    public sealed class SpellZoneCreatureChange
    {
        // The result that changes the zones for the creature, as a spell condition names it. Empty for every result.
        public readonly string When;
        // The extra feet the creature spends for each foot it moves in the zones. -1 leaves the zones as they are.
        public readonly int StrideCost;
        // The cost lasts until the end of the creature's turn instead of as long as the spell.
        public readonly bool StrideCostEndsWithTurn;
        // The creature doesn't get what the spell gives in its zones until the end of its turn, and the zones don't act on it again this turn.
        public readonly bool SparesUntilTurnEnd;
        public readonly bool LetsGoThisTurn;
        // The creature clears the squares it leaves until the end of its move action. Only when it used the skill that can replace the save.
        public readonly bool ClearsSquaresWithSkill;

        public SpellZoneCreatureChange(string When, int StrideCost, bool StrideCostEndsWithTurn, bool SparesUntilTurnEnd, bool LetsGoThisTurn, bool ClearsSquaresWithSkill)
        {
            this.When = When;
            this.StrideCost = StrideCost;
            this.StrideCostEndsWithTurn = StrideCostEndsWithTurn;
            this.SparesUntilTurnEnd = SparesUntilTurnEnd;
            this.LetsGoThisTurn = LetsGoThisTurn;
            this.ClearsSquaresWithSkill = ClearsSquaresWithSkill;
        }

        // UsedSkill: the creature used the skill that can replace its save against the spell.
        public void ApplyTo(ActiveSpell SourceSpell, PlayerCharacter Creature, bool UsedSkill, Skirmish Fight)
        {
            foreach (SpellZone ChangedZone in SourceSpell.ListZone)
            {
                SpellZoneCreatureState CreatureState = ChangedZone.GetCreatureState(Creature);
                if (StrideCost >= 0)
                {
                    CreatureState.HasStrideCost = true;
                    CreatureState.StrideCost = StrideCost;
                    CreatureState.StrideCostEndsWithTurn = StrideCostEndsWithTurn;
                }

                CreatureState.IsSparedUntilTurnEnd |= SparesUntilTurnEnd;
                if (LetsGoThisTurn)
                {
                    CreatureState.IgnoredRound = Fight.Round;
                    CreatureState.IgnoredTurn = Fight.Turn;
                }

                if (ClearsSquaresWithSkill && UsedSkill)
                {
                    CreatureState.ClearingMoveAction = Creature.Combat.MoveActionsStarted;
                }
            }

            if (SparesUntilTurnEnd && SourceSpell.ListAffected.Contains(Creature))
            {
                SourceSpell.SpellUser.ActiveSpells.SpareAffectedCreature(SourceSpell, Creature);
            }
        }
    }
}
