using ProjectEternity.Core.Graphics.Importing;
using ProjectEternity.Core.Graphics;
using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class GroundTurnMotion
    {
        const string TurnLeftClip = "Locomotion Turn Left";
        const string TurnRightClip = "Locomotion Turn Right";
        const string PivotLeftClip = "Locomotion Pivot Left";
        const string PivotRightClip = "Locomotion Pivot Right";
        const string AroundLeftClip = "Locomotion Turn Around Left";
        const string AroundRightClip = "Locomotion Turn Around Right";
        public bool Active { get; private set; }
        public int SwingingFoot { get; private set; } = -1;
        public float PivotBlend { get; private set; }
        public float TurnBlend { get; private set; }
        public float YawRate { get; private set; }
        public float MovementScale { get; private set; } = 1f;
        public bool MovingRequested;
        public bool TurningAround { get; private set; }
        public float AroundProgress { get; private set; }
        ArmatureInstance Rig;
        readonly List<Matrix4x4> ListBase;
        readonly List<Matrix4x4> ListLast;
        readonly List<Matrix4x4> ListExit;
        readonly List<Foot> ListFeet;
        float PreviousYaw;
        bool Tracking;
        bool PivotRequested;
        int Direction = 1;
        int NextFoot;
        float StepProgress;
        float StepDuration;
        Vector3 StepCenter;
        float ExitSeconds;
        float Phase;
        int TurnLeft;
        int TurnRight;
        int PivotLeft;
        int PivotRight;
        int AroundLeft;
        int AroundRight;
        float AroundStartYaw;
        float AroundAngle;
        float AroundSeconds;
        float AroundBlend;

        sealed class Foot
        {
            public readonly string Side;
            public Matrix4x4 Neutral;
            public Vector3 Point;
            public Vector3 From;
            public Vector3 Target;
            public Quaternion Rotation;
            public Quaternion FromRotation;
            public Quaternion TargetRotation;

            public Foot(string Side)
            {
                this.Side = Side;
            }
        }

        public GroundTurnMotion()
        {
            ListBase = new List<Matrix4x4>();
            ListLast = new List<Matrix4x4>();
            ListExit = new List<Matrix4x4>();
            ListFeet = new List<Foot> { new Foot("Right"), new Foot("Left") };
        }


        public float Steer(PlayerCharacter Owner, float Aim, Xna.Vector3 TravelDirection, float Speed, float Seconds, float Response)
        {
            float Yaw = ThirdPersonRig.YawOf(Owner.RotationMatrix);
            float Error = Xna.MathHelper.WrapAngle(Aim - Yaw);
            if (TurningAround && (MovingRequested || Speed > 6f || MathF.Abs(Xna.MathHelper.WrapAngle(Aim - AroundStartYaw - AroundAngle)) > .5f))
            {
                TurningAround = false;
            }
            if (!TurningAround && Tracking && !Active && ListExit.Count == 0 && !MovingRequested && Speed < .5f && MathF.Abs(Error) > Xna.MathHelper.ToRadians(150f))
            {
                TurningAround = true;
                AroundStartYaw = Yaw;
                AroundAngle = Error;
                AroundSeconds = 0f;
                AroundProgress = 0f;
            }
            if (TurningAround)
            {
                AroundSeconds += Seconds;
                AroundProgress = Math.Clamp(AroundSeconds / 1.4f, 0f, 1f);
                float AlongTurn = SeatMotion.Smooth((AroundSeconds - .12f) / .96f);
                Owner.RotationMatrix = Xna.Matrix.CreateRotationY(AroundStartYaw + AroundAngle * AlongTurn);
                MovementScale = 1f;
                if (AroundProgress == 1f)
                {
                    TurningAround = false;
                }
                return MovementScale;
            }
            float Rate = Xna.MathHelper.ToRadians(150f + 150f * Math.Clamp(Speed / MathF.Max(1f, Owner.Movement.BaseMoveSpeed * 1.75f), 0f, 1f));
            if (Owner.Combat.CombatEncounter != null && Owner.Combat.CombatEncounter.RealTime)
            {
                Rate *= ActionStep.GetQuicknessShare(Owner);
            }

            float Step = Error * (1f - MathF.Exp(-Response * Seconds));
            Step = Math.Clamp(Step, -Rate * Seconds, Rate * Seconds);
            Owner.RotationMatrix = Xna.Matrix.CreateRotationY(Yaw + Step);
            float Along = TravelDirection.X * MathF.Sin(Aim) + TravelDirection.Y * MathF.Cos(Aim);
            PivotRequested = Speed > 6f && MathF.Abs(Error) > .85f && Along > .9f;
            MovementScale = 1f;
            if (Along > .9f)
            {
                MovementScale = 1f - .8f * Math.Clamp((MathF.Abs(Error) - .52f) / (MathF.PI - .52f), 0f, 1f);
            }
            return MovementScale;
        }

        public void CancelTurnaround()
        {
            TurningAround = false;
        }

        public bool PoseBody(PlayerCharacter Owner, float Seconds, float Speed, float Metre)
        {
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            Matrix4x4 World = FootPlant.ToNumerics(Owner.Rendering.GetBodyWorld(Xna.Vector3.Zero));
            float Yaw = ThirdPersonRig.YawOf(Owner.RotationMatrix);
            if (Rig != Armature)
            {
                Prepare(Owner, Armature, ListNodes);
            }
            float Change = Xna.MathHelper.WrapAngle(Yaw - PreviousYaw);
            PreviousYaw = Yaw;
            if (!Tracking)
            {
                Change = 0f;
                Tracking = true;
                CaptureFeet(ListNodes, World);
            }
            YawRate = Change / Seconds;
            float AroundTarget = 0f;
            if (TurningAround)
            {
                AroundTarget = 1f;
            }
            AroundBlend += (AroundTarget - AroundBlend) * (1f - MathF.Exp(-Seconds * 18f));
            if (MathF.Abs(Change) > .0001f)
            {
                Direction = Math.Sign(Change);
            }
            float PivotTarget = 0f;
            if (Speed > 6f && MathF.Abs(YawRate) > .5f)
            {
                PivotTarget = Math.Clamp((MathF.Abs(YawRate) - .5f) / 2f, 0f, 1f);
                if (PivotRequested)
                {
                    PivotTarget = 1f;
                }
            }
            PivotBlend += (PivotTarget - PivotBlend) * (1f - MathF.Exp(-Seconds * 14f));
            Phase = (Phase + MathF.Abs(Change) / (MathF.PI * .5f)) % 1f;
            if (PivotBlend > .001f)
            {
                int Track = PivotRight;
                if (Direction < 0)
                {
                    Track = PivotLeft;
                }
                BlendClip(Armature, ListNodes, Track, Phase * .6f, PivotBlend, true);
            }
            bool Turning = !MovingRequested && Speed < 6f && MathF.Abs(YawRate) > .08f;
            if (Turning && !Active && ListExit.Count == 0)
            {
                Active = true;
                NextFoot = 0;
                if (Direction < 0)
                {
                    NextFoot = 1;
                }
            }
            if (Active && (MovingRequested || Speed > 8f))
            {
                BeginExit();
            }
            if (Active)
            {
                Matrix4x4 GoalWorld = GoalWorldAt(World, Owner.Animation.BodyScale, Yaw, .12f);
                if (SwingingFoot < 0)
                {
                    int Chosen = -1;
                    for (int O = 0; O < 2; O++)
                    {
                        int Index = (NextFoot + O) % 2;
                        Foot Foot = ListFeet[Index];
                        Matrix4x4 Goal = Foot.Neutral * GoalWorld;
                        Quaternion Rotation = RotationOf(Goal);
                        Vector3 Difference = Goal.Translation - Foot.Point;
                        Difference.Y = 0f;
                        float Angle = 2f * MathF.Acos(Math.Clamp(MathF.Abs(Quaternion.Dot(Foot.Rotation, Rotation)), 0f, 1f));
                        if (Difference.Length() > Metre * Owner.Animation.BodyScale * .035f || Angle > .15f)
                        {
                            Chosen = Index;
                            break;
                        }
                    }
                    if (Chosen >= 0)
                    {
                        SwingingFoot = Chosen;
                        Foot Foot = ListFeet[Chosen];
                        Foot.From = Foot.Point;
                        Foot.FromRotation = Foot.Rotation;
                        Matrix4x4 InitialGoal = Foot.Neutral * GoalWorld;
                        Foot.Target = InitialGoal.Translation;
                        Foot.TargetRotation = RotationOf(InitialGoal);
                        StepCenter = World.Translation;
                        StepProgress = 0f;
                        StepDuration = .22f;
                        if (TurningAround)
                        {
                            StepDuration = .28f;
                        }
                    }
                    else if (!Turning)
                    {
                        BeginExit();
                    }
                }
                if (SwingingFoot >= 0)
                {
                    Foot Foot = ListFeet[SwingingFoot];
                    StepProgress = MathF.Min(1f, StepProgress + Seconds / StepDuration);
                    if (StepProgress < .85f)
                    {
                        GoalWorld = GoalWorldAt(World, Owner.Animation.BodyScale, Yaw, (1f - StepProgress) * StepDuration);
                        Matrix4x4 Goal = Foot.Neutral * GoalWorld;
                        Foot.Target = Goal.Translation;
                        Foot.TargetRotation = RotationOf(Goal);
                    }
                    float Weight = SeatMotion.Smooth(StepProgress);
                    Vector3 Start = Foot.From - StepCenter;
                    Vector3 End = Foot.Target - World.Translation;
                    float StartAngle = MathF.Atan2(Start.X, Start.Z);
                    float EndAngle = MathF.Atan2(End.X, End.Z);
                    float Angle = StartAngle + Xna.MathHelper.WrapAngle(EndAngle - StartAngle) * Weight;
                    float Radius = new Vector2(Start.X, Start.Z).Length() * (1f - Weight) + new Vector2(End.X, End.Z).Length() * Weight;
                    Vector3 Center = Vector3.Lerp(StepCenter, World.Translation, Weight);
                    Foot.Point = new Vector3(Center.X + MathF.Sin(Angle) * Radius, Foot.From.Y * (1f - Weight) + Foot.Target.Y * Weight, Center.Z + MathF.Cos(Angle) * Radius);
                    Foot.Point.Y += MathF.Sin(StepProgress * MathF.PI) * Metre * Owner.Animation.BodyScale * .075f;
                    Foot.Rotation = Quaternion.Slerp(Foot.FromRotation, Foot.TargetRotation, Weight);
                    if (StepProgress == 1f)
                    {
                        NextFoot = 1 - SwingingFoot;
                        SwingingFoot = -1;
                    }
                }
            }
            if (Active)
            {
                TurnBlend = MathF.Min(1f, TurnBlend + Seconds / .12f);
                int Track = TurnRight;
                if (Direction < 0)
                {
                    Track = TurnLeft;
                }
                float TurnPhase = NextFoot * .5f;
                if (SwingingFoot >= 0)
                {
                    TurnPhase = SwingingFoot * .5f + StepProgress * .5f;
                }
                BlendClip(Armature, ListNodes, Track, TurnPhase * .6f, TurnBlend, false);
                PoseAround(Armature, ListNodes);
                Matrix4x4 Inverse;
                Matrix4x4.Invert(World, out Inverse);
                foreach (Foot TurningFoot in ListFeet)
                {
                    Quaternion Rotation = RotationOf(Matrix4x4.CreateFromQuaternion(TurningFoot.Rotation) * Inverse);
                    Vector3 Guide = new Vector3(-.12f, -.2f, 1f);
                    if (TurningFoot.Side == "Left")
                    {
                        Guide.X = .12f;
                    }
                    SeatMotion.PlaceLimb(Armature, ListNodes, TurningFoot.Side + "UpLeg", TurningFoot.Side + "Leg", TurningFoot.Side + "Foot", Vector3.Transform(TurningFoot.Point, Inverse), Rotation, Guide);
                }
                SaveLast(ListNodes);
                return true;
            }
            PoseAround(Armature, ListNodes);
            if (ListExit.Count == ListNodes.Count)
            {
                ExitSeconds += Seconds;
                float Weight = SeatMotion.Smooth(ExitSeconds / .18f);
                TurnBlend = 1f - Weight;
                for (int N = 0; N < ListNodes.Count; N++)
                {
                    Armature.SetLocalMatrix(ListNodes[N].Name, SeatMotion.Blend(ListExit[N], ListNodes[N].LocalMatrix, Weight));
                }
                if (Weight == 1f)
                {
                    ListExit.Clear();
                }
                CaptureFeet(ListNodes, World);
                return Weight < 1f;
            }
            CaptureFeet(ListNodes, World);
            return false;
        }

        Matrix4x4 GoalWorldAt(Matrix4x4 World, float Scale, float Yaw, float LeadSeconds)
        {
            float Lead = Math.Clamp(YawRate * LeadSeconds, -.3f, .3f);
            return Matrix4x4.CreateScale(Scale) * Matrix4x4.CreateRotationY(Yaw + Lead) * Matrix4x4.CreateTranslation(World.Translation);
        }

        void PoseAround(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes)
        {
            if (AroundBlend > .001f)
            {
                int Track = AroundRight;
                if (AroundAngle < 0f)
                {
                    Track = AroundLeft;
                }
                BlendClip(Armature, ListNodes, Track, AroundProgress * 1.4f, AroundBlend, true);
            }
        }

        void BeginExit()
        {
            Active = false;
            SwingingFoot = -1;
            ExitSeconds = 0f;
            ListExit.Clear();
            ListExit.AddRange(ListLast);
        }

        void CaptureFeet(IReadOnlyList<NodeInstance> ListNodes, Matrix4x4 World)
        {
            foreach (Foot FootToCapture in ListFeet)
            {
                Matrix4x4 Pose = ListNodes[SeatMotion.Find(ListNodes, FootToCapture.Side + "Foot")].ModelMatrix * World;
                FootToCapture.Point = Pose.Translation;
                FootToCapture.Rotation = RotationOf(Pose);
            }
        }

        void BlendClip(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, int Track, float Seconds, float Weight, bool KeepLegs)
        {
            ListBase.Clear();
            foreach (NodeInstance BasePoseNode in ListNodes)
            {
                ListBase.Add(BasePoseNode.LocalMatrix);
            }
            Armature.SampleMotionFrame(Track, Seconds, false);
            for (int N = 0; N < ListNodes.Count; N++)
            {
                string Name = ListNodes[N].Name;
                float UsedWeight = Weight;
                if (KeepLegs && (Name.EndsWith("Leg", StringComparison.Ordinal) || Name.Contains("Foot") || Name.Contains("Toe")))
                {
                    UsedWeight = 0f;
                }
                Armature.SetLocalMatrix(Name, SeatMotion.Blend(ListBase[N], ListNodes[N].LocalMatrix, UsedWeight));
            }
        }

        void SaveLast(IReadOnlyList<NodeInstance> ListNodes)
        {
            ListLast.Clear();
            foreach (NodeInstance PreviousPoseNode in ListNodes)
            {
                ListLast.Add(PreviousPoseNode.LocalMatrix);
            }
        }

        // Starts reading the turn, pivot and turn-around clips in the background.
        internal void PrepareClips(GltfModel Body)
        {
            Body.PrepareAnimation(TurnLeftClip);
            Body.PrepareAnimation(TurnRightClip);
            Body.PrepareAnimation(PivotLeftClip);
            Body.PrepareAnimation(PivotRightClip);
            Body.PrepareAnimation(AroundLeftClip);
            Body.PrepareAnimation(AroundRightClip);
        }

        void Prepare(PlayerCharacter Owner, ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes)
        {
            Reset();
            Rig = Armature;
            List<string> ListNames = new List<string>(Owner.Animation.BodyModel.AnimationNames);
            TurnLeft = ListNames.IndexOf(TurnLeftClip);
            TurnRight = ListNames.IndexOf(TurnRightClip);
            PivotLeft = ListNames.IndexOf(PivotLeftClip);
            PivotRight = ListNames.IndexOf(PivotRightClip);
            AroundLeft = ListNames.IndexOf(AroundLeftClip);
            AroundRight = ListNames.IndexOf(AroundRightClip);
            SaveLast(ListNodes);
            Armature.SampleMotionFrame(ListNames.IndexOf(CharacterAnimation.FindClip(Owner.Animation.BodyModel, "Idle")), 0f, false);
            foreach (Foot FootToReset in ListFeet)
            {
                FootToReset.Neutral = ListNodes[SeatMotion.Find(ListNodes, FootToReset.Side + "Foot")].ModelMatrix;
            }
            for (int N = 0; N < ListNodes.Count; N++)
            {
                Armature.SetLocalMatrix(ListNodes[N].Name, ListLast[N]);
            }
        }

        static Quaternion RotationOf(Matrix4x4 Matrix)
        {
            Vector3 Scale;
            Quaternion Rotation;
            Vector3 Position;
            Matrix4x4.Decompose(Matrix, out Scale, out Rotation, out Position);
            return Rotation;
        }

        public void Reset()
        {
            Tracking = false;
            Active = false;
            SwingingFoot = -1;
            PivotBlend = 0f;
            TurnBlend = 0f;
            YawRate = 0f;
            PivotRequested = false;
            MovementScale = 1f;
            Phase = 0f;
            TurningAround = false;
            AroundProgress = 0f;
            AroundBlend = 0f;
            ListExit.Clear();
            ListLast.Clear();
        }
    }
}
