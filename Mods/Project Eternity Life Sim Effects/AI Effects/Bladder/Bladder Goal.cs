using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class UseToiletBehavior : FurnitureNeedBehavior
    {
        public UseToiletBehavior()
            : base("Bladder", "Use Toilet")
        {
        }

        public override AIBehavior Copy()
        {
            UseToiletBehavior Clone = new UseToiletBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (Params == null)
            {
                return new List<AutomatedAction>();
            }
            else
            {
                return GetUseToiletPlan();
            }
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            NeedSeverity = 0;
            AnswersCriticalNeed = false;
            if (Params == null || Params.Owner == null || Params.Owner.Bladder < Params.Owner.AI.BladderBehaviorThreshold)
            {
                return;
            }

            NeedSeverity = CharacterAI.GetNeedSeverity(Params.Owner.Bladder, Params.Owner.AI.BladderBehaviorThreshold);
            AnswersCriticalNeed = true;
            if (GetUseToiletPlan().Exists(ActiveAction => ActiveAction is ToiletAction))
            {
                EligibilityWeight = 40;
            }
        }

        private List<AutomatedAction> GetUseToiletPlan()
        {
            PlayerCharacter Owner = Params.Owner;
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Owner == null || Owner.AI.Belief == null || Owner.SharedMapContex == null)
            {
                return ListSteps;
            }

            foreach (BelievedObject KnownToilet in Owner.AI.Belief.ListObject)
            {
                if (KnownToilet == null || KnownToilet.Kind != WorldMarkerKind.Object || KnownToilet.Chunk == null || !FurniturePrivacy.IsToilet(KnownToilet.Tag))
                {
                    continue;
                }

                Vector3 ApproachPosition;
                if (KnownToilet.Furniture == null)
                {
                    ApproachPosition = KnownToilet.LocalPosition;
                }
                else
                {
                    ApproachPosition = KnownToilet.ApproachPosition;
                }

                if (!IsFurnitureFree(KnownToilet, ApproachPosition))
                {
                    Owner.Orders.FurnitureUnavailable = true;
                    continue;
                }

                List<AutomatedAction> ListTravel = LifePlan.GoTo(Owner, KnownToilet.Chunk, ApproachPosition);
                if (!LifePlan.HasRouteTo(Owner, KnownToilet.Chunk, ApproachPosition, ListTravel))
                {
                    continue;
                }

                ListSteps.AddRange(ListTravel);
                ActivateLifeCapability("Use Toilet", KnownToilet, ApproachPosition, ListSteps);
                return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
            }

            return ListSteps;
        }
    }
}
