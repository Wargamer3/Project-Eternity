using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class WatchTelevisionBehavior : LifeSimBehavior
    {
        private const string FunGoalName = "Fun";
        private const string WatchBehaviorName = "Watch TV";

        public WatchTelevisionBehavior()
            : base(FunGoalName, WatchBehaviorName)
        {
            TimeRequired = 10;
        }

        public override AIBehavior Copy()
        {
            WatchTelevisionBehavior Clone = new WatchTelevisionBehavior();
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
                return LifePlan.WatchTelevision(Params.Owner);
            }
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            if (Params != null && Params.Owner != null && Params.Owner.Fun >= Params.Owner.AI.FunBehaviorThreshold
                && LifePlan.WatchTelevision(Params.Owner).Exists(ActiveAction => ActiveAction is WatchShowAction))
            {
                EligibilityWeight = 40;
            }
        }
    }

    public class SitForComfortBehavior : LifeSimBehavior
    {
        private const string ComfortGoalName = "Comfort";
        private const string SitBehaviorName = "Sit For Comfort";

        public SitForComfortBehavior()
            : base(ComfortGoalName, SitBehaviorName)
        {
            TimeRequired = 1;
        }

        public override AIBehavior Copy()
        {
            SitForComfortBehavior Clone = new SitForComfortBehavior();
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
                return LifePlan.SitForComfort(Params.Owner);
            }
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            if (Params != null && Params.Owner != null && Params.Owner.Comfort >= Params.Owner.AI.ComfortBehaviorThreshold && LifePlan.KnowsSeat(Params.Owner, out BelievedObject Seat))
            {
                EligibilityWeight = 40;
            }
        }
    }
}
