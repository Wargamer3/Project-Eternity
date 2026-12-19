using ProjectEternity.Core.Graphics.Importing;
using ProjectEternity.Core.Graphics;
using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    [FirstUpdateMethods(nameof(Advance))]
    public sealed class BedMotion
    {
        const string SleepingClip = "Laying Sleeping";
        const string SittingClip = "Sitting Idle";
        public bool Active { get; private set; }
        public bool Waking { get; private set; }
        public bool Interrupted { get; private set; }
        public float Progress { get; private set; }
        public float RestSeconds { get; private set; }
        public FurnitureItem Furniture { get; private set; }
        MapInfo Map;
        SleepInBedAction SourceAction;
        Vector3 Shape;
        Xna.Vector3 OriginalPosition;
        float OriginalAngle;
        float StartYaw;
        float ApproachTurnAngle;
        int LeadingFoot;
        float IdleTime;
        float SideSign;
        float HeelClearance;
        bool Prepared;
        int SleepTrack;
        readonly List<Matrix4x4> ListStanding;
        readonly List<Matrix4x4> ListSitting;
        readonly List<Vector3> ListStandingFeet;
        readonly List<Vector3> ListSeatedFeet;
        readonly List<Quaternion> ListFootRotations;
        readonly List<Quaternion> ListSeatedFootRotations;
        readonly List<Vector3> ListSleepFeet;
        readonly List<Quaternion> ListSleepFootRotations;
        readonly List<int> ListSupportBones;
        readonly List<Matrix4x4> ListSupportRotations;
        Vector3 StandingHip;
        Vector3 ApproachHip;
        Vector3 TurningFoot;
        Quaternion TurningFootRotation;
        Vector3 SeatHip;
        Vector3 SleepHip;

        public BedMotion()
        {
            ListStanding = new List<Matrix4x4>();
            ListSitting = new List<Matrix4x4>();
            ListStandingFeet = new List<Vector3>();
            ListSeatedFeet = new List<Vector3>();
            ListFootRotations = new List<Quaternion>();
            ListSeatedFootRotations = new List<Quaternion>();
            ListSleepFeet = new List<Vector3>();
            ListSleepFootRotations = new List<Quaternion>();
            ListSupportBones = new List<int>();
            ListSupportRotations = new List<Matrix4x4>();
        }


        public static float SurfaceHeight(FurnitureItem Bed)
        {
            if (Bed.Interaction == "Bunk Bed")
            {
                return Bed.Height * .27f;
            }
            return Bed.Height * .60f;
        }

        public static Xna.Vector3 Approach(PlayerCharacter Owner, FurnitureItem Bed)
        {
            Xna.Vector3 Point = Bed.Beside();
            if (Bed.Interaction == "King Bed")
            {
                foreach (LifeSimStep Reservation in Bed.Reservations)
                {
                    if (Reservation.Owner == Owner || !Reservation.ReservationCurrent)
                    {
                        continue;
                    }
                    float Across;
                    float Along;
                    Bed.MapToLocal(Reservation.ReservedPosition.X, Reservation.ReservedPosition.Y, out Across, out Along);
                    if (Across < 0f)
                    {
                        Point.X = 2f * Bed.Position.X - Point.X;
                        Point.Y = 2f * Bed.Position.Y - Point.Y;
                    }
                    break;
                }
            }
            return Point;
        }

        // Starts reading the sitting and sleeping clips in the background.
        internal void PrepareClips(GltfModel Body)
        {
            Body.PrepareAnimation(SittingClip);
            Body.PrepareAnimation(SleepingClip);
        }

        public bool Owns(AutomatedAction Step)
        {
            return Step == SourceAction;
        }

        public void Begin(PlayerCharacter Owner, SleepInBedAction Action, FurnitureItem Bed, MapInfo Area)
        {
            Furniture = Bed;
            Map = Area;
            SourceAction = Action;
            Shape = new Vector3(Bed.Width, Bed.Length, Bed.Height);
            OriginalPosition = Bed.Position;
            OriginalAngle = Bed.Angle;
            StartYaw = ThirdPersonRig.YawOf(Owner.RotationMatrix);
            Xna.Vector3 LocalPosition = ChunkOrigin.ChunkToPiece(Owner, Bed, Owner.Position);
            float Across;
            float Along;
            Bed.MapToLocal(LocalPosition.X, LocalPosition.Y, out Across, out Along);
            SideSign = -1f;
            if (Across > 0f)
            {
                SideSign = 1f;
            }
            LeadingFoot = 0;
            if (SideSign > 0f)
            {
                LeadingFoot = 1;
            }
            ApproachTurnAngle = Xna.MathHelper.WrapAngle(-Bed.Angle + SideSign * MathF.PI * .5f - StartYaw);
            if (MathF.Abs(ApproachTurnAngle) > MathF.PI * .99f)
            {
                ApproachTurnAngle = SideSign * MathF.PI;
            }
            Active = true;
            Waking = false;
            Interrupted = false;
            Prepared = false;
            Progress = 0f;
            IdleTime = 0f;
            Owner.Movement.MovementSpeed = Xna.Vector3.Zero;
        }

        public void Wake(bool Interrupt)
        {
            if (Active)
            {
                Waking = true;
                Interrupted |= Interrupt;
            }
        }

        public void Advance(PlayerCharacter Owner, float Seconds)
        {
            RestSeconds = 0f;
            if (!Active)
            {
                return;
            }
            if (Owner.SharedMapContex.CurrentMapInfo != Map || !LifeKnowledge.FurniturePresent(Map, Furniture) || Furniture.Position != OriginalPosition || Furniture.Angle != OriginalAngle
                || new Vector3(Furniture.Width, Furniture.Length, Furniture.Height) != Shape)
            {
                Interrupted = true;
                Finish(Owner);
                return;
            }
            if (!Waking && !SourceAction.ReservationCurrent)
            {
                Wake(true);
            }
            float Direction = 1f;
            if (Waking)
            {
                Direction = -1f;
            }
            else
            {
                RestSeconds = MathF.Max(0f, Seconds - (1f - Progress) * 4.4f);
            }
            Progress = Math.Clamp(Progress + Direction * Seconds / 4.4f, 0f, 1f);
            float Turn = ApproachTurn(Progress);
            float BedTurn = SeatMotion.Smooth((Progress - .46f) / .38f);
            float Yaw = StartYaw + ApproachTurnAngle * Turn - SideSign * BedTurn * MathF.PI * .5f;
            Owner.RotationMatrix = Xna.Matrix.CreateRotationY(Yaw);
            if (Waking && Progress <= 0f)
            {
                Finish(Owner);
            }
        }

        void Finish(PlayerCharacter Owner)
        {
            Active = false;
            Waking = false;
            Furniture = null;
            Owner.Movement.CurrentPose = Pose.Stand;
        }

        Matrix4x4 BedWorld(PlayerCharacter Owner)
        {
            Xna.Vector3 Point = ChunkOrigin.PieceToChunk(Map, Furniture, Furniture.Position);
            Point = ChunkOrigin.Rebase(Point, Map, Owner.SharedMapContex.CurrentMapInfo);
            Xna.Vector3 Origin = ChunkOrigin.ModelWorld(Point, ChunkOrigin.Near(Owner.SharedMapContex.CurrentMapInfo));
            return Matrix4x4.CreateRotationY(-Furniture.Angle) * Matrix4x4.CreateTranslation(Origin.X, Origin.Y, Origin.Z);
        }

        static float ApproachTurn(float Phase)
        {
            return .5f * SeatMotion.Smooth(Phase / .08f) + .5f * SeatMotion.Smooth((Phase - .09f) / .09f);
        }

        static Vector3 SupportShift(Vector3 Hip, Vector3 Foot, float Amount)
        {
            Vector3 Direction = Foot - Hip;
            Direction.Y = 0f;
            return Direction * (Amount / MathF.Max(1f, Direction.Length()));
        }

        void ApproachFoot(int Side, Matrix4x4 Bed, out Vector3 Foot, out Quaternion Rotation)
        {
            Vector3 SeatedFoot = Vector3.Transform(ListSeatedFeet[Side], Bed);
            if (Side == LeadingFoot)
            {
                float First = SeatMotion.Smooth(Progress / .08f);
                float Last = SeatMotion.Smooth((Progress - .19f) / .07f);
                Foot = Vector3.Lerp(ListStandingFeet[Side], TurningFoot, First);
                Foot = Vector3.Lerp(Foot, SeatedFoot, Last);
                Foot.Y += MathF.Sin(First * MathF.PI) * 1.2f + MathF.Sin(Last * MathF.PI);
                Rotation = Quaternion.Slerp(ListFootRotations[Side], TurningFootRotation, First);
                Rotation = Quaternion.Slerp(Rotation, ListSeatedFootRotations[Side], Last);
            }
            else
            {
                float Step = SeatMotion.Smooth((Progress - .09f) / .09f);
                Foot = Vector3.Lerp(ListStandingFeet[Side], SeatedFoot, Step);
                Foot.Y += MathF.Sin(Step * MathF.PI) * 1.4f;
                Rotation = Quaternion.Slerp(ListFootRotations[Side], ListSeatedFootRotations[Side], Step);
            }
        }

        Vector3 SupportedHip(PlayerCharacter Owner, IReadOnlyList<NodeInstance> ListNodes, Matrix4x4 World, Matrix4x4 Bed, Vector3 Desired)
        {
            if (Progress >= .4f)
            {
                return Desired;
            }
            Vector3 Hip = ListNodes[SeatMotion.Find(ListNodes, "Hips")].ModelMatrix.Translation;
            int SideIndex = 0;
            foreach (string Side in new List<string> { "Left", "Right" })
            {
                Vector3 Thigh = ListNodes[SeatMotion.Find(ListNodes, Side + "UpLeg")].ModelMatrix.Translation;
                Vector3 Knee = ListNodes[SeatMotion.Find(ListNodes, Side + "Leg")].ModelMatrix.Translation;
                Vector3 Ankle = ListNodes[SeatMotion.Find(ListNodes, Side + "Foot")].ModelMatrix.Translation;
                float Reach = (Vector3.Distance(Thigh, Knee) + Vector3.Distance(Knee, Ankle)) * Owner.Animation.BodyScale * .998f;
                Vector3 Offset = Vector3.TransformNormal(Thigh - Hip, World);
                Vector3 Foot;
                Quaternion Rotation;
                ApproachFoot(SideIndex, Bed, out Foot, out Rotation);
                Vector3 Across = Foot - Desired - Offset;
                Across.Y = 0f;
                float Rise = MathF.Sqrt(MathF.Max(0f, Reach * Reach - Across.LengthSquared()));
                Desired.Y = MathF.Min(Desired.Y, Foot.Y + Rise - Offset.Y);
                SideIndex++;
            }
            return Desired;
        }

        public void PoseBody(PlayerCharacter Owner, float Seconds)
        {
            if (!Active)
            {
                return;
            }
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            Matrix4x4 World = FootPlant.ToNumerics(Owner.Rendering.GetBodyWorld(ChunkOrigin.Near(Owner.SharedMapContex.CurrentMapInfo)));
            Matrix4x4 Inverse;
            Matrix4x4.Invert(World, out Inverse);
            Matrix4x4 Bed = BedWorld(Owner);
            if (!Prepared)
            {
                Prepare(Owner, Armature, ListNodes, World, Bed);
            }
            float Sit = SeatMotion.Smooth((Progress - .27f) / .13f);
            float Lie = SeatMotion.Smooth((Progress - .52f) / .45f);
            float Across = SeatMotion.Smooth((Progress - .50f) / .34f);
            IdleTime += Seconds;
            Armature.SampleMotionFrame(SleepTrack, IdleTime, true);
            for (int S = 0; S < ListSupportBones.Count; S++)
            {
                NodeInstance Node = ListNodes[ListSupportBones[S]];
                Matrix4x4 Rest = ListSupportRotations[S];
                Rest.Translation = Node.LocalMatrix.Translation;
                Armature.SetLocalMatrix(Node.Name, Rest);
            }
            foreach (NodeInstance PoseNode in ListNodes)
            {
                Armature.SetLocalMatrix(PoseNode.Name, PoseNode.LocalMatrix);
            }
            int Hips = SeatMotion.Find(ListNodes, "Hips");
            Vector3 ClipHip = ListNodes[Hips].ModelMatrix.Translation;
            ListSleepFeet.Clear();
            ListSleepFootRotations.Clear();
            Matrix4x4 FinalWorld = Matrix4x4.CreateScale(Owner.Animation.BodyScale) * Matrix4x4.CreateRotationY(-Furniture.Angle);
            foreach (string Side in new List<string> { "Left", "Right" })
            {
                Matrix4x4 Foot = ListNodes[SeatMotion.Find(ListNodes, Side + "Foot")].ModelMatrix;
                Vector3 Thigh = ListNodes[SeatMotion.Find(ListNodes, Side + "UpLeg")].ModelMatrix.Translation;
                Vector3 Knee = ListNodes[SeatMotion.Find(ListNodes, Side + "Leg")].ModelMatrix.Translation;
                float LegLength = (Vector3.Distance(Thigh, Knee) + Vector3.Distance(Knee, Foot.Translation)) * Owner.Animation.BodyScale;
                Vector3 Target = SleepHip + (Thigh - ClipHip) * Owner.Animation.BodyScale;
                float Rise = SurfaceHeight(Furniture) + HeelClearance - Target.Y;
                // Almost full extension leaves a soft knee instead of the source clip's crouch.
                Target.Z += MathF.Sqrt(LegLength * LegLength * .994f - Rise * Rise);
                Target.Y += Rise;
                ListSleepFeet.Add(Target);
                Vector3 Scale;
                Quaternion Rotation;
                Vector3 Position;
                Matrix4x4.Decompose(Foot * FinalWorld, out Scale, out Rotation, out Position);
                ListSleepFootRotations.Add(Rotation);
            }
            for (int N = 0; N < ListNodes.Count; N++)
            {
                Matrix4x4 Posed = SeatMotion.Blend(ListStanding[N], ListSitting[N], Sit);
                Armature.SetLocalMatrix(ListNodes[N].Name, SeatMotion.Blend(Posed, ListNodes[N].LocalMatrix, Lie));
            }
            float FirstStep = SeatMotion.Smooth(Progress / .08f);
            float SecondStep = SeatMotion.Smooth((Progress - .09f) / .09f);
            float LastStep = SeatMotion.Smooth((Progress - .19f) / .07f);
            Vector3 HipWorld = Vector3.Lerp(StandingHip, ApproachHip, ApproachTurn(Progress));
            HipWorld = Vector3.Lerp(HipWorld, Vector3.Transform(SeatHip, Bed), Sit);
            float FirstWeight = MathF.Sin(FirstStep * MathF.PI);
            float SecondWeight = MathF.Sin(SecondStep * MathF.PI);
            float LastWeight = MathF.Sin(LastStep * MathF.PI);
            HipWorld += SupportShift(HipWorld, ListStandingFeet[1 - LeadingFoot], FirstWeight * .6f);
            HipWorld += SupportShift(HipWorld, TurningFoot, SecondWeight * .6f);
            HipWorld += SupportShift(HipWorld, Vector3.Transform(ListSeatedFeet[1 - LeadingFoot], Bed), LastWeight * .35f);
            HipWorld.Y -= .8f * (FirstWeight + SecondWeight) + .35f * LastWeight;
            Vector3 RestingHip = Vector3.Lerp(SeatHip, SleepHip, Lie);
            RestingHip.X = SeatHip.X + (SleepHip.X - SeatHip.X) * Across;
            HipWorld += Vector3.TransformNormal(RestingHip - SeatHip, Bed);
            HipWorld = SupportedHip(Owner, ListNodes, World, Bed, HipWorld);
            SeatMotion.Move(Armature, ListNodes[Hips], Quaternion.Identity, Vector3.Transform(HipWorld, Inverse));
            bool[] ArrayPosed = new bool[ListNodes.Count];
            ArrayPosed[Hips] = true;
            FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            int SideIndex = 0;
            foreach (string Side in new List<string> { "Left", "Right" })
            {
                float Start = .40f + SideIndex * .035f;
                float Lift = SeatMotion.Smooth((Progress - Start) / .15f);
                float TurnLegs = SeatMotion.Smooth((Progress - .46f) / .38f);
                float Extend = SeatMotion.Smooth((Progress - .65f) / .32f);
                Vector3 Foot;
                Quaternion SeatedRotation;
                // Only the swinging foot travels. Its partner remains a world-space
                // support until the next step, including during the reversed exit.
                ApproachFoot(SideIndex, Bed, out Foot, out SeatedRotation);
                Vector3 Offset = ListSeatedFeet[SideIndex] - SeatHip;
                Offset.Y = 0f;
                float SeatedReach = MathF.Abs(Offset.X);
                float RaisedReach = (ListSleepFeet[SideIndex].Z - SleepHip.Z) * .93f;
                Offset.X = SideSign * (SeatedReach + (RaisedReach - SeatedReach) * Lift);
                Offset = Vector3.TransformNormal(Offset, Matrix4x4.CreateRotationY(-SideSign * TurnLegs * MathF.PI * .5f));
                Offset = Vector3.Lerp(Offset, ListSleepFeet[SideIndex] - SleepHip, Extend);
                Vector3 Lifted = RestingHip + Offset;
                float ClearHeight = SurfaceHeight(Furniture) + HeelClearance + .9f;
                Lifted.Y = ListSeatedFeet[SideIndex].Y + (ClearHeight - ListSeatedFeet[SideIndex].Y) * Lift - .9f * Extend;
                if (Progress > Start)
                {
                    Foot = Vector3.Transform(Lifted, Bed);
                }
                Quaternion WorldRotation = Quaternion.Slerp(SeatedRotation, ListSleepFootRotations[SideIndex], TurnLegs);
                Vector3 Scale;
                Quaternion Rotation;
                Vector3 Position;
                Matrix4x4.Decompose(Matrix4x4.CreateFromQuaternion(WorldRotation) * Inverse, out Scale, out Rotation, out Position);
                Vector3 KneeDirection = ListNodes[SeatMotion.Find(ListNodes, Side + "Leg")].ModelMatrix.Translation - ListNodes[SeatMotion.Find(ListNodes, Side + "UpLeg")].ModelMatrix.Translation;
                Vector3 Facing = Vector3.TransformNormal(Vector3.UnitZ, FootPlant.ToNumerics(Owner.RotationMatrix));
                Vector3 Up = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY * .6f + Facing, Inverse));
                Vector3 BendDirection = Vector3.Lerp(Vector3.Normalize(KneeDirection), Up, SeatMotion.Smooth((Progress - .38f) / .13f));
                SeatMotion.PlaceLimb(Armature, ListNodes, Side + "UpLeg", Side + "Leg", Side + "Foot", Vector3.Transform(Foot, Inverse), Rotation, BendDirection);
                SideIndex++;
            }
            float Support = SeatMotion.Smooth((Progress - .20f) / .12f) * (1f - SeatMotion.Smooth((Progress - .68f) / .16f));
            string SupportSide = "Right";
            if (SideSign > 0f)
            {
                SupportSide = "Left";
            }
            Matrix4x4 Hand = ListNodes[SeatMotion.Find(ListNodes, SupportSide + "Hand")].ModelMatrix;
            Vector3 Contact = Vector3.Transform(new Vector3(SeatHip.X - SideSign * .7f, SurfaceHeight(Furniture) + .6f, SeatHip.Z - 3.5f), Bed);
            Vector3 HandScale;
            Quaternion HandRotation;
            Vector3 HandPosition;
            Matrix4x4.Decompose(Hand, out HandScale, out HandRotation, out HandPosition);
            SeatMotion.PlaceLimb(Armature, ListNodes, SupportSide + "Arm", SupportSide + "ForeArm", SupportSide + "Hand", Vector3.Lerp(HandPosition, Vector3.Transform(Contact, Inverse), Support), HandRotation);
        }

        void SupportSleepingBody(PlayerCharacter Owner, ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes)
        {
            NodeInstance Hips = ListNodes[SeatMotion.Find(ListNodes, "Hips")];
            NodeInstance Chest = ListNodes[SeatMotion.Find(ListNodes, "Spine2")];
            NodeInstance Head = ListNodes[SeatMotion.Find(ListNodes, "Head")];
            NodeInstance Crown = ListNodes[SeatMotion.Find(ListNodes, "HeadTop_End")];
            float HeadLength = Vector3.Distance(Head.ModelMatrix.Translation, Crown.ModelMatrix.Translation);
            HeelClearance = HeadLength * Owner.Animation.BodyScale * .32f;
            float BodyClearance = HeadLength * Owner.Animation.BodyScale * .08f;
            SleepHip.Y = SurfaceHeight(Furniture) + BodyClearance;

            // Support the pelvis and shoulder blades independently. The source clip's
            // root height and head turn were leaving the back suspended over the bed.
            RestRotation(Armature, ListNodes, "Hips", 0f);
            float BackLength = Vector3.Distance(Hips.ModelMatrix.Translation, Chest.ModelMatrix.Translation);
            float BackRise = HeadLength * .17f;
            float BackAngle = MathF.Asin(Math.Clamp(BackRise / BackLength, 0f, .4f));
            RestRotation(Armature, ListNodes, "Spine", BackAngle);
            RestRotation(Armature, ListNodes, "Spine1", BackAngle);
            RestRotation(Armature, ListNodes, "Spine2", 0f);
            RestRotation(Armature, ListNodes, "Neck", 0f);
            RestRotation(Armature, ListNodes, "Head", .45f);

            Vector3 Pillow = PillowContact(Furniture);
            Vector3 HeadBack = HeadSupport(Head, HeadLength);
            Vector3 NeckSpan = Head.ModelMatrix.Translation - Chest.ModelMatrix.Translation;
            float NeckLength = MathF.Sqrt(NeckSpan.Y * NeckSpan.Y + NeckSpan.Z * NeckSpan.Z);
            float HeadOffset = HeadBack.Y - Head.ModelMatrix.Translation.Y;
            float Rise = (Pillow.Y - SleepHip.Y) / Owner.Animation.BodyScale - HeadOffset;
            Rise -= Chest.ModelMatrix.Translation.Y - Hips.ModelMatrix.Translation.Y;
            float ChestAngle = MathF.Asin(Math.Clamp(Rise / NeckLength, -.2f, .95f)) - MathF.Atan2(NeckSpan.Y, -NeckSpan.Z);
            RestRotation(Armature, ListNodes, "Spine2", ChestAngle);
            RestRotation(Armature, ListNodes, "Neck", ChestAngle);
            RestRotation(Armature, ListNodes, "Head", .45f);
            HeadBack = HeadSupport(Head, HeadLength);
            SleepHip.Z = Pillow.Z - (HeadBack.Z - Hips.ModelMatrix.Translation.Z) * Owner.Animation.BodyScale;
        }

        static Vector3 PillowContact(FurnitureItem Bed)
        {
            // Contact points measured on the sloping pillow surfaces of the catalog models.
            switch (Bed.Interaction)
            {
                case "King Bed":
                    return new Vector3(0f, Bed.Height * .75f, -Bed.Length * .36f);

                case "Bunk Bed":
                    return new Vector3(0f, Bed.Height * .332f, -Bed.Length * .35f);

                default:
                    return new Vector3(0f, Bed.Height * .73f, -Bed.Length * .35f);
            }
        }

        static Vector3 HeadSupport(NodeInstance Head, float HeadLength)
        {
            Matrix4x4 Pose = Head.ModelMatrix;
            Vector3 Along = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, Pose));
            Vector3 Forward = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitZ, Pose));
            return Pose.Translation + Along * (HeadLength * .4f) - Forward * (HeadLength * .5f);
        }

        static void RestRotation(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, string Name, float Incline)
        {
            int Index = SeatMotion.Find(ListNodes, Name);
            NodeInstance Node = ListNodes[Index];
            Vector3 Scale;
            Quaternion Rotation;
            Vector3 Position;
            Matrix4x4.Decompose(Node.ModelMatrix, out Scale, out Rotation, out Position);
            FootPlant.Write(Armature, Node.Name, Scale, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI * .5f + Incline), Position);
            bool[] ArrayPosed = new bool[ListNodes.Count];
            ArrayPosed[Index] = true;
            FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
        }

        void Prepare(PlayerCharacter Owner, ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, Matrix4x4 World, Matrix4x4 Bed)
        {
            ListStanding.Clear();
            ListSitting.Clear();
            ListStandingFeet.Clear();
            ListSeatedFeet.Clear();
            ListFootRotations.Clear();
            ListSeatedFootRotations.Clear();
            foreach (NodeInstance StandingPoseNode in ListNodes)
            {
                ListStanding.Add(StandingPoseNode.LocalMatrix);
            }
            StandingHip = Vector3.Transform(ListNodes[SeatMotion.Find(ListNodes, "Hips")].ModelMatrix.Translation, World);
            Matrix4x4 BedInverse;
            Matrix4x4.Invert(Bed, out BedInverse);
            foreach (string Side in new List<string> { "Left", "Right" })
            {
                Matrix4x4 Foot = ListNodes[SeatMotion.Find(ListNodes, Side + "Foot")].ModelMatrix * World;
                ListStandingFeet.Add(Foot.Translation);
                Vector3 Scale;
                Quaternion Rotation;
                Vector3 Position;
                Matrix4x4.Decompose(Foot, out Scale, out Rotation, out Position);
                ListFootRotations.Add(Rotation);
                Matrix4x4 SeatedFoot = ListNodes[SeatMotion.Find(ListNodes, Side + "Foot")].ModelMatrix * Matrix4x4.CreateRotationY(-Furniture.Angle + SideSign * MathF.PI * .5f);
                Matrix4x4.Decompose(SeatedFoot, out Scale, out Rotation, out Position);
                ListSeatedFootRotations.Add(Rotation);
                Vector3 LocalFoot = Vector3.Transform(Foot.Translation, BedInverse);
                LocalFoot.X = SideSign * (Furniture.Width * .43f + 6.5f);
                LocalFoot.Z = Furniture.Length * .08f - SideSign * (2f - ListSeatedFeet.Count * 4f);
                ListSeatedFeet.Add(LocalFoot);
            }
            List<string> ListClips = new List<string>(Owner.Animation.BodyModel.AnimationNames);
            SleepTrack = ListClips.IndexOf(SleepingClip);
            Armature.SampleMotionFrame(ListClips.IndexOf(SittingClip), 0f, false);
            foreach (NodeInstance SittingPoseNode in ListNodes)
            {
                ListSitting.Add(SittingPoseNode.LocalMatrix);
            }
            SeatHip = new Vector3(SideSign * Furniture.Width * .43f, SurfaceHeight(Furniture) + 1.4f, Furniture.Length * .08f);
            Vector3 StandingFootCenter = (ListStandingFeet[0] + ListStandingFeet[1]) * .5f;
            Vector3 SeatedFootCenter = Vector3.Transform((ListSeatedFeet[0] + ListSeatedFeet[1]) * .5f, Bed);
            ApproachHip = SeatedFootCenter + Vector3.TransformNormal(StandingHip - StandingFootCenter, Matrix4x4.CreateRotationY(ApproachTurnAngle));
            Matrix4x4 HalfTurn = Matrix4x4.CreateRotationY(ApproachTurnAngle * .5f);
            TurningFoot = Vector3.Lerp(StandingHip, ApproachHip, .5f) + Vector3.TransformNormal(ListStandingFeet[LeadingFoot] - StandingHip, HalfTurn);
            TurningFootRotation = Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateFromQuaternion(ListFootRotations[LeadingFoot]) * HalfTurn);
            SleepHip = Vector3.Zero;
            if (Furniture.Interaction == "King Bed")
            {
                SleepHip.X = SideSign * Furniture.Width * .22f;
            }
            Armature.SampleMotionFrame(SleepTrack, 0f, false);
            SupportSleepingBody(Owner, Armature, ListNodes);
            ListSupportBones.Clear();
            ListSupportRotations.Clear();
            foreach (string SupportBoneName in new List<string> { "Hips", "Spine", "Spine1", "Spine2", "Neck", "Head" })
            {
                int Index = SeatMotion.Find(ListNodes, SupportBoneName);
                ListSupportBones.Add(Index);
                ListSupportRotations.Add(ListNodes[Index].LocalMatrix);
            }
            for (int N = 0; N < ListNodes.Count; N++)
            {
                Armature.SetLocalMatrix(ListNodes[N].Name, ListStanding[N]);
            }
            Prepared = true;
        }
    }
}
