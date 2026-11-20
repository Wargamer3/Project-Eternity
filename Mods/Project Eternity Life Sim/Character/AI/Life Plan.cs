using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class LifePlan
    {
        public static List<AutomatedAction> EatJerky(PlayerCharacter Owner)
        {
            return EatFood(Owner);
        }

        public static List<AutomatedAction> EatFood(PlayerCharacter Owner)
        {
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

            if (Owner.AI.Belief != null && Owner.SharedMapContex != null)
            {
                foreach (BelievedObject ActiveObject in Owner.AI.Belief.ListObject)
                {
                    if (!IsKnownFoodSource(ActiveObject))
                    {
                        continue;
                    }

                    Vector3 PickupPosition = ActiveObject.LocalPosition;
                    if (Owner.Animation.BodyModel != null && ActiveObject.Furniture == null && ActiveObject.Tag != "Jerky")
                    {
                        PickupPosition = PickupMotion.Approach(Owner, ActiveObject);
                    }
                    List<AutomatedAction> ListTravel = GoTo(Owner, ActiveObject.Chunk, PickupPosition);
                    if (!HasRouteTo(Owner, ActiveObject.Chunk, PickupPosition, ListTravel))
                    {
                        continue;
                    }

                    ListSteps.AddRange(ListTravel);
                    string FoodName;
                    if (ActiveObject.Tag == "Jerky")
                    {
                        FoodName = "Jerky";
                    }
                    else
                    {
                        FoodName = ActiveObject.Name;
                    }
                    if (ActiveObject.Tag == "Jerky")
                    {
                        ListSteps.Add(new OpenContainerAction(Owner));
                    }

                    ListSteps.Add(new TakeItemAction(Owner, ActiveObject, FoodName));
                    ListSteps.Add(new EatMealAction(Owner, FoodName));
                    return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
                }

                foreach (BelievedObject ActiveObject in Owner.AI.Belief.ListObject)
                {
                    if (!IsKnownFridge(ActiveObject) || !Available(Owner, ActiveObject, ActiveObject.ApproachPosition))
                    {
                        continue;
                    }

                    List<AutomatedAction> ListTravel = GoTo(Owner, ActiveObject.Chunk, ActiveObject.ApproachPosition);
                    if (!HasRouteTo(Owner, ActiveObject.Chunk, ActiveObject.ApproachPosition, ListTravel))
                    {
                        continue;
                    }

                    ListSteps.AddRange(ListTravel);
                    ListSteps.Add(new EatMealAction(Owner, null).AtFurniture(ActiveObject, ActiveObject.ApproachPosition));
                    return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
                }
            }

            return ListSteps;
        }

        static bool IsKnownFoodSource(BelievedObject Object)
        {
            return Object != null && Object.Kind == WorldMarkerKind.Object && (Object.Tag == "Food" || (!string.IsNullOrEmpty(Object.Tag) && Object.Tag.StartsWith("Food/")) || Object.Tag == "Jerky");
        }

        static bool IsKnownFridge(BelievedObject Object)
        {
            return Object != null && Object.Kind == WorldMarkerKind.Object && (Object.Tag == "Fridge" || Object.Tag == "Kitchen Fridge");
        }

        public static List<AutomatedAction> Restaurant(PlayerCharacter Owner)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Owner == null || Owner.SharedMapContex == null || !KnowsRestaurant(Owner, out MapInfo Chunk, out Vector3 Place))
            {
                return ListSteps;
            }

            List<AutomatedAction> ListTravel = GoTo(Owner, Chunk, Place);
            if (Chunk != null && Chunk != Owner.SharedMapContex.CurrentMapInfo && ListTravel.Count == 0)
            {
                return ListSteps;
            }

            ListSteps.AddRange(ListTravel);
            ListSteps.Add(new EatMealAction(Owner, null));
            return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
        }

        public static bool HasKnownFoodPlan(PlayerCharacter Owner)
        {
            return Owner != null && EatFood(Owner).Exists(ActiveAction => ActiveAction.ActionName == "Eat");
        }

        public static List<AutomatedAction> Socialize(PlayerCharacter Owner)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Owner == null || Owner.AI.Belief == null)
            {
                return ListSteps;
            }

            float BestDistance = float.MaxValue;
            foreach (PlayerCharacter ActiveCharacter in Owner.AI.Belief.ListVisibleCharacter)
            {
                if (!SocialStep.CanMeet(Owner, ActiveCharacter))
                {
                    continue;
                }

                float Distance = Vector3.DistanceSquared(Owner.Position, ActiveCharacter.Position);
                if (Distance >= BestDistance)
                {
                    continue;
                }

                List<AutomatedAction> ListCandidate = Meet(Owner, ActiveCharacter, SocialKind.Talk);
                if (ListCandidate.Count == 0)
                {
                    continue;
                }

                ListSteps = ListCandidate;
                BestDistance = Distance;
            }

            return ListSteps;
        }

        public static List<AutomatedAction> Meet(PlayerCharacter Owner, PlayerCharacter Other, SocialKind Kind)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!SocialStep.CanMeet(Owner, Other))
            {
                return ListSteps;
            }

            if (!SocialStep.InReach(Owner, Other))
            {
                MapInfo Chunk;
                if (Other.SharedMapContex == null)
                {
                    Chunk = null;
                }
                else
                {
                    Chunk = Other.SharedMapContex.CurrentMapInfo;
                }
                if (Chunk == null)
                {
                    return ListSteps;
                }

                Vector3[] ArrayOffsets = { new Vector3(20f, 0f, 0f), new Vector3(-20f, 0f, 0f),
                    new Vector3(0f, 20f, 0f), new Vector3(0f, -20f, 0f) };
                bool Found = false;
                foreach (Vector3 ActiveOffset in ArrayOffsets)
                {
                    Vector3 Spot = Other.Position + ActiveOffset;
                    List<AutomatedAction> ListTravel = GoTo(Owner, Chunk, Spot);
                    if (!HasRouteTo(Owner, Chunk, Spot, ListTravel))
                    {
                        continue;
                    }

                    ListSteps.AddRange(ListTravel);
                    Found = true;
                    break;
                }

                if (!Found)
                {
                    return ListSteps;
                }
            }

            ListSteps.Add(new SocialStep(Owner, Other, Kind));
            return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
        }

        public static List<AutomatedAction> Wash(PlayerCharacter Owner)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Owner == null || Owner.AI.Belief == null || Owner.SharedMapContex == null)
            {
                return ListSteps;
            }

            BelievedObject BestFixture = null;
            int BestHygiene = 0;
            Vector3 BestApproach = Vector3.Zero;
            foreach (BelievedObject ActiveObject in Owner.AI.Belief.ListObject)
            {
                if (!IsWashFixture(ActiveObject) || ActiveObject.Chunk == null || !Available(Owner, ActiveObject, ActiveObject.ApproachPosition))
                {
                    continue;
                }

                Vector3 Approach;
                if (ActiveObject.Furniture == null)
                {
                    Approach = ActiveObject.LocalPosition;
                }
                else
                {
                    Approach = ActiveObject.ApproachPosition;
                }
                List<AutomatedAction> ListTravel = GoTo(Owner, ActiveObject.Chunk, Approach);
                if (!HasRouteTo(Owner, ActiveObject.Chunk, Approach, ListTravel))
                {
                    continue;
                }

                string FixtureName;
                if (ActiveObject.Furniture == null)
                {
                    FixtureName = ActiveObject.Tag;
                }
                else
                {
                    FixtureName = ActiveObject.Furniture.Interaction;
                }
                CatalogItem Card = BuildCatalog.Find(FixtureName);
                int FixtureHygiene;
                if (Card == null)
                {
                    FixtureHygiene = 0;
                }
                else
                {
                    FixtureHygiene = Card.Hygiene;
                }
                if (FixtureHygiene <= BestHygiene)
                {
                    continue;
                }

                BestFixture = ActiveObject;
                BestHygiene = FixtureHygiene;
                BestApproach = Approach;
            }

            if (BestFixture == null)
            {
                return ListSteps;
            }

            ListSteps.AddRange(GoTo(Owner, BestFixture.Chunk, BestApproach));
            ListSteps.Add(new WashAction(Owner, BestHygiene * 5).AtFurniture(BestFixture, BestApproach));
            return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
        }

        static bool IsWashFixture(BelievedObject Object)
        {
            return Object != null && Object.Kind == WorldMarkerKind.Object && FurniturePrivacy.IsWashFixture(Object.Tag);
        }

        public static List<AutomatedAction> UseToilet(PlayerCharacter Owner)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Owner == null || Owner.AI.Belief == null || Owner.SharedMapContex == null)
            {
                return ListSteps;
            }

            foreach (BelievedObject ActiveObject in Owner.AI.Belief.ListObject)
            {
                if (ActiveObject == null || ActiveObject.Kind != WorldMarkerKind.Object || ActiveObject.Chunk == null || !FurniturePrivacy.IsToilet(ActiveObject.Tag))
                {
                    continue;
                }

                Vector3 Approach;
                if (ActiveObject.Furniture == null)
                {
                    Approach = ActiveObject.LocalPosition;
                }
                else
                {
                    Approach = ActiveObject.ApproachPosition;
                }
                if (!Available(Owner, ActiveObject, Approach))
                {
                    continue;
                }

                List<AutomatedAction> ListTravel = GoTo(Owner, ActiveObject.Chunk, Approach);
                if (!HasRouteTo(Owner, ActiveObject.Chunk, Approach, ListTravel))
                {
                    continue;
                }

                ListSteps.AddRange(ListTravel);
                ListSteps.Add(new ToiletAction(Owner).AtFurniture(ActiveObject, Approach));
                return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
            }

            return ListSteps;
        }

        public static List<AutomatedAction> Sleep(PlayerCharacter Owner)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Owner == null || !TryFindReachableBed(Owner, out BelievedObject Bed, out int Comfort))
            {
                return ListSteps;
            }

            Vector3 BedPosition;
            if (Bed.Furniture == null)
            {
                BedPosition = Bed.LocalPosition;
            }
            else
            {
                BedPosition = Bed.ApproachPosition;
            }
            if (Bed.Furniture != null && Bed.Tag == "King Bed")
            {
                BedPosition = BedMotion.Approach(Owner, Bed.Furniture) - Bed.Furniture.Position + Bed.LocalPosition;
            }
            List<AutomatedAction> ListTravel = GoTo(Owner, Bed.Chunk, BedPosition);
            ListSteps.AddRange(ListTravel);
            ListSteps.Add(new SleepInBedAction(Owner, Comfort).AtFurniture(Bed, BedPosition));
            return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
        }

        public static List<AutomatedAction> WatchTelevision(PlayerCharacter Owner)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Owner == null || Owner.AI.Belief == null)
            {
                return ListSteps;
            }

            foreach (BelievedObject ActiveObject in Owner.AI.Belief.ListObject)
            {
                if (!IsTelevision(ActiveObject) || ActiveObject.Furniture == null)
                {
                    continue;
                }

                FurnitureItem Screen;
                List<FurnitureItem> ListKnownFurniture = KnownFurnitureIn(Owner, ActiveObject.Chunk, ActiveObject, out Screen);
                if (Screen == null)
                {
                    continue;
                }

                float Tile = FurnitureUse.Spacing(ActiveObject.Chunk);
                if (ActiveObject.Chunk == Owner.SharedMapContex.CurrentMapInfo && FurnitureUse.CanWatchFrom(Screen, Owner.Position, Owner.Movement.CurrentPose, Tile))
                {
                    if (ActiveObject.State != PassageState.Open)
                    {
                        ListSteps.Add(new ScreenPowerAction(Owner, ActiveObject.Furniture, true, ActiveObject.Chunk).AtFurniture(ActiveObject, Owner.Position));
                    }

                    LifeSimStep Watch = new WatchShowAction(Owner, true, 10, 20).AtFurniture(ActiveObject, Owner.Position);
                    if (Owner.Movement.Seating.Active && Owner.Movement.Seating.Chair != null)
                    {
                        FurnitureItem Chair = Owner.Movement.Seating.Chair.Furniture;
                        Watch.AtSeat(Chair, Owner.Movement.Seating.Chair.Point - ChunkOrigin.PieceToChunk(Owner.Movement.Seating.Chair.Map, Chair, Chair.Position) + Chair.Position);
                    }
                    foreach (BelievedObject ActiveSeat in Owner.AI.Belief.ListObject)
                    {
                        if (ActiveSeat.Chunk != ActiveObject.Chunk || ActiveSeat.Furniture == null || !KnownSeat(ActiveSeat))
                        {
                            continue;
                        }

                        CatalogItem Card = BuildCatalog.Find(ActiveSeat.Tag);
                        foreach (Vector3 ActivePoint in FurnitureUse.SeatSpots(ActiveSeat.LocalPosition, ActiveSeat.Width, ActiveSeat.Angle, Card.Seats))
                        {
                            if (GroundController.IsAtGroundDestination(Owner.Position, ActivePoint, 1f))
                            {
                                Watch.AtSeat(ActiveSeat.Furniture, ActivePoint - ActiveSeat.LocalPosition + ActiveSeat.Furniture.Position);
                            }
                        }
                    }

                    ListSteps.Add(Watch);
                    return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
                }

                List<UseSpot> ListSpots = FurnitureUse.Choices(Screen, ListKnownFurniture, Owner.AI.Belief.ListVisibleCharacter, Owner, Tile);
                foreach (UseSpot ActiveSpot in ListSpots)
                {
                    BelievedObject Seat;
                    if (ActiveSpot.Seat == null)
                    {
                        Seat = null;
                    }
                    else
                    {
                        Seat = Owner.AI.Belief.ListObject.Find(ActiveKnown => ActiveKnown.Chunk == ActiveObject.Chunk && ActiveKnown.Furniture != null
                            && ActiveKnown.LocalPosition == ActiveSpot.Seat.Position);
                    }
                    Vector3 SeatPoint;
                    if (Seat == null)
                    {
                        SeatPoint = ActiveSpot.Point;
                    }
                    else
                    {
                        SeatPoint = ActiveSpot.Point - Seat.LocalPosition + Seat.Furniture.Position;
                    }
                    if (!Available(Owner, ActiveObject, ActiveSpot.Point) || (Seat != null && !FurnitureUse.Available(Seat.Furniture, Owner, SeatPoint)))
                    {
                        continue;
                    }

                    Vector3 Approach = ActiveSpot.Point;
                    if (Seat != null)
                    {
                        Approach = SeatMotion.Approach(Seat.Tag, Approach, Seat.Angle, Seat.Length);
                    }
                    List<AutomatedAction> ListTravel = GoTo(Owner, ActiveObject.Chunk, Approach);
                    if (!HasRouteTo(Owner, ActiveObject.Chunk, Approach, ListTravel))
                    {
                        continue;
                    }

                    ListSteps.AddRange(ListTravel);
                    if (ActiveObject.State != PassageState.Open)
                    {
                        ListSteps.Add(new ScreenPowerAction(Owner, ActiveObject.Furniture, true, ActiveObject.Chunk).AtFurniture(ActiveObject, ActiveSpot.Point));
                    }

                    LifeSimStep Watch = new WatchShowAction(Owner, ActiveSpot.Sitting, 10, 20).AtFurniture(ActiveObject, ActiveSpot.Point);
                    if (Seat != null)
                    {
                        Watch.AtSeat(Seat.Furniture, SeatPoint);
                    }

                    ListSteps.Add(Watch);
                    return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
                }
            }

            return ListSteps;
        }

        static List<FurnitureItem> KnownFurnitureIn(PlayerCharacter Owner, MapInfo Chunk, BelievedObject Target, out FurnitureItem TargetFurniture)
        {
            List<FurnitureItem> ListKnownFurniture = new List<FurnitureItem>();
            TargetFurniture = null;
            foreach (BelievedObject ActiveObject in Owner.AI.Belief.ListObject)
            {
                if (ActiveObject == null || ActiveObject.Chunk != Chunk || ActiveObject.Kind != WorldMarkerKind.Object)
                {
                    continue;
                }

                FurnitureItem Known = new FurnitureItem();
                Known.Interaction = ActiveObject.Tag;
                Known.Position = ActiveObject.LocalPosition;
                Known.Width = ActiveObject.Width;
                Known.Length = ActiveObject.Length;
                Known.Angle = ActiveObject.Angle;
                Known.Floor = ActiveObject.Floor;
                ListKnownFurniture.Add(Known);
                if (ActiveObject == Target)
                {
                    TargetFurniture = Known;
                }
            }

            return ListKnownFurniture;
        }

        static bool IsTelevision(BelievedObject Object)
        {
            return Object != null && Object.Kind == WorldMarkerKind.Object && (Object.Tag == "Television" || Object.Tag == "Wall Television");
        }

        static bool Available(PlayerCharacter Owner, BelievedObject Object, Vector3 Position)
        {
            bool Available = FurniturePrivacy.BlockingUse(Owner, Object.Chunk, Position) == null && (Object.Furniture == null
                || FurnitureUse.Available(Object.Furniture, Owner, Position - Object.LocalPosition + Object.Furniture.Position));
            if (!Available)
            {
                Owner.Orders.FurnitureUnavailable = true;
            }

            return Available;
        }

        static bool HasRouteTo(PlayerCharacter Owner, MapInfo Chunk, Vector3 Position, List<AutomatedAction> Travel)
        {
            if (Chunk == null || Owner.SharedMapContex == null)
            {
                return true;
            }

            if (Owner.SharedMapContex.CurrentMapInfo != Chunk)
            {
                return Travel.Count > 0;
            }

            foreach (AutomatedAction ActiveAction in Travel)
            {
                FollowPath Path = ActiveAction as FollowPath;
                if (Path != null && Path.Segments.Count > 0)
                {
                    return true;
                }
            }

            return GroundController.IsAtGroundDestination(Owner.Position, Position, 0.1f);
        }

        public static bool KnowsSeat(PlayerCharacter Owner, out BelievedObject Seat)
        {
            Seat = null;
            if (Owner == null || Owner.AI.Belief == null)
            {
                return false;
            }

            foreach (BelievedObject ActiveObject in Owner.AI.Belief.ListObject)
            {
                if (KnownSeat(ActiveObject) && !SeatOccupied(Owner, ActiveObject))
                {
                    Seat = ActiveObject;
                    return true;
                }
            }

            return false;
        }

        static bool KnownSeat(BelievedObject Seat)
        {
            if (Seat == null || Seat.Kind != WorldMarkerKind.Object)
            {
                return false;
            }

            CatalogItem Card = BuildCatalog.Find(Seat.Tag);
            return Card != null && Card.Seat;
        }

        static bool SeatOccupied(PlayerCharacter Owner, BelievedObject Seat)
        {
            if (Seat.Chunk == null || Owner.SharedMapContex == null || Owner.SharedMapContex.CurrentMapInfo != Seat.Chunk)
            {
                return false;
            }

            CatalogItem Card = BuildCatalog.Find(Seat.Tag);
            int SelectedCount;

            if (Card == null)
            {
                SelectedCount = 1;
            }
            else
            {
                SelectedCount = Card.Seats;
            }

            List<Vector3> ListSpots = FurnitureUse.SeatSpots(Seat.LocalPosition, Seat.Width, Seat.Angle, SelectedCount);
            foreach (Vector3 ActiveSpot in ListSpots)
            {
                if (!FurnitureUse.Taken(ActiveSpot, Owner.AI.Belief.ListVisibleCharacter, Owner, FurnitureUse.Spacing(Seat.Chunk)))
                {
                    if (Available(Owner, Seat, ActiveSpot))
                    {
                        return false;
                    }
                }
            }

            if (ListSpots.Count > 0)
            {
                Owner.Orders.FurnitureUnavailable = true;
            }

            return ListSpots.Count > 0;
        }

        public static List<AutomatedAction> SitForComfort(PlayerCharacter Owner)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Owner == null || Owner.AI.Belief == null)
            {
                return ListSteps;
            }

            foreach (BelievedObject ActiveObject in Owner.AI.Belief.ListObject)
            {
                if (!KnownSeat(ActiveObject) || SeatOccupied(Owner, ActiveObject))
                {
                    continue;
                }

                CatalogItem Card = BuildCatalog.Find(ActiveObject.Tag);
                int SelectedCount2;

                if (Card == null)
                {
                    SelectedCount2 = 1;
                }
                else
                {
                    SelectedCount2 = Card.Seats;
                }

                foreach (Vector3 ActiveSpot in FurnitureUse.SeatSpots(ActiveObject.LocalPosition, ActiveObject.Width, ActiveObject.Angle, SelectedCount2))
                {
                    if (!Available(Owner, ActiveObject, ActiveSpot) || FurnitureUse.Taken(ActiveSpot, Owner.AI.Belief.ListVisibleCharacter, Owner, FurnitureUse.Spacing(ActiveObject.Chunk)))
                    {
                        continue;
                    }
                
                    Vector3 Approach = SeatMotion.Approach(ActiveObject.Tag, ActiveSpot, ActiveObject.Angle, ActiveObject.Length);
                    List<AutomatedAction> ListTravel = GoTo(Owner, ActiveObject.Chunk, Approach);
                    if (!HasRouteTo(Owner, ActiveObject.Chunk, Approach, ListTravel))
                    {
                        continue;
                    }
                
                    ListSteps.AddRange(ListTravel);
                    ListSteps.Add(new SitAction(Owner).AtFurniture(ActiveObject, ActiveSpot));
                    return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
                }
            }

            return ListSteps;
        }

        public static bool KnowsBed(PlayerCharacter Owner, out BelievedObject Bed)
        {
            return TryFindReachableBed(Owner, out Bed, out int Comfort);
        }

        static bool TryFindReachableBed(PlayerCharacter Owner, out BelievedObject Bed, out int Comfort)
        {
            Bed = null;
            Comfort = 0;
            if (Owner == null || Owner.AI.Belief == null || Owner.SharedMapContex == null)
            {
                return false;
            }

            int BestComfort = int.MinValue;
            foreach (BelievedObject ActiveObject in Owner.AI.Belief.ListObject)
            {
                if (ActiveObject == null || ActiveObject.Kind != WorldMarkerKind.Object)
                {
                    continue;
                }

                if (ActiveObject.Tag == "Tent" || (!string.IsNullOrEmpty(ActiveObject.Tag) && ActiveObject.Tag.IndexOf("Bed", System.StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    Vector3 Position;
                    if (ActiveObject.Furniture == null)
                    {
                        Position = ActiveObject.LocalPosition;
                    }
                    else
                    {
                        Position = ActiveObject.ApproachPosition;
                    }
                    if (!Available(Owner, ActiveObject, Position))
                    {
                        continue;
                    }

                    List<AutomatedAction> ListTravel = GoTo(Owner, ActiveObject.Chunk, Position);
                    if (!HasRouteTo(Owner, ActiveObject.Chunk, Position, ListTravel))
                    {
                        continue;
                    }

                    string FurnitureName;
                    if (ActiveObject.Furniture == null)
                    {
                        FurnitureName = ActiveObject.Tag;
                    }
                    else
                    {
                        FurnitureName = ActiveObject.Furniture.Interaction;
                    }
                    CatalogItem Card = BuildCatalog.Find(FurnitureName);
                    int ActiveComfort;
                    if (Card == null)
                    {
                        ActiveComfort = 0;
                    }
                    else
                    {
                        ActiveComfort = Card.Comfort;
                    }
                    if (ActiveComfort <= BestComfort)
                    {
                        continue;
                    }

                    Bed = ActiveObject;
                    Comfort = ActiveComfort;
                    BestComfort = ActiveComfort;
                }
            }

            return Bed != null;
        }

        public static bool KnowsDoor(PlayerCharacter Owner, string DoorName)
        {
            return FindDoor(Owner, DoorName) != null;
        }

        public static bool CanOpen(PlayerCharacter Owner, string DoorName)
        {
            BelievedObject Door = FindDoor(Owner, DoorName);
            return Door != null && Door.State == PassageState.Closed;
        }

        public static bool CanLock(PlayerCharacter Owner, string DoorName)
        {
            BelievedObject Door = FindDoor(Owner, DoorName);
            return Door != null && Door.State != PassageState.Broken && Door.State != PassageState.Locked;
        }

        public static bool CanUnlock(PlayerCharacter Owner, string DoorName)
        {
            BelievedObject Door = FindDoor(Owner, DoorName);
            return Door != null && Door.State == PassageState.Locked && DoorOpening.CanUnlock(Owner, Door);
        }

        public static bool CanBreak(PlayerCharacter Owner, string DoorName)
        {
            BelievedObject Door = FindDoor(Owner, DoorName);
            return Door != null && Door.State != PassageState.Broken;
        }

        public static List<AutomatedAction> UseDoor(PlayerCharacter Owner, string DoorName, string Interaction)
        {
            return UseDoor(Owner, DoorName, Interaction, DoorOpenManner.Normally);
        }

        public static List<AutomatedAction> UseDoor(PlayerCharacter Owner, string DoorName, string Interaction, DoorOpenManner Manner)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            BelievedObject Door = FindDoor(Owner, DoorName);
            if (Door == null || !Allowed(Owner, Door, Interaction))
            {
                return ListSteps;
            }

            bool Elsewhere = Door.Chunk != null && Owner.SharedMapContex != null && Door.Chunk != Owner.SharedMapContex.CurrentMapInfo;
            List<AutomatedAction> ListTravel = GoTo(Owner, Door.Chunk, Door.LocalPosition);
            if (Elsewhere && ListTravel.Count == 0)
            {
                return ListSteps;
            }

            ListSteps.AddRange(ListTravel);
            bool Running = DoorOpening.ArrivingAtARun(ListTravel);
            string StepName = Interaction;
            PassageState Result = PassageState.Open;
            double Seconds = 0.3;
            if (Interaction == "Lock Door")
            {
                Result = PassageState.Locked;
            }
            else if (Interaction == "Unlock Door")
            {
                Result = PassageState.Closed;
            }
            else if (Interaction == "Break Door")
            {
                Result = PassageState.Broken;
                Seconds = DoorOpening.Seconds(DoorOpenManner.Bash, Running);
            }
            else
            {
                StepName = DoorOpening.StepName(Manner);
                Result = PassageState.Open;
                Seconds = DoorOpening.Seconds(Manner, Running);
            }

            ListSteps.Add(new DoorInteractionAction(Owner, Door, StepName, Result, Seconds));
            return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
        }

        static bool Allowed(PlayerCharacter Owner, BelievedObject Door, string Interaction)
        {
            if (Interaction == "Lock Door")
            {
                return Door.State != PassageState.Broken && Door.State != PassageState.Locked;
            }

            if (Interaction == "Unlock Door")
            {
                return Door.State == PassageState.Locked && DoorOpening.CanUnlock(Owner, Door);
            }

            if (Interaction == "Break Door")
            {
                return Door.State != PassageState.Broken;
            }

            return Door.State == PassageState.Closed;
        }

        public static List<AutomatedAction> GoTo(PlayerCharacter Owner, MapInfo TargetChunk, Vector3 TargetPosition)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            MapInfo Here = Owner.SharedMapContex.CurrentMapInfo;
            List<ChunkHop> ListHops = new List<ChunkHop>();
            if (TargetChunk != null && Here != null && TargetChunk != Here && TargetChunk.MapMapContainer != null)
            {
                BuildingZone Stay = BuildingZones.Shared(Here, Owner.Position.X, Owner.Position.Y, TargetChunk, TargetPosition.X, TargetPosition.Y);
                if (Stay != null)
                {
                    ListHops = BuildingZones.Walk(Stay, Here, TargetChunk);
                }
                else
                {
                    ListHops = new InterMapMovementAlgorithm().FindHops(Here, TargetChunk.MapMapContainer.AreaName, Owner.AI.Belief);
                }
            }

            if (ListHops.Count > 0)
            {
                if (CharacterJourney.AppendChunkJourney(Owner, ListHops, TargetPosition, TargetChunk, ListSteps))
                {
                    return ListSteps;
                }

                return new List<AutomatedAction>();
            }

            MapInfo Local;

            if (TargetChunk != null)
            {
                Local = TargetChunk;
            }
            else
            {
                Local = Here;
            }
            if (Local == null || (TargetChunk != null && Here != null && TargetChunk != Here))
            {
                return ListSteps;
            }

            FollowPath Path = Owner.Navigation.PlanPath(Local, TargetPosition, false);
            if (Path.Segments.Count > 0)
            {
                ListSteps.Add(Path);
            }

            return ListSteps;
        }

        public static List<AutomatedAction> Drive(PlayerCharacter Owner, Vector3 Goal)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Owner == null || Owner.AI.Belief == null)
            {
                return ListSteps;
            }

            BelievedObject Car = Owner.AI.Belief.FindTagged("Car");
            if (Car == null)
            {
                return ListSteps;
            }

            ListSteps.AddRange(GoTo(Owner, Car.Chunk, Car.LocalPosition));
            ListSteps.Add(new DriveLegAction(Owner, Goal));
            return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
        }

        static BelievedObject FindDoor(PlayerCharacter Owner, string DoorName)
        {
            if (Owner == null || Owner.AI.Belief == null || string.IsNullOrEmpty(DoorName))
            {
                return null;
            }

            BelievedObject Door = Owner.AI.Belief.FindObject(DoorName);
            if (Door == null)
            {
                Door = Owner.AI.Belief.FindTagged(DoorName);
            }

            return Door;
        }

        public static bool KnowsRestaurant(PlayerCharacter Owner, out MapInfo Chunk, out Vector3 Place)
        {
            Chunk = null;
            Place = Vector3.Zero;
            if (Owner == null || Owner.AI.Belief == null)
            {
                return false;
            }

            BuildingZone Zone = BuildingZones.KnownNamed(Owner, "Restaurant");
            if (Zone != null && Zone.EntryChunk != null)
            {
                Chunk = Zone.EntryChunk;
                Place = Zone.Entry;
                return true;
            }

            BelievedObject Spot = Owner.AI.Belief.FindTagged("Restaurant");
            if (Spot != null)
            {
                Chunk = Spot.Chunk;
                Place = Spot.LocalPosition;
                return true;
            }

            Chunk = Owner.AI.Belief.FindAreaNamed("Restaurant");
            return Chunk != null;
        }

    }
}
