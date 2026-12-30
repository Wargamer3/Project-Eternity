namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Someone tries to chat with a person who wants nothing to do with them.
    public sealed class RefusedTalkStep : LifeSimStep
    {
        private const string StepName = "Refused";
        private const double RefusalSeconds = .4d;

        private readonly PlayerCharacter RefusingPerson;
        private readonly string RefusalLines;

        public RefusedTalkStep(PlayerCharacter Owner, PlayerCharacter RefusingPerson, string RefusalLines)
            : base(StepName, Owner, RefusalSeconds)
        {
            this.RefusingPerson = RefusingPerson;
            this.RefusalLines = RefusalLines;
        }

        protected override void OnFinished()
        {
            SpokenLines.Say(RefusingPerson, RefusalLines);
            Owner.Logs.AddLog(RefusingPerson.Name + " doesn't want to talk with " + Owner.Name + ".");
        }

        protected override AutomatedAction Copy()
        {
            return new RefusedTalkStep(Owner, RefusingPerson, RefusalLines);
        }
    }
}
