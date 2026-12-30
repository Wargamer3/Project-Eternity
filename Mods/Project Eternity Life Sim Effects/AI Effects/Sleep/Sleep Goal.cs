using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class SleepInBedBehavior : FurnitureNeedBehavior
    {
        private const string SleepGoalName = "Sleep";
        private const string SleepBehaviorName = "Sleep In Bed";

        public SleepInBedBehavior()
            : this(SleepBehaviorName)
        {
        }

        protected SleepInBedBehavior(string BehaviorName)
            : base(SleepGoalName, BehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            SleepInBedBehavior Clone = new SleepInBedBehavior();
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
                return GetSleepPlan();
            }
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            NeedSeverity = 0;
            AnswersCriticalNeed = false;
            if (Params == null || Params.Owner == null || Params.Owner.Sleep < Params.Owner.AI.SleepBehaviorThreshold)
            {
                return;
            }

            NeedSeverity = CharacterAI.GetNeedSeverity(Params.Owner.Sleep, Params.Owner.AI.SleepBehaviorThreshold);
            AnswersCriticalNeed = true;
            if (KnowsFreeBed())
            {
                EligibilityWeight = 40;
            }
        }

        /// <summary>
        /// A town resident sleeps in the bed of its own home. Anyone else takes the most comfortable bed it knows.
        /// </summary>
        private List<AutomatedAction> GetSleepPlan()
        {
            PlayerCharacter Owner = Params.Owner;
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            TownPerson Resident = GetResidentAtHomeTown();
            if (Resident != null)
            {
                AddHomeSleepSteps(ListSteps);
                return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
            }

            if (Owner == null || !FindReachableBed(out BelievedObject KnownBed, out int BedComfort))
            {
                return ListSteps;
            }

            Vector3 BedPosition;
            if (KnownBed.Furniture == null)
            {
                BedPosition = KnownBed.LocalPosition;
            }
            else
            {
                BedPosition = KnownBed.ApproachPosition;
            }

            if (KnownBed.Furniture != null && KnownBed.Tag == "King Bed")
            {
                BedPosition = BedMotion.Approach(Owner, KnownBed.Furniture) - KnownBed.Furniture.Position + KnownBed.LocalPosition;
            }

            ListSteps.AddRange(LifePlan.GoTo(Owner, KnownBed.Chunk, BedPosition));
            ActivateLifeCapability("Sleep", KnownBed, BedPosition, ListSteps);
            return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
        }

        protected bool KnowsFreeBed()
        {
            TownPerson Resident = GetResidentAtHomeTown();
            if (Resident == null)
            {
                return FindReachableBed(out BelievedObject KnownBed, out int BedComfort);
            }

            BelievedObject HomeBed = HomeWalk.GetHomeBed(Params.Owner);
            if (HomeBed == null)
            {
                return false;
            }

            if (!IsFurnitureFree(HomeBed, HomeBed.ApproachPosition))
            {
                Params.Owner.Orders.FurnitureUnavailable = true;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Null when the owner is not a town resident currently living in its home town.
        /// </summary>
        protected TownPerson GetResidentAtHomeTown()
        {
            PlayerCharacter Owner = Params.Owner;
            if (Owner == null || TownLife.Book == null || WorldStream.Lots == null || string.IsNullOrEmpty(Owner.TownPersonId))
            {
                return null;
            }

            TownPerson Resident = TownLife.Book.Find(Owner.TownPersonId);
            if (Resident == null || Resident.HomeLotId == 0 || Resident.Traveling)
            {
                return null;
            }

            BuildingZone HomeLot = WorldStream.Lots.Find(Resident.HomeLotId);
            if (HomeLot == null || HomeLot.Town != Resident.Town)
            {
                return null;
            }

            return Resident;
        }

        /// <summary>
        /// Leaves the list empty when the home bed is taken or cannot be reached.
        /// </summary>
        private void AddHomeSleepSteps(List<AutomatedAction> ListSteps)
        {
            PlayerCharacter Owner = Params.Owner;
            BelievedObject HomeBed = HomeWalk.GetHomeBed(Params.Owner);
            if (HomeBed == null)
            {
                return;
            }

            if (!IsFurnitureFree(HomeBed, HomeBed.ApproachPosition))
            {
                Owner.Orders.FurnitureUnavailable = true;
                return;
            }

            if (!HomeWalk.AppendStepsToBed(Owner, HomeBed, ListSteps))
            {
                return;
            }

            ActivateLifeCapability("Sleep", HomeBed, HomeBed.ApproachPosition, ListSteps);
        }

        private bool FindReachableBed(out BelievedObject KnownBed, out int BedComfort)
        {
            PlayerCharacter Owner = Params.Owner;
            KnownBed = null;
            BedComfort = 0;
            if (Owner == null || Owner.AI.Belief == null || Owner.SharedMapContex == null)
            {
                return false;
            }

            int BestComfort = int.MinValue;
            foreach (BelievedObject KnownObject in Owner.AI.Belief.ListObject)
            {
                if (KnownObject == null || KnownObject.Kind != WorldMarkerKind.Object)
                {
                    continue;
                }

                if (KnownObject.Tag != "Tent" && (string.IsNullOrEmpty(KnownObject.Tag) || KnownObject.Tag.IndexOf("Bed", StringComparison.OrdinalIgnoreCase) < 0))
                {
                    continue;
                }

                Vector3 BedPosition;
                string BedName;
                if (KnownObject.Furniture == null)
                {
                    BedPosition = KnownObject.LocalPosition;
                    BedName = KnownObject.Tag;
                }
                else
                {
                    BedPosition = KnownObject.ApproachPosition;
                    BedName = KnownObject.Furniture.Interaction;
                }

                if (!IsFurnitureFree(KnownObject, BedPosition))
                {
                    Owner.Orders.FurnitureUnavailable = true;
                    continue;
                }

                List<AutomatedAction> ListTravel = LifePlan.GoTo(Owner, KnownObject.Chunk, BedPosition);
                if (!LifePlan.HasRouteTo(Owner, KnownObject.Chunk, BedPosition, ListTravel))
                {
                    continue;
                }

                CatalogItem BedCatalogItem = BuildCatalog.Find(BedName);
                int KnownBedComfort = 0;
                if (BedCatalogItem != null)
                {
                    KnownBedComfort = BedCatalogItem.Comfort;
                }

                if (KnownBedComfort <= BestComfort)
                {
                    continue;
                }

                KnownBed = KnownObject;
                BedComfort = KnownBedComfort;
                BestComfort = KnownBedComfort;
            }

            return KnownBed != null;
        }
    }
}
