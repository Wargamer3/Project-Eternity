using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AIInvasionTrials
    {
        private static readonly AIInvasionTrialColumn EmptyColumn = new AIInvasionTrialColumn(null, 0);

        public readonly CreatureCard Creature;
        public readonly int HandIndex;
        public readonly int SummonCost;
        public readonly List<AIInvasionTrialColumn> ListColumn;
        public int Wins;
        public int Stalemates;
        public int Deaths;
        public int GoodOutcomes;

        public AIInvasionTrials(CreatureCard Creature, int HandIndex, int SummonCost)
        {
            this.Creature = Creature;
            this.HandIndex = HandIndex;
            this.SummonCost = SummonCost;
            ListColumn = new List<AIInvasionTrialColumn>();
        }

        public void ClearUndamagingStalemates()
        {
            AIInvasionTrialColumn NoItemColumn = ListColumn[0];
            if (NoItemColumn.Stalemates > 0 && NoItemColumn.DamagingTrials == 0)
            {
                NoItemColumn.Stalemates = 0;
            }

            if (Stalemates > 0 && GoodOutcomes == 0)
            {
                Stalemates = 0;
            }
        }

        public AIInvasionTrialColumn GetHandSlotColumn(Player Invader, int HandSlot)
        {
            Card SlotItem = null;
            if (HandSlot < Invader.ListCardInHand.Count)
            {
                SlotItem = Invader.ListCardInHand[HandSlot];
            }
            else if (HandSlot > Invader.ListCardInHand.Count)
            {
                return EmptyColumn;
            }

            foreach (AIInvasionTrialColumn ItemColumn in ListColumn)
            {
                if (ItemColumn.Item == SlotItem)
                {
                    return ItemColumn;
                }
            }

            return EmptyColumn;
        }
    }
}
