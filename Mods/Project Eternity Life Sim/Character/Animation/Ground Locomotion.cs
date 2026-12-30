using ProjectEternity.Core.Graphics.Importing;
using ProjectEternity.Core.Graphics;
using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Every directional cycle starts with right-foot touchdown. Actual distance advances the shared stride phase.
    [FirstUpdateMethods(nameof(Prepare))]
    public sealed class GroundLocomotion
    {
        public const float WalkStrength = 1f;
        public const float RunStrength = 1.75f;
        public const float SprintStrength = 2.5f;
        public float DesiredSpeed;
        internal bool GroundingEnabled;
        internal float GroundingSeconds;
        internal Xna.Vector3 GroundTravel;
        internal int GroundingRevision;
        internal float StairBlend;
        // The run of one tread of the last stair flight the feet measured, which sets the stride while StairBlend holds.
        internal float StairTreadRun;
        // The share of the walking speed the body keeps on stairs, so the legs climb a tread at a time at the clip's own cadence.
        internal float StairPace = 1f;
        public readonly GroundStartStopMotion StartsAndStops;
        public float Speed { get; private set; }
        public float Phase { get; private set; }
        public float RunBlend { get; private set; }
        public float SprintBlend { get; private set; }
        public float MovingBlend { get; private set; }
        public float Sideways { get; private set; }
        public float Forward { get; private set; } = 1f;
        public float StanceFraction { get; private set; } = .62f;
        public float StrideDistance { get; private set; }
        public bool Settling
        {
            get
            {
                foreach (Foot GroundFoot in ListFeet)
                {
                    if (GroundFoot.Settling)
                    {
                        return true;
                    }
                }
                return false;
            }
        }
        ArmatureInstance Rig;
        readonly List<Matrix4x4> ListPose;
        readonly List<Matrix4x4> ListDirectionPose;
        readonly List<DirectionClip> ListWalk;
        readonly List<DirectionClip> ListRun;
        readonly List<float> ListDirectionWeight;
        readonly List<Foot> ListFeet;
        Xna.Vector3 PreviousPosition;
        bool Tracking;
        bool WasMoving;
        float Metre;
        float IdleSeconds;
        string IdleName;
        int IdleTrack;
        int WalkTrack;
        int RunTrack;
        int SprintTrack;
        float IdleDuration;
        float SprintDuration;

        sealed class DirectionClip
        {
            public readonly string Name;
            public readonly float Stride;
            public readonly float Stance;
            public readonly int Direction;
            public int Track;
            public float Duration;

            public DirectionClip(string Name, float Stride, float Stance, int Direction)
            {
                this.Name = Name;
                this.Stride = Stride;
                this.Stance = Stance;
                this.Direction = Direction;
            }
        }

        public GroundLocomotion()
        {
            StartsAndStops = new GroundStartStopMotion();
            ListPose = new List<Matrix4x4>();
            ListDirectionPose = new List<Matrix4x4>();
            ListWalk = new List<DirectionClip>
            {
                new DirectionClip("Locomotion Walk", 1.26f, .62f, 0),
                new DirectionClip("Locomotion Walk Left", .52f, .62f, 1),
                new DirectionClip("Locomotion Walk Right", .52f, .62f, 2),
                new DirectionClip("Locomotion Walk Backward", .96f, .62f, 3)
            };
            ListRun = new List<DirectionClip>
            {
                new DirectionClip("Locomotion Run", 1.36f, .42f, 0),
                new DirectionClip("Locomotion Run Left", .75f, .52f, 1),
                new DirectionClip("Locomotion Run Right", .75f, .52f, 2),
                new DirectionClip("Locomotion Run Backward", 1.06f, .48f, 3)
            };
            ListDirectionWeight = new List<float> { 1f, 0f, 0f, 0f };
            ListFeet = new List<Foot> { new Foot("Right", 0f), new Foot("Left", .5f) };
        }


        public static float FacingStrength(float Strength, Xna.Vector3 Direction, float Yaw)
        {
            float Length = MathF.Sqrt(Direction.X * Direction.X + Direction.Y * Direction.Y);
            if (Length <= .0001f)
            {
                return Strength;
            }
            float Side = (Direction.X * MathF.Cos(Yaw) - Direction.Y * MathF.Sin(Yaw)) / Length;
            float Ahead = (Direction.X * MathF.Sin(Yaw) + Direction.Y * MathF.Cos(Yaw)) / Length;
            if (Ahead < .95f)
            {
                Strength = MathF.Min(Strength, RunStrength);
            }
            return Strength * DirectionPace(Side, Ahead);
        }

        static float DirectionPace(float Side, float Ahead)
        {
            float Total = MathF.Abs(Side) + MathF.Abs(Ahead);
            if (Total < .0001f)
            {
                return 1f;
            }
            return (MathF.Abs(Side) * .65f + MathF.Max(Ahead, 0f) + MathF.Max(-Ahead, 0f) * .75f) / Total;
        }

        sealed class Foot
        {
            public readonly string Side;
            public readonly float Offset;
            public bool Planted;
            public Vector3 Point;
            public Vector3 Last;
            public Vector3 From;
            public Quaternion Rotation;
            public float SwingSeconds = .12f;
            public float Settle;
            public bool Settling;
            public bool StairSwinging;
            public Vector3 StairLanding;

            public Foot(string Side, float Offset)
            {
                this.Side = Side;
                this.Offset = Offset;
            }
        }

        public static float InputStrength(bool Crouching, bool Shift, bool Alt)
        {
            if (Crouching)
            {
                return .5f;
            }
            if (Shift && Alt)
            {
                return SprintStrength;
            }
            if (Shift)
            {
                return RunStrength;
            }
            return WalkStrength;
        }

        public void PoseBody(PlayerCharacter Owner, float Seconds)
        {
            GroundingEnabled = false;
            GroundingSeconds = Seconds;
            if (!CanStep(Owner, Seconds))
            {
                Reset();
                Owner.Movement.Turning.Reset();
                return;
            }
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            if (Rig != Armature)
            {
                Prepare(Owner, Armature, ListNodes);
            }
            if (!IsStepClip(Owner.Animation.BodyModel.ActiveAnimationName))
            {
                Reset();
                Owner.Movement.Turning.Reset();
                return;
            }
            if (!HasStepTracks())
            {
                return;
            }
            Xna.Vector3 Travel = Owner.Position - PreviousPosition;
            float HeightChange = MathF.Abs(Travel.Z);
            Travel.Z = 0f;
            float Distance = Travel.Length();
            PreviousPosition = Owner.Position;
            float ResetDistance = Owner.Movement.BaseMoveSpeed * MathF.Max(.5f, Seconds * 4f);
            if (!Tracking || Distance > ResetDistance || HeightChange > ResetDistance)
            {
                Reset();
                Owner.Movement.Turning.Reset();
                Tracking = true;
                Distance = 0f;
            }
            Speed = Distance / Seconds;
            GroundTravel = Travel;
            GroundingEnabled = true;
            UpdateDirection(Owner, Travel, Distance, Seconds);
            if (!WasMoving && Speed > .5f && MovingBlend < .01f)
            {
                // The idle support foot starts below the hips, halfway through stance, rather than ahead at touchdown.
                Phase = .31f;
            }
            float Ratio = Speed / MathF.Max(1f, Owner.Movement.BaseMoveSpeed * Owner.Movement.GroundMovementMultiplier * DirectionPace(Sideways, Forward));
            float Response = 1f - MathF.Exp(-Seconds * 14f);
            RunBlend += (Math.Clamp((Ratio - 1f) / .75f, 0f, 1f) - RunBlend) * Response;
            float SprintWeight = Math.Clamp((Ratio - 1.75f) / .75f, 0f, 1f) * Math.Clamp((ListDirectionWeight[0] - .5f) * 2f, 0f, 1f);
            SprintBlend += (SprintWeight - SprintBlend) * Response;
            MovingBlend += (Math.Clamp(Speed / 4f, 0f, 1f) - MovingBlend) * Response;
            float Stride = Lerp(Lerp(DirectionStride(ListWalk), DirectionStride(ListRun), RunBlend), 1.80f, SprintBlend) * Metre * Owner.Animation.BodyScale;
            // On stairs each foot passes the other onto the second tread up or down, so a stride spans two treads. The body slows by the same
            // share, so the legs keep the clip's cadence instead of hurrying.
            float StairStride = StairTreadRun * 2f;
            if (StairBlend > .001f && StairStride > 0f && StairStride < Stride)
            {
                float WalkingStride = Stride;
                Stride = Lerp(WalkingStride, StairStride, StairBlend);
                StairPace = Stride / WalkingStride;
            }
            else
            {
                StairPace = 1f;
            }

            StrideDistance = Stride;
            Phase = (Phase + Distance / MathF.Max(Stride, 1f)) % 1f;
            IdleSeconds += Seconds;
            if (MovingBlend <= .001f)
            {
                Armature.SampleMotionFrame(IdleTrack, IdleSeconds % IdleDuration, false);
            }
            else
            {
                if (SprintBlend >= .999f)
                {
                    Armature.SampleMotionFrame(SprintTrack, Phase * SprintDuration, false);
                }
                else
                {
                    if (RunBlend >= .999f)
                    {
                        PoseDirection(Armature, ListNodes, ListRun);
                    }
                    else
                    {
                        PoseDirection(Armature, ListNodes, ListWalk);
                        if (RunBlend > .001f)
                        {
                            Save(ListNodes);
                            PoseDirection(Armature, ListNodes, ListRun);
                            Blend(Armature, ListNodes, RunBlend);
                        }
                    }
                    if (SprintBlend > .001f)
                    {
                        Save(ListNodes);
                        Armature.SampleMotionFrame(SprintTrack, Phase * SprintDuration, false);
                        Blend(Armature, ListNodes, SprintBlend);
                    }
                }
                if (MovingBlend < .999f)
                {
                    Save(ListNodes);
                    Armature.SampleMotionFrame(IdleTrack, IdleSeconds % IdleDuration, false);
                    Blend(Armature, ListNodes, 1f - MovingBlend);
                }
            }
            StanceFraction = Lerp(Lerp(DirectionStance(ListWalk), DirectionStance(ListRun), RunBlend), .36f, SprintBlend);
            if (Owner.Movement.Turning.PoseBody(Owner, Seconds, Speed, Metre))
            {
                StartsAndStops.Reset();
                foreach (Foot FootToReset in ListFeet)
                {
                    FootToReset.Planted = false;
                    FootToReset.Settling = false;
                    FootToReset.StairSwinging = false;
                    FootToReset.Point = Vector3.Zero;
                    FootToReset.Last = Vector3.Zero;
                }
                return;
            }
            StartsAndStops.PoseBody(Owner, Seconds);
            PlaceFeet(Owner, Armature, ListNodes, Seconds, StanceFraction);
        }

        // Whether PoseBody will give the body a whole new pose, whatever the one it has.
        public bool ReplacesPose(PlayerCharacter Owner, float Seconds)
        {
            return CanStep(Owner, Seconds) && Rig == Owner.Animation.BodyModel.Armature && IsStepClip(Owner.Animation.BodyModel.ActiveAnimationName) && HasStepTracks();
        }

        static bool CanStep(PlayerCharacter Owner, float Seconds)
        {
            if (Owner.Animation.BodyModel == null || Seconds <= 0f || Owner.Movement.CurrentPose != Pose.Stand)
            {
                return false;
            }

            bool IsAtRest = Owner.Movement.Seating.Active || Owner.Movement.BedRest.Active || Owner.Combat.KnockedOut || Owner.Combat.Dying;
            bool HasBusyHands = Owner.Movement.Pickup.Active || Owner.Movement.HandingItem || Owner.RealTimeAction.BlowOwnsBody();
            bool TravelsOtherwise = Owner.Movement.Swimming.Active || Owner.Movement.OnBike || (Owner.Movement.Parkour != null && Owner.Movement.Parkour.IsActive);
            return !IsAtRest && !HasBusyHands && !TravelsOtherwise;
        }

        bool IsStepClip(string Name)
        {
            return Name == IdleName || Name == "Walking" || Name == "Running" || Name == "Locomotion Walk" || Name == "Locomotion Run" || Name == "Locomotion Sprint";
        }

        bool HasStepTracks()
        {
            return WalkTrack >= 0 && RunTrack >= 0 && SprintTrack >= 0 && IdleTrack >= 0;
        }

        void UpdateDirection(PlayerCharacter Owner, Xna.Vector3 Travel, float Distance, float Seconds)
        {
            if (Speed <= .5f || Distance <= .0001f)
            {
                return;
            }
            float Yaw = ThirdPersonRig.YawOf(Owner.RotationMatrix);
            float Side = (Travel.X * MathF.Cos(Yaw) - Travel.Y * MathF.Sin(Yaw)) / Distance;
            float Ahead = (Travel.X * MathF.Sin(Yaw) + Travel.Y * MathF.Cos(Yaw)) / Distance;
            float Total = MathF.Abs(Side) + MathF.Abs(Ahead);
            float Response = 1f - MathF.Exp(-Seconds * 20f);
            if (!WasMoving && MovingBlend < .01f)
            {
                Response = 1f;
            }
            for (int D = 0; D < ListDirectionWeight.Count; D++)
            {
                float Weight = 0f;
                switch (D)
                {
                    case 0:
                        Weight = MathF.Max(Ahead, 0f) / Total;
                        break;

                    case 1:
                        Weight = MathF.Max(-Side, 0f) / Total;
                        break;

                    case 2:
                        Weight = MathF.Max(Side, 0f) / Total;
                        break;

                    case 3:
                        Weight = MathF.Max(-Ahead, 0f) / Total;
                        break;
                }
                ListDirectionWeight[D] += (Weight - ListDirectionWeight[D]) * Response;
            }
            Sideways = ListDirectionWeight[2] - ListDirectionWeight[1];
            Forward = ListDirectionWeight[0] - ListDirectionWeight[3];
        }

        float DirectionStride(List<DirectionClip> ListClips)
        {
            float Total = 0f;
            foreach (DirectionClip LocomotionClip in ListClips)
            {
                Total += ListDirectionWeight[LocomotionClip.Direction] / LocomotionClip.Stride;
            }
            float Length = MathF.Sqrt(Sideways * Sideways + Forward * Forward);
            return MathF.Max(.45f, Length) / MathF.Max(.001f, Total);
        }

        float DirectionStance(List<DirectionClip> ListClips)
        {
            float Total = 0f;
            float Stance = 0f;
            foreach (DirectionClip LocomotionClip in ListClips)
            {
                float Weight = ListDirectionWeight[LocomotionClip.Direction] / LocomotionClip.Stride;
                Total += Weight;
                Stance += Weight * LocomotionClip.Stance;
            }
            return Stance / MathF.Max(.001f, Total);
        }

        void PoseDirection(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, List<DirectionClip> ListClips)
        {
            float Total = 0f;
            foreach (DirectionClip LocomotionClip in ListClips)
            {
                float Weight = ListDirectionWeight[LocomotionClip.Direction] / LocomotionClip.Stride;
                if (Weight < .001f)
                {
                    continue;
                }
                if (Total > 0f)
                {
                    ListDirectionPose.Clear();
                    foreach (NodeInstance DirectionPoseNode in ListNodes)
                    {
                        ListDirectionPose.Add(DirectionPoseNode.LocalMatrix);
                    }
                }
                Armature.SampleMotionFrame(LocomotionClip.Track, Phase * LocomotionClip.Duration, false);
                Total += Weight;
                if (ListDirectionPose.Count == ListNodes.Count && Total > Weight)
                {
                    for (int N = 0; N < ListNodes.Count; N++)
                    {
                        ListNodes[N].LocalMatrix = SeatMotion.Blend(ListDirectionPose[N], ListNodes[N].LocalMatrix, Weight / Total);
                    }
                }
            }
        }

        // Where the foot on that side touches down when it swings up or down a stair flight, in map coordinates with the height up: PlaceFeet
        // plants it there. False while it stands or swings off stairs.
        public bool GetStairLanding(string Side, out Vector3 Landing)
        {
            Landing = Vector3.Zero;
            foreach (Foot GroundFoot in ListFeet)
            {
                if (GroundFoot.Side == Side && !GroundFoot.Planted && GroundFoot.StairSwinging)
                {
                    Landing = GroundFoot.StairLanding;
                    return true;
                }
            }

            return false;
        }

        // The foot swinging on that side comes down here instead, in the same coordinates.
        public void SetStairLanding(string Side, Vector3 Landing)
        {
            foreach (Foot GroundFoot in ListFeet)
            {
                if (GroundFoot.Side == Side)
                {
                    GroundFoot.StairLanding = Landing;
                }
            }
        }

        void PlaceFeet(PlayerCharacter Owner, ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, float Seconds, float Stance)
        {
            // Map coordinates avoid moving the anchors when the renderer changes its chunk origin.
            Matrix4x4 World = FootPlant.ToNumerics(Owner.Rendering.GetBodyWorld(Xna.Vector3.Zero));
            Matrix4x4 Inverse;
            Matrix4x4.Invert(World, out Inverse);
            bool Traveling = Speed > .5f || (Owner.Movement.Turning.MovingRequested && Owner.Movement.Turning.PivotBlend > .01f);
            bool OtherSettling = false;
            foreach (Foot GroundFoot in ListFeet)
            {
                OtherSettling |= GroundFoot.Settling;
            }
        
            foreach (Foot GroundFoot in ListFeet)
            {
                Matrix4x4 Matrix = ListNodes[SeatMotion.Find(ListNodes, GroundFoot.Side + "Foot")].ModelMatrix;
                Vector3 Animated = Vector3.Transform(Matrix.Translation, World);
                float FootPhase = (Phase + GroundFoot.Offset) % 1f;
                bool StanceNow = FootPhase < Stance;
                if (Traveling && MathF.Abs(Sideways) > .35f && (!GroundFoot.Planted || !StanceNow))
                {
                    Foot Other = ListFeet[0];
                    if (Other == GroundFoot)
                    {
                        Other = ListFeet[1];
                    }
        
                    Vector3 OtherPoint = ListNodes[SeatMotion.Find(ListNodes, Other.Side + "Foot")].ModelMatrix.Translation;
                    if (Other.Planted && (Phase + Other.Offset) % 1f < Stance)
                    {
                        OtherPoint = Vector3.Transform(Other.Point, Inverse);
                    }
        
                    Vector3 FreePoint = Vector3.Transform(Animated, Inverse);
                    float Clearance = Metre * .16f;
                    if (GroundFoot.Side == "Left")
                    {
                        FreePoint.X = MathF.Max(FreePoint.X, OtherPoint.X + Clearance);
                    }
                    else
                    {
                        FreePoint.X = MathF.Min(FreePoint.X, OtherPoint.X - Clearance);
                    }
        
                    Animated = Vector3.Transform(FreePoint, World);
                }
        
                Vector3 Target = Animated;
                if (WasMoving && !Traveling)
                {
                    GroundFoot.Point = GroundFoot.Last;
                    GroundFoot.Planted = false;
                    GroundFoot.StairSwinging = false;
                }
        
                if (Traveling)
                {
                    GroundFoot.Settling = false;
                    if (!StanceNow && (GroundFoot.Planted || !WasMoving && GroundFoot.Last != Vector3.Zero))
                    {
                        GroundFoot.From = GroundFoot.Last;
                        GroundFoot.SwingSeconds = 0f;
                        GroundFoot.StairSwinging = StairBlend > .15f && Forward > .8f && GroundTravel.LengthSquared() > .000001f;
                        if (GroundFoot.StairSwinging)
                        {
                            Vector3 Travel = Vector3.Normalize(new Vector3(GroundTravel.X, 0f, GroundTravel.Y));
                            GroundFoot.StairLanding = GroundFoot.From + Travel * StrideDistance;
                        }
                    }
        
                    if (StanceNow && !GroundFoot.Planted)
                    {
                        GroundFoot.Point = Animated;
                        if (GroundFoot.StairSwinging)
                        {
                            GroundFoot.Point.X = GroundFoot.StairLanding.X;
                            GroundFoot.Point.Z = GroundFoot.StairLanding.Z;
                            GroundFoot.StairSwinging = false;
                        }
        
                        // Restart from the visible settling foot rather than teleporting to the new cycle's touchdown.
                        if (!WasMoving && GroundFoot.Last != Vector3.Zero)
                        {
                            GroundFoot.Point = GroundFoot.Last;
                        }
        
                        Vector3 PlantScale;
                        Vector3 PlantPosition;
                        Matrix4x4.Decompose(Matrix * World, out PlantScale, out GroundFoot.Rotation, out PlantPosition);
                    }
        
                    GroundFoot.Planted = StanceNow;
                    if (StanceNow)
                    {
                        Target.X = GroundFoot.Point.X;
                        Target.Z = GroundFoot.Point.Z;
                    }
                    else if (GroundFoot.SwingSeconds < .12f)
                    {
                        GroundFoot.SwingSeconds = MathF.Min(.12f, GroundFoot.SwingSeconds + Seconds);
                        Target = Vector3.Lerp(GroundFoot.From, Animated, SeatMotion.Smooth(GroundFoot.SwingSeconds / .12f));
                    }
        
                    if (!StanceNow && GroundFoot.StairSwinging)
                    {
                        float Swing = (FootPhase - Stance) / (1f - Stance);
                        float ReachTime = Lerp(Lerp(.65f, .85f, RunBlend), 1f, SprintBlend);
                        float Reach = SeatMotion.Smooth(Swing / ReachTime);
                        Target.X = GroundFoot.From.X + (GroundFoot.StairLanding.X - GroundFoot.From.X) * Reach;
                        Target.Z = GroundFoot.From.Z + (GroundFoot.StairLanding.Z - GroundFoot.From.Z) * Reach;
                    }
                }
                else
                {
                    if (GroundFoot.Planted || GroundFoot.Last == Vector3.Zero)
                    {
                        GroundFoot.Point = GroundFoot.Last;
                        GroundFoot.Planted = false;
                    }
        
                    if (GroundFoot.Point == Vector3.Zero)
                    {
                        GroundFoot.Point = Animated;
                    }
        
                    Vector3 Difference = Animated - GroundFoot.Point;
                    Difference.Y = 0f;
                    if (!OtherSettling && !GroundFoot.Settling && MovingBlend < .4f && Difference.Length() > Metre * Owner.Animation.BodyScale * .035f)
                    {
                        GroundFoot.From = GroundFoot.Point;
                        GroundFoot.Settle = 0f;
                        GroundFoot.Settling = true;
                        OtherSettling = true;
                    }
        
                    if (GroundFoot.Settling)
                    {
                        GroundFoot.Settle = MathF.Min(1f, GroundFoot.Settle + Seconds / .22f);
                        GroundFoot.Point = Vector3.Lerp(GroundFoot.From, Animated, SeatMotion.Smooth(GroundFoot.Settle));
                        if (GroundFoot.Settle == 1f)
                        {
                            GroundFoot.Settling = false;
                        }
                    }
        
                    Target.X = GroundFoot.Point.X;
                    Target.Z = GroundFoot.Point.Z;
                    if (GroundFoot.Settling)
                    {
                        Target.Y += MathF.Sin(GroundFoot.Settle * MathF.PI) * Metre * Owner.Animation.BodyScale * .06f;
                    }
                }
        
                GroundFoot.Last = Target;
                Vector3 Scale;
                Quaternion Rotation;
                Vector3 Translation;
                Matrix4x4.Decompose(Matrix, out Scale, out Rotation, out Translation);
                if (Traveling && StanceNow && GroundFoot.Planted)
                {
                    Quaternion PlantRotation;
                    Matrix4x4.Decompose(Matrix4x4.CreateFromQuaternion(GroundFoot.Rotation) * Inverse, out Scale, out PlantRotation, out Translation);
                    float Release = SeatMotion.Smooth((FootPhase - (Stance - .12f)) / .12f);
                    Rotation = Quaternion.Slerp(PlantRotation, Rotation, Release);
                }
        
                Vector3 BendDirection = Vector3.Zero;
                if (Owner.Movement.Turning.PivotBlend > .001f)
                {
                    Vector3 Hip = ListNodes[SeatMotion.Find(ListNodes, GroundFoot.Side + "UpLeg")].ModelMatrix.Translation;
                    Vector3 Knee = ListNodes[SeatMotion.Find(ListNodes, GroundFoot.Side + "Leg")].ModelMatrix.Translation;
                    Vector3 Guide = new Vector3(-.12f, -.2f, 1f);
                    if (GroundFoot.Side == "Left")
                    {
                        Guide.X = .12f;
                    }
        
                    BendDirection = Vector3.Lerp(Vector3.Normalize(Knee - Hip), Vector3.Normalize(Guide), Owner.Movement.Turning.PivotBlend);
                }
        
                SeatMotion.PlaceLimb(Armature, ListNodes, GroundFoot.Side + "UpLeg", GroundFoot.Side + "Leg", GroundFoot.Side + "Foot", Vector3.Transform(Target, Inverse), Rotation, BendDirection);
            }
        
            WasMoving = Traveling;
        }

        // Starts reading the standing, walking, running and sprinting clips, and the starts and stops, in the background.
        internal void PrepareClips(GltfModel Body)
        {
            Body.PrepareAnimation(CharacterAnimation.FindClip(Body, "Idle"));
            Body.PrepareAnimation("Locomotion Sprint");
            foreach (DirectionClip WalkClip in ListWalk)
            {
                Body.PrepareAnimation(WalkClip.Name);
            }
            foreach (DirectionClip RunClip in ListRun)
            {
                Body.PrepareAnimation(RunClip.Name);
            }
            StartsAndStops.PrepareClips(Body);
        }

        void Prepare(PlayerCharacter Owner, ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes)
        {
            Reset();
            Rig = Armature;
            List<string> ListNames = new List<string>(Owner.Animation.BodyModel.AnimationNames);
            IdleName = CharacterAnimation.FindClip(Owner.Animation.BodyModel, "Idle");
            IdleTrack = ListNames.IndexOf(IdleName);
            WalkTrack = ListNames.IndexOf("Locomotion Walk");
            RunTrack = ListNames.IndexOf("Locomotion Run");
            SprintTrack = ListNames.IndexOf("Locomotion Sprint");
            if (IdleTrack < 0 || WalkTrack < 0 || RunTrack < 0 || SprintTrack < 0)
            {
                return;
            }
            IdleDuration = Convert.ToSingle(Owner.Animation.BodyModel.AnimationDuration(IdleName));
            SprintDuration = Convert.ToSingle(Owner.Animation.BodyModel.AnimationDuration("Locomotion Sprint"));
            foreach (DirectionClip WalkClip in ListWalk)
            {
                WalkClip.Track = ListNames.IndexOf(WalkClip.Name);
                WalkClip.Duration = Convert.ToSingle(Owner.Animation.BodyModel.AnimationDuration(WalkClip.Name));
            }
            foreach (DirectionClip RunClip in ListRun)
            {
                RunClip.Track = ListNames.IndexOf(RunClip.Name);
                RunClip.Duration = Convert.ToSingle(Owner.Animation.BodyModel.AnimationDuration(RunClip.Name));
            }
            Vector3 Hip = ListNodes[SeatMotion.Find(ListNodes, "RightUpLeg")].ModelMatrix.Translation;
            Vector3 Knee = ListNodes[SeatMotion.Find(ListNodes, "RightLeg")].ModelMatrix.Translation;
            Vector3 Ankle = ListNodes[SeatMotion.Find(ListNodes, "RightFoot")].ModelMatrix.Translation;
            // Stride follows the target leg proportions, which may differ from its hand or overall height.
            Metre = (Vector3.Distance(Hip, Knee) + Vector3.Distance(Knee, Ankle)) / 1.0148698f;
        }

        internal void RebaseStride(MapInfo PreviousChunk, MapInfo CurrentChunk)
        {
            if (!Tracking)
            {
                return;
            }

            Xna.Vector3 Shift = ChunkOrigin.Rebase(Xna.Vector3.Zero, PreviousChunk, CurrentChunk);
            PreviousPosition += Shift;
            // The foot targets use Y as up, while the simulation uses Z as up.
            Vector3 FootShift = new Vector3(Shift.X, Shift.Z, Shift.Y);
            foreach (Foot GroundFoot in ListFeet)
            {
                if (GroundFoot.Point != Vector3.Zero)
                {
                    GroundFoot.Point += FootShift;
                }
                if (GroundFoot.Last != Vector3.Zero)
                {
                    GroundFoot.Last += FootShift;
                }
                if (GroundFoot.Settling || GroundFoot.SwingSeconds < .12f)
                {
                    GroundFoot.From += FootShift;
                }
                if (GroundFoot.StairSwinging)
                {
                    GroundFoot.StairLanding += FootShift;
                }
            }
        }

        void Reset()
        {
            GroundingRevision++;
            StartsAndStops.Reset();
            Tracking = false;
            Speed = 0f;
            Phase = .31f;
            MovingBlend = 0f;
            RunBlend = 0f;
            SprintBlend = 0f;
            StairBlend = 0f;
            StairPace = 1f;
            Sideways = 0f;
            Forward = 1f;
            ListDirectionWeight[0] = 1f;
            ListDirectionWeight[1] = 0f;
            ListDirectionWeight[2] = 0f;
            ListDirectionWeight[3] = 0f;
            WasMoving = false;
            foreach (Foot FootToReset in ListFeet)
            {
                FootToReset.Planted = false;
                FootToReset.Settling = false;
                FootToReset.StairSwinging = false;
                FootToReset.SwingSeconds = .12f;
                FootToReset.Point = Vector3.Zero;
                FootToReset.Last = Vector3.Zero;
            }
        }

        void Save(IReadOnlyList<NodeInstance> ListNodes)
        {
            ListPose.Clear();
            foreach (NodeInstance PoseNode in ListNodes)
            {
                ListPose.Add(PoseNode.LocalMatrix);
            }
        }

        void Blend(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, float Weight)
        {
            for (int N = 0; N < ListNodes.Count; N++)
            {
                ListNodes[N].LocalMatrix = SeatMotion.Blend(ListPose[N], ListNodes[N].LocalMatrix, Weight);
            }
        }

        static float Lerp(float Start, float End, float Weight)
        {
            return Start + (End - Start) * Weight;
        }
    }
}
