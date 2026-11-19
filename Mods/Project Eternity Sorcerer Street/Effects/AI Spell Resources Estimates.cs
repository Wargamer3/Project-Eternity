using System;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AISpellResourcesEstimates
    {
        private const int HandLimit = 6;
        private const int EstimatedGoldPerDrawnCard = 25;

        public readonly SpellActivationContext SpellContext;
        public readonly int SpellCost;
        public int SpellUserGold;
        public int TargetGold;
        public int TargetHandSize;
        internal long EstimatedGoldValue;

        private readonly SorcererStreetBattleParams Params;
        private readonly int SpellUserStartingHandSize;
        private int SpellUserHandSize;
        private bool DrewCards;
        private bool TookSelectedCard;
        private bool AddedCardValueToSpellScore;

        internal AISpellResourcesEstimates(SorcererStreetBattleParams Params, SpellActivationContext SpellContext)
        {
            this.Params = Params;
            this.SpellContext = SpellContext;
            SpellUserStartingHandSize = SpellContext.SpellUser.ListCardInHand.Count;
            SpellUserHandSize = SpellUserStartingHandSize;
            SpellUserGold = SpellContext.SpellUser.Gold;
            TargetGold = SpellContext.Target.Gold;
            TargetHandSize = SpellContext.Target.ListCardInHand.Count;
        }

        internal AISpellResourcesEstimates(SorcererStreetBattleParams Params, SpellActivationContext SpellContext, int SpellCost)
            : this(Params, SpellContext)
        {
            this.SpellCost = SpellCost;
            SpellUserGold -= SpellCost;
            if (SpellContext.HandSpell != null)
            {
                SpellUserHandSize -= SpellContext.HandSpell.DiscardCost + 1;
            }
            if (SpellContext.Target == SpellContext.SpellUser)
            {
                TargetGold = SpellUserGold;
                TargetHandSize = SpellUserHandSize;
            }
        }

        public FormulaParser CreateFormulaParser()
        {
            int SpellUserHandSizeReduction = SpellUserStartingHandSize - SpellUserHandSize;

            return new SorcererStreetFormulaParser(Params, SpellContext, SpellUserGold, TargetGold, SpellUserHandSizeReduction);
        }

        /// <summary>Adds a gold-equivalent value to the score for the caster's team.</summary>
        public void AddBoardGoldEstimate(long EstimatedBoardGoldValue)
        {
            EstimatedGoldValue += EstimatedBoardGoldValue;
        }

        public void ChangeGold(int SpellUserGoldChange, int TargetGoldChange)
        {
            SpellUserGold += SpellUserGoldChange;

            if (SpellContext.Target == SpellContext.SpellUser)
            {
                SpellUserGold += TargetGoldChange;
                TargetGold = SpellUserGold;
            }
            else
            {
                TargetGold += TargetGoldChange;
            }

            EstimatedGoldValue += SpellUserGoldChange + SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, TargetGoldChange);
        }

        public void EstimateCardDraw(int DrawCount, out bool DrawEstimated)
        {
            DrawEstimated = false;
            if (DrewCards)
            {
                return;
            }

            DrewCards = true;
            int CardsThatFitInHand = Math.Min(DrawCount, Math.Max(0, HandLimit - TargetHandSize));
            long EstimatedDrawGoldValue = CardsThatFitInHand * EstimatedGoldPerDrawnCard;
            TargetHandSize += DrawCount;

            if (SpellContext.Target == SpellContext.SpellUser)
            {
                SpellUserHandSize = TargetHandSize;
            }
            EstimatedGoldValue += SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, EstimatedDrawGoldValue);
            DrawEstimated = true;
        }

        public void AddCardValueToSpellScore(long EstimatedCardValueChange, out bool CardValueAdded)
        {
            CardValueAdded = false;
            if (AddedCardValueToSpellScore)
            {
                return;
            }

            AddedCardValueToSpellScore = true;
            EstimatedGoldValue += SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, EstimatedCardValueChange);
            CardValueAdded = true;
        }

        public void EstimateTakingSelectedCard(out bool SelectedCardEstimated)
        {
            SelectedCardEstimated = false;
            if (TookSelectedCard)
            {
                return;
            }

            long EstimatedCardGoldValue = EstimateSelectedCardGoldValue(out bool UseReturnedResult);

            if (!UseReturnedResult)
            {
                return;
            }

            TookSelectedCard = true;
            EstimatedGoldValue += EstimatedCardGoldValue;

            if (SpellContext.Target != SpellContext.SpellUser || SpellContext.Location != SpellActivationContext.CardLocations.Book)
            {
                EstimatedGoldValue += SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, -EstimatedCardGoldValue);
            }

            SelectedCardEstimated = true;
        }

        private long EstimateSelectedCardGoldValue(out bool UseReturnedResult)
        {
            if (SpellContext.SelectedCard != null)
            {
                UseReturnedResult = true;

                return SpellBoardValue.GetCardValueForAI(SpellContext.SelectedCard);
            }

            if (SpellContext.SelectedCardType == null || SpellContext.Location != SpellActivationContext.CardLocations.Book || SpellContext.Target != SpellContext.SpellUser)
            {
                UseReturnedResult = false;

                return 0;
            }

            long TotalEstimatedCardGoldValue = 0;
            int MatchingCardCount = 0;

            foreach (Card BookCard in SpellContext.SpellUser.ListCardInDeck)
            {
                if (BookCard.CardType == SpellContext.SelectedCardType)
                {
                    TotalEstimatedCardGoldValue += SpellBoardValue.GetCardValueForAI(BookCard);
                    MatchingCardCount++;
                }
            }

            UseReturnedResult = true;

            if (MatchingCardCount == 0)
            {
                return EstimatedGoldPerDrawnCard;
            }

            return TotalEstimatedCardGoldValue / MatchingCardCount;
        }
    }
}
