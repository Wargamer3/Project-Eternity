using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reactions a character has on top of its usual one, each only for the reaction it names, as one more Reactive Strike each round. The passive bonuses grant them
    // (PlayerCharacter.RefreshPassiveBonuses), and each one is back at the start of the character's turn. Another one can be gained at the start of the turn of each foe,
    // for any reaction of a list, and is lost with that turn.
    public sealed class ExtraReactions
    {
        private readonly List<string> ListGranted;
        private readonly List<string> ListGrantedBeforeRefresh;
        private readonly List<string> ListLeft;
        // The reactions the one gained in the turn of a foe can be used for. Empty for a character that gains none.
        private readonly List<string> ListFoeTurnReaction;
        private bool HasFoeTurnReaction;
        // The reactions one more reaction can be used for, once, as after a moment spent to get ready. Empty for a character that has none.
        private readonly List<string> ListSharedReaction;
        private bool HadSharedReaction;
        private bool HasSharedReaction;

        public ExtraReactions()
        {
            ListGranted = new List<string>();
            ListGrantedBeforeRefresh = new List<string>();
            ListLeft = new List<string>();
            ListFoeTurnReaction = new List<string>();
            ListSharedReaction = new List<string>();
        }

        public void BeginRefresh()
        {
            ListGrantedBeforeRefresh.Clear();
            ListGrantedBeforeRefresh.AddRange(ListGranted);
            ListGranted.Clear();
            ListFoeTurnReaction.Clear();
            HadSharedReaction = ListSharedReaction.Count > 0;
            ListSharedReaction.Clear();
        }

        // One more reaction, for any one of those granted this way.
        public void GrantShared(string ReactionName)
        {
            if (!ListSharedReaction.Contains(ReactionName))
            {
                ListSharedReaction.Add(ReactionName);
            }
        }

        // The reaction gained at the start of the turn of each foe can be used for this one, among others.
        public void GrantInFoeTurns(string ReactionName)
        {
            if (!ListFoeTurnReaction.Contains(ReactionName))
            {
                ListFoeTurnReaction.Add(ReactionName);
            }
        }

        // Another creature starts its turn: the reaction gained in the turn before is lost.
        public void StartOtherTurn(bool IsFoeTurn)
        {
            HasFoeTurnReaction = IsFoeTurn;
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
            if (ListSharedReaction.Count == 0)
            {
                HasSharedReaction = false;
            }
            else if (!HadSharedReaction)
            {
                HasSharedReaction = true;
            }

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
            HasFoeTurnReaction = false;
            if (!LosesReaction)
            {
                ListLeft.AddRange(ListGranted);
            }
        }

        public void LoseAll()
        {
            ListLeft.Clear();
            HasSharedReaction = false;
            HasFoeTurnReaction = false;
        }

        public bool HasLeft(string ReactionName)
        {
            return ListLeft.Contains(ReactionName) || CanUseInFoeTurn(ReactionName) || CanUseShared(ReactionName);
        }

        // True when the character had an extra reaction left for the one named. The one that is lost with the turn goes first.
        public bool Spend(string ReactionName)
        {
            if (CanUseInFoeTurn(ReactionName))
            {
                HasFoeTurnReaction = false;
                return true;
            }

            if (ListLeft.Remove(ReactionName))
            {
                return true;
            }

            if (CanUseShared(ReactionName))
            {
                HasSharedReaction = false;
                return true;
            }

            return false;
        }

        private bool CanUseShared(string ReactionName)
        {
            return HasSharedReaction && ListSharedReaction.Contains(ReactionName);
        }

        private bool CanUseInFoeTurn(string ReactionName)
        {
            return HasFoeTurnReaction && ListFoeTurnReaction.Contains(ReactionName);
        }
    }
}
