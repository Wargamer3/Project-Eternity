namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The rules of a world can leave something of an incapacitation spell on a creature too powerful for it, such as stupefied 1 for 1 round.
    public static class ResistedIncapacitation
    {
        private const string UntilNextTurnClock = "SourceStart";

        // Outcome and Degree: the spell, and the result of the save once its incapacitation made it one degree better.
        public static void GiveCondition(PlayerCharacter SpellUser, PlayerCharacter Creature, SpellOutcomeRules Outcome, StrikeDegree Degree)
        {
            WorldRules Rules = LifeSimCharacterParams.Rules;
            if (Rules.ResistedIncapacitationCondition.Length == 0 || !Outcome.HasIncapacitation || Creature.Level <= Outcome.IncapacitationRank * 2)
            {
                return;
            }

            if (Degree < StrikeDegree.Success || Creature.CurrentHP <= 0)
            {
                return;
            }

            RollCondition LeftCondition = new RollCondition();
            LeftCondition.Name = Rules.ResistedIncapacitationCondition;
            LeftCondition.Value = Rules.ResistedIncapacitationValue;
            LeftCondition.Clock = UntilNextTurnClock;
            LeftCondition.Rounds = 1;
            Creature.Combat.TakeCondition(LeftCondition, SpellUser);
        }
    }
}
