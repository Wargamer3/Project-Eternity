using ProjectEternity.Core.Graphics.Importing;
using ProjectEternity.Core.Graphics;
using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum JumpPhases { Grounded, Preparing, Rising, Falling, Landing }

    [FirstUpdateMethods(nameof(Save))]
    public sealed class JumpMotion
    {
        // Its clips are in Tools/Blender/create_jumping.py.
        private const string TakeoffClip = "Jump Takeoff";
        private const string RiseClip = "Jump Rise";
        private const string AirClip = "Jump Air";
        private const string FallClip = "Jump Fall";
        private const string FreeFallClip = "Free Fall";
        private const string LandClip = "Jump Land";
        private const string HardLandClip = "Jump Hard Land";
        // Followed by the side of the leg ahead.
        private const string RunningRiseClip = "Running Jump Rise ";
        private const string RunningFallClip = "Running Jump Fall ";
        private const float RiseSeconds = .5f;
        private const float FloatSeconds = .8f;
        private const float FreeFallSeconds = 1f;
        private const float LandSeconds = .45f;
        private const float HardLandSeconds = .8f;
        // How long the body stays down before it gets up from its landing.
        private const float LandHold = .12f;
        private const float HardLandHold = .3f;
        // The speeds, in units a second, at which the legs of a jumper look for the ground, and at which it beats the air: a jump on flat ground lands before that.
        private const float ReachingFall = 65f;
        private const float SlowestFreeFall = 120f;
        private const float FastestFreeFall = 165f;
        // The share of a run at which the legs of a jumper start to be in a stride, and at which they are.
        private const float SlowestStride = .3f;
        private const float FastestStride = .85f;
        private const float StrideRate = 5f;
        // How much of the crouch of a jumper the hips of a runner take before it jumps.
        private const float RunningCrouch = .3f;
        private const float EaseSeconds = .08f;
        // For a body that steps off an edge, without a jump.
        private const float DropEaseSeconds = .25f;

        public JumpPhases Phase { get; private set; }
        public bool Active
        {
            get
            {
                return Phase != JumpPhases.Grounded;
            }
        }
        public bool Airborne { get; private set; }
        public int AirJumpsUsed { get; private set; }
        public float VerticalSpeed { get; private set; }
        public float ImpactSpeed { get; private set; }
        public float FlightSeconds { get; private set; }
        public float LandingSeconds { get; private set; }
        public float RenderOffset { get; private set; }
        float PreparationSeconds;
        float UnsupportedSeconds;
        float FallSpeed;
        float LaunchSpeed;
        float BlendSeconds;
        float LongestBlend;
        // How much of a stride the legs are in, from 0 to 1, and the side of the leg ahead.
        float StrideShare;
        string LeadingSide;
        float AirLean;
        bool TrackingPosition;
        Xna.Vector3 PreviousPosition;
        bool[] ArrayPosed;
        ArmatureInstance Rig;
        JumpPhases ShownPhase;
        readonly Dictionary<string, int> DicTrackByClip;
        readonly List<Matrix4x4> ListBase;
        readonly List<Matrix4x4> ListLast;
        readonly List<Matrix4x4> ListTransition;
        readonly List<Matrix4x4> ListAir;
        readonly List<Vector3> ListContacts;
        readonly List<string> ListSides;
        readonly List<string> ListClipName;

        public JumpMotion()
        {
            ListSides = new List<string> { "Right", "Left" };
            LeadingSide = "Left";
            ListClipName = new List<string> { TakeoffClip, RiseClip, AirClip, FallClip, FreeFallClip, LandClip, HardLandClip };
            foreach (string Side in ListSides)
            {
                ListClipName.Add(RunningRiseClip + Side);
                ListClipName.Add(RunningFallClip + Side);
            }

            DicTrackByClip = new Dictionary<string, int>();
            ListBase = new List<Matrix4x4>();
            ListLast = new List<Matrix4x4>();
            ListTransition = new List<Matrix4x4>();
            ListAir = new List<Matrix4x4>();
            ListContacts = new List<Vector3>();
        }


        // Starts reading the jump clips in the background.
        internal void PrepareClips(GltfModel Body)
        {
            foreach (string JumpClipName in ListClipName)
            {
                Body.PrepareAnimation(JumpClipName);
            }
        }

        public void BeginJump(PlayerCharacter Owner, float Speed)
        {
            Owner.Movement.WallRun.BeginJump(Speed);
            RenderOffset = Owner.Position.Z + Owner.Movement.StepFollow.GetOffset().Y - Owner.Rendering.GetBodyWorld(Xna.Vector3.Zero).Translation.Y;
            Phase = JumpPhases.Preparing;
            PreparationSeconds = 0f;
            LaunchSpeed = Speed;
            Airborne = false;
            AirJumpsUsed = 0;
            FallSpeed = 0f;
            Owner.Movement.CurrentPose = Pose.Stand;
        }

        // A jump made in the air: it counts against the character's air jumps until it lands.
        public void BeginAirJump()
        {
            AirJumpsUsed++;
            Phase = JumpPhases.Rising;
        }

        public bool AdvanceLaunch(float Seconds)
        {
            if (Phase != JumpPhases.Preparing)
            {
                return false;
            }
            PreparationSeconds += Seconds;
            if (PreparationSeconds < .18f)
            {
                return false;
            }
            Phase = JumpPhases.Rising;
            return true;
        }

        public void Observe(PlayerCharacter Owner, bool Supported, float Up, float Seconds)
        {
            if (!UsesGroundBody(Owner))
            {
                Reset();
                return;
            }
            VerticalSpeed = Up;
            if (!Supported)
            {
                UnsupportedSeconds += Seconds;
                // The controller can settle through its one-unit clearance after a supported traversal.
                // An explicit jump bypasses this grace; a real drop takes over as speed or time increases.
                if (Phase == JumpPhases.Grounded && UnsupportedSeconds < .12f && Up > -20f && Up < 4f)
                {
                    return;
                }
                if (!Airborne)
                {
                    if (Phase != JumpPhases.Rising)
                    {
                        RenderOffset = Owner.Position.Z + Owner.Movement.StepFollow.GetOffset().Y - Owner.Rendering.GetBodyWorld(Xna.Vector3.Zero).Translation.Y;
                    }
                    FlightSeconds = 0f;
                    FallSpeed = 0f;
                }
                Airborne = true;
                FlightSeconds += Seconds;
                FallSpeed = MathF.Max(FallSpeed, -Up);
                Phase = JumpPhases.Falling;
                if (Up > 4f)
                {
                    Phase = JumpPhases.Rising;
                }
                Owner.Movement.CurrentPose = Pose.MidAir;
                return;
            }
            UnsupportedSeconds = 0f;
            if (Airborne)
            {
                Airborne = false;
                AirJumpsUsed = 0;
                ImpactSpeed = FallSpeed;
                LandingSeconds = 0f;
                Phase = JumpPhases.Landing;
                Owner.Movement.CurrentPose = Pose.Stand;
            }
            else if (Phase == JumpPhases.Landing)
            {
                LandingSeconds += Seconds;
                if (IsHardLanding() && Owner.Movement.Locomotion.DesiredSpeed > .5f)
                {
                    // It walks away: it gets up faster.
                    LandingSeconds += Seconds;
                }

                if (LandingSeconds >= GetLandingDuration())
                {
                    Phase = JumpPhases.Grounded;
                }
            }
            else if (Phase == JumpPhases.Rising || Phase == JumpPhases.Falling)
            {
                Phase = JumpPhases.Grounded;
            }
            if (Owner.Movement.CurrentPose == Pose.MidAir)
            {
                Owner.Movement.CurrentPose = Pose.Stand;
            }
        }

        private bool IsHardLanding()
        {
            return ImpactSpeed > CharacterMotion.JumpVelocity * 1.25f;
        }

        private float GetLandingDuration()
        {
            if (IsHardLanding())
            {
                return HardLandSeconds;
            }

            return LandSeconds;
        }

        public void PoseBody(PlayerCharacter Owner, float Seconds)
        {
            if (!UsesGroundBody(Owner))
            {
                Reset();
            }
            if (Owner.Animation.BodyModel == null || Seconds <= 0f)
            {
                return;
            }
            Xna.Vector3 Travel = Owner.Position - PreviousPosition;
            PreviousPosition = Owner.Position;
            Travel.Z = 0f;
            float TargetLean = 0f;
            float WantedStride = StrideShare;
            // The motion of a jump starts a moment before the physics lifts the body.
            bool HasLeftGround = Airborne || Phase == JumpPhases.Rising;
            if (TrackingPosition && HasLeftGround && Travel.Length() < Owner.Movement.BaseMoveSpeed * MathF.Max(.5f, Seconds * 4f))
            {
                float Yaw = ThirdPersonRig.YawOf(Owner.RotationMatrix);
                float ForwardSpeed = (Travel.X * MathF.Sin(Yaw) + Travel.Y * MathF.Cos(Yaw)) / Seconds;
                float Pace = Math.Clamp(ForwardSpeed / MathF.Max(1f, Owner.Movement.BaseMoveSpeed * 1.75f), -1f, 1f);
                float Degrees = 12f;
                if (Pace < 0f)
                {
                    Degrees = 9f;
                }
                TargetLean = Pace * Degrees * MathF.PI / 180f;
                WantedStride = SeatMotion.Smooth((Pace - SlowestStride) / (FastestStride - SlowestStride));
            }
            TrackingPosition = true;
            AirLean += (TargetLean - AirLean) * (1f - MathF.Exp(-Seconds * 10f));
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            if (Rig != Armature)
            {
                Rig = Armature;
                DicTrackByClip.Clear();
                List<string> ListNames = new List<string>(Owner.Animation.BodyModel.AnimationNames);
                foreach (string JumpClipName in ListClipName)
                {
                    DicTrackByClip.Add(JumpClipName, ListNames.IndexOf(JumpClipName));
                }
                ListLast.Clear();
                ListTransition.Clear();
                ArrayPosed = new bool[ListNodes.Count];
            }
            Save(ListBase, ListNodes);
            if (!Active || Owner.RealTimeAction.StrikeAnimationPlaying)
            {
                ShownPhase = JumpPhases.Grounded;
                AirLean = 0f;
                Save(ListLast, ListNodes);
                return;
            }
            bool Changed = ShownPhase != Phase;
            StrideShare += (WantedStride - StrideShare) * (1f - MathF.Exp(-Seconds * StrideRate));
            if (Changed)
            {
                LongestBlend = EaseSeconds;
                if (HasLeftGround && (ShownPhase == JumpPhases.Grounded || ShownPhase == JumpPhases.Preparing || ShownPhase == JumpPhases.Landing))
                {
                    LeaveGround(ListNodes, WantedStride);
                }

                ShownPhase = Phase;
                BlendSeconds = 0f;
                ListTransition.Clear();
                ListTransition.AddRange(ListLast);
            }
            BlendSeconds += Seconds;
            Matrix4x4 World = FootPlant.ToNumerics(Owner.Rendering.GetBodyWorld(Xna.Vector3.Zero));
            if (Phase == JumpPhases.Landing && Changed)
            {
                ListContacts.Clear();
                foreach (string Side in ListSides)
                {
                    Vector3 Foot = ListNodes[SeatMotion.Find(ListNodes, Side + "Foot")].ModelMatrix.Translation;
                    ListContacts.Add(Vector3.Transform(Foot, World));
                }
            }
            float Weight = 1f;
            switch (Phase)
            {
                case JumpPhases.Preparing:
                    AddClip(Armature, ListNodes, TakeoffClip, MathF.Min(1f, PreparationSeconds / .18f) * .2f, 1f);
                    Weight = SeatMotion.Smooth(PreparationSeconds / .07f);
                    break;

                case JumpPhases.Rising:
                    float RisenSeconds = Math.Clamp(1f - VerticalSpeed / CharacterMotion.JumpVelocity, 0f, 1f) * RiseSeconds;
                    AddClip(Armature, ListNodes, RiseClip, RisenSeconds, 1f);
                    AddClip(Armature, ListNodes, RunningRiseClip + LeadingSide, RisenSeconds, StrideShare);
                    break;

                case JumpPhases.Falling:
                    AddClip(Armature, ListNodes, AirClip, FlightSeconds % FloatSeconds, 1f);
                    AddClip(Armature, ListNodes, RunningRiseClip + LeadingSide, RiseSeconds, StrideShare);
                    // The speed it fell at, not the current one: the ground stops the body a frame before it lands, and the legs would fold up for that frame.
                    float FallShare = Math.Clamp(FallSpeed / ReachingFall, 0f, 1f);
                    float StridingFallShare = FallShare * StrideShare;
                    if (StridingFallShare < 1f)
                    {
                        // The next clip goes over this one, and leaves it its share.
                        AddClip(Armature, ListNodes, FallClip, FlightSeconds % FloatSeconds, FallShare * (1f - StrideShare) / (1f - StridingFallShare));
                    }

                    AddClip(Armature, ListNodes, RunningFallClip + LeadingSide, FlightSeconds % FloatSeconds, StridingFallShare);
                    AddClip(Armature, ListNodes, FreeFallClip, FlightSeconds % FreeFallSeconds, SeatMotion.Smooth((FallSpeed - SlowestFreeFall) / (FastestFreeFall - SlowestFreeFall)));
                    break;

                case JumpPhases.Landing:
                    float Duration = GetLandingDuration();
                    string LandingClip = LandClip;
                    float Hold = LandHold;
                    // A runner goes on with its stride.
                    float LandingShare = Math.Clamp(ImpactSpeed / 70f, .25f, 1f) * (1f - StrideShare * .5f);
                    if (IsHardLanding())
                    {
                        LandingClip = HardLandClip;
                        Hold = HardLandHold;
                        LandingShare = 1f;
                    }

                    AddClip(Armature, ListNodes, LandingClip, MathF.Min(LandingSeconds, Duration), 1f);
                    Weight = (1f - SeatMotion.Smooth((LandingSeconds - Hold) / (Duration - Hold))) * LandingShare;
                    break;
            }
            for (int N = 0; N < ListNodes.Count; N++)
            {
                float UsedWeight = Weight;
                string Name = ListNodes[N].Name;
                if (Phase == JumpPhases.Preparing && LaunchSpeed > Owner.Movement.BaseMoveSpeed * .5f)
                {
                    // The legs of a runner go on with their stride.
                    if (Name.EndsWith("Leg", StringComparison.Ordinal) || Name.Contains("Foot") || Name.Contains("Toe"))
                    {
                        UsedWeight = 0f;
                    }
                    else if (Name.EndsWith("Hips", StringComparison.Ordinal))
                    {
                        UsedWeight *= RunningCrouch;
                    }
                }

                Armature.SetLocalMatrix(Name, SeatMotion.Blend(ListBase[N], ListNodes[N].LocalMatrix, UsedWeight));
            }
            float LeanWeight = 1f;
            if (Phase == JumpPhases.Landing)
            {
                LeanWeight = 1f - SeatMotion.Smooth(LandingSeconds / .12f);
            }
            if (Phase == JumpPhases.Rising || Phase == JumpPhases.Falling || Phase == JumpPhases.Landing)
            {
                int Hips = SeatMotion.Find(ListNodes, "Hips");
                Matrix4x4 Pelvis = ListNodes[Hips].ModelMatrix;
                Vector3 Pivot = Pelvis.Translation;
                Pelvis.Translation = Vector3.Zero;
                Pelvis *= Matrix4x4.CreateRotationX(AirLean * LeanWeight);
                Pelvis.Translation = Pivot;
                Armature.SetModelMatrix(ListNodes[Hips].Name, Pelvis);
                Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
                ArrayPosed[Hips] = true;
                FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            }
            if (ListTransition.Count == ListNodes.Count && BlendSeconds < LongestBlend)
            {
                Blend(Armature, ListNodes, ListTransition, SeatMotion.Smooth(BlendSeconds / LongestBlend));
            }
            if (Phase == JumpPhases.Landing && ListContacts.Count == 2)
            {
                Matrix4x4 Inverse;
                Matrix4x4.Invert(World, out Inverse);
                float Release = SeatMotion.Smooth((LandingSeconds - .07f) / .18f);
                for (int S = 0; S < ListSides.Count; S++)
                {
                    string Side = ListSides[S];
                    Matrix4x4 Foot = ListNodes[SeatMotion.Find(ListNodes, Side + "Foot")].ModelMatrix;
                    // It gets there from where it was in the air.
                    float ContactShare = SeatMotion.Smooth(BlendSeconds / LongestBlend) * (1f - Release);
                    Vector3 Target = Vector3.Lerp(Vector3.Transform(Foot.Translation, World), ListContacts[S], ContactShare);
                    Vector3 Scale;
                    Quaternion Rotation;
                    Vector3 Position;
                    Matrix4x4.Decompose(Foot, out Scale, out Rotation, out Position);
                    SeatMotion.PlaceLimb(Armature, ListNodes, Side + "UpLeg", Side + "Leg", Side + "Foot", Vector3.Transform(Target, Inverse), Rotation, Vector3.UnitZ);
                }
            }
            Save(ListLast, ListNodes);
        }

        // The body of a runner goes up in its stride, with the leg ahead that was going there.
        private void LeaveGround(IReadOnlyList<NodeInstance> ListNodes, float WantedStride)
        {
            StrideShare = WantedStride;
            LeadingSide = "Right";
            if (ListNodes[SeatMotion.Find(ListNodes, "LeftLeg")].ModelMatrix.Translation.Z > ListNodes[SeatMotion.Find(ListNodes, "RightLeg")].ModelMatrix.Translation.Z)
            {
                LeadingSide = "Left";
            }

            if (Phase == JumpPhases.Falling)
            {
                LongestBlend = DropEaseSeconds;
            }
        }

        // Puts that share of the clip over the pose the body has.
        private void AddClip(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, string ClipName, float ClipSeconds, float Share)
        {
            if (Share <= 0f)
            {
                return;
            }

            Save(ListAir, ListNodes);
            Armature.SampleMotionFrame(DicTrackByClip[ClipName], ClipSeconds, false);
            if (Share < 1f)
            {
                Blend(Armature, ListNodes, ListAir, Share);
            }
        }

        static void Save(List<Matrix4x4> ListPose, IReadOnlyList<NodeInstance> ListNodes)
        {
            ListPose.Clear();
            foreach (NodeInstance PoseNode in ListNodes)
            {
                ListPose.Add(PoseNode.LocalMatrix);
            }
        }

        public static bool UsesGroundBody(PlayerCharacter Owner)
        {
            return !Owner.Movement.Swimming.Active && !Owner.Movement.Seating.Active && !Owner.Movement.BedRest.Active && !Owner.Movement.Pickup.Active && !Owner.Movement.HandingItem && !Owner.Combat.KnockedOut && !Owner.Combat.Dying && !Owner.Movement.OnBike
                && (Owner.Movement.Parkour == null || !Owner.Movement.Parkour.IsActive) && (Owner.Movement.CurrentPose == Pose.Stand || Owner.Movement.CurrentPose == Pose.MidAir
                || Owner.Movement.CurrentPose == Pose.Crouch);
        }

        static void Blend(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, List<Matrix4x4> ListPose, float Weight)
        {
            for (int N = 0; N < ListNodes.Count; N++)
            {
                Armature.SetLocalMatrix(ListNodes[N].Name, SeatMotion.Blend(ListPose[N], ListNodes[N].LocalMatrix, Weight));
            }
        }

        public void Reset()
        {
            Phase = JumpPhases.Grounded;
            Airborne = false;
            AirJumpsUsed = 0;
            VerticalSpeed = 0f;
            UnsupportedSeconds = 0f;
            AirLean = 0f;
            TrackingPosition = false;
            ListTransition.Clear();
            RenderOffset = 0f;
            ListContacts.Clear();
        }
    }
}
