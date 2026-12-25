using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The cards an AI discards for a creature and the creature it gets: the cheapest cards, unless one of them makes the creature worth more.
    /// </summary>
    public sealed class AISummonPayment
    {
        public readonly CreatureCard SummonedCreature;
        public readonly List<Card> ListSacrifice;
        public readonly List<Card> ListCardLeavingHand;//The discarded cards, and the card of the creature when another one takes its place.

        public AISummonPayment(SorcererStreetMap Map, Player Summoner, CreatureCard HandCreature)
        {
            ListSacrifice = new List<Card>();
            int SacrificeCount = ActionPanelCreatureSummon.GetSummonDiscardCount(Map, HandCreature);
            for (int S = 0; S < SacrificeCount; S++)
            {
                ListSacrifice.Add(GetBestSacrificeAI(Map, Summoner, HandCreature));
            }

            SummonedCreature = CreatureSynthesis.GetSummonedCreature(Map, Summoner, HandCreature, ListSacrifice);
            ListCardLeavingHand = new List<Card>(ListSacrifice);
            if (SummonedCreature != HandCreature)
            {
                ListCardLeavingHand.Add(HandCreature);
            }
        }

        private Card GetBestSacrificeAI(SorcererStreetMap Map, Player Summoner, CreatureCard HandCreature)
        {
            Card BestSacrifice = null;
            int BestScore = 0;
            foreach (Card HandCard in Summoner.ListCardInHand)
            {
                if (HandCard == HandCreature || ListSacrifice.Contains(HandCard))
                {
                    continue;
                }

                List<Card> ListPossibleSacrifice = new List<Card>(ListSacrifice);
                ListPossibleSacrifice.Add(HandCard);
                int Score = GetCreatureScoreAI(CreatureSynthesis.GetSummonedCreature(Map, Summoner, HandCreature, ListPossibleSacrifice)) - HandCard.MagicCost;
                if (BestSacrifice == null || Score > BestScore)
                {
                    BestSacrifice = HandCard;
                    BestScore = Score;
                }
            }

            return BestSacrifice;
        }

        private static int GetCreatureScoreAI(CreatureCard Creature)
        {
            return 2 * Creature.CurrentHP + Creature.CurrentST + Creature.MagicCost;
        }
    }
}
