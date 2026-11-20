using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class DungeonSpellPositionBehavior : DungeonSpellPositionBehaviorBase
    {
        public override AIBehavior Copy()
        {
            DungeonSpellPositionBehavior Clone = new DungeonSpellPositionBehavior();
            CopyTo(Clone);
            return Clone;
        }
    }

    public sealed class DungeonSpellBehavior : DungeonSpellBehaviorBase
    {
        public override AIBehavior Copy()
        {
            DungeonSpellBehavior Clone = new DungeonSpellBehavior();
            CopyTo(Clone);
            return Clone;
        }
    }

    public sealed class DungeonMeleeBehavior : DungeonMeleeBehaviorBase
    {
        public override AIBehavior Copy()
        {
            DungeonMeleeBehavior Clone = new DungeonMeleeBehavior();
            CopyTo(Clone);
            return Clone;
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
