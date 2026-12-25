using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelCreatureExchangeSacrifice : ActionPanelSpellCardChoice
    {
        private readonly ActionPanelCreatureExchange Exchange;
        private readonly CreatureCard Replacement;
        private readonly List<Card> ListSacrificeChoice;
        private readonly List<Card> ListSacrifice;
        private readonly Card AIPreferredSacrifice;

        public ActionPanelCreatureExchangeSacrifice(SorcererStreetMap Map, Player Owner, ActionPanelCreatureExchange Exchange, CreatureCard Replacement, int SacrificeCount,
            List<Card> ListSacrificeChoice, List<Card> ListSacrifice)
            : base(Map, Owner, Owner, "Choose sacrifice " + (ListSacrifice.Count + 1) + " of " + SacrificeCount, ListSacrificeChoice.Count)
        {
            this.Exchange = Exchange;
            this.Replacement = Replacement;
            this.ListSacrificeChoice = ListSacrificeChoice;
            this.ListSacrifice = ListSacrifice;
            ListSynthesisCard.AddRange(CreatureSynthesis.GetTriggeringCards(Map, Owner, Replacement, ListSacrifice, ListSacrificeChoice));
            if (Owner.IsAIControlled())
            {
                AIPreferredSacrifice = new AISummonPayment(Map, Owner, Replacement).ListSacrifice[ListSacrifice.Count];
            }
        }

        protected override int GetPreferredChoiceIndex()
        {
            return ListSacrificeChoice.IndexOf(AIPreferredSacrifice);
        }

        protected override Card GetChoiceCard(int ChoiceIndex)
        {
            return ListSacrificeChoice[ChoiceIndex];
        }

        protected override void Choose(int ChoiceIndex)
        {
            ListSacrifice.Add(ListSacrificeChoice[ChoiceIndex]);
            Exchange.ChooseSacrifices(Replacement, ListSacrifice);
        }
    }
}
