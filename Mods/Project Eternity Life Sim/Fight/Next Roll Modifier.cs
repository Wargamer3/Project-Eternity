namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A typed bonus a creature has against one other creature, for the first of the rolls it makes against it, as what a hunter notes about its prey for the next attack.
    public sealed class NextRollModifier
    {
        public readonly ActiveSpellModifier Modifier;
        public readonly PlayerCharacter Opponent;

        public NextRollModifier(ActiveSpellModifier Modifier, PlayerCharacter Opponent)
        {
            this.Modifier = Modifier;
            this.Opponent = Opponent;
        }

        public bool CountsFor(string Roll, PlayerCharacter RollOpponent)
        {
            return Opponent == RollOpponent && BattleCondition.Listed(Modifier.Rolls, Roll);
        }
    }
}
