using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Runs the egg errand of an Outpost match: to the base for an egg, then to an outpost that can take it. The match picks
    // the egg up and sets it down as the bot walks in.
    public class HatchEggBehavior : LifeSimBehavior
    {
        const int ErrandWeight = 4;

        public HatchEggBehavior()
            : base("Hatch Egg", "Hatch Egg")
        {
        }

        public override AIBehavior Copy()
        {
            HatchEggBehavior Clone = new HatchEggBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            ArenaFighter Bot = ArenaBotAI.GetBotAI(Map, Params.Owner);
            if (Bot == null)
            {
                return new List<AutomatedAction>();
            }

            WorldArea Destination = ArenaBotAI.GetEggDestinationAI(Map.Arena.Match, Bot);
            if (Destination == null)
            {
                return new List<AutomatedAction>();
            }

            Vector3 Feet;
            MapInfo Chunk = ArenaGround.GetChunkAt(Destination.GetCenter(), out Feet);
            List<AutomatedAction> ListSteps = LifePlan.GoTo(Params.Owner, Chunk, Feet);
            return StanceSequence.Splice(Params.Owner.Movement.CurrentPose, ListSteps);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            ArenaFighter Bot = ArenaBotAI.GetBotAI(Map, Params.Owner);
            if (Bot == null || !MatchRole.Accepts(Params.Owner, BehaviorName) || ArenaBotAI.GetEggDestinationAI(Map.Arena.Match, Bot) == null)
            {
                EligibilityWeight = 0;
            }
            else
            {
                EligibilityWeight = ErrandWeight;
            }
        }
    }
}
