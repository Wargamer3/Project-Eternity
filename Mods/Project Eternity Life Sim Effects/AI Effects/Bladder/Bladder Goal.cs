using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class UseToiletBehavior : LifeSimBehavior
    {
        public UseToiletBehavior()
            : base("Bladder", "Use Toilet")
        {
            TimeRequired = 4;
        }

        public override AIBehavior Copy()
        {
            UseToiletBehavior Clone = new UseToiletBehavior();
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
                return LifePlan.UseToilet(Params.Owner);
            }
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            if (Params != null && Params.Owner != null && Params.Owner.Bladder >= Params.Owner.AI.BladderBehaviorThreshold
                && LifePlan.UseToilet(Params.Owner).Exists(ActiveAction => ActiveAction is ToiletAction))
            {
                EligibilityWeight = 40;
            }
        }
    }
}
