namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Recall Knowledge whose cost is paid.
    public sealed class EncounterRecallKnowledgeAction : EncounterWatchedAction
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter User;
        private readonly CharacterCapability Capability;
        private readonly RecallKnowledgeCheck KnowledgeCheck;
        private readonly int CircumstanceBonus;
        private readonly PlayerCharacter Creature;
        private readonly EncounterKnowledge.Questions Question;
        private readonly int Natural;

        public EncounterRecallKnowledgeAction(OverworldEncounter Encounter, PlayerCharacter User, CharacterCapability Capability, RecallKnowledgeCheck KnowledgeCheck,
            int CircumstanceBonus, PlayerCharacter Creature, EncounterKnowledge.Questions Question, int Natural)
            : base(Encounter, User, Capability)
        {
            Fight = Encounter.Fight;
            this.User = User;
            this.Capability = Capability;
            this.KnowledgeCheck = KnowledgeCheck;
            this.CircumstanceBonus = CircumstanceBonus;
            this.Creature = Creature;
            this.Question = Question;
            this.Natural = Natural;
        }

        protected override void TakeEffect()
        {
            EncounterRecallKnowledge.AnswerQuestion(Fight, User, Capability, KnowledgeCheck, CircumstanceBonus, Creature, Question, Natural);
        }
    }
}
