using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class DungeonMeleeBehavior : DungeonBehavior
    {
        public DungeonMeleeBehavior()
            : base("Fight", "Dungeon Melee")
        {
        }

        public override AIBehavior Copy()
        {
            DungeonMeleeBehavior Clone = new DungeonMeleeBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (Params != null && Params.Owner != null && Params.Owner.DungeonMind != null && Params.Owner.DungeonMind.CanFight)
            {
                EligibilityWeight = 40;
            }
            else
            {
                EligibilityWeight = 0;
            }
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Params != null && Params.Owner != null && Params.Owner.DungeonMind != null)
            {
                ListSteps.Add(new DungeonFightStep(Params.Owner));
            }

            return ListSteps;
        }
    }

    public sealed class DungeonFollowBehavior : DungeonBehavior
    {
        public DungeonFollowBehavior()
            : base("Follow", "Follow Dungeon Leader")
        {
        }

        public override AIBehavior Copy()
        {
            DungeonFollowBehavior Clone = new DungeonFollowBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if ((Params != null && Params.Owner != null && Params.Owner.DungeonMind != null && Params.Owner.DungeonMind.CanFollow == true))
            {
                EligibilityWeight = 1;
            }
            else
            {
                EligibilityWeight = 0;
            }
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if ((Params == null || Params.Owner == null || Params.Owner.DungeonMind == null))
            {
                return new List<AutomatedAction>();
            }
            else
            {
                return new List<AutomatedAction>
                {
                    new DungeonFollowStep(Params.Owner)
                };
            }
        }
    }
}
