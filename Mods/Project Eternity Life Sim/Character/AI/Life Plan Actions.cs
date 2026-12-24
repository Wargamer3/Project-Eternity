using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class LifeSimStep : AutomatedAction
    {
        private double Remaining;
        private bool Finished;
        private FurnitureItem RequiredFurniture;
        private MapInfo FurnitureChunk;
        private Vector3 FurniturePosition;
        private Vector3 FurnitureShape;
        private Vector3 UsePosition;
        private FurnitureItem Seat;
        private Vector3 SeatPosition;
        private Vector3 SeatOrigin;
        private Vector3 SeatShape;
        private HashSet<Point> PrivateRoom;
        private float PrivacyTile;
        private List<LifeSimStep> PrivacyRegistry;
        private StructureWorld PrivacyWorld;

        internal bool UsingFurniture { get; private set; }
        public FurnitureItem FurnitureTarget => RequiredFurniture;
        public MapInfo FurnitureTargetChunk => FurnitureChunk;
        public Vector3 FurnitureUsePosition => UsePosition;

        internal FurnitureItem ReservedFurniture
        {
            get
            {
                if (Seat != null)
                {
                    return Seat;
                }
                else
                {
                    return RequiredFurniture;
                }
            }
        }
        internal Vector3 ReservedPosition
        {
            get
            {
                if (Seat == null)
                {
                    Vector3 CurrentFurniturePosition = Vector3.Zero;
                    if (RequiredFurniture != null)
                    {
                        CurrentFurniturePosition = RequiredFurniture.Position;
                    }
                    return UsePosition - FurniturePosition + CurrentFurniturePosition;
                }
                else
                {
                    return SeatPosition;
                }
            }
        }
        internal bool ReservationCurrent
        {
            get
            {
                bool CanKeepFurnitureReservation = !Finished && ReservedFurniture != null && Owner.Orders.TopObjective() != null && Owner.Orders.TopObjective().ListRemainingStep.Contains(this)
                    && (Owner.AI.AIControlled || Owner.Orders.TopObjective().IsPlayerOrder) && !Owner.Life.Away.Busy && !Owner.Combat.KnockedOut && !Owner.Combat.Dying && !(Owner.Combat.IsInCombat && Owner.AI.TurnBased)
                    && !(Owner.MaxHP > 0 && Owner.CurrentHP <= 0);

                if (CanKeepFurnitureReservation)
                {
                    bool HasValidFurnitureUse = !UsingFurniture;
                    if (!HasValidFurnitureUse)
                    {
                        LifeSimCharacterParams SharedMapContex2 = Owner.SharedMapContex;
                        MapInfo CurrentMapInfo2 = null;
                        if (SharedMapContex2 != null)
                        {
                            CurrentMapInfo2 = SharedMapContex2.CurrentMapInfo;
                        }
                
                        HasValidFurnitureUse = (CurrentMapInfo2 == FurnitureChunk && Vector3.DistanceSquared(Owner.Position, UsePosition) <= LifeOrder.Reach * LifeOrder.Reach);
                    }
                
                    CanKeepFurnitureReservation = (HasValidFurnitureUse);
                }

                return CanKeepFurnitureReservation && LifeKnowledge.FurniturePresent(FurnitureChunk, RequiredFurniture)
                    && LifeKnowledge.FurniturePosition(FurnitureChunk, RequiredFurniture, RequiredFurniture.Position) == FurniturePosition && ShapeOf(RequiredFurniture) == FurnitureShape
                    && (Seat == null || (LifeKnowledge.FurniturePresent(FurnitureChunk, Seat) && Seat.Position == SeatOrigin && ShapeOf(Seat) == SeatShape));
            }
        }

        protected virtual bool ReservesFurniture => true;

        public override Pose PoseNeeded => Pose.Stand;

        public override Pose PoseLeft => Pose.Stand;

        protected LifeSimStep(string Name, PlayerCharacter Owner, double Seconds)
            : base(Name, Owner)
        {
            Remaining = Seconds;
        }

        internal bool PrivacyContains(MapInfo Chunk, Vector3 Position)
        {
            if (Chunk == null || PrivateRoom == null || BuildFloor.Index(Position.Z) != BuildFloor.Index(UsePosition.Z))
            {
                return false;
            }

            Position = ChunkOrigin.Rebase(Position, Chunk, FurnitureChunk);
            return PrivateRoom.Contains(new Point((int)Math.Floor(Position.X / PrivacyTile), (int)Math.Floor(Position.Y / PrivacyTile)));
        }

        internal FollowPath ExitRoom(PlayerCharacter Who)
        {
            MapInfo Here;

            if (Who.SharedMapContex != null)
            {
                Here = Who.SharedMapContex.CurrentMapInfo;
            }
            else
            {
                Here = null;
            }
            if (!PrivacyContains(Here, Who.Position))
            {
                return null;
            }

            HashSet<Point> Outside = new HashSet<Point>();
            Point[] ArrayOffsets = { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1) };
            foreach (Point PrivateRoomCell in PrivateRoom)
            {
                foreach (Point ActiveOffset in ArrayOffsets)
                {
                    Point Next = new Point(PrivateRoomCell.X + ActiveOffset.X * 2, PrivateRoomCell.Y + ActiveOffset.Y * 2);
                    if (!PrivateRoom.Contains(Next))
                    {
                        Outside.Add(Next);
                    }
                }
            }

            List<Vector3> ListGoals = new List<Vector3>();
            foreach (Point OutsideCell in Outside)
            {
                ListGoals.Add(ChunkOrigin.Rebase(new Vector3((OutsideCell.X + 0.5f) * PrivacyTile, (OutsideCell.Y + 0.5f) * PrivacyTile, Who.Position.Z), FurnitureChunk, Here));
            }

            ListGoals.Sort((A, B) => Vector3.DistanceSquared(Who.Position, A).CompareTo(Vector3.DistanceSquared(Who.Position, B)));
            foreach (Vector3 ActiveGoal in ListGoals)
            {
                FollowPath Path = Who.Navigation.PlanPath(Here, ActiveGoal, false);
                if (Path.Segments.Count == 0)
                {
                    continue;
                }

                PathSegment Last = Path.Segments[Path.Segments.Count - 1];
                Vector3 End = Last.Polyline[Last.Polyline.Count - 1];
                if (!PrivacyContains(Here, End) && GroundController.IsPathEndAtDestination(End, ActiveGoal, 2f))
                {
                    return Path;
                }
            }

            Who.Logs.AddLog("Could not leave the private room: no reachable exit.");
            return null;
        }

        public LifeSimStep AtSeat(FurnitureItem Furniture, Vector3 Position)
        {
            Seat = Furniture;
            SeatPosition = Position;
            SeatOrigin = Furniture.Position;
            SeatShape = ShapeOf(Furniture);
            return this;
        }

        internal bool TryReserve()
        {
            FurnitureItem Furniture = ReservedFurniture;
            if (!ReservesFurniture || Furniture == null)
            {
                return true;
            }

            if (!LifeKnowledge.FurniturePresent(FurnitureChunk, RequiredFurniture) || LifeKnowledge.FurniturePosition(FurnitureChunk, RequiredFurniture,
                RequiredFurniture.Position) != FurniturePosition || ShapeOf(RequiredFurniture) != FurnitureShape || (Seat != null && (!LifeKnowledge.FurniturePresent(FurnitureChunk, Seat)
                || Seat.Position != SeatOrigin || ShapeOf(Seat) != SeatShape)))
            {
                ReleaseReservation();
                return true;
            }

            if (!FurnitureUse.Available(Furniture, Owner, ReservedPosition))
            {
                return false;
            }

            CatalogItem Card = BuildCatalog.Find(Furniture.Interaction);
            bool UsesSeatPose = Card != null && Card.Seat;

            if (UsesSeatPose)
            {
                LifeSimCharacterParams SharedMapContex3 = Owner.SharedMapContex;
                MapInfo CurrentMapInfo3 = null;
                if (SharedMapContex3 != null)
                {
                    CurrentMapInfo3 = SharedMapContex3.CurrentMapInfo;
                }
            
                UsesSeatPose = CurrentMapInfo3 == FurnitureChunk;
            }

            if (UsesSeatPose && FurnitureUse.Taken(ReservedPosition, FurnitureChunk.People, Owner, FurnitureUse.Spacing(FurnitureChunk), Furniture))
            {
                return false;
            }

            if (!Furniture.Reservations.Contains(this))
            {
                Furniture.Reservations.Add(this);
            }

            return true;
        }

        internal void ReleaseReservation()
        {
            if (ReservedFurniture != null)
            {
                ReservedFurniture.Reservations.Remove(this);
            }
            UsingFurniture = false;
            if (PrivacyRegistry != null && PrivacyRegistry.Remove(this) && PrivacyWorld != null)
            {
                PrivacyWorld.PrivateFurnitureUseCount--;
            }

            PrivacyRegistry = null;
            PrivacyWorld = null;
        }

        static Vector3 ShapeOf(FurnitureItem Furniture)
        {
            return new Vector3(Furniture.Width, Furniture.Length, Furniture.Angle);
        }

        internal override SeatMotion.Target GetSeatTarget()
        {
            FurnitureItem Furniture = ReservedFurniture;
            if (Furniture == null || !FurnitureUse.IsSeat(Furniture))
            {
                return null;
            }
            return new SeatMotion.Target(Furniture, FurnitureChunk, ChunkOrigin.PieceToChunk(FurnitureChunk, Furniture, ReservedPosition));
        }

        public override void OnStarted()
        {
        }

        public LifeSimStep AtFurniture(BelievedObject Source, Vector3 UsePosition)
        {
            RequiredFurniture = Source.Furniture;
            FurnitureChunk = Source.Chunk;
            FurniturePosition = Source.LocalPosition;
            FurnitureShape = new Vector3(Source.Width, Source.Length, Source.Angle);
            this.UsePosition = UsePosition;
            return this;
        }

        public LifeSimStep AtFurniture(FurnitureItem Furniture, MapInfo Chunk, Vector3 UsePosition)
        {
            RequiredFurniture = Furniture;
            FurnitureChunk = Chunk;
            FurniturePosition = LifeKnowledge.FurniturePosition(Chunk, Furniture, Furniture.Position);
            FurnitureShape = ShapeOf(Furniture);
            this.UsePosition = UsePosition;
            return this;
        }

        public override bool Update(GameTime gameTime)
        {
            if (Finished)
            {
                return false;
            }

            if (RequiredFurniture != null && (!LifeKnowledge.FurniturePresent(FurnitureChunk, RequiredFurniture)
                || LifeKnowledge.FurniturePosition(FurnitureChunk, RequiredFurniture, RequiredFurniture.Position) != FurniturePosition || ShapeOf(RequiredFurniture) != FurnitureShape
                || !WithinUseReach(FurnitureChunk, UsePosition)
                || (Seat != null && (!LifeKnowledge.FurniturePresent(FurnitureChunk, Seat) || Seat.Position != SeatOrigin || ShapeOf(Seat) != SeatShape)) || !CanUseFurniture(RequiredFurniture)))
            {
                Finished = true;
                ReleaseReservation();
                LifeSimCharacterParams SharedMapContex4 = Owner.SharedMapContex;

                MapInfo CurrentMapInfo4 = null;

                if (SharedMapContex4 != null)
                {
                    CurrentMapInfo4 = SharedMapContex4.CurrentMapInfo;
                }

                if (CurrentMapInfo4 == FurnitureChunk && Vector3.DistanceSquared(Owner.Position, FurniturePosition) <= Owner.AI.PerceptionRadius * Owner.AI.PerceptionRadius
                    && (!LifeKnowledge.FurniturePresent(FurnitureChunk, RequiredFurniture) || LifeKnowledge.FurniturePosition(FurnitureChunk, RequiredFurniture,
                    RequiredFurniture.Position) != FurniturePosition))
                {
                    if (Owner.AI.Belief != null)
                    {
                        Owner.AI.Belief.ForgetFurniture(FurnitureChunk, RequiredFurniture, FurniturePosition);
                    }
                }

                Owner.Logs.AddLog("Could not " + ActionName + ": the furniture is no longer available at the planned position.");
                return false;
            }

            if (!TryReserve())
            {
                Owner.Logs.AddLog("Waiting to " + ActionName + ": the furniture is reserved.");
                return true;
            }

            if (RequiredFurniture != null && !UsingFurniture)
            {
                LifeSimStep Blocker = FurniturePrivacy.BlockingUse(Owner, FurnitureChunk, UsePosition);
                if (Blocker != null)
                {
                    Owner.FurniturePrivacy.RefusePrivateRoom(Blocker);
                    return true;
                }

                UsingFurniture = true;
                if (FurniturePrivacy.IsPrivate(RequiredFurniture.Interaction))
                {
                    PrivateRoom = Motives.PrivacyRoom(FurnitureChunk, RequiredFurniture, UsePosition, out PrivacyTile);
                    if (RequiredFurniture.Structure == null)
                    {
                        PrivacyRegistry = FurnitureChunk.PrivateFurnitureUsers;
                    }
                    else
                    {
                        PrivacyRegistry = RequiredFurniture.Structure.PrivateFurnitureUsers;
                    }
                    if (PrivateRoom != null && !PrivacyRegistry.Contains(this))
                    {
                        PrivacyRegistry.Add(this);
                        if (RequiredFurniture.Structure != null)
                        {
                            PrivacyWorld = RequiredFurniture.Structure.World;
                        }
                        else
                        {
                            PrivacyWorld = null;
                        }
                        if (PrivacyWorld != null)
                        {
                            PrivacyWorld.PrivateFurnitureUseCount++;
                        }
                    }
                }
            }

            if (AdvanceUse(gameTime))
            {
                return true;
            }

            Finished = true;
            try
            {
                OnFinished();
            }
            finally
            {
                ReleaseReservation();
            }
            return false;
        }

        protected virtual void OnFinished()
        {
        }

        protected virtual bool AdvanceUse(GameTime Time)
        {
            Remaining -= Time.ElapsedGameTime.TotalSeconds;
            return Remaining > 0d;
        }

        protected virtual bool WithinUseReach(MapInfo Map, Vector3 Spot)
        {
            return Owner.SharedMapContex != null && Owner.SharedMapContex.CurrentMapInfo == Map && Vector3.DistanceSquared(Owner.Position, Spot) <= LifeOrder.Reach * LifeOrder.Reach;
        }

        protected virtual bool CanUseFurniture(FurnitureItem Furniture)
        {
            return true;
        }

        public override void OnCancel()
        {
            Finished = true;
            ReleaseReservation();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DrawIcon(CustomSpriteBatch g, Vector2 Position)
        {
        }
    }

    public class EatMealAction : LifeSimStep
    {
        private readonly string ConsumedFoodName;
        private readonly Pose MealPose;

        public override Pose PoseNeeded => MealPose;
        public override Pose PoseLeft => MealPose;

        public EatMealAction(PlayerCharacter Owner, string ConsumedFoodName)
            : this(Owner, ConsumedFoodName, Pose.Stand)
        {
        }

        public EatMealAction(PlayerCharacter Owner, string ConsumedFoodName, Pose MealPose)
            : base("Eat", Owner, 0.4)
        {
            this.ConsumedFoodName = ConsumedFoodName;
            this.MealPose = MealPose;
        }

        protected override bool CanUseFurniture(FurnitureItem Furniture)
        {
            if (MealPose == Pose.Sit)
            {
                SeatMotion Seating = Owner.Movement.Seating;
                return Owner.Movement.CurrentPose == Pose.Sit && !Seating.Transition && Seating.Chair != null && Seating.Chair.Furniture == ReservedFurniture;
            }
            return true;
        }

        protected override void OnFinished()
        {
            if (!string.IsNullOrEmpty(ConsumedFoodName))
            {
                if (!Owner.Inventory.ConsumeCarried(ConsumedFoodName))
                {
                    Owner.Logs.AddLog("Could not eat " + ConsumedFoodName + ": the item is no longer carried.");
                    return;
                }
            }

            PreparedMeal Meal = Kitchen.FromNothing();
            HouseholdState Home;

            if (Owner.SharedMapContex != null)
            {
                if (Owner.SharedMapContex.RootMapContainer != null)
                {
                    Home = Owner.SharedMapContex.RootMapContainer.Home;
                }
                else
                {
                    Home = null;
                }
            }
            else
            {
                Home = null;
            }
            if (ConsumedFoodName == null && Home != null)
            {
                Kitchen.Tick(Home.Meals, Owner.SimHour);
                int Index = Home.Meals.FindIndex(ActiveMeal => ActiveMeal.OnTable && ActiveMeal.Quality > 0);
                if (Index >= 0)
                {
                    Meal = Home.Meals[Index];
                    Home.Meals.RemoveAt(Index);
                }
            }
            Kitchen.Eat(Owner.Life, Meal, Owner.SimHour, Owner);
        }

        protected override AutomatedAction Copy()
        {
            return new EatMealAction(Owner, ConsumedFoodName, MealPose);
        }
    }

    public class OpenContainerAction : LifeSimStep
    {
        public OpenContainerAction(PlayerCharacter Owner)
            : base("Open", Owner, 0.3)
        {
        }

        protected override AutomatedAction Copy()
        {
            return new OpenContainerAction(Owner);
        }
    }

    public class TakeItemAction : LifeSimStep
    {
        private readonly BelievedObject Source;
        private readonly string ItemName;
        bool Started;
        bool Animated;
        bool TransferAttempted;

        public TakeItemAction(PlayerCharacter Owner, BelievedObject Source, string ItemName)
            : base("Take " + ItemName, Owner, 0.3)
        {
            this.Source = Source;
            this.ItemName = ItemName;
        }

        // The item's height against the floor under the body picks the clip only on arrival, so both are read.
        internal override void PrepareClips()
        {
            Owner.Animation.BodyModel.PrepareAnimation(PickupMotion.TablePickupClip);
            Owner.Animation.BodyModel.PrepareAnimation(PickupMotion.GroundPickupClip);
        }

        protected override void OnFinished()
        {
            if (Animated)
            {
                return;
            }
            TakeFoodToInventory();
        }

        bool TakeFoodToInventory()
        {
            Item Carried = new Item();
            Carried.Name = ItemName;
            Carried.ArrayTags = new string[] { ItemName, "Food" };
            ItemInfo Stack = new ItemInfo(Carried, 1);
            if (!Owner.Inventory.CanAddItem(Stack))
            {
                Owner.Logs.AddLog("Cannot carry " + ItemName + ": inventory limit reached.");
                return false;
            }

            if (Source != null && !LifeKnowledge.TakeKnownFood(Owner, Source))
            {
                return false;
            }

            return Owner.Inventory.AddItem(Stack);
        }

        protected override bool AdvanceUse(GameTime Time)
        {
            if (!Started)
            {
                Started = true;
                Animated = Source != null && Source.Furniture == null && Source.Tag != "Jerky" && Owner.Animation.BodyModel != null
                    && CharacterAnimation.FindClip(Owner.Animation.BodyModel, PickupMotion.AnimationName(Owner, Source.LocalPosition)) != null && Source.Chunk == Owner.SharedMapContex.CurrentMapInfo;
                if (Animated)
                {
                    float Reach = Owner.Animation.BodyScale * 16f;
                    Vector3 Direction = Source.LocalPosition - Owner.Position;
                    float Height = Direction.Z;
                    Direction.Z = 0f;
                    Vector3 Facing = Vector3.TransformNormal(Vector3.UnitZ, Owner.RotationMatrix);
                    if (Direction.LengthSquared() > Reach * Reach || Direction.X * Facing.X + Direction.Y * Facing.Z <= 0f || Height < -2f || Height > Owner.Animation.BodyScale * 21f)
                    {
                        Owner.Logs.AddLog("Could not pick up " + ItemName + ": stand closer and face the item.");
                        return false;
                    }
                    Owner.Movement.Pickup.Begin(Owner, this, Source.LocalPosition);
                }
            }
            if (!Animated)
            {
                return base.AdvanceUse(Time);
            }
            if (!Owner.Movement.Pickup.Active)
            {
                return false;
            }
            if (!TransferAttempted && !SourcePresent())
            {
                Owner.Movement.Pickup.Cancel();
            }
            if (!Owner.Movement.Pickup.Interrupted && !TransferAttempted && Owner.Movement.Pickup.Progress >= PickupMotion.GraspPhase)
            {
                if (Owner.Movement.Pickup.ContactGap <= .35f)
                {
                    TransferAttempted = true;
                    if (TakeFoodToInventory())
                    {
                        Owner.Movement.Pickup.Grasp();
                    }
                    else
                    {
                        Owner.Movement.Pickup.Cancel();
                    }
                }
                else if (Owner.Movement.Pickup.Progress > .60f)
                {
                    Owner.Movement.Pickup.Cancel();
                }
            }
            return true;
        }

        bool SourcePresent()
        {
            if (string.IsNullOrEmpty(Source.Tag))
            {
                return false;
            }
            foreach (WorldMarker Marker in Source.Chunk.ListMarker)
            {
                if (Marker.Name == Source.Name && Marker.Tag == Source.Tag && Marker.LocalPosition == Source.LocalPosition)
                {
                    return true;
                }
            }
            return false;
        }

        public override void OnCancel()
        {
            if (Owner.Movement.Pickup.Owns(this))
            {
                Owner.Movement.Pickup.Cancel();
            }
            base.OnCancel();
        }

        protected override AutomatedAction Copy()
        {
            return new TakeItemAction(Owner, Source, ItemName);
        }
    }

    // Returns the loose food handled by TakeItemAction to its now-empty world marker.
    public class PutItemAction : LifeSimStep
    {
        readonly BelievedObject Destination;
        readonly ItemInfo Carried;
        bool Started;
        bool Animated;
        bool Allowed;
        bool Transferred;

        public PutItemAction(PlayerCharacter Owner, BelievedObject Destination, ItemInfo Carried)
            : base("Put down " + Destination.Name, Owner, .3)
        {
            this.Destination = Destination;
            this.Carried = Carried;
        }

        WorldMarker GetDestination()
        {
            if (Destination.Furniture != null || Destination.Chunk != Owner.SharedMapContex.CurrentMapInfo)
            {
                return null;
            }
            foreach (WorldMarker Marker in Destination.Chunk.ListMarker)
            {
                if (Marker.Kind == WorldMarkerKind.Object && Marker.Name == Destination.Name && Marker.LocalPosition == Destination.LocalPosition && string.IsNullOrEmpty(Marker.Tag))
                {
                    return Marker;
                }
            }
            return null;
        }

        bool ItemCarried()
        {
            if (Carried.OwnedItem == null || Carried.OwnedItem.Name != Destination.Name || Carried.OwnedItem.RelativePath != string.Empty || Array.IndexOf(Carried.OwnedItem.ArrayTags, "Food") < 0)
            {
                return false;
            }
            List<ItemInfo> ListCarried = new List<ItemInfo>();
            Owner.Inventory.CopyCarried(ListCarried);
            foreach (ItemInfo CarriedStack in ListCarried)
            {
                if (CarriedStack.OwnedItem == Carried.OwnedItem && CarriedStack.QuantityOwned > 0)
                {
                    return true;
                }
            }
            return false;
        }

        bool PutDown()
        {
            WorldMarker Marker = GetDestination();
            if (Transferred || Marker == null || !ItemCarried())
            {
                return false;
            }
            if (!Owner.Inventory.RemoveCarried(Carried))
            {
                return false;
            }
            Marker.Tag = "Food";
            Destination.Tag = Marker.Tag;
            Transferred = true;
            Owner.AI.Belief.Perceive(Destination.Chunk, Owner.Position, Owner.AI.PerceptionRadius, Owner);
            return true;
        }

        internal override void PrepareClips()
        {
            Owner.Animation.BodyModel.PrepareAnimation(PickupMotion.TablePutDownClip);
        }

        protected override void OnFinished()
        {
            if (Allowed && !Animated)
            {
                PutDown();
            }
        }

        protected override bool AdvanceUse(GameTime Time)
        {
            if (!Started)
            {
                Started = true;
                Vector3 Direction = Destination.LocalPosition - Owner.Position;
                float Height = Direction.Z;
                Direction.Z = 0f;
                Vector3 Facing = Vector3.TransformNormal(Vector3.UnitZ, Owner.RotationMatrix);
                float Reach = Owner.Animation.BodyScale * 16f;
                Allowed = GetDestination() != null && ItemCarried() && Height > 2f && Height <= Owner.Animation.BodyScale * 21f && Direction.LengthSquared() <= Reach * Reach
                    && Direction.X * Facing.X + Direction.Y * Facing.Z > 0f;
                if (!Allowed)
                {
                    Owner.Logs.AddLog("Could not put down " + Destination.Name + ": the item or table position is unavailable.");
                    return false;
                }
                Animated = Owner.Animation.BodyModel != null && CharacterAnimation.FindClip(Owner.Animation.BodyModel, PickupMotion.TablePutDownClip) != null;
                if (Animated)
                {
                    Owner.Movement.Pickup.BeginPlacement(Owner, this, Destination.LocalPosition);
                }
            }
            if (!Animated)
            {
                return base.AdvanceUse(Time);
            }
            if (!Owner.Movement.Pickup.Active)
            {
                return false;
            }
            if (!Transferred && (GetDestination() == null || !ItemCarried()))
            {
                Owner.Movement.Pickup.Cancel();
            }
            if (!Transferred && !Owner.Movement.Pickup.Interrupted && Owner.Movement.Pickup.Progress >= PickupMotion.ReleasePhase)
            {
                if (Owner.Movement.Pickup.ContactGap <= .35f)
                {
                    if (PutDown())
                    {
                        Owner.Movement.Pickup.Release();
                    }
                    else
                    {
                        Owner.Movement.Pickup.Cancel();
                    }
                }
                else if (Owner.Movement.Pickup.Progress > .60f)
                {
                    Owner.Movement.Pickup.Cancel();
                }
            }
            return true;
        }

        public override void OnCancel()
        {
            if (Owner.Movement.Pickup.Owns(this))
            {
                Owner.Movement.Pickup.Cancel();
            }
            base.OnCancel();
        }

        protected override AutomatedAction Copy()
        {
            return new PutItemAction(Owner, Destination, Carried);
        }
    }

    public class DoorInteractionAction : LifeSimStep
    {
        private readonly BelievedObject Door;
        private readonly PassageState Result;
        private readonly double Seconds;

        public DoorInteractionAction(PlayerCharacter Owner, BelievedObject Door, string Interaction, PassageState Result, double Seconds)
            : base(Interaction, Owner, Seconds)
        {
            this.Door = Door;
            this.Result = Result;
            this.Seconds = Seconds;
        }

        protected override void OnFinished()
        {
            if (Door == null)
            {
                return;
            }

            if (Result == PassageState.Open && Door.Chunk != null)
            {
                foreach (WorldMarker Marker in Door.Chunk.ListMarker)
                {
                    if (Marker.Name != Door.Name || Marker.State != PassageState.Locked)
                    {
                        continue;
                    }

                    Owner.AI.Belief.LearnThatItIsLocked(Door, Marker.Link);
                    Owner.Orders.PassageAttemptFailed = true;
                    return;
                }
            }

            Door.State = Result;
            if (Door.Chunk == null)
            {
                return;
            }

            bool Through = Passage.LetsPeopleThrough(Result);
            foreach (WorldMarker Marker in Door.Chunk.ListMarker)
            {
                if (Marker.Name != Door.Name)
                {
                    continue;
                }

                Marker.State = Result;
                if (Marker.Link != null)
                {
                    Marker.Link.IsOpen = Through;
                    Owner.AI.Belief.SetLinkOpen(Marker.Link.FromChunk, Marker.Link.ToChunk, Through);
                }
            }
        }

        protected override AutomatedAction Copy()
        {
            return new DoorInteractionAction(Owner, Door, ActionName, Result, Seconds);
        }
    }

    public class CrossPortalAction : LifeSimStep
    {
        public readonly ChunkHop Hop;
        private readonly double Seconds;

        public CrossPortalAction(PlayerCharacter Owner, ChunkHop Hop)
            : this(Owner, Hop, 0.1)
        {
        }

        public CrossPortalAction(PlayerCharacter Owner, ChunkHop Hop, double Seconds)
            : base("Cross Portal", Owner, Seconds)
        {
            this.Hop = Hop;
            this.Seconds = Seconds;
        }

        public static void Land(PlayerCharacter Owner, ChunkHop Hop)
        {
            if (Owner == null || Hop == null)
            {
                return;
            }

            WorldMarker Blocking = Passage.Find(Hop);
            if (Blocking != null && Blocking.State == PassageState.Locked)
            {
                BelievedObject Known = Owner.AI.Belief.FindObject(Blocking.Name);
                if (Known == null)
                {
                    Known = new BelievedObject();
                    Known.Name = Blocking.Name;
                    Known.Kind = Blocking.Kind;
                    Known.Chunk = Hop.FromChunk;
                    Owner.AI.Belief.ListObject.Add(Known);
                }

                Owner.AI.Belief.LearnThatItIsLocked(Known, Hop);
                Owner.Orders.PassageAttemptFailed = true;
                return;
            }

            if (Blocking != null && Blocking.State == PassageState.Closed)
            {
                Blocking.State = PassageState.Open;
                if (Blocking.Link != null)
                {
                    Blocking.Link.IsOpen = true;
                }

                BelievedObject Known = Owner.AI.Belief.FindObject(Blocking.Name);
                if (Known != null)
                {
                    Known.State = PassageState.Open;
                }

                Owner.AI.Belief.SetLinkOpen(Hop.FromChunk, Hop.ToChunk, true);
            }

            Vector3 Landing = new Vector3(Hop.ToPosition.X, Hop.ToPosition.Y, Owner.Position.Z);
            if (Hop.ToChunk != null && Owner.SharedMapContex != null)
            {
                Vector3 FromShift = ChunkOrigin.Shift(Owner.SharedMapContex.CurrentMapInfo);
                float WorldX = Owner.Position.X + FromShift.X;
                float WorldY = Owner.Position.Y + FromShift.Z;
                if (ChunkCross.At(WorldX, WorldY) == Hop.ToChunk)
                {
                    Vector3 ToShift = ChunkOrigin.Shift(Hop.ToChunk);
                    Landing = new Vector3(WorldX - ToShift.X, WorldY - ToShift.Z, Owner.Position.Z);
                }

                Hop.ToChunk.Adopt(Owner);
            }

            Owner.Movement.SetPosition(Landing);

        }

        protected override void OnFinished()
        {
            Land(Owner, Hop);
        }

        protected override AutomatedAction Copy()
        {
            return new CrossPortalAction(Owner, Hop, Seconds);
        }
    }

    public class BorderCrossAction : LifeSimStep
    {
        public readonly ChunkHop Hop;

        public BorderCrossAction(PlayerCharacter Owner, ChunkHop Hop)
            : base("Cross Border", Owner, 0)
        {
            this.Hop = Hop;
        }

        protected override void OnFinished()
        {
            CrossPortalAction.Land(Owner, Hop);
        }

        protected override AutomatedAction Copy()
        {
            return new BorderCrossAction(Owner, Hop);
        }
    }

    public class DriveLegAction : LifeSimStep
    {
        private readonly Vector3 Goal;

        public DriveLegAction(PlayerCharacter Owner, Vector3 Goal)
            : base("Drive", Owner, 0.1)
        {
            this.Goal = Goal;
        }

        public override bool Update(GameTime gameTime)
        {
            Vector3 Offset = Goal - Owner.Position;
            Offset.Z = 0f;
            float Distance = Offset.Length();
            float Step = Owner.Movement.BaseMoveSpeed * 3f * (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (Distance <= Step || Distance < NavMeshLimits.AgentRadius)
            {
                Owner.Movement.StepBody(new Vector3(Offset.X, Offset.Y, Goal.Z - Owner.Position.Z));
                OnFinished();
                return false;
            }

            Owner.Movement.StepBody(Offset / Distance * Step);
            return true;
        }

        protected override AutomatedAction Copy()
        {
            return new DriveLegAction(Owner, Goal);
        }
    }

    public class WaitAction : LifeSimStep
    {

        public override Pose PoseNeeded => Owner.Movement.CurrentPose;

        public override Pose PoseLeft => Owner.Movement.CurrentPose;
        public WaitAction(PlayerCharacter Owner, double Seconds)
            : base("Wait", Owner, Seconds)
        {
        }

        protected override AutomatedAction Copy()
        {
            return new WaitAction(Owner, 1);
        }
    }
}
