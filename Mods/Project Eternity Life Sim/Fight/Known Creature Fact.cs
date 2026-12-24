namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One thing a side of the fight believes about a kind of creature, as the creature's weakest save.
    public sealed class KnownCreatureFact
    {
        public readonly SkirmishSide Side;
        public readonly PlayerCharacter Creature;
        public readonly EncounterKnowledge.Questions Question;
        public readonly string Text;

        public KnownCreatureFact(SkirmishSide Side, PlayerCharacter Creature, EncounterKnowledge.Questions Question, string Text)
        {
            this.Side = Side;
            this.Creature = Creature;
            this.Question = Question;
            this.Text = Text;
        }
    }
}
