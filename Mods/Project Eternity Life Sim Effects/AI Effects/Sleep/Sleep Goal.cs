using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class SleepInBedBehavior : LifeSimBehavior
    {
        private const string SleepGoalName = "Sleep";
        private const string SleepBehaviorName = "Sleep In Bed";

        public SleepInBedBehavior()
            : base(SleepGoalName, SleepBehaviorName)
        {
            TimeRequired = 8;
        }

        public override AIBehavior Copy()
        {
            SleepInBedBehavior Clone = new SleepInBedBehavior();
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
                return LifePlan.Sleep(Params.Owner);
            }
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            if (Params != null && Params.Owner != null && Params.Owner.Sleep >= Params.Owner.AI.SleepBehaviorThreshold && LifePlan.KnowsBed(Params.Owner, out BelievedObject Bed))
            {
                EligibilityWeight = 40;
            }
        }
    }
}
