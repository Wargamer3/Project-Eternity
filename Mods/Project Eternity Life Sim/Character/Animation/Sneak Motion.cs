using ProjectEternity.Core.Graphics.Importing;
using ProjectEternity.Core.Graphics;
using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class SneakMotion
    {
        const string IdleClip = "Sneak Idle";
        const string WalkClip = "Sneak Walk";
        const string EnterClip = "Sneak Enter";
        const string ExitClip = "Sneak Exit";
        public float Blend { get; private set; }
        public bool Active
        {
            get
            {
                return Blend > 0f;
            }
        }
        public int SwingingFoot { get; private set; } = -1;
        public float Phase { get; private set; }
        public float WalkBlend { get; private set; }
        ArmatureInstance Rig;
        readonly List<Foot> ListFeet;
        readonly List<Matrix4x4> ListBase;
        readonly List<Matrix4x4> ListIdle;
        readonly List<Matrix4x4> ListLast;
        readonly List<Matrix4x4> ListExitStart;
        bool WasCrouching;
        float ExitSeconds;
        Vector3 StandingHip;
        Vector3 ClipHip;
        Vector3 PreviousWorld;
        int IdleTrack;
        int WalkTrack;
        int EnterTrack;
        int ExitTrack;
        float IdleDuration;
        float WalkDuration;
        float EnterDuration;
        float ExitDuration;
        float IdleSeconds;
        float StepProgress;
        float StepDuration;
        float StepLead;
        bool TravelStep;
        float Pause;
        int NextFoot;

        sealed class Foot
        {
            public string Side;
            public Matrix4x4 Neutral;
            public Matrix4x4 GroundPose;
            public Vector3 Point;
            public Vector3 From;
            public Vector3 Target;
            public Quaternion Rotation;
            public Quaternion FromRotation;
            public Quaternion TargetRotation;
            public float SoleHeight;
        }

        public SneakMotion()
        {
            ListFeet = new List<Foot>();
            ListBase = new List<Matrix4x4>();
            ListIdle = new List<Matrix4x4>();
            ListLast = new List<Matrix4x4>();
            ListExitStart = new List<Matrix4x4>();
        }


        // Starts reading the crouched idle, walk, entry and exit clips in the background.
        internal void PrepareClips(GltfModel Body)
        {
            Body.PrepareAnimation(IdleClip);
            Body.PrepareAnimation(WalkClip);
            Body.PrepareAnimation(EnterClip);
            Body.PrepareAnimation(ExitClip);
        }

        // The body is already down, as after a slide: it goes on crouched without going down first.
        public void StartCrouched()
        {
            Blend = 1f;
        }

        // A creature crouches to go unseen, and stays down behind the cover it took.
        public static bool IsCrouched(PlayerCharacter Owner)
        {
            return Owner.Movement.CurrentPose == Pose.Crouch || (!Owner.Combat.Prone && TakenCover.IsTaken(Owner));
        }

        public void PoseBody(PlayerCharacter Owner, float Seconds, Xna.Vector3 Shift, GroundSample Ground)
        {
            if (Owner.Animation.BodyModel == null || Owner.Movement.Seating.Active || Owner.Movement.BedRest.Active || Owner.Movement.Pickup.Active || Owner.Movement.HandingItem
                || Owner.Movement.Swimming.Active || Owner.Movement.OnBike || Owner.Combat.KnockedOut
                || Owner.Combat.Dying || (Owner.Movement.CurrentPose != Pose.Crouch && Owner.Movement.CurrentPose != Pose.Stand) || (Owner.Movement.Parkour != null && Owner.Movement.Parkour.IsActive) || Owner.RealTimeAction.StrikeAnimationPlaying)
            {
                Reset();
                return;
            }
            bool Crouching = IsCrouched(Owner);
            if (!Crouching && !Active)
            {
                return;
            }
            if (CharacterAnimation.FindClip(Owner.Animation.BodyModel, IdleClip) == null || CharacterAnimation.FindClip(Owner.Animation.BodyModel, WalkClip) == null
                || CharacterAnimation.FindClip(Owner.Animation.BodyModel, EnterClip) == null || CharacterAnimation.FindClip(Owner.Animation.BodyModel, ExitClip) == null)
            {
                return;
            }
            if (Ground == null)
            {
                Ground = Owner.Movement.TownGround;
            }
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            Matrix4x4 World = FootPlant.ToNumerics(Owner.Rendering.GetBodyWorld(Shift));
            Matrix4x4 Inverse;
            Matrix4x4.Invert(World, out Inverse);
            ListBase.Clear();
            foreach (NodeInstance BasePoseNode in ListNodes)
            {
                ListBase.Add(BasePoseNode.LocalMatrix);
            }
            if (Rig != Armature || ListFeet.Count == 0)
            {
                // A body that is already down stays there.
                float StartingBlend = Blend;
                Prepare(Owner, Armature, ListNodes, World, Shift, Ground);
                Blend = StartingBlend;
            }
            foreach (Foot FootToInitialize in ListFeet)
            {
                FootToInitialize.GroundPose = ListNodes[SeatMotion.Find(ListNodes, FootToInitialize.Side + "Foot")].ModelMatrix;
            }
            Vector3 Travel = World.Translation - PreviousWorld;
            PreviousWorld = World.Translation;
            Travel.Y = 0f;
            float Distance = Travel.Length();
            float Speed = 0f;
            if (Seconds > 0f)
            {
                Speed = Distance / Seconds;
            }
            if (Distance > Owner.Animation.BodyScale * 12f)
            {
                Reset();
                return;
            }
            bool Moving = Speed > 1f;
            Pause = MathF.Max(0f, Pause - Seconds);
            bool FeetHome = true;
            foreach (Foot SwingFoot in ListFeet)
            {
                Vector3 Neutral = Vector3.Transform(SwingFoot.Neutral.Translation, World);
                Vector3 Difference = Neutral - SwingFoot.Point;
                Difference.Y = 0f;
                if (Difference.LengthSquared() > .36f)
                {
                    FeetHome = false;
                }
            }
            if (Crouching)
            {
                Blend = MathF.Min(1f, Blend + Seconds / .6f);
            }
            else if (Moving || (SwingingFoot < 0 && FeetHome))
            {
                Blend = MathF.Max(0f, Blend - Seconds / .6f);
            }
            if (SwingingFoot < 0 && Pause == 0f && (Blend > .55f || !Crouching))
            {
                if (Moving)
                {
                    float Stride = Owner.Animation.BodyScale * 16f;
                    float Duration = Math.Clamp(Stride * .45f / Speed, .22f, .38f);
                    Vector3 Lead = Vector3.Normalize(Travel) * (Speed * Duration + Stride * .2f);
                    StartStep(NextFoot, World, Shift, Ground, Lead, Duration);
                    StepLead = Stride * .2f;
                    TravelStep = true;
                }
                else if (!FeetHome)
                {
                    for (int F = 0; F < ListFeet.Count; F++)
                    {
                        Vector3 Delta = Vector3.Transform(ListFeet[F].Neutral.Translation, World) - ListFeet[F].Point;
                        Delta.Y = 0f;
                        if (Delta.LengthSquared() > .36f)
                        {
                            StartStep(F, World, Shift, Ground, Vector3.Zero, .28f);
                            break;
                        }
                    }
                }
            }
            if (SwingingFoot >= 0)
            {
                Foot Foot = ListFeet[SwingingFoot];
                StepProgress = MathF.Min(1f, StepProgress + Seconds / StepDuration);
                if (TravelStep && Moving && StepProgress < .85f)
                {
                    Vector3 Neutral = Vector3.Transform(Foot.Neutral.Translation, World);
                    Vector3 Lead = Vector3.Normalize(Travel) * (Speed * (1f - StepProgress) * StepDuration + StepLead);
                    Foot.Target = OnGround(Neutral + Lead, Foot.SoleHeight, Shift, Ground);
                }
                float Weight = SeatMotion.Smooth(StepProgress);
                Foot.Point = Vector3.Lerp(Foot.From, Foot.Target, Weight);
                Foot.Point.Y += MathF.Sin(StepProgress * MathF.PI) * Owner.Animation.BodyScale * 1.5f;
                Foot.Rotation = Quaternion.Slerp(Foot.FromRotation, Foot.TargetRotation, Weight);
                if (TravelStep)
                {
                    Phase = (SwingingFoot * .5f + StepProgress * .5f) % 1f;
                }
                if (StepProgress == 1f)
                {
                    NextFoot = 1 - SwingingFoot;
                    SwingingFoot = -1;
                    Pause = .04f;
                }
            }
            float TargetWalk = 0f;
            if (Moving)
            {
                TargetWalk = 1f;
            }
            WalkBlend += Math.Clamp(TargetWalk - WalkBlend, -Seconds / .2f, Seconds / .2f);
            IdleSeconds += Seconds;
            int Hips = SeatMotion.Find(ListNodes, "Hips");
            if (!Crouching && WasCrouching)
            {
                ListExitStart.Clear();
                ListExitStart.AddRange(ListLast);
                ExitSeconds = 0f;
            }
            if (Crouching)
            {
                ListExitStart.Clear();
            }
            WasCrouching = Crouching;
            ExitSeconds += Seconds;
            if (Blend < 1f)
            {
                if (Crouching)
                {
                    Armature.SampleMotionFrame(EnterTrack, Blend * EnterDuration, false);
                }
                else
                {
                    Armature.SampleMotionFrame(ExitTrack, (1f - Blend) * ExitDuration, false);
                }
            }
            else
            {
                Armature.SampleMotionFrame(IdleTrack, IdleSeconds % IdleDuration, false);
                ListIdle.Clear();
                foreach (NodeInstance IdlePoseNode in ListNodes)
                {
                    ListIdle.Add(IdlePoseNode.LocalMatrix);
                }
                Armature.SampleMotionFrame(WalkTrack, Phase * WalkDuration, false);
                for (int N = 0; N < ListNodes.Count; N++)
                {
                    Armature.SetLocalMatrix(ListNodes[N].Name, SeatMotion.Blend(ListIdle[N], ListNodes[N].LocalMatrix, WalkBlend));
                }
            }
            if (!Crouching && ListExitStart.Count == ListNodes.Count)
            {
                float ExitWeight = SeatMotion.Smooth(ExitSeconds / .22f);
                for (int N = 0; N < ListNodes.Count; N++)
                {
                    if (N != Hips)
                    {
                        Armature.SetLocalMatrix(ListNodes[N].Name, SeatMotion.Blend(ListExitStart[N], ListNodes[N].LocalMatrix, ExitWeight));
                    }
                }
            }
            Vector3 Hip = StandingHip + ListNodes[Hips].ModelMatrix.Translation - ClipHip;
            float ExitBlend = 1f - SeatMotion.Smooth(Blend / .2f);
            for (int N = 0; N < ListNodes.Count; N++)
            {
                Armature.SetLocalMatrix(ListNodes[N].Name, SeatMotion.Blend(ListNodes[N].LocalMatrix, ListBase[N], ExitBlend));
            }
            Hip = Vector3.Lerp(Hip, ListNodes[Hips].ModelMatrix.Translation, ExitBlend);
            SeatMotion.Move(Armature, ListNodes[Hips], Quaternion.Identity, Hip);
            bool[] ArrayPosed = new bool[ListNodes.Count];
            ArrayPosed[Hips] = true;
            FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            for (int F = 0; F < ListFeet.Count; F++)
            {
                Foot Foot = ListFeet[F];
                if (F != SwingingFoot)
                {
                    Foot.Point = OnGround(Foot.Point, Foot.SoleHeight, Shift, Ground);
                }
                Vector3 Target = Vector3.Lerp(Vector3.Transform(Foot.Point, Inverse), Foot.GroundPose.Translation, ExitBlend);
                Vector3 Scale;
                Quaternion Rotation;
                Vector3 Position;
                Matrix4x4.Decompose(Matrix4x4.CreateFromQuaternion(Foot.Rotation) * Inverse, out Scale, out Rotation, out Position);
                Quaternion GroundRotation;
                Matrix4x4.Decompose(Foot.GroundPose, out Scale, out GroundRotation, out Position);
                Rotation = Quaternion.Slerp(Rotation, GroundRotation, ExitBlend);
                Xna.Vector3 Forward = Xna.Vector3.TransformNormal(Xna.Vector3.UnitZ, Owner.RotationMatrix);
                Vector3 Bend = Vector3.TransformNormal(new Vector3(Forward.X, -.2f, Forward.Z), Inverse);
                SeatMotion.PlaceLimb(Armature, ListNodes, Foot.Side + "UpLeg", Foot.Side + "Leg", Foot.Side + "Foot", Target, Rotation, Bend);
            }
            ListLast.Clear();
            foreach (NodeInstance PreviousPoseNode in ListNodes)
            {
                ListLast.Add(PreviousPoseNode.LocalMatrix);
            }
            if (Blend == 0f)
            {
                Reset();
            }
        }

        void StartStep(int Index, Matrix4x4 World, Xna.Vector3 Shift, GroundSample Ground, Vector3 Lead, float Duration)
        {
            SwingingFoot = Index;
            StepProgress = 0f;
            StepDuration = Duration;
            TravelStep = false;
            Foot Foot = ListFeet[Index];
            Foot.From = Foot.Point;
            Foot.FromRotation = Foot.Rotation;
            Vector3 Scale;
            Quaternion Rotation;
            Vector3 Position;
            Matrix4x4.Decompose(Foot.Neutral * World, out Scale, out Rotation, out Position);
            Foot.Target = OnGround(Position + Lead, Foot.SoleHeight, Shift, Ground);
            Foot.TargetRotation = GroundRotation(Rotation, Foot.Target, Shift, Ground);
        }

        static Quaternion GroundRotation(Quaternion Rotation, Vector3 Point, Xna.Vector3 Shift, GroundSample Ground)
        {
            GroundContact Contact = Ground(Point.X - Shift.X, Point.Z - Shift.Z);
            Vector3 Normal = FootPlant.SlopeNormal(Contact.SlopeX, Contact.SlopeY);
            return Quaternion.Normalize(FootPlant.FromTo(Vector3.UnitY, Normal) * Rotation);
        }

        static Vector3 OnGround(Vector3 Point, float SoleHeight, Xna.Vector3 Shift, GroundSample Ground)
        {
            GroundContact Contact = Ground(Point.X - Shift.X, Point.Z - Shift.Z);
            Point.Y = Contact.Height + Shift.Y + SoleHeight;
            return Point;
        }

        void Prepare(PlayerCharacter Owner, ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, Matrix4x4 World, Xna.Vector3 Shift, GroundSample Ground)
        {
            Reset();
            Rig = Armature;
            List<string> ListNames = new List<string>(Owner.Animation.BodyModel.AnimationNames);
            IdleTrack = ListNames.IndexOf(IdleClip);
            WalkTrack = ListNames.IndexOf(WalkClip);
            EnterTrack = ListNames.IndexOf(EnterClip);
            ExitTrack = ListNames.IndexOf(ExitClip);
            IdleDuration = Convert.ToSingle(Owner.Animation.BodyModel.AnimationDuration(IdleClip));
            WalkDuration = Convert.ToSingle(Owner.Animation.BodyModel.AnimationDuration(WalkClip));
            EnterDuration = Convert.ToSingle(Owner.Animation.BodyModel.AnimationDuration(EnterClip));
            ExitDuration = Convert.ToSingle(Owner.Animation.BodyModel.AnimationDuration(ExitClip));
            Armature.SampleMotionFrame(ListNames.IndexOf(CharacterAnimation.FindClip(Owner.Animation.BodyModel, "Idle")), 0f, false);
            StandingHip = ListNodes[SeatMotion.Find(ListNodes, "Hips")].ModelMatrix.Translation;
            foreach (string Side in new List<string> { "Left", "Right" })
            {
                Foot Foot = new Foot();
                Foot.Side = Side;
                Foot.Neutral = ListNodes[SeatMotion.Find(ListNodes, Side + "Foot")].ModelMatrix;
                Vector3 Scale;
                Quaternion Rotation;
                Vector3 Position;
                Matrix4x4.Decompose(Foot.Neutral * World, out Scale, out Rotation, out Position);
                Foot.SoleHeight = Position.Y - World.Translation.Y;
                Foot.Point = OnGround(Position, Foot.SoleHeight, Shift, Ground);
                Foot.Rotation = GroundRotation(Rotation, Foot.Point, Shift, Ground);
                ListFeet.Add(Foot);
            }
            Armature.SampleMotionFrame(EnterTrack, 0f, false);
            ClipHip = ListNodes[SeatMotion.Find(ListNodes, "Hips")].ModelMatrix.Translation;
            PreviousWorld = World.Translation;
        }

        void Reset()
        {
            Blend = 0f;
            WalkBlend = 0f;
            SwingingFoot = -1;
            NextFoot = 0;
            Phase = 0f;
            Pause = 0f;
            ListFeet.Clear();
            ListLast.Clear();
            ListExitStart.Clear();
            WasCrouching = false;
        }
    }
}
