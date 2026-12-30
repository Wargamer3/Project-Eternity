using ProjectEternity.Core.Graphics.Importing;
using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class OrderAleAction : LifeSimStep
    {
        public const string Ale = "Tavern Ale";

        readonly PlayerCharacter Innkeeper;
        readonly MapInfo ServiceChunk;
        readonly Xna.Vector3 ServicePosition;
        bool Ordered;
        internal bool AtCounter { get; private set; }
        internal GiveItemAction Handoff { get; private set; }
        internal AIObjective ServiceOrder { get; private set; }
        internal PlayerCharacter Server { get { return Innkeeper; } }

        internal OrderAleAction(PlayerCharacter Patron, PlayerCharacter Innkeeper, MapInfo ServiceChunk, Xna.Vector3 ServicePosition)
            : base("Order ale", Patron, 0d)
        {
            this.Innkeeper = Innkeeper;
            this.ServiceChunk = ServiceChunk;
            this.ServicePosition = ServicePosition;
        }

        protected override bool AdvanceUse(Xna.GameTime Time)
        {
            if (Owner.Inventory.IsCarrying(Ale))
            {
                return false;
            }

            if (Ordered)
            {
                return Innkeeper.Orders.TopObjective() == ServiceOrder;
            }

            if (!GroundController.IsAtGroundDestination(Owner.Position, FurnitureUsePosition, 2f))
            {
                return false;
            }

            AtCounter = true;
            bool WaitsForOrders = WorkSchedule.WaitsAtPost(Innkeeper);
            if (Innkeeper.SceneHold != null || (Innkeeper.Orders.TopObjective() != null && !WaitsForOrders))
            {
                return true;
            }

            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!CharacterJourney.AppendTravelSteps(Innkeeper, ServiceChunk, ServicePosition, ListSteps))
            {
                return false;
            }

            ItemInfo Drink = FindAle();
            bool NeedsBottle = Drink.OwnedItem == null;
            if (NeedsBottle)
            {
                Drink = NewAle();
            }

            if (!Owner.Inventory.CanAddItem(Drink))
            {
                Owner.Logs.AddLog("Could not receive the ale: your inventory is full.");
                return false;
            }

            if (NeedsBottle && !Innkeeper.Inventory.AddItem(Drink))
            {
                return false;
            }

            Owner.Movement.MovementSpeed = Xna.Vector3.Zero;
            Owner.Logs.AddLog("Ordered an ale from " + Innkeeper.Name + ".");
            Handoff = new GiveItemAction(Innkeeper, Owner, Drink, this);
            ListSteps.Add(Handoff);
            if (WaitsForOrders)
            {
                Innkeeper.Orders.PopTopObjective();
            }

            TavernLife.StartAIPlan(Innkeeper, "Serve ale", ListSteps);
            ServiceOrder = Innkeeper.Orders.TopObjective();
            Ordered = true;
            return true;
        }

        public static ItemInfo NewAle()
        {
            return new ItemInfo(new Item(Ale, null), 1);
        }

        ItemInfo FindAle()
        {
            List<ItemInfo> ListCarried = new List<ItemInfo>();
            Innkeeper.Inventory.CopyCarried(ListCarried);
            foreach (ItemInfo CarriedStack in ListCarried)
            {
                if (CarriedStack.OwnedItem.Name == Ale)
                {
                    return new ItemInfo(CarriedStack.OwnedItem, 1);
                }
            }

            return default;
        }

        protected override AutomatedAction Copy()
        {
            return new OrderAleAction(Owner, Innkeeper, ServiceChunk, ServicePosition);
        }
    }

    public sealed class DrinkAleAction : LifeSimStep
    {
        const string DrinkClip = "Drink Potion";

        readonly List<Matrix4x4> ListSeatedPose;
        int ClipTrack = -1;
        float Duration;
        float Elapsed;
        internal bool Consumed { get; private set; }
        internal bool RecordVisit { get; set; }

        public override Pose PoseNeeded => Pose.Sit;
        public override Pose PoseLeft => Pose.Sit;

        public DrinkAleAction(PlayerCharacter Patron)
            : base("Drink ale", Patron, 0d)
        {
            ListSeatedPose = new List<Matrix4x4>();
            RecordVisit = true;
        }

        internal static bool SeatedAt(PlayerCharacter Customer, FurnitureItem Seat)
        {
            SeatMotion Seating = Customer.Movement.Seating;
            return Customer.Movement.CurrentPose == Pose.Sit && Seating.Active && !Seating.Transition && Seating.Chair != null
                && Seating.Chair.Furniture == Seat && Seating.Chair.Present();
        }

        public static void QueueDrink(PlayerCharacter Customer, FurnitureItem Seat, MapInfo Area)
        {
            if (!Customer.Inventory.IsCarrying(OrderAleAction.Ale) || Customer.Animation.Drinking != null)
            {
                return;
            }

            AIObjective Current = Customer.Orders.TopObjective();
            if (Current != null && Current.GoalName == "Drink ale")
            {
                return;
            }

            List<AutomatedAction> ListSteps;
            if (SeatedAt(Customer, Seat))
            {
                ListSteps = new List<AutomatedAction>();
            }
            else
            {
                ListSteps = SitInteraction.BuildSeatPlan(Customer, Seat, Area, true);
                if (ListSteps == null)
                {
                    return;
                }
            }

            ListSteps.Add(new DrinkAleAction(Customer));
            Customer.Orders.GiveOrder("Drink ale", StanceSequence.Splice(Customer.Movement.CurrentPose, ListSteps));
        }

        internal override void PrepareClips()
        {
            Owner.Animation.BodyModel.PrepareAnimation(DrinkClip);
        }

        public override void OnStarted()
        {
            if (Owner.Animation.BodyModel == null || !Owner.Movement.Seating.Active || Owner.Movement.Seating.Transition
                || Owner.Movement.Seating.Chair == null || !Owner.Inventory.IsCarrying(OrderAleAction.Ale))
            {
                return;
            }

            ClipTrack = new List<string>(Owner.Animation.BodyModel.AnimationNames).IndexOf(DrinkClip);
            if (ClipTrack < 0)
            {
                return;
            }

            Duration = Convert.ToSingle(Owner.Animation.BodyModel.AnimationDuration(DrinkClip));
            if (Duration > 0f)
            {
                Owner.Animation.Drinking = this;
            }
        }

        protected override bool AdvanceUse(Xna.GameTime Time)
        {
            if (Owner.Animation.Drinking != this || !Owner.Movement.Seating.Active || Owner.Movement.Seating.Chair == null)
            {
                return false;
            }

            Elapsed += Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds);
            if (Elapsed < Duration)
            {
                return true;
            }

            if (Owner.Inventory.ConsumeCarried(OrderAleAction.Ale))
            {
                Consumed = true;
                if (RecordVisit)
                {
                    TavernLife.RecordAle(Owner);
                }
                Owner.Logs.AddLog("Drank the ale.");
            }

            return false;
        }

        protected override void OnFinished()
        {
            EndPose();
        }

        public override void OnCancel()
        {
            EndPose();
            base.OnCancel();
        }

        void EndPose()
        {
            if (Owner.Animation.Drinking == this)
            {
                Owner.Animation.Drinking = null;
            }
        }

        internal void PoseBody()
        {
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListJoints = Armature.LogicalNodes;
            ListSeatedPose.Clear();
            foreach (NodeInstance SeatedJoint in ListJoints)
            {
                ListSeatedPose.Add(SeatedJoint.LocalMatrix);
            }

            Armature.SampleMotionFrame(ClipTrack, Elapsed, false);
            float Blend = SeatMotion.Smooth(Elapsed / .25f) * SeatMotion.Smooth((Duration - Elapsed) / .25f);
            for (int J = 0; J < ListJoints.Count; J++)
            {
                NodeInstance BodyJoint = ListJoints[J];
                Matrix4x4 Pose = ListSeatedPose[J];
                if (DrinkingJoint(BodyJoint.Name))
                {
                    Pose = SeatMotion.Blend(Pose, BodyJoint.LocalMatrix, Blend);
                }

                BodyJoint.LocalMatrix = Pose;
            }

            AlignSip(Armature, ListJoints);
        }

        void AlignSip(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListJoints)
        {
            float Phase = Elapsed / Duration;
            float Contact = SeatMotion.Smooth((Phase - .33f) / .13f) * SeatMotion.Smooth((.85f - Phase) / .17f);
            if (Contact <= 0f)
            {
                return;
            }

            int HeadJoint = SeatMotion.Find(ListJoints, "Head");
            int HeadEnd = SeatMotion.Find(ListJoints, "HeadTop_End");
            int LeftShoulder = SeatMotion.Find(ListJoints, "LeftArm");
            int RightShoulder = SeatMotion.Find(ListJoints, "RightArm");
            int WristJoint = SeatMotion.Find(ListJoints, "RightHand");
            if (HeadJoint < 0 || HeadEnd < 0 || LeftShoulder < 0 || RightShoulder < 0 || WristJoint < 0)
            {
                return;
            }

            Vector3 Head = ListJoints[HeadJoint].ModelMatrix.Translation;
            Vector3 Up = ListJoints[HeadEnd].ModelMatrix.Translation - Head;
            Vector3 Across = ListJoints[LeftShoulder].ModelMatrix.Translation - ListJoints[RightShoulder].ModelMatrix.Translation;
            float HeadLength = Up.Length();
            Vector3 Forward = Vector3.Cross(Across, Up);
            if (HeadLength < .01f || Forward.LengthSquared() < .0001f)
            {
                return;
            }

            Up /= HeadLength;
            Forward = Vector3.Normalize(Forward);
            Vector3 Lips = Head + (Forward * .5f - Up * .10f) * HeadLength;
            Matrix4x4 Bottle = FootPlant.ToNumerics(DrinkBottle.GetWorld(Owner.Animation.BodyModel, Xna.Matrix.Identity));
            Vector3 Spout = Vector3.Transform(new Vector3(0f, DrinkBottle.MouthpieceHeight, 0f), Bottle);
            Vector3 BottleAxis = Vector3.TransformNormal(Vector3.UnitY, Bottle);
            Quaternion Turn = Quaternion.Slerp(Quaternion.Identity, FootPlant.FromTo(BottleAxis, -Forward - Up * .25f), Contact);
            Matrix4x4 WristMatrix = ListJoints[WristJoint].ModelMatrix;
            if (!Matrix4x4.Decompose(WristMatrix, out Vector3 Scale, out Quaternion WristRotation, out Vector3 Wrist))
            {
                return;
            }

            Vector3 ReorientedSpout = Wrist + Vector3.Transform(Spout - Wrist, Turn);
            Vector3 Grip = Wrist + (Lips - ReorientedSpout) * Contact;
            SeatMotion.PlaceLimb(Armature, ListJoints, "RightArm", "RightForeArm", "RightHand", Grip, Quaternion.Normalize(Turn * WristRotation));
        }

        static bool DrinkingJoint(string Name)
        {
            if (string.IsNullOrEmpty(Name))
            {
                return false;
            }

            string Joint = Name.Substring(Name.LastIndexOf(':') + 1);
            return Joint == "Spine2" || Joint == "Neck" || Joint == "Head" || Joint == "RightShoulder"
                || Joint == "RightArm" || Joint == "RightForeArm" || Joint.StartsWith("RightHand", StringComparison.Ordinal);
        }

        protected override AutomatedAction Copy()
        {
            return new DrinkAleAction(Owner) { RecordVisit = RecordVisit };
        }
    }
}
