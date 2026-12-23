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
        float AirLean;
        bool TrackingPosition;
        Xna.Vector3 PreviousPosition;
        bool[] ArrayPosed;
        ArmatureInstance Rig;
        JumpPhases ShownPhase;
        readonly List<int> ListTracks;
        readonly List<Matrix4x4> ListBase;
        readonly List<Matrix4x4> ListLast;
        readonly List<Matrix4x4> ListTransition;
        readonly List<Matrix4x4> ListAir;
        readonly List<Vector3> ListContacts;
        readonly List<string> ListSides;
        // Takeoff, rise, air, fall, land and hard land, in the order the jump's tracks are read.
        readonly List<string> ListClipName;

        public JumpMotion()
        {
            ListClipName = new List<string> { "Jump Takeoff", "Jump Rise", "Jump Air", "Jump Fall", "Jump Land", "Jump Hard Land" };
            ListTracks = new List<int>();
            ListBase = new List<Matrix4x4>();
            ListLast = new List<Matrix4x4>();
            ListTransition = new List<Matrix4x4>();
            ListAir = new List<Matrix4x4>();
            ListContacts = new List<Vector3>();
            ListSides = new List<string> { "Right", "Left" };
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
            RenderOffset = Owner.Position.Z - Owner.Rendering.GetBodyWorld(Xna.Vector3.Zero).Translation.Y;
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
                        RenderOffset = Owner.Position.Z - Owner.Rendering.GetBodyWorld(Xna.Vector3.Zero).Translation.Y;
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
                float Duration = .45f;
                if (ImpactSpeed > CharacterMotion.JumpVelocity * 1.25f)
                {
                    Duration = .65f;
                }
                if (LandingSeconds >= Duration)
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
            if (TrackingPosition && Airborne && Travel.Length() < Owner.Movement.BaseMoveSpeed * MathF.Max(.5f, Seconds * 4f))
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
            }
            TrackingPosition = true;
            AirLean += (TargetLean - AirLean) * (1f - MathF.Exp(-Seconds * 10f));
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            if (Rig != Armature)
            {
                Rig = Armature;
                ListTracks.Clear();
                List<string> ListNames = new List<string>(Owner.Animation.BodyModel.AnimationNames);
                foreach (string JumpClipName in ListClipName)
                {
                    ListTracks.Add(ListNames.IndexOf(JumpClipName));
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
            if (Changed)
            {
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
                    Armature.SampleMotionFrame(ListTracks[0], MathF.Min(1f, PreparationSeconds / .18f) * .2f, false);
                    Weight = SeatMotion.Smooth(PreparationSeconds / .07f);
                    break;

                case JumpPhases.Rising:
                    Armature.SampleMotionFrame(ListTracks[1], Math.Clamp(1f - VerticalSpeed / CharacterMotion.JumpVelocity, 0f, 1f) * .5f, false);
                    break;

                case JumpPhases.Falling:
                    Armature.SampleMotionFrame(ListTracks[2], FlightSeconds % .6f, false);
                    Save(ListAir, ListNodes);
                    Armature.SampleMotionFrame(ListTracks[3], FlightSeconds % .6f, false);
                    // The speed it fell at, not the current one: the ground stops the body a frame before it lands, and the legs would fold up for that frame.
                    Blend(Armature, ListNodes, ListAir, Math.Clamp(FallSpeed / 65f, 0f, 1f));
                    break;

                case JumpPhases.Landing:
                    int Track = ListTracks[4];
                    float Duration = .45f;
                    if (ImpactSpeed > CharacterMotion.JumpVelocity * 1.25f)
                    {
                        Track = ListTracks[5];
                        Duration = .65f;
                    }
                    Armature.SampleMotionFrame(Track, MathF.Min(LandingSeconds, Duration), false);
                    Weight = (1f - SeatMotion.Smooth((LandingSeconds - .12f) / (Duration - .12f))) * Math.Clamp(ImpactSpeed / 70f, .25f, 1f);
                    break;
            }
            for (int N = 0; N < ListNodes.Count; N++)
            {
                float UsedWeight = Weight;
                string Name = ListNodes[N].Name;
                if (Phase == JumpPhases.Preparing && LaunchSpeed > Owner.Movement.BaseMoveSpeed * .5f && (Name.EndsWith("Leg", StringComparison.Ordinal) || Name.Contains("Foot")
                    || Name.Contains("Toe")))
                {
                    UsedWeight = 0f;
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
            if (ListTransition.Count == ListNodes.Count && BlendSeconds < .08f)
            {
                Blend(Armature, ListNodes, ListTransition, SeatMotion.Smooth(BlendSeconds / .08f));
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
                    Vector3 Target = Vector3.Lerp(ListContacts[S], Vector3.Transform(Foot.Translation, World), Release);
                    Vector3 Scale;
                    Quaternion Rotation;
                    Vector3 Position;
                    Matrix4x4.Decompose(Foot, out Scale, out Rotation, out Position);
                    SeatMotion.PlaceLimb(Armature, ListNodes, Side + "UpLeg", Side + "Leg", Side + "Foot", Vector3.Transform(Target, Inverse), Rotation, Vector3.UnitZ);
                }
            }
            Save(ListLast, ListNodes);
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
            return !Owner.Movement.Swimming.Active && !Owner.Movement.Seating.Active && !Owner.Movement.BedRest.Active && !Owner.Movement.Pickup.Active && !Owner.Movement.HandingItem && !Owner.Combat.KnockedOut && !Owner.Combat.Dying && (!Owner.Movement.OnBike
                || Owner.Movement.DungeonPose) && (Owner.Movement.Parkour == null || !Owner.Movement.Parkour.IsActive) && (Owner.Movement.CurrentPose == Pose.Stand || Owner.Movement.CurrentPose == Pose.MidAir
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
