using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class WashBehavior : LifeSimBehavior
    {
        private const string HygieneGoalName = "Hygiene";
        private const string WashBehaviorName = "Wash";

        public WashBehavior()
            : base(HygieneGoalName, WashBehaviorName)
        {
            TimeRequired = 4;
        }

        public override AIBehavior Copy()
        {
            WashBehavior Clone = new WashBehavior();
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
                return LifePlan.Wash(Params.Owner);
            }
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            if (Params != null && Params.Owner != null && Params.Owner.Hygiene >= Params.Owner.AI.HygieneBehaviorThreshold
                && LifePlan.Wash(Params.Owner).Exists(ActiveAction => ActiveAction is WashAction))
            {
                EligibilityWeight = 40;
            }
        }
    }
}
