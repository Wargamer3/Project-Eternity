using ProjectEternity.Core.Graphics.Importing;
using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    [FirstUpdateMethods(nameof(Advance))]
    public sealed class PickupMotion
    {
        internal const string TablePickupClip = "Table Pickup";
        internal const string GroundPickupClip = "Ground Pickup";
        internal const string TablePutDownClip = "Table Put Down";
        public const float GraspPhase = .52f;
        public const float StowPhase = .90f;
        public const float ReleasePhase = .52f;
        public bool Active { get; private set; }
        public bool Interrupted { get; private set; }
        public bool Grasped { get; private set; }
        public float Progress { get; private set; }
        public float ContactGap { get; private set; }
        public bool Placing { get; private set; }
        public bool Released { get; private set; }
        public bool Holding
        {
            get
            {
                if (Placing)
                {
                    return Active && !Released;
                }
                return Active && Grasped && Progress < StowPhase;
            }
        }
        AutomatedAction SourceAction;
        MapInfo Map;
        Xna.Vector3 StartPosition;
        Xna.Vector3 ItemPosition;
        bool Returning;
        bool Prepared;
        int Track;
        float Duration;
        Vector3 StandingHip;
        Vector3 ClipHip;
        Vector3 ContactAdjustment;
        readonly List<Matrix4x4> ListStanding;
        readonly List<Vector3> ListFeet;
        readonly List<Quaternion> ListFootRotations;

        public PickupMotion()
        {
            ListStanding = new List<Matrix4x4>();
            ListFeet = new List<Vector3>();
            ListFootRotations = new List<Quaternion>();
        }


        public static Xna.Vector3 Approach(PlayerCharacter Owner, BelievedObject Item)
        {
            Xna.Vector3 Start = ChunkOrigin.Rebase(Owner.Position, Owner.SharedMapContex.CurrentMapInfo, Item.Chunk);
            Xna.Vector3 Direction = Item.LocalPosition - Start;
            Direction.Z = 0f;
            if (Direction.LengthSquared() < .001f)
            {
                Xna.Vector3 Facing = Xna.Vector3.TransformNormal(Xna.Vector3.UnitZ, Owner.RotationMatrix);
                Direction = new Xna.Vector3(Facing.X, Facing.Z, 0f);
            }
            Direction.Normalize();
            Xna.Vector3 Position = Item.LocalPosition - Direction * (Owner.Animation.BodyScale * 9f);
            if (Item.LocalPosition.Z - Start.Z > 2f)
            {
                Position.Z = Start.Z;
            }
            return Position;
        }

        public static string AnimationName(PlayerCharacter Owner, Xna.Vector3 Item)
        {
            if (Item.Z - Owner.Position.Z > 2f)
            {
                return TablePickupClip;
            }
            return GroundPickupClip;
        }

        public bool Owns(AutomatedAction Step)
        {
            return SourceAction == Step;
        }

        public void Begin(PlayerCharacter Owner, TakeItemAction Step, Xna.Vector3 Item)
        {
            Start(Owner, Step, Item, AnimationName(Owner, Item));
        }

        public void BeginPlacement(PlayerCharacter Owner, PutItemAction Step, Xna.Vector3 Item)
        {
            Start(Owner, Step, Item, TablePutDownClip);
            Placing = true;
        }

        void Start(PlayerCharacter Owner, AutomatedAction Step, Xna.Vector3 Item, string Clip)
        {
            SourceAction = Step;
            Map = Owner.SharedMapContex.CurrentMapInfo;
            StartPosition = Owner.Position;
            ItemPosition = Item;
            Active = true;
            Interrupted = false;
            Returning = false;
            Grasped = false;
            Placing = false;
            Released = false;
            Prepared = false;
            Progress = 0f;
            ContactGap = float.PositiveInfinity;
            Track = new List<string>(Owner.Animation.BodyModel.AnimationNames).IndexOf(Clip);
            Duration = Convert.ToSingle(Owner.Animation.BodyModel.AnimationDuration(Clip));
            Owner.Movement.MovementSpeed = Xna.Vector3.Zero;
        }

        public void Grasp()
        {
            Grasped = true;
        }

        public void Release()
        {
            Released = true;
        }

        public void Cancel()
        {
            if (!Active)
            {
                return;
            }
            Interrupted = true;
            Returning = !Grasped;
            if (Placing)
            {
                Returning = !Released;
            }
        }

        public void Advance(PlayerCharacter Owner, float Seconds)
        {
            if (!Active)
            {
                return;
            }
            if (Owner.SharedMapContex.CurrentMapInfo != Map || Xna.Vector3.DistanceSquared(Owner.Position, StartPosition) > 1f || Owner.Combat.KnockedOut || Owner.Combat.Dying)
            {
                Interrupted = true;
                Finish(Owner);
                return;
            }
            AIObjective Objective = Owner.Orders.TopObjective();
            if (Objective == null || Objective.ListRemainingStep.Count == 0 || Objective.ListRemainingStep[0] != SourceAction)
            {
                Cancel();
            }
            if (Returning)
            {
                Progress = MathF.Max(0f, Progress - Seconds / 1.4f);
                if (Progress <= 0f)
                {
                    Finish(Owner);
                }
            }
            else
            {
                Progress = MathF.Min(1f, Progress + Seconds / Duration);
                if (Progress >= 1f)
                {
                    Finish(Owner);
                }
            }
        }

        void Finish(PlayerCharacter Owner)
        {
            Active = false;
        }

        static Vector3 Palm(IReadOnlyList<NodeInstance> ListNodes)
        {
            Vector3 Hand = ListNodes[SeatMotion.Find(ListNodes, "RightHand")].ModelMatrix.Translation;
            Vector3 Fingers = ListNodes[SeatMotion.Find(ListNodes, "RightHandMiddle1")].ModelMatrix.Translation;
            return Vector3.Lerp(Hand, Fingers, .7f);
        }

        public Xna.Vector3 GripPosition(PlayerCharacter Owner, Xna.Vector3 Shift)
        {
            Vector3 Point = Palm(Owner.Animation.BodyModel.Armature.LogicalNodes);
            return Xna.Vector3.Transform(new Xna.Vector3(Point.X, Point.Y, Point.Z), Owner.Rendering.GetBodyWorld(Shift));
        }

        Vector3 Contact(PlayerCharacter Owner)
        {
            Xna.Vector3 Point = ChunkOrigin.ModelWorld(ItemPosition, ChunkOrigin.Near(Owner.SharedMapContex.CurrentMapInfo));
            return new Vector3(Point.X, Point.Y + Owner.Animation.BodyScale * 1.35f, Point.Z);
        }

        public void PoseBody(PlayerCharacter Owner)
        {
            if (!Active)
            {
                return;
            }
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            Matrix4x4 World = FootPlant.ToNumerics(Owner.Rendering.GetBodyWorld(ChunkOrigin.Near(Map)));
            Matrix4x4 Inverse;
            Matrix4x4.Invert(World, out Inverse);
            if (!Prepared)
            {
                Prepare(Owner, Armature, ListNodes, World);
            }
            Armature.SampleMotionFrame(Track, Progress * Duration, false);
            int Hips = SeatMotion.Find(ListNodes, "Hips");
            Vector3 AnimatedHip = ListNodes[Hips].ModelMatrix.Translation;
            float Blend = SeatMotion.Smooth(Progress / .12f) * (1f - SeatMotion.Smooth((Progress - .90f) / .10f));
            float Reach = SeatMotion.Smooth((Progress - .16f) / .25f) * (1f - SeatMotion.Smooth((Progress - .65f) / .23f));
            for (int N = 0; N < ListNodes.Count; N++)
            {
                Armature.SetLocalMatrix(ListNodes[N].Name, SeatMotion.Blend(ListStanding[N], ListNodes[N].LocalMatrix, Blend));
            }
            Vector3 Hip = StandingHip + Vector3.TransformNormal(AnimatedHip - ClipHip, World) * Blend + ContactAdjustment * Reach;
            SeatMotion.Move(Armature, ListNodes[Hips], Quaternion.Identity, Vector3.Transform(Hip, Inverse));
            bool[] ArrayPosed = new bool[ListNodes.Count];
            ArrayPosed[Hips] = true;
            FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            int SideIndex = 0;
            foreach (string Side in new List<string> { "Left", "Right" })
            {
                Vector3 Scale;
                Quaternion Rotation;
                Vector3 Position;
                Matrix4x4.Decompose(Matrix4x4.CreateFromQuaternion(ListFootRotations[SideIndex]) * Inverse, out Scale, out Rotation, out Position);
                SeatMotion.PlaceLimb(Armature, ListNodes, Side + "UpLeg", Side + "Leg", Side + "Foot", Vector3.Transform(ListFeet[SideIndex], Inverse), Rotation);
                SideIndex++;
            }
            NodeInstance Hand = ListNodes[SeatMotion.Find(ListNodes, "RightHand")];
            Vector3 HandScale;
            Quaternion HandRotation;
            Vector3 HandPosition;
            Matrix4x4.Decompose(Hand.ModelMatrix, out HandScale, out HandRotation, out HandPosition);
            Vector3 PalmOffset = Palm(ListNodes) - HandPosition;
            Vector3 DesiredHand = Vector3.Transform(Contact(Owner), Inverse) - PalmOffset;
            float Plant = SeatMotion.Smooth((Progress - .30f) / .13f) * (1f - SeatMotion.Smooth((Progress - .55f) / .15f));
            SeatMotion.PlaceLimb(Armature, ListNodes, "RightArm", "RightForeArm", "RightHand", Vector3.Lerp(HandPosition, DesiredHand, Plant), HandRotation);
            ContactGap = Vector3.Distance(Vector3.Transform(Palm(ListNodes), World), Contact(Owner));
        }

        void Prepare(PlayerCharacter Owner, ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, Matrix4x4 World)
        {
            ListStanding.Clear();
            ListFeet.Clear();
            ListFootRotations.Clear();
            foreach (NodeInstance StandingPoseNode in ListNodes)
            {
                ListStanding.Add(StandingPoseNode.LocalMatrix);
            }
            StandingHip = Vector3.Transform(ListNodes[SeatMotion.Find(ListNodes, "Hips")].ModelMatrix.Translation, World);
            foreach (string Side in new List<string> { "Left", "Right" })
            {
                Matrix4x4 Foot = ListNodes[SeatMotion.Find(ListNodes, Side + "Foot")].ModelMatrix * World;
                ListFeet.Add(Foot.Translation);
                Vector3 Scale;
                Quaternion Rotation;
                Vector3 Position;
                Matrix4x4.Decompose(Foot, out Scale, out Rotation, out Position);
                ListFootRotations.Add(Rotation);
            }
            Armature.SampleMotionFrame(Track, 0f, false);
            ClipHip = ListNodes[SeatMotion.Find(ListNodes, "Hips")].ModelMatrix.Translation;
            Armature.SampleMotionFrame(Track, Duration * .5f, false);
            Vector3 ExpectedPalm = StandingHip + Vector3.TransformNormal(Palm(ListNodes) - ClipHip, World);
            float AdjustmentWeight = .5f;
            float AdjustmentLimit = 1.5f;
            float UpwardLimit = AdjustmentLimit;
            if (ItemPosition.Z - StartPosition.Z > 2f)
            {
                AdjustmentWeight = 1f;
                AdjustmentLimit = Owner.Animation.BodyScale * 6f;
                UpwardLimit = 0f;
            }
            ContactAdjustment = (Contact(Owner) - ExpectedPalm) * AdjustmentWeight;
            ContactAdjustment.X = Math.Clamp(ContactAdjustment.X, -AdjustmentLimit, AdjustmentLimit);
            ContactAdjustment.Y = Math.Clamp(ContactAdjustment.Y, -AdjustmentLimit, UpwardLimit);
            ContactAdjustment.Z = Math.Clamp(ContactAdjustment.Z, -AdjustmentLimit, AdjustmentLimit);
            Prepared = true;
        }
    }
}
