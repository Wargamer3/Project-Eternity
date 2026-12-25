using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>A Strike made as a reaction. No reaction to a movement is offered until it is over.</summary>
    public sealed class EncounterReactionStrike : EncounterSequence
    {
        public enum Stages { BeginReaction, PlayStrike }

        public readonly StrikeContext Context;
        // What the reaction adds once the Strike is made. Whoever started the Strike activates these skills.
        public readonly List<BaseAutomaticSkill> ListActiveSkill;
        private readonly Skirmish Fight;
        private readonly EncounterStrike ReactionStrike;
        private Stages Stage;
        private bool WasInReaction;

        public EncounterReactionStrike(Skirmish Fight, StrikeContext Context)
        {
            this.Fight = Fight;
            this.Context = Context;
            ListActiveSkill = new List<BaseAutomaticSkill>();
            ReactionStrike = new EncounterStrike(Fight, Context);
            Stage = Stages.BeginReaction;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.BeginReaction)
            {
                WasInReaction = Fight.PlayedAct.InReaction;
                Fight.PlayedAct.InReaction = true;
                Stage = Stages.PlayStrike;
            }

            ReactionStrike.PlayStages();
            if (ReactionStrike.IsComplete)
            {
                Fight.PlayedAct.InReaction = WasInReaction;
                IsComplete = true;
            }
        }
    }
}
