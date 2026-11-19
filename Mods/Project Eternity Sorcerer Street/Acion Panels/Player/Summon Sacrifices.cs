using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    internal sealed class ActionPanelSummonSacrifices : ActionPanelSpellChoice
    {
        private readonly Player Summoner;
        private readonly CreatureCard Creature;
        private readonly int SacrificeCost;
        private readonly List<Card> ListSacrificeChoice;
        private readonly List<Card> ListSacrifice;

        internal ActionPanelSummonSacrifices(SorcererStreetMap Map, Player Summoner, CreatureCard Creature, int SacrificeCost, List<Card> ListSacrifice)
            : this(Map, Summoner, Creature, SacrificeCost, ListSacrifice, GetSacrificeChoices(Summoner, Creature, ListSacrifice))
        {
        }

        private ActionPanelSummonSacrifices(SorcererStreetMap Map, Player Summoner, CreatureCard Creature, int SacrificeCost, List<Card> ListSacrifice, List<Card> ListSacrificeChoice)
            : base(Map, Summoner, "Choose sacrifice " + (ListSacrifice.Count + 1) + " of " + SacrificeCost, ListSacrificeChoice.Count)
        {
            this.Summoner = Summoner;
            this.Creature = Creature;
            this.SacrificeCost = SacrificeCost;
            this.ListSacrificeChoice = ListSacrificeChoice;
            this.ListSacrifice = ListSacrifice;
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

        internal static List<Card> GetCheapestCreatureSacrifices(Player Summoner, CreatureCard Creature, int SacrificeCost)
        {
            List<Card> ListSacrifice = new List<Card>(SacrificeCost);
            for (int C = 0; C < SacrificeCost; C++)
            {
                Card CheapestCard = null;
                foreach (Card HandCard in Summoner.ListCardInHand)
                {
                    if (HandCard != Creature && !ListSacrifice.Contains(HandCard) && (CheapestCard == null || HandCard.MagicCost < CheapestCard.MagicCost))
                    {
                        CheapestCard = HandCard;
                    }
                }
                ListSacrifice.Add(CheapestCard);
            }
            return ListSacrifice;
        }

        protected override int GetPreferredChoiceIndex()
        {
            int CheapestCardIndex = 0;
            int CheapestCardCost = int.MaxValue;
            for (int C = 0; C < ListSacrificeChoice.Count; C++)
            {
                int CardCost = ListSacrificeChoice[C].MagicCost;
                if (CardCost < CheapestCardCost)
                {
                    CheapestCardCost = CardCost;
                    CheapestCardIndex = C;
                }
            }
            return CheapestCardIndex;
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

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            Card ChoiceCard = ListSacrificeChoice[ChoiceIndex];
            return ChoiceCard.Name + " [" + ChoiceCard.CardType + "]";
        }
    }
}
