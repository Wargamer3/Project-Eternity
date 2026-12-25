using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelSummonSacrifices : ActionPanelSpellCardChoice
    {
        private readonly Player Summoner;
        private readonly CreatureCard Creature;
        private readonly int SacrificeCost;
        private readonly List<Card> ListSacrificeChoice;
        private readonly List<Card> ListSacrifice;
        private readonly Card AIPreferredSacrifice;

        public ActionPanelSummonSacrifices(SorcererStreetMap Map, Player Summoner, CreatureCard Creature, int SacrificeCost, List<Card> ListSacrifice)
            : this(Map, Summoner, Creature, SacrificeCost, ListSacrifice, GetSacrificeChoices(Summoner, Creature, ListSacrifice))
        {
        }

        private ActionPanelSummonSacrifices(SorcererStreetMap Map, Player Summoner, CreatureCard Creature, int SacrificeCost, List<Card> ListSacrifice, List<Card> ListSacrificeChoice)
            : base(Map, Summoner, Summoner, "Choose sacrifice " + (ListSacrifice.Count + 1) + " of " + SacrificeCost, ListSacrificeChoice.Count)
        {
            this.Summoner = Summoner;
            this.Creature = Creature;
            this.SacrificeCost = SacrificeCost;
            this.ListSacrificeChoice = ListSacrificeChoice;
            this.ListSacrifice = ListSacrifice;
            ListSynthesisCard.AddRange(CreatureSynthesis.GetTriggeringCards(Map, Summoner, Creature, ListSacrifice, ListSacrificeChoice));
            if (Summoner.IsAIControlled())
            {
                AIPreferredSacrifice = new AISummonPayment(Map, Summoner, Creature).ListSacrifice[ListSacrifice.Count];
            }
        }

        private static List<Card> GetSacrificeChoices(Player Summoner, CreatureCard Creature, List<Card> ListSacrifice)
        {
            List<Card> ListSacrificeChoice = new List<Card>();
            foreach (Card HandCard in Summoner.ListCardInHand)
            {
                if (HandCard != Creature && !ListSacrifice.Contains(HandCard))
                {
                    ListSacrificeChoice.Add(HandCard);
                }
            }
            return ListSacrificeChoice;
        }

        protected override int GetPreferredChoiceIndex()
        {
            return ListSacrificeChoice.IndexOf(AIPreferredSacrifice);
        }

        protected override void Choose(int ChoiceIndex)
        {
            ListSacrifice.Add(ListSacrificeChoice[ChoiceIndex]);
            if (ListSacrifice.Count < SacrificeCost)
            {
                AddToPanelListAndSelect(new ActionPanelSummonSacrifices(Map, Summoner, Creature, SacrificeCost, ListSacrifice));
            }
        }

        protected override void OnCancelPanel()
        {
            ListSacrifice.Clear();
            base.OnCancelPanel();
        }

        protected override Card GetChoiceCard(int ChoiceIndex)
        {
            return ListSacrificeChoice[ChoiceIndex];
        }
    }
}
