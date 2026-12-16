using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Sacrifice choice for a creature exchange. Each chosen card goes back to the exchange, which asks for the next one or completes the exchange.</summary>
    public sealed class ActionPanelCreatureExchangeSacrifice : ActionPanelSpellChoice
    {
        private readonly ActionPanelCreatureExchange Exchange;
        private readonly CreatureCard Replacement;
        private readonly List<Card> ListSacrificeChoice;
        private readonly List<Card> ListSacrifice;

        public ActionPanelCreatureExchangeSacrifice(SorcererStreetMap Map, Player Owner, ActionPanelCreatureExchange Exchange, CreatureCard Replacement, int SacrificeCount,
            List<Card> ListSacrificeChoice, List<Card> ListSacrifice)
            : base(Map, Owner, "Choose sacrifice " + (ListSacrifice.Count + 1) + " of " + SacrificeCount, ListSacrificeChoice.Count)
        {
            this.Exchange = Exchange;
            this.Replacement = Replacement;
            this.ListSacrificeChoice = ListSacrificeChoice;
            this.ListSacrifice = ListSacrifice;
        }

        protected override int GetPreferredChoiceIndex()
        {
            int BestIndex = 0;
            int BestCost = int.MaxValue;
            for (int C = 0; C < ListSacrificeChoice.Count; C++)
            {
                int Cost = ListSacrificeChoice[C].MagicCost;
                if (Cost < BestCost)
                {
                    BestCost = Cost;
                    BestIndex = C;
                }
            }
            return BestIndex;
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            Card Sacrifice = ListSacrificeChoice[ChoiceIndex];
            return Sacrifice.Name + " [" + Sacrifice.CardType + "]";
        }

        protected override void Choose(int ChoiceIndex)
        {
            ListSacrifice.Add(ListSacrificeChoice[ChoiceIndex]);
            Exchange.ChooseSacrifices(Replacement, ListSacrifice);
        }
    }
}
