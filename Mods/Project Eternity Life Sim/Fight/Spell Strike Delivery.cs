using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// How the Strikes of an action deliver a spell of their user, as a blade charged with it: a spell attack takes the degree of the Strike, and a save is rolled as usual unless
    /// the Strike critically failed. The spell reaches the creatures struck, or its area when it keeps it.
    /// </summary>
    public sealed class SpellStrikeDelivery
    {
        // False for a spell cast as usual.
        public bool IsRequested;
        // The spell fills its area around the creature struck, or toward it, instead of reaching that creature alone.
        public bool KeepsArea;
        // The spell reaches the creatures the Strikes hit alone, as one that sweeps through several foes.
        public bool NeedsHit;
        // The spell can reach every creature hit rather than the first one, as one with an area or several targets. Read as the action takes the area and the targets away.
        public bool ReachesEveryHit;
        // How near a creature the spell brought down another one must be for the spell to go on to it. 0 for a spell that stops there.
        public int ChainFeet;
        // The action its user takes on the target right before the Strike, as a Feint. Empty for none.
        public string OpeningActionPath;
        // How the Strikes came out, once made, for what follows them.
        public readonly List<SpellStrikeResult> ListMadeResult;

        public SpellStrikeDelivery()
        {
            OpeningActionPath = string.Empty;
            ListMadeResult = new List<SpellStrikeResult>();
        }

        public void Clear()
        {
            IsRequested = false;
            KeepsArea = false;
            NeedsHit = false;
            ReachesEveryHit = false;
            ChainFeet = 0;
            OpeningActionPath = string.Empty;
            ListMadeResult.Clear();
        }

        // Notes how the Strikes came out, and gives the results of those that deliver the spell. Empty when it is lost.
        public List<SpellStrikeResult> TakeStrikeResults(List<SpellStrikeResult> ListStrikeResult)
        {
            List<SpellStrikeResult> ListDeliveringResult = new List<SpellStrikeResult>();
            ListMadeResult.AddRange(ListStrikeResult);
            foreach (SpellStrikeResult MadeStrikeResult in ListStrikeResult)
            {
                bool Delivers = MadeStrikeResult.Degree != StrikeDegree.CriticalFailure;
                if (NeedsHit)
                {
                    Delivers = MadeStrikeResult.IsHit() && (ReachesEveryHit || ListDeliveringResult.Count == 0);
                }

                if (Delivers)
                {
                    ListDeliveringResult.Add(MadeStrikeResult);
                }
            }

            return ListDeliveringResult;
        }
    }
}
