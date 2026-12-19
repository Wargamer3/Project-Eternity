using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class EatingBehavior : FurnitureNeedBehavior
    {
        public const string EatGoal = "Eat";

        protected EatingBehavior(string BehaviorName)
            : base(EatGoal, BehaviorName)
        {
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (Params == null)
            {
                return new List<AutomatedAction>();
            }
            else
            {
                return GetKnownFoodPlan();
            }
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            NeedSeverity = 0;
            AnswersCriticalNeed = false;
            if (Params == null || Params.Owner == null || Params.Owner.Hunger < Params.Owner.AI.HungerBehaviorThreshold)
            {
                return;
            }

            NeedSeverity = CharacterAI.GetNeedSeverity(Params.Owner.Hunger, Params.Owner.AI.HungerBehaviorThreshold);
            AnswersCriticalNeed = true;
            if (HasKnownFoodPlan())
            {
                EligibilityWeight = 40;
            }
        }

        protected bool HasKnownFoodPlan()
        {
            foreach (AutomatedAction PlannedStep in GetKnownFoodPlan())
            {
                if (PlannedStep.ActionName == "Eat")
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Food carried first, then food the character has seen, then a fridge.
        /// </summary>
        protected List<AutomatedAction> GetKnownFoodPlan()
        {
            PlayerCharacter Owner = Params.Owner;
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Owner == null)
            {
                return ListSteps;
            }

            if (Owner.Inventory.FindCarriedFood(out string CarriedFood))
            {
                ListSteps.Add(new EatMealAction(Owner, CarriedFood));
                return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
            }

            if (Owner.AI.Belief == null || Owner.SharedMapContex == null)
            {
                return ListSteps;
            }

            foreach (BelievedObject KnownFood in Owner.AI.Belief.ListObject)
            {
                if (!IsKnownFoodSource(KnownFood))
                {
                    continue;
                }

                Vector3 PickupPosition = KnownFood.LocalPosition;
                if (Owner.Animation.BodyModel != null && KnownFood.Furniture == null && KnownFood.Tag != "Jerky")
                {
                    PickupPosition = PickupMotion.Approach(Owner, KnownFood);
                }

                List<AutomatedAction> ListTravel = LifePlan.GoTo(Owner, KnownFood.Chunk, PickupPosition);
                if (!LifePlan.HasRouteTo(Owner, KnownFood.Chunk, PickupPosition, ListTravel))
                {
                    continue;
                }

                ListSteps.AddRange(ListTravel);
                string FoodName;
                if (KnownFood.Tag == "Jerky")
                {
                    FoodName = "Jerky";
                    ListSteps.Add(new OpenContainerAction(Owner));
                }
                else
                {
                    FoodName = KnownFood.Name;
                }

                ListSteps.Add(new TakeItemAction(Owner, KnownFood, FoodName));
                ListSteps.Add(new EatMealAction(Owner, FoodName));
                return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
            }

            foreach (BelievedObject KnownFridge in Owner.AI.Belief.ListObject)
            {
                if (!IsKnownFridge(KnownFridge))
                {
                    continue;
                }

                if (!IsFurnitureFree(KnownFridge, KnownFridge.ApproachPosition))
                {
                    Owner.Orders.FurnitureUnavailable = true;
                    continue;
                }

                List<AutomatedAction> ListTravel = LifePlan.GoTo(Owner, KnownFridge.Chunk, KnownFridge.ApproachPosition);
                if (!LifePlan.HasRouteTo(Owner, KnownFridge.Chunk, KnownFridge.ApproachPosition, ListTravel))
                {
                    continue;
                }

                ListSteps.AddRange(ListTravel);
                ActivateLifeCapability("Eat", KnownFridge, KnownFridge.ApproachPosition, ListSteps);
                return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
            }

            return ListSteps;
        }

        private static bool IsKnownFoodSource(BelievedObject KnownObject)
        {
            if (KnownObject == null || KnownObject.Kind != WorldMarkerKind.Object)
            {
                return false;
            }

            return KnownObject.Tag == "Food" || (!string.IsNullOrEmpty(KnownObject.Tag) && KnownObject.Tag.StartsWith("Food/")) || KnownObject.Tag == "Jerky";
        }

        private static bool IsKnownFridge(BelievedObject KnownObject)
        {
            return KnownObject != null && KnownObject.Kind == WorldMarkerKind.Object && (KnownObject.Tag == "Fridge" || KnownObject.Tag == "Kitchen Fridge");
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

    /// <summary>
    /// Only chosen when the character knows no food it could eat where it lives.
    /// </summary>
    public class GoToRestaurantBehavior : EatingBehavior
    {
        private const string GoToRestaurantBehaviorName = "Go To Restaurant";

        public GoToRestaurantBehavior()
            : base(GoToRestaurantBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            GoToRestaurantBehavior Clone = new GoToRestaurantBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (Params == null)
            {
                return new List<AutomatedAction>();
            }

            return GetRestaurantPlan();
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            NeedSeverity = 0;
            AnswersCriticalNeed = false;
            if (Params == null || Params.Owner == null || Params.Owner.Hunger < Params.Owner.AI.HungerBehaviorThreshold)
            {
                return;
            }

            NeedSeverity = CharacterAI.GetNeedSeverity(Params.Owner.Hunger, Params.Owner.AI.HungerBehaviorThreshold);
            AnswersCriticalNeed = true;
            MapInfo RestaurantChunk;
            Vector3 RestaurantPosition;
            if (!HasKnownFoodPlan() && KnowsRestaurant(out RestaurantChunk, out RestaurantPosition))
            {
                EligibilityWeight = 40;
            }
        }

        private List<AutomatedAction> GetRestaurantPlan()
        {
            PlayerCharacter Owner = Params.Owner;
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Owner == null || Owner.SharedMapContex == null || !KnowsRestaurant(out MapInfo RestaurantChunk, out Vector3 RestaurantPosition))
            {
                return ListSteps;
            }

            List<AutomatedAction> ListTravel = LifePlan.GoTo(Owner, RestaurantChunk, RestaurantPosition);
            if (RestaurantChunk != null && RestaurantChunk != Owner.SharedMapContex.CurrentMapInfo && ListTravel.Count == 0)
            {
                return ListSteps;
            }

            ListSteps.AddRange(ListTravel);
            ListSteps.Add(new EatMealAction(Owner, null));
            return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
        }

        public bool KnowsRestaurant(out MapInfo RestaurantChunk, out Vector3 RestaurantPosition)
        {
            PlayerCharacter Owner = Params.Owner;
            RestaurantChunk = null;
            RestaurantPosition = Vector3.Zero;
            if (Owner == null || Owner.AI.Belief == null)
            {
                return false;
            }

            BuildingZone RestaurantZone = BuildingZones.KnownNamed(Owner, "Restaurant");
            if (RestaurantZone != null && RestaurantZone.EntryChunk != null)
            {
                RestaurantChunk = RestaurantZone.EntryChunk;
                RestaurantPosition = RestaurantZone.Entry;
                return true;
            }

            BelievedObject RestaurantMarker = Owner.AI.Belief.FindTagged("Restaurant");
            if (RestaurantMarker != null)
            {
                RestaurantChunk = RestaurantMarker.Chunk;
                RestaurantPosition = RestaurantMarker.LocalPosition;
                return true;
            }

            RestaurantChunk = Owner.AI.Belief.FindAreaNamed("Restaurant");
            return RestaurantChunk != null;
        }
    }
}
