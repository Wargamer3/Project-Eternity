using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reactions a character has on top of its usual one, each only for the reaction it names, as one more Reactive Strike each round. The passive bonuses grant them
    // (PlayerCharacter.RefreshPassiveBonuses), and each one is back at the start of the character's turn.
    public sealed class ExtraReactions
    {
        private readonly List<string> ListGranted;
        private readonly List<string> ListGrantedBeforeRefresh;
        private readonly List<string> ListLeft;

        public ExtraReactions()
        {
            ListGranted = new List<string>();
            ListGrantedBeforeRefresh = new List<string>();
            ListLeft = new List<string>();
        }

        public void BeginRefresh()
        {
            ListGrantedBeforeRefresh.Clear();
            ListGrantedBeforeRefresh.AddRange(ListGranted);
            ListGranted.Clear();
        }

        public void Grant(string ReactionName)
        {
            if (!ListGranted.Contains(ReactionName))
            {
                ListGranted.Add(ReactionName);
            }
        }

        // An extra reaction the character just gained can be used at once, and one it lost is gone.
        public void EndRefresh()
        {
            foreach (string GainedReaction in ListGranted)
            {
                if (!ListGrantedBeforeRefresh.Contains(GainedReaction))
                {
                    ListLeft.Add(GainedReaction);
                }
            }

            foreach (string PreviousReaction in ListGrantedBeforeRefresh)
            {
                if (!ListGranted.Contains(PreviousReaction))
                {
                    ListLeft.Remove(PreviousReaction);
                }
            }
        }

        public void StartTurn(bool LosesReaction)
        {
            ListLeft.Clear();
            if (!LosesReaction)
            {
                ListLeft.AddRange(ListGranted);
            }
        }

        public bool HasLeft(string ReactionName)
        {
            return ListLeft.Contains(ReactionName);
        }

        // True when the character had an extra reaction left for the one named.
        public bool Spend(string ReactionName)
        {
            return ListLeft.Remove(ReactionName);
        }
    }
}
