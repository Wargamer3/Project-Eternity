using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class WashBehavior : FurnitureNeedBehavior
    {
        private const string HygieneGoalName = "Hygiene";
        private const string WashBehaviorName = "Wash";
        private const string WashCapabilityName = "Wash";

        public WashBehavior()
            : base(HygieneGoalName, WashBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            WashBehavior Clone = new WashBehavior();
            CopyTo(Clone);
            return Clone;
        }

        /// <summary>
        /// Goes to the picked fixture, then activates the Wash capability on it.
        /// </summary>
        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            if (Params == null)
            {
                return ListStep;
            }

            Vector3 UsePosition;
            BelievedObject BestFixture = PickAIWashFixture(out UsePosition);
            if (BestFixture == null)
            {
                return ListStep;
            }

            PlayerCharacter Owner = Params.Owner;

            ListStep.AddRange(LifePlan.GoTo(Owner, BestFixture.Chunk, UsePosition));
            ActivateLifeCapability(WashCapabilityName, BestFixture, UsePosition, ListStep);

            return StanceSequence.Splice(Owner.Movement.CurrentPose, ListStep);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            NeedSeverity = 0;
            AnswersCriticalNeed = false;
            if (Params == null || Params.Owner == null || Params.Owner.Hygiene < Params.Owner.AI.HygieneBehaviorThreshold)
            {
                return;
            }

            NeedSeverity = CharacterAI.GetNeedSeverity(Params.Owner.Hygiene, Params.Owner.AI.HygieneBehaviorThreshold);
            AnswersCriticalNeed = true;

            Vector3 UsePosition;
            if (PickAIWashFixture(out UsePosition) != null)
            {
                EligibilityWeight = 40;
            }
        }

        /// <summary>
        /// Picks the free reachable fixture that cleans the most, among those the character knows about.
        /// </summary>
        private BelievedObject PickAIWashFixture(out Vector3 UsePosition)
        {
            PlayerCharacter Owner = Params.Owner;
            BelievedObject BestFixture = null;
            int BestHygiene = 0;
            UsePosition = Vector3.Zero;
            if (Owner == null || Owner.AI.Belief == null || Owner.SharedMapContex == null)
            {
                return BestFixture;
            }

            foreach (BelievedObject KnownFixture in Owner.AI.Belief.ListObject)
            {
                if (!IsWashFixture(KnownFixture) || KnownFixture.Chunk == null)
                {
                    continue;
                }

                if (!IsFurnitureFree(KnownFixture, KnownFixture.ApproachPosition))
                {
                    Owner.Orders.FurnitureUnavailable = true;
                    continue;
                }

                Vector3 ApproachPosition;
                string FixtureName;
                if (KnownFixture.Furniture == null)
                {
                    ApproachPosition = KnownFixture.LocalPosition;
                    FixtureName = KnownFixture.Tag;
                }
                else
                {
                    ApproachPosition = KnownFixture.ApproachPosition;
                    FixtureName = KnownFixture.Furniture.Interaction;
                }

                List<AutomatedAction> ListTravel = LifePlan.GoTo(Owner, KnownFixture.Chunk, ApproachPosition);
                if (!LifePlan.HasRouteTo(Owner, KnownFixture.Chunk, ApproachPosition, ListTravel))
                {
                    continue;
                }

                CatalogItem FixtureCatalogItem = BuildCatalog.Find(FixtureName);
                int FixtureHygiene = 0;
                if (FixtureCatalogItem != null)
                {
                    FixtureHygiene = FixtureCatalogItem.Hygiene;
                }

                if (FixtureHygiene <= BestHygiene)
                {
                    continue;
                }

                BestFixture = KnownFixture;
                BestHygiene = FixtureHygiene;
                UsePosition = ApproachPosition;
            }

            return BestFixture;
        }

        private static bool IsWashFixture(BelievedObject KnownObject)
        {
            return KnownObject != null && KnownObject.Kind == WorldMarkerKind.Object && FurniturePrivacy.IsWashFixture(KnownObject.Tag);
        }
    }
}
