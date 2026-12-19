using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class WatchTelevisionBehavior : FurnitureNeedBehavior
    {
        private const string FunGoalName = "Fun";
        private const string WatchBehaviorName = "Watch TV";

        public WatchTelevisionBehavior()
            : base(FunGoalName, WatchBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            WatchTelevisionBehavior Clone = new WatchTelevisionBehavior();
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
                return GetWatchTelevisionPlan();
            }
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            NeedSeverity = 0;
            AnswersCriticalNeed = false;
            if (Params == null || Params.Owner == null || Params.Owner.Fun < Params.Owner.AI.FunBehaviorThreshold)
            {
                return;
            }

            NeedSeverity = CharacterAI.GetNeedSeverity(Params.Owner.Fun, Params.Owner.AI.FunBehaviorThreshold);
            if (GetWatchTelevisionPlan().Exists(ActiveAction => ActiveAction is WatchShowAction))
            {
                EligibilityWeight = 40;
            }
        }

        private List<AutomatedAction> GetWatchTelevisionPlan()
        {
            PlayerCharacter Owner = Params.Owner;
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Owner == null || Owner.AI.Belief == null)
            {
                return ListSteps;
            }

            foreach (BelievedObject KnownTelevision in Owner.AI.Belief.ListObject)
            {
                if (!IsTelevision(KnownTelevision) || KnownTelevision.Furniture == null)
                {
                    continue;
                }

                FurnitureItem ScreenCopy;
                List<FurnitureItem> ListKnownFurnitureCopy = CopyKnownFurnitureIn(KnownTelevision.Chunk, KnownTelevision, out ScreenCopy);
                if (ScreenCopy == null)
                {
                    continue;
                }

                float TileSpacing = FurnitureUse.Spacing(KnownTelevision.Chunk);
                if (KnownTelevision.Chunk == Owner.SharedMapContex.CurrentMapInfo && FurnitureUse.CanWatchFrom(ScreenCopy, Owner.Position, Owner.Movement.CurrentPose, TileSpacing))
                {
                    return GetWatchFromHerePlan(KnownTelevision);
                }

                List<UseSpot> ListWatchSpot = FurnitureUse.Choices(ScreenCopy, ListKnownFurnitureCopy, Owner.AI.Belief.ListVisibleCharacter, Owner, TileSpacing);
                foreach (UseSpot WatchSpot in ListWatchSpot)
                {
                    BelievedObject KnownSeat = null;
                    if (WatchSpot.Seat != null)
                    {
                        KnownSeat = FindKnownFurnitureAt(KnownTelevision.Chunk, WatchSpot.Seat.Position);
                    }

                    Vector3 SeatPoint;
                    if (KnownSeat == null)
                    {
                        SeatPoint = WatchSpot.Point;
                    }
                    else
                    {
                        SeatPoint = WatchSpot.Point - KnownSeat.LocalPosition + KnownSeat.Furniture.Position;
                    }

                    if (!IsFurnitureFree(KnownTelevision, WatchSpot.Point))
                    {
                        Owner.Orders.FurnitureUnavailable = true;
                        continue;
                    }

                    if (KnownSeat != null && !FurnitureUse.Available(KnownSeat.Furniture, Owner, SeatPoint))
                    {
                        continue;
                    }

                    Vector3 ApproachPosition = WatchSpot.Point;
                    if (KnownSeat != null)
                    {
                        ApproachPosition = SeatMotion.Approach(KnownSeat.Tag, ApproachPosition, KnownSeat.Angle, KnownSeat.Length, KnownSeat.Width, KnownSeat.Chunk);
                    }

                    List<AutomatedAction> ListTravel = LifePlan.GoTo(Owner, KnownTelevision.Chunk, ApproachPosition);
                    if (!LifePlan.HasRouteTo(Owner, KnownTelevision.Chunk, ApproachPosition, ListTravel))
                    {
                        continue;
                    }

                    ListSteps.AddRange(ListTravel);
                    if (KnownTelevision.State != PassageState.Open)
                    {
                        ActivateLifeCapability("Open TV", KnownTelevision, WatchSpot.Point, ListSteps);
                    }

                    LifeSimStep WatchStep = new WatchShowAction(Owner, WatchSpot.Sitting, 10, 20).AtFurniture(KnownTelevision, WatchSpot.Point);
                    if (KnownSeat != null)
                    {
                        WatchStep.AtSeat(KnownSeat.Furniture, SeatPoint);
                    }

                    ListSteps.Add(WatchStep);
                    return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
                }
            }

            return ListSteps;
        }

        /// <summary>
        /// The owner already sees the screen from where it stands or sits, so it stays there.
        /// </summary>
        private List<AutomatedAction> GetWatchFromHerePlan(BelievedObject KnownTelevision)
        {
            PlayerCharacter Owner = Params.Owner;
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (KnownTelevision.State != PassageState.Open)
            {
                ActivateLifeCapability("Open TV", KnownTelevision, Owner.Position, ListSteps);
            }

            LifeSimStep WatchStep = new WatchShowAction(Owner, true, 10, 20).AtFurniture(KnownTelevision, Owner.Position);
            if (Owner.Movement.Seating.Active && Owner.Movement.Seating.Chair != null)
            {
                FurnitureItem CurrentChair = Owner.Movement.Seating.Chair.Furniture;
                WatchStep.AtSeat(CurrentChair, Owner.Movement.Seating.Chair.Point - ChunkOrigin.PieceToChunk(Owner.Movement.Seating.Chair.Map, CurrentChair, CurrentChair.Position) + CurrentChair.Position);
            }

            foreach (BelievedObject KnownSeat in Owner.AI.Belief.ListObject)
            {
                if (KnownSeat.Chunk != KnownTelevision.Chunk || KnownSeat.Furniture == null || !IsKnownSeat(KnownSeat))
                {
                    continue;
                }

                CatalogItem SeatCatalogItem = BuildCatalog.Find(KnownSeat.Tag);
                foreach (Vector3 SeatSpot in FurnitureUse.SeatSpots(KnownSeat.LocalPosition, KnownSeat.Width, KnownSeat.Length, KnownSeat.Angle, SeatCatalogItem))
                {
                    if (GroundController.IsAtGroundDestination(Owner.Position, SeatSpot, 1f))
                    {
                        WatchStep.AtSeat(KnownSeat.Furniture, SeatSpot - KnownSeat.LocalPosition + KnownSeat.Furniture.Position);
                    }
                }
            }

            ListSteps.Add(WatchStep);
            return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
        }

        /// <summary>
        /// Rebuilds the room from what the owner believes, so furniture it has not seen cannot be chosen.
        /// </summary>
        private List<FurnitureItem> CopyKnownFurnitureIn(MapInfo Chunk, BelievedObject KnownTelevision, out FurnitureItem ScreenCopy)
        {
            List<FurnitureItem> ListKnownFurnitureCopy = new List<FurnitureItem>();
            ScreenCopy = null;
            foreach (BelievedObject KnownObject in Params.Owner.AI.Belief.ListObject)
            {
                if (KnownObject == null || KnownObject.Chunk != Chunk || KnownObject.Kind != WorldMarkerKind.Object)
                {
                    continue;
                }

                FurnitureItem KnownFurnitureCopy = new FurnitureItem();
                KnownFurnitureCopy.Interaction = KnownObject.Tag;
                KnownFurnitureCopy.Position = KnownObject.LocalPosition;
                KnownFurnitureCopy.Width = KnownObject.Width;
                KnownFurnitureCopy.Length = KnownObject.Length;
                KnownFurnitureCopy.Angle = KnownObject.Angle;
                KnownFurnitureCopy.Floor = KnownObject.Floor;
                ListKnownFurnitureCopy.Add(KnownFurnitureCopy);
                if (KnownObject == KnownTelevision)
                {
                    ScreenCopy = KnownFurnitureCopy;
                }
            }

            return ListKnownFurnitureCopy;
        }

        private BelievedObject FindKnownFurnitureAt(MapInfo Chunk, Vector3 FurniturePosition)
        {
            foreach (BelievedObject KnownObject in Params.Owner.AI.Belief.ListObject)
            {
                if (KnownObject.Chunk == Chunk && KnownObject.Furniture != null && KnownObject.LocalPosition == FurniturePosition)
                {
                    return KnownObject;
                }
            }

            return null;
        }

        private static bool IsTelevision(BelievedObject KnownObject)
        {
            return KnownObject != null && KnownObject.Kind == WorldMarkerKind.Object && (KnownObject.Tag == "Television" || KnownObject.Tag == "Wall Television");
        }
    }

    public class SitForComfortBehavior : FurnitureNeedBehavior
    {
        private const string ComfortGoalName = "Comfort";
        private const string SitBehaviorName = "Sit For Comfort";

        public SitForComfortBehavior()
            : base(ComfortGoalName, SitBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            SitForComfortBehavior Clone = new SitForComfortBehavior();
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
                return GetSitPlan();
            }
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            NeedSeverity = 0;
            AnswersCriticalNeed = false;
            if (Params == null || Params.Owner == null || Params.Owner.Comfort < Params.Owner.AI.ComfortBehaviorThreshold)
            {
                return;
            }

            NeedSeverity = CharacterAI.GetNeedSeverity(Params.Owner.Comfort, Params.Owner.AI.ComfortBehaviorThreshold);
            if (KnowsFreeSeat(out BelievedObject FreeSeat))
            {
                EligibilityWeight = 40;
            }
        }

        public bool KnowsFreeSeat(out BelievedObject FreeSeat)
        {
            PlayerCharacter Owner = Params.Owner;
            FreeSeat = null;
            if (Owner == null || Owner.AI.Belief == null)
            {
                return false;
            }

            foreach (BelievedObject KnownSeat in Owner.AI.Belief.ListObject)
            {
                if (!IsKnownSeat(KnownSeat))
                {
                    continue;
                }

                if (IsSeatFull(KnownSeat))
                {
                    Owner.Orders.FurnitureUnavailable = true;
                    continue;
                }

                FreeSeat = KnownSeat;
                return true;
            }

            return false;
        }

        private List<AutomatedAction> GetSitPlan()
        {
            PlayerCharacter Owner = Params.Owner;
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Owner == null || Owner.AI.Belief == null)
            {
                return ListSteps;
            }

            foreach (BelievedObject KnownSeat in Owner.AI.Belief.ListObject)
            {
                if (!IsKnownSeat(KnownSeat))
                {
                    continue;
                }

                // Already seated on it: she keeps her place instead of standing to walk to its approach and sitting down again.
                if (Owner.Movement.Seating.SitsOn(KnownSeat.Furniture) && Owner.Movement.Seating.Chair.Map == KnownSeat.Chunk)
                {
                    ActivateLifeCapability("Sit", KnownSeat, Owner.Movement.Seating.Chair.Point, ListSteps);
                    return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
                }

                if (IsSeatFull(KnownSeat))
                {
                    Owner.Orders.FurnitureUnavailable = true;
                    continue;
                }

                CatalogItem SeatCatalogItem = BuildCatalog.Find(KnownSeat.Tag);
                foreach (Vector3 SeatSpot in FurnitureUse.SeatSpots(KnownSeat.LocalPosition, KnownSeat.Width, KnownSeat.Length, KnownSeat.Angle, SeatCatalogItem))
                {
                    if (!IsFurnitureFree(KnownSeat, SeatSpot))
                    {
                        Owner.Orders.FurnitureUnavailable = true;
                        continue;
                    }

                    if (FurnitureUse.Taken(SeatSpot, KnownSeat.Chunk, Owner.AI.Belief.ListVisibleCharacter, Owner, FurnitureUse.Spacing(KnownSeat.Chunk)))
                    {
                        continue;
                    }

                    Vector3 ApproachPosition = SeatMotion.Approach(KnownSeat.Tag, SeatSpot, KnownSeat.Angle, KnownSeat.Length, KnownSeat.Width, KnownSeat.Chunk);
                    List<AutomatedAction> ListTravel = LifePlan.GoTo(Owner, KnownSeat.Chunk, ApproachPosition);
                    if (!LifePlan.HasRouteTo(Owner, KnownSeat.Chunk, ApproachPosition, ListTravel))
                    {
                        continue;
                    }

                    ListSteps.AddRange(ListTravel);
                    ActivateLifeCapability("Sit", KnownSeat, SeatSpot, ListSteps);
                    return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
                }
            }

            return ListSteps;
        }

        /// <summary>
        /// Only seats in the owner's own chunk are checked: it cannot see who sits elsewhere.
        /// </summary>
        private bool IsSeatFull(BelievedObject KnownSeat)
        {
            PlayerCharacter Owner = Params.Owner;
            if (KnownSeat.Chunk == null || Owner.SharedMapContex == null || Owner.SharedMapContex.CurrentMapInfo != KnownSeat.Chunk)
            {
                return false;
            }

            CatalogItem SeatCatalogItem = BuildCatalog.Find(KnownSeat.Tag);
            List<Vector3> ListSeatSpot = FurnitureUse.SeatSpots(KnownSeat.LocalPosition, KnownSeat.Width, KnownSeat.Length, KnownSeat.Angle, SeatCatalogItem);
            foreach (Vector3 SeatSpot in ListSeatSpot)
            {
                if (FurnitureUse.Taken(SeatSpot, KnownSeat.Chunk, Owner.AI.Belief.ListVisibleCharacter, Owner, FurnitureUse.Spacing(KnownSeat.Chunk)))
                {
                    continue;
                }

                if (IsFurnitureFree(KnownSeat, SeatSpot))
                {
                    return false;
                }
            }

            return ListSeatSpot.Count > 0;
        }
    }
}
