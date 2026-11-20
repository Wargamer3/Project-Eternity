using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class ItemHandover
    {
        public const float TransferPhase = .54f;
        public bool Active { get; private set; }
        public bool Transferred { get; private set; }
        public bool Interrupted { get; private set; }
        public float Progress { get; private set; }
        public bool Holding
        {
            get
            {
                return Active && (!Transferred || Progress < .92f);
            }
        }
        public float GiverGap
        {
            get
            {
                return Giver.Gap;
            }
        }
        public float ReceiverGap
        {
            get
            {
                return Receiver.Gap;
            }
        }
        readonly Participant Giver;
        readonly Participant Receiver;
        readonly GiveItemAction Step;
        readonly ItemInfo Carried;
        readonly MapInfo Map;
        readonly AIObjective ReceiverObjective;
        readonly Vector3 Center;
        readonly Vector3 GiverOffset;
        readonly Vector3 ReceiverOffset;
        bool Returning;

        public ItemHandover(PlayerCharacter Source, PlayerCharacter Target, GiveItemAction Step, ItemInfo Carried)
        {
            this.Step = Step;
            this.Carried = Carried;
            Map = Source.SharedMapContex.CurrentMapInfo;
            ReceiverObjective = Target.Orders.TopObjective();
            Giver = new Participant(Source, "Give Item", "Right");
            Receiver = new Participant(Target, "Receive Item", "Right");
            Xna.Vector3 A = ChunkOrigin.ModelWorld(Source.Position, ChunkOrigin.Near(Map));
            Xna.Vector3 B = ChunkOrigin.ModelWorld(Target.Position, ChunkOrigin.Near(Map));
            Vector3 Direction = Vector3.Normalize(new Vector3(B.X - A.X, 0f, B.Z - A.Z));
            float Scale = MathF.Min(Source.Animation.BodyScale, Target.Animation.BodyScale);
            Center = new Vector3((A.X + B.X) * .5f, MathF.Max(A.Y, B.Y) + Scale * 25f, (A.Z + B.Z) * .5f);
            GiverOffset = -Direction * .45f + Vector3.UnitY * .4f;
            ReceiverOffset = Direction * .45f - Vector3.UnitY * .4f;
            Source.Movement.Handover = this;
            Target.Movement.Handover = this;
            Source.Movement.MovementSpeed = Xna.Vector3.Zero;
            Target.Movement.MovementSpeed = Xna.Vector3.Zero;
            Source.Animation.PlayMotion("Idle", true);
            Target.Animation.PlayMotion("Idle", true);
            Active = true;
        }

        public static bool Available(PlayerCharacter Source, PlayerCharacter Target, ItemInfo Item)
        {
            if (Source == Target || Item.OwnedItem == null || !Ready(Source) || !Ready(Target) || Source.SharedMapContex.CurrentMapInfo != Target.SharedMapContex.CurrentMapInfo
                || !Carrying(Source, Item) || Target.Inventory.HasItem(Item.OwnedItem.RelativePath))
            {
                return false;
            }
            AIObjective Objective = Target.Orders.TopObjective();
            if (Objective != null && Objective.ListRemainingStep.Count > 0)
            {
                return false;
            }
            if (CharacterAnimation.FindClip(Source.Animation.BodyModel, "Give Item") == null || CharacterAnimation.FindClip(Target.Animation.BodyModel, "Receive Item") == null)
            {
                return false;
            }
            Xna.Vector3 Direction = Target.Position - Source.Position;
            if (MathF.Abs(Direction.Z) > .5f)
            {
                return false;
            }
            Direction.Z = 0f;
            float Distance = Direction.Length();
            float Scale = MathF.Min(Source.Animation.BodyScale, Target.Animation.BodyScale);
            if (Distance < PhysicsManager.CharacterRadius * 2f + .1f || Distance > Scale * 30f)
            {
                return false;
            }
            Direction /= Distance;
            Xna.Vector3 SourceFacing = Xna.Vector3.TransformNormal(Xna.Vector3.UnitZ, Source.RotationMatrix);
            Xna.Vector3 TargetFacing = Xna.Vector3.TransformNormal(Xna.Vector3.UnitZ, Target.RotationMatrix);
            return Direction.X * SourceFacing.X + Direction.Y * SourceFacing.Z > .9f && Direction.X * TargetFacing.X + Direction.Y * TargetFacing.Z < -.9f;
        }

        static bool Ready(PlayerCharacter Owner)
        {
            return Owner.Animation.BodyModel != null && !Owner.Movement.HandingItem && !Owner.Movement.Pickup.Active && !Owner.Movement.Seating.Active && !Owner.Movement.BedRest.Active && !Owner.Movement.Swimming.Active && !Owner.Combat.KnockedOut
                && !Owner.Combat.Dying && !Owner.Combat.IsInCombat && !Owner.Life.Away.Busy && !Owner.Movement.OnBike && Owner.Movement.CurrentPose == Pose.Stand && (Owner.MaxHP == 0 || Owner.CurrentHP > 0)
                && (Owner.Movement.Parkour == null || !Owner.Movement.Parkour.IsActive) && Owner.Movement.MovementSpeed.LengthSquared() < .01f;
        }

        static bool Carrying(PlayerCharacter Owner, ItemInfo Item)
        {
            List<ItemInfo> ListCarried = new List<ItemInfo>();
            Owner.Inventory.CopyCarried(ListCarried);
            foreach (ItemInfo Stored in ListCarried)
            {
                if (Stored.OwnedItem == Item.OwnedItem && Stored.QuantityOwned > 0)
                {
                    return true;
                }
            }
            return false;
        }

        public void Cancel()
        {
            Interrupted = true;
            Returning = !Transferred;
        }

        public void Advance(PlayerCharacter Owner, float Seconds)
        {
            // One clock drives both characters regardless of their update order.
            if (!Active || Owner != Giver.Owner)
            {
                return;
            }
            if (!Giver.InPlace(Map) || !Receiver.InPlace(Map))
            {
                Cancel();
                Finish();
                return;
            }
            AIObjective Objective = Owner.Orders.TopObjective();
            if (Objective == null || Objective.ListRemainingStep.Count == 0 || Objective.ListRemainingStep[0] != Step || Receiver.Owner.Orders.TopObjective() != ReceiverObjective)
            {
                Cancel();
            }
            if (!Transferred && (!Carrying(Owner, Carried) || Receiver.Owner.Inventory.HasItem(Carried.OwnedItem.RelativePath)))
            {
                Cancel();
            }
            if (Returning)
            {
                Progress = MathF.Max(0f, Progress - Seconds / 1.2f);
                if (Progress == 0f)
                {
                    Finish();
                }
                return;
            }
            Progress = MathF.Min(1f, Progress + Seconds / Giver.Duration);
            if (!Transferred && !Interrupted && Progress >= TransferPhase)
            {
                if (Giver.Gap < .25f && Receiver.Gap < .25f)
                {
                    if (Owner.Inventory.RemoveCarried(Carried))
                    {
                        Receiver.Owner.Inventory.AddItem(new ItemInfo(Carried.OwnedItem, 1));
                        Transferred = true;
                    }
                    else
                    {
                        Cancel();
                    }
                }
                else if (Progress > .62f)
                {
                    Cancel();
                }
            }
            if (Progress == 1f)
            {
                Finish();
            }
        }

        void Finish()
        {
            Active = false;
            Giver.Owner.Movement.Handover = null;
            Receiver.Owner.Movement.Handover = null;
            Giver.Owner.Animation.PlayMotion("Idle", true);
            Receiver.Owner.Animation.PlayMotion("Idle", true);
        }

        public Xna.Vector3 ItemPosition()
        {
            Vector3 Point = Giver.PalmWorld() - GiverOffset;
            if (Transferred)
            {
                Point = Receiver.PalmWorld() - ReceiverOffset;
            }
            return new Xna.Vector3(Point.X, Point.Y, Point.Z);
        }

        public void PoseBody(PlayerCharacter Owner)
        {
            if (!Active)
            {
                return;
            }
            if (Owner == Giver.Owner)
            {
                Giver.Pose(Progress, Center + GiverOffset);
            }
            else
            {
                Receiver.Pose(Progress, Center + ReceiverOffset);
            }
        }

        sealed class Participant
        {
            public readonly PlayerCharacter Owner;
            public readonly float Duration;
            public float Gap = float.PositiveInfinity;
            readonly string Side;
            readonly int Track;
            readonly Xna.Vector3 Start;
            readonly Xna.Matrix Facing;
            readonly List<Matrix4x4> ListStanding;
            readonly List<Matrix4x4> ListFeet;
            Vector3 StandingHip;
            Vector3 ClipHip;
            Vector3 Adjustment;

            public Participant(PlayerCharacter Owner, string Clip, string Side)
            {
                ListStanding = new List<Matrix4x4>();
                ListFeet = new List<Matrix4x4>();
                this.Owner = Owner;
                this.Side = Side;
                Start = Owner.Position;
                Facing = Owner.RotationMatrix;
                Track = new List<string>(Owner.Animation.BodyModel.AnimationNames).IndexOf(Clip);
                Duration = Convert.ToSingle(Owner.Animation.BodyModel.AnimationDuration(Clip));
            }

            public bool InPlace(MapInfo Map)
            {
                return Owner.SharedMapContex.CurrentMapInfo == Map && !Owner.Combat.Dying && !Owner.Combat.KnockedOut && !Owner.Combat.IsInCombat && !Owner.Life.Away.Busy && Owner.RotationMatrix == Facing
                    && Xna.Vector3.DistanceSquared(Start, Owner.Position) < .25f;
            }

            Vector3 Palm()
            {
                IReadOnlyList<NodeInstance> ListNodes = Owner.Animation.BodyModel.Armature.LogicalNodes;
                return Vector3.Lerp(ListNodes[SeatMotion.Find(ListNodes, Side + "Hand")].ModelMatrix.Translation, ListNodes[SeatMotion.Find(ListNodes, Side + "HandMiddle1")].ModelMatrix.Translation, .7f);
            }

            Matrix4x4 World()
            {
                return FootPlant.ToNumerics(Owner.Rendering.GetBodyWorld(ChunkOrigin.Near(Owner.SharedMapContex.CurrentMapInfo)));
            }

            public Vector3 PalmWorld()
            {
                return Vector3.Transform(Palm(), World());
            }

            public void Pose(float Progress, Vector3 Target)
            {
                ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
                IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
                Matrix4x4 Transform = World();
                Matrix4x4 Inverse;
                Matrix4x4.Invert(Transform, out Inverse);
                int Hips = SeatMotion.Find(ListNodes, "Hips");
                if (ListStanding.Count == 0)
                {
                    foreach (NodeInstance Node in ListNodes)
                    {
                        ListStanding.Add(Node.LocalMatrix);
                    }
                    StandingHip = Vector3.Transform(ListNodes[Hips].ModelMatrix.Translation, Transform);
                    ListFeet.Add(ListNodes[SeatMotion.Find(ListNodes, "LeftFoot")].ModelMatrix * Transform);
                    ListFeet.Add(ListNodes[SeatMotion.Find(ListNodes, "RightFoot")].ModelMatrix * Transform);
                    Armature.SetAnimationFrame(Track, 0f, false);
                    ClipHip = ListNodes[Hips].ModelMatrix.Translation;
                    Armature.SetAnimationFrame(Track, Duration * .5f, false);
                    Adjustment = Target - (StandingHip + Vector3.TransformNormal(Palm() - ClipHip, Transform));
                    float Limit = Owner.Animation.BodyScale * 2f;
                    Adjustment.X = Math.Clamp(Adjustment.X, -Limit, Limit);
                    Adjustment.Y = Math.Clamp(Adjustment.Y, -Limit, 0f);
                    Adjustment.Z = Math.Clamp(Adjustment.Z, -Limit, Limit);
                }
                Armature.SetAnimationFrame(Track, Progress * Duration, false);
                Vector3 AnimatedHip = ListNodes[Hips].ModelMatrix.Translation;
                float Blend = SeatMotion.Smooth(Progress / .12f) * (1f - SeatMotion.Smooth((Progress - .9f) / .1f));
                float Reach = SeatMotion.Smooth((Progress - .12f) / .3f) * (1f - SeatMotion.Smooth((Progress - .65f) / .23f));
                for (int N = 0; N < ListNodes.Count; N++)
                {
                    Armature.SetLocalMatrix(ListNodes[N].Name, SeatMotion.Blend(ListStanding[N], ListNodes[N].LocalMatrix, Blend));
                }
                Vector3 Hip = StandingHip + Vector3.TransformNormal(AnimatedHip - ClipHip, Transform) * Blend + Adjustment * Reach;
                SeatMotion.Move(Armature, ListNodes[Hips], Quaternion.Identity, Vector3.Transform(Hip, Inverse));
                bool[] ArrayPosed = new bool[ListNodes.Count];
                ArrayPosed[Hips] = true;
                FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
                int FootIndex = 0;
                foreach (string FootSide in new List<string> { "Left", "Right" })
                {
                    Vector3 Scale;
                    Quaternion Rotation;
                    Vector3 Position;
                    Matrix4x4.Decompose(ListFeet[FootIndex] * Inverse, out Scale, out Rotation, out Position);
                    SeatMotion.PlaceLimb(Armature, ListNodes, FootSide + "UpLeg", FootSide + "Leg", FootSide + "Foot", Position, Rotation);
                    FootIndex++;
                }
                NodeInstance Hand = ListNodes[SeatMotion.Find(ListNodes, Side + "Hand")];
                Vector3 HandScale;
                Quaternion HandRotation;
                Vector3 HandPosition;
                Matrix4x4.Decompose(Hand.ModelMatrix, out HandScale, out HandRotation, out HandPosition);
                Vector3 Desired = Vector3.Transform(Target, Inverse) - (Palm() - HandPosition);
                float Contact = SeatMotion.Smooth((Progress - .30f) / .14f) * (1f - SeatMotion.Smooth((Progress - .60f) / .16f));
                SeatMotion.PlaceLimb(Armature, ListNodes, Side + "Arm", Side + "ForeArm", Side + "Hand", Vector3.Lerp(HandPosition, Desired, Contact), HandRotation);
                Gap = Vector3.Distance(PalmWorld(), Target);
            }
        }
    }

    public sealed class GiveItemAction : LifeSimStep
    {
        readonly PlayerCharacter Receiver;
        readonly ItemInfo Carried;
        ItemHandover Motion;
        bool Started;

        public GiveItemAction(PlayerCharacter Owner, PlayerCharacter Receiver, ItemInfo Carried)
            : base("Hand over item", Owner, 0d)
        {
            this.Receiver = Receiver;
            this.Carried = Carried;
        }

        protected override bool AdvanceUse(Xna.GameTime Time)
        {
            if (!Started)
            {
                Started = true;
                if (!ItemHandover.Available(Owner, Receiver, Carried))
                {
                    Owner.Logs.AddLog("Could not hand over the item: both characters must be ready, facing each other and within reach.");
                    return false;
                }
                Motion = new ItemHandover(Owner, Receiver, this, Carried);
            }
            return Motion.Active;
        }

        public override void OnCancel()
        {
            if (Motion != null)
            {
                Motion.Cancel();
            }
            base.OnCancel();
        }

        protected override AutomatedAction Copy()
        {
            return new GiveItemAction(Owner, Receiver, Carried);
        }
    }
}
