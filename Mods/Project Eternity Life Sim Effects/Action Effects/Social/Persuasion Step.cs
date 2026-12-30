namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The speaker asks for a favor, threatens or lies, and gets the favor or not.
    public sealed class PersuasionStep : ConversationStep
    {
        private readonly Persuasions Persuasion;
        private readonly CharacterCapability Favor;
        private readonly double Seconds;
        private readonly string AgreeingLines;
        private readonly string RefusingLines;

        public PersuasionStep(Conversation Talk, Persuasions Persuasion, CharacterCapability Favor, double Seconds, string AgreeingLines, string RefusingLines)
            : base(Persuasion.ToString(), Talk, Seconds)
        {
            this.Persuasion = Persuasion;
            this.Favor = Favor;
            this.Seconds = Seconds;
            this.AgreeingLines = AgreeingLines;
            this.RefusingLines = RefusingLines;
        }

        public bool Order(string OrderName)
        {
            return ConversationOrder.Give(OrderName, Talk, this, Seconds);
        }

        protected override void Conclude()
        {
            FavorEffect.Prepare(Favor, Owner, Talk.Listener);
            FavorTerms Terms = Owner.SharedMapContex.ActivationContext.FavorTerms;
            if (Persuasion == Persuasions.Coerce)
            {
                CoerceEveryone(Terms.Difficulty);
                return;
            }

            if (Persuasion == Persuasions.Request)
            {
                Receive(Talk.Listener, RequestRules.GetAnswer(Owner, Talk.Listener, Terms.Difficulty, Terms.Hours));
                return;
            }

            Receive(Talk.Listener, LieRules.GetAnswer(Owner, Talk.Listener, Terms.Difficulty, Terms.Hours));
        }

        // Those around hear the threat too when the speaker is good at it.
        private void CoerceEveryone(int Difficulty)
        {
            SocialCheck Check = CoercionRules.CreateCheck(Owner, Difficulty);
            foreach (PlayerCharacter Listener in ListenersAround.GetListeners(Talk, Owner.SocialTraining.GetAudience(Owner, CoercionRules.ActionName, 1)))
            {
                if (CoercionRules.WouldHear(Owner, Listener))
                {
                    Receive(Listener, CoercionRules.GetAnswer(Check, Owner, Listener));
                }
            }
        }

        private void Receive(PlayerCharacter Listener, FavorAnswer Answer)
        {
            Owner.Logs.AddLog(Favor.Name + ": " + Listener.Name + " " + Answer.Text);
            if (!Answer.IsAgreed)
            {
                SpokenLines.Say(Listener, RefusingLines);
                return;
            }

            SpokenLines.Say(Listener, AgreeingLines);
            FavorEffect.Prepare(Favor, Owner, Listener);
            Owner.SharedMapContex.ActivationContext.FavorTerms.Hours = Answer.Hours;
            foreach (ActionEffect ActiveEffect in Favor.ListActionEffect)
            {
                ActiveEffect.ActivateAutomatedAction();
            }
        }

        protected override AutomatedAction Copy()
        {
            return new PersuasionStep(Talk, Persuasion, Favor, Seconds, AgreeingLines, RefusingLines);
        }
    }
}
