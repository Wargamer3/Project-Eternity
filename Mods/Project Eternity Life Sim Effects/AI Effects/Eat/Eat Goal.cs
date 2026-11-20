using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class EatingBehavior : LifeSimBehavior
    {
        public const string EatGoal = "Eat";

        protected EatingBehavior(string BehaviorName)
            : base(EatGoal, BehaviorName)
        {
            TimeRequired = 1;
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
                return LifePlan.EatFood(Params.Owner);
            }
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            if (Params != null && Params.Owner != null && Params.Owner.Hunger >= Params.Owner.AI.HungerBehaviorThreshold
                && LifePlan.EatFood(Params.Owner).Exists(ActiveAction => ActiveAction.ActionName == "Eat"))
            {
                EligibilityWeight = 40;
            }
        }
    }

    public class EatFoodBehavior : EatingBehavior
    {
        private const string EatFoodBehaviorName = "Eat Food";

        public EatFoodBehavior()
            : base(EatFoodBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            EatFoodBehavior Clone = new EatFoodBehavior();
            CopyTo(Clone);
            return Clone;
        }
    }

    public class EatJerkyBehavior : EatingBehavior
    {
        private const string EatJerkyBehaviorName = "Eat Jerky";

        public EatJerkyBehavior()
            : base(EatJerkyBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            EatJerkyBehavior Clone = new EatJerkyBehavior();
            CopyTo(Clone);
            return Clone;
        }
    }

    public class GoToRestaurantBehavior : LifeSimBehavior
    {
        private const string GoToRestaurantBehaviorName = "Go To Restaurant";

        private bool CanEat;

        public GoToRestaurantBehavior()
            : base(EatingBehavior.EatGoal, GoToRestaurantBehaviorName)
        {
            TimeRequired = 10;
        }

        public override AIBehavior Copy()
        {
            GoToRestaurantBehavior Clone = new GoToRestaurantBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public void Execute()
        {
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

            return LifePlan.Restaurant(Params.Owner);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            MapInfo Chunk;
            Vector3 Place;
            CanEat = Params != null && Params.Owner != null && Params.Owner.Hunger >= Params.Owner.AI.HungerBehaviorThreshold && !LifePlan.HasKnownFoodPlan(Params.Owner)
                && LifePlan.KnowsRestaurant(Params.Owner, out Chunk, out Place);

            if (CanEat)
            {
                EligibilityWeight = 40;
            }
            else
            {
                EligibilityWeight = 0;
            }
        }
    }
}
