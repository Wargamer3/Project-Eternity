using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class TalkBehavior : LifeSimBehavior
    {
        public TalkBehavior()
            : base("Social", "Talk")
        {
            TimeRequired = 4;
        }

        public override AIBehavior Copy()
        {
            TalkBehavior Clone = new TalkBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            throw new NotImplementedException();
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (Params == null)
            {
                return new List<AutomatedAction>();
            }
            else
            {
                return LifePlan.Socialize(Params.Owner);
            }
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            if (Params != null && Params.Owner != null && Params.Owner.Social >= Params.Owner.AI.SocialBehaviorThreshold
                && LifePlan.Socialize(Params.Owner).Exists(ActiveAction => ActiveAction is SocialStep))
            {
                EligibilityWeight = 40;
            }
        }
    }
}
