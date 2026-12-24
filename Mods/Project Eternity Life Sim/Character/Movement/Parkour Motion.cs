using System;
using System.Collections.Generic;
using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using Physics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum ParkourPhase { Takeoff, Crossing, Landing, Complete, Cancelled }

    internal struct ParkourHit : ISweepHitHandler
    {
        public BodyHandle Self;
        public BodyHandle PassThrough;
        public bool AllowsPassThrough;
        public bool StaticOnly;
        public bool WallsOnly;
        public bool LimitsCollider;
        public CollidableReference RequiredCollider;
        public List<CollidableReference> ListIgnoredCollider;
        // The bodies that pass through others for now. Null for a sweep they don't change.
        public IgnoredContacts IgnoredContacts;
        public bool Hit;
        public bool Overlap;
        public float Fraction;
        public Vector3 Contact;
        public Vector3 Normal;
        public CollidableReference Collider;

        public bool AllowTest(CollidableReference Collidable)
        {
            if (LimitsCollider && !Collidable.Equals(RequiredCollider) || ListIgnoredCollider != null && ListIgnoredCollider.Contains(Collidable))
            {
                return false;
            }
            if (IgnoredContacts != null && IgnoredContacts.Contains(new CollidableReference(CollidableMobility.Dynamic, Self), Collidable))
            {
                return false;
            }
            if (Collidable.Mobility == CollidableMobility.Static)
            {
                return true;
            }
            return !StaticOnly && Collidable.BodyHandle != Self && (!AllowsPassThrough || Collidable.BodyHandle != PassThrough);
        }

        public bool AllowTest(CollidableReference Collidable, int ChildIndex)
        {
            return true;
        }

        public void OnHit(ref float MaximumT, float T, in Vector3 Location, in Vector3 HitNormal, CollidableReference Collidable)
        {
            if (T <= MaximumT && (!WallsOnly || MathF.Abs(HitNormal.Y) < .25f))
            {
                Hit = true;
                Fraction = T;
                Contact = Location;
                Normal = HitNormal;
                Collider = Collidable;
                MaximumT = T;
            }
        }

        public void OnHitAtZeroT(ref float MaximumT, CollidableReference Collidable)
        {
            if (WallsOnly)
            {
                return;
            }
            Hit = true;
            Overlap = true;
            Fraction = 0;
            Collider = Collidable;
            MaximumT = 0;
        }
    }

    public sealed class ParkourMotion
    {
        const string SideVaultClip = "Side Vault";
        const string LeftHandVaultClip = "Side Vault Left Hand";
        const string LowVaultClip = "Low Vault";
        const string LedgeMantleClip = "Ledge Mantle";
        public Traversal Kind { get; private set; }
        public ParkourPhase Phase { get; private set; }
        public string StopReason { get; private set; }
        public float AnimationProgress { get; private set; }
        public bool RunningVault { get; private set; }
        public bool FenceVault { get; private set; }
        public bool LeftHandVault { get; private set; }
        internal bool WallCatch;
        float CatchSeconds;
        internal float FenceHalfDepth;
        public string AnimationName
        {
            get
            {
                if (FenceVault)
                {
                    if (LeftHandVault)
                    {
                        return LeftHandVaultClip;
                    }
        
                    return SideVaultClip;
                }
        
                if (Kind == Traversal.LeapOver)
                {
                    if (RunningVault)
                    {
                        return SideVaultClip;
                    }
        
                    return LowVaultClip;
                }
        
                return LedgeMantleClip;
            }
        }
        public bool IsActive
        {
            get
            {
                return Phase != ParkourPhase.Complete && Phase != ParkourPhase.Cancelled;
            }
        }
        internal Vector3 Landing;
        internal bool Driving;
        internal float HorizontalForce;
        internal float VerticalForce;
        internal float StepHeight;
        internal Vector3 Forward;
        internal Vector3 SupportCenter;
        internal Vector3 LedgeCenter;
        internal Vector3 LedgeNormal;
        internal Vector2 LeftLedgeLegAngles;
        internal Vector2 RightLedgeLegAngles;
        internal Vector3 LeftLedgeHipOffset;
        internal Vector3 RightLedgeHipOffset;
        internal bool LedgeLegsPosed;
        internal ParkourLedgeFeet.RecoveryPose LedgeRecovery;
        internal const float SupportHandSpacing = PhysicsManager.CharacterRadius * .75f;
        Vector3 TakeoffStart;
        readonly Vector3[] ArrayWaypoints;
        int Waypoint;
        float Elapsed;
        float Stalled;
        float LastDistance = float.MaxValue;

        public ParkourMotion()
        {
            ArrayWaypoints = new Vector3[3];
        }


        // Starts reading, in the background, the vault and mantle clips of the obstacles this body can cross.
        internal static void PrepareClips(GltfModel Body, TraversalCapabilities Capabilities)
        {
            if (Capabilities.CanLeapOver)
            {
                Body.PrepareAnimation(SideVaultClip);
                Body.PrepareAnimation(LeftHandVaultClip);
                Body.PrepareAnimation(LowVaultClip);
            }

            if (Capabilities.CanLedgeClimb)
            {
                Body.PrepareAnimation(LedgeMantleClip);
            }
        }

        internal static ParkourMotion Detect(PhysicsManager Physics, PlayerCharacter Owner, Vector3 Forward, bool WallCatch = false)
        {
            Vector3 Feet = Physics.GetParkourFeet(Owner);
            ParkourHit Front = Physics.ProbeParkour(Owner, Feet + Vector3.UnitY * 14f, Forward * 32f);
            if (!WallCatch)
            {
                ParkourMotion Fence = GetFenceVault(Physics, Owner, Feet, Forward, Front, out bool ThinFence);
                if (ThinFence)
                {
                    return Fence;
                }
            }
        
            if (!Front.Hit || Front.Overlap || Math.Abs(Front.Normal.Y) > 0.45f || Vector3.Dot(Front.Normal, Forward) > -0.5f)
            {
                return null;
            }
        
            Vector3 AboveTop = Feet + Forward * (Front.Fraction * 32f + 4f) + Vector3.UnitY * 58f;
            ParkourHit Top = Physics.ProbeParkour(Owner, AboveTop, -Vector3.UnitY * 58f);
            if (!Top.Hit || Top.Overlap || Top.Normal.Y < 0.7f)
            {
                return null;
            }
        
            Vector3 TopFeet = AboveTop - Vector3.UnitY * (Top.Fraction * 58f + 1f);
            float Rise = TopFeet.Y - Feet.Y;
            if (WallCatch && (Rise < 16f || Rise > 30f || Front.Fraction * 32f > PhysicsManager.CharacterRadius + 3f))
            {
                return null;
            }
            if (Rise <= 10f || Rise > 52f)
            {
                return null;
            }
        
        
            Vector3 Destination = TopFeet + Forward * (PhysicsManager.CharacterRadius + 2f);
            Traversal Kind = Traversal.LedgeClimb;
            if (!WallCatch && Rise <= 28f && Owner.Movement.Body.CanLeapOver)
            {
                for (int D = 16; D <= 48; D += 4)
                {
                    Vector3 Probe = TopFeet + Forward * D + Vector3.UnitY * 4f;
                    ParkourHit Ground = Physics.SweepParkour(Owner, Probe, -Vector3.UnitY * (Rise + 16f));
                    if (!Ground.Hit || Ground.Overlap || Ground.Normal.Y < 0.7f)
                    {
                        continue;
                    }
        
                    Vector3 Candidate = Probe - Vector3.UnitY * (Ground.Fraction * (Rise + 16f));
                    if (Math.Abs(Candidate.Y - Feet.Y) <= 8f)
                    {
                        Destination = Candidate;
                        Kind = Traversal.LeapOver;
                        break;
                    }
                }
            }
        
            if (!Owner.Movement.Body.Allows(Kind))
            {
                return null;
            }
        
            ParkourMotion Motion = new ParkourMotion();
            Motion.Kind = Kind;
            Motion.RunningVault = Kind == Traversal.LeapOver && Physics.HorizontalSpeed(Owner) > Owner.Movement.BaseMoveSpeed * Owner.Movement.GroundMovementMultiplier * 1.2f;
            Motion.Forward = Forward;
            Motion.TakeoffStart = Feet;
            Motion.SupportCenter = TopFeet;
            // The probe is a one-unit sphere. Keep the actual front face,
            // independently of the support point sampled farther onto the top.
            Motion.LedgeCenter = Feet + Forward * (Front.Fraction * 32f) - Front.Normal;
            Motion.LedgeCenter.Y = TopFeet.Y;
            Motion.LedgeNormal = Vector3.Normalize(new Vector3(Front.Normal.X, 0f, Front.Normal.Z));
            Motion.Phase = ParkourPhase.Takeoff;
            Motion.Landing = Destination + Vector3.UnitY;
            if (WallCatch)
            {
                Motion.WallCatch = true;
                Motion.SupportCenter = Motion.LedgeCenter + Forward * 1.5f;
                if (!Motion.HasCatchSupport(Physics, Owner))
                {
                    return null;
                }
            }
            float Clearance = TopFeet.Y + 2f;
            Motion.ArrayWaypoints[0] = new Vector3(Feet.X, Clearance, Feet.Z);
            Motion.ArrayWaypoints[1] = new Vector3(Destination.X, Clearance, Destination.Z);
            Motion.ArrayWaypoints[2] = Motion.Landing;
            if (Motion.RunningVault)
            {
                // The running pose swings to the character's left. Check the
                // extra space before choosing it; use the step-over if blocked.
                Vector3 Side = Vector3.Cross(Vector3.UnitY, Forward) * 24f;
                if (Physics.SweepParkour(Owner, Motion.ArrayWaypoints[0], Side).Hit || Physics.SweepParkour(Owner, Motion.ArrayWaypoints[0] + Side,
                    Motion.ArrayWaypoints[1] - Motion.ArrayWaypoints[0]).Hit || Physics.SweepParkour(Owner, Motion.ArrayWaypoints[1] + Side, -Side).Hit)
                {
                    Motion.RunningVault = false;
                }
            }
        
            Vector3 Previous = Feet;
            foreach (Vector3 Point in Motion.ArrayWaypoints)
            {
                ParkourHit Obstacle = Physics.SweepParkour(Owner, Previous, Point - Previous);
                if (Obstacle.Hit)
                {
                    return null;
                }
        
                Previous = Point;
            }
        
            if (!Motion.HasLanding(Physics, Owner))
            {
                return null;
            }
            return Motion;
        }

        static ParkourMotion GetFenceVault(PhysicsManager Physics, PlayerCharacter Owner, Vector3 Feet, Vector3 Forward, ParkourHit Front, out bool ThinFence)
        {
            ThinFence = false;
            if (!Owner.Movement.Body.CanLeapOver)
            {
                return null;
            }
        
            float ProbeHeight = 14f;
            for (int H = 0; H < 11; H++)
            {
                if (Front.Hit && !Front.Overlap && MathF.Abs(Front.Normal.Y) <= .45f && Vector3.Dot(Front.Normal, Forward) <= -.5f)
                {
                    break;
                }
        
                ProbeHeight = 7f + H * 2f;
                Front = Physics.ProbeParkour(Owner, Feet + Vector3.UnitY * ProbeHeight, Forward * 32f);
            }
        
            if (!Front.Hit || Front.Overlap || MathF.Abs(Front.Normal.Y) > .45f || Vector3.Dot(Front.Normal, Forward) > -.5f)
            {
                return null;
            }
        
            float Incidence = -Vector3.Dot(Front.Normal, Forward);
            float FrontDistance = Front.Fraction * 32f + 1f / Incidence;
            Vector3 Beyond = Feet + Forward * 56f + Vector3.UnitY * ProbeHeight;
            ParkourHit Back = Physics.ProbeParkour(Owner, Beyond, -Forward * 56f);
            if (!Back.Hit || Back.Overlap || Vector3.Dot(Back.Normal, -Front.Normal) < .98f)
            {
                return null;
            }
        
            float BackIncidence = Vector3.Dot(Back.Normal, Forward);
            float BackDistance = 56f - Back.Fraction * 56f - 1f / BackIncidence;
            float Depth = (BackDistance - FrontDistance) * Incidence;
            if (Depth < .5f || Depth > 8f)
            {
                return null;
            }
        
            float CenterDistance = (FrontDistance + BackDistance) * .5f;
            Vector3 Above = Feet + Forward * CenterDistance + Vector3.UnitY * 42f;
            ParkourHit Top = Physics.ProbeParkour(Owner, Above, -Vector3.UnitY * 42f);
            if (!Top.Hit || Top.Overlap || Top.Normal.Y < .7f)
            {
                return null;
            }
        
            Vector3 TopPoint = Above - Vector3.UnitY * (Top.Fraction * 42f + 1f);
            float Rise = TopPoint.Y - Feet.Y;
            if (Rise < 10f || Rise > 28f)
            {
                return null;
            }
        
            ThinFence = true;
            if (Incidence < .7f)
            {
                return null;
            }
        
            float LandingDistance = CenterDistance * 2f;
            Vector3 GroundStart = Feet + Forward * LandingDistance + Vector3.UnitY * (Rise + 6f);
            ParkourHit Ground = Physics.SweepParkour(Owner, GroundStart, -Vector3.UnitY * (Rise + 16f));
            if (!Ground.Hit || Ground.Overlap || Ground.Normal.Y < .7f)
            {
                return null;
            }
        
            Vector3 GroundFeet = GroundStart - Vector3.UnitY * (Ground.Fraction * (Rise + 16f));
            if (MathF.Abs(GroundFeet.Y - Feet.Y) > 8f)
            {
                return null;
            }
        
            ParkourMotion Motion = new ParkourMotion();
            Motion.Kind = Traversal.LeapOver;
            Motion.FenceVault = true;
            Motion.RunningVault = Physics.HorizontalSpeed(Owner) > Owner.Movement.BaseMoveSpeed * Owner.Movement.GroundMovementMultiplier * 1.2f;
            Motion.Forward = Forward;
            Motion.TakeoffStart = Feet;
            Motion.SupportCenter = TopPoint;
            Motion.LedgeCenter = TopPoint;
            Motion.LedgeNormal = Vector3.Normalize(new Vector3(Front.Normal.X, 0f, Front.Normal.Z));
            Motion.FenceHalfDepth = Depth * .5f;
            Motion.Landing = GroundFeet + Vector3.UnitY;
            Motion.Phase = ParkourPhase.Takeoff;
            float Clearance = TopPoint.Y + 2f;
            Motion.ArrayWaypoints[0] = new Vector3(Feet.X, Clearance, Feet.Z);
            Motion.ArrayWaypoints[1] = new Vector3(GroundFeet.X, Clearance, GroundFeet.Z);
            Motion.ArrayWaypoints[2] = Motion.Landing;
            Vector3 RailAcross = Vector3.Cross(Vector3.UnitY, -Motion.LedgeNormal);
            Motion.LeftHandVault = Vector3.Dot(Forward, RailAcross) < -.01f;
            if (!Motion.HasFenceSide(Physics, Owner))
            {
                Motion.LeftHandVault = !Motion.LeftHandVault;
                if (!Motion.HasFenceSide(Physics, Owner))
                {
                    return null;
                }
            }
        
            Vector3 Previous = Feet;
            foreach (Vector3 Point in Motion.ArrayWaypoints)
            {
                if (Physics.SweepParkour(Owner, Previous, Point - Previous).Hit)
                {
                    return null;
                }
        
                Previous = Point;
            }
        
            if (!Motion.HasLanding(Physics, Owner))
            {
                return null;
            }
        
            return Motion;
        }

        internal Vector3 FenceHandPoint()
        {
            Vector3 Across = Vector3.Cross(Vector3.UnitY, -LedgeNormal) * SupportHandSpacing;
            if (!LeftHandVault)
            {
                Across = -Across;
            }
        
            return SupportCenter + Across;
        }

        Vector3 FenceSwingOffset()
        {
            Vector3 Side = Vector3.Cross(Vector3.UnitY, Forward) * 18f;
            if (LeftHandVault)
            {
                Side = -Side;
            }
        
            return Side;
        }

        bool HasFenceSide(PhysicsManager Physics, PlayerCharacter Owner)
        {
            ParkourHit Rail = Physics.ProbeParkour(Owner, FenceHandPoint() + Vector3.UnitY * 3f, -Vector3.UnitY * 6f);
            if (!Rail.Hit || Rail.Overlap || Rail.Normal.Y < .7f || MathF.Abs(Rail.Fraction * 6f - 2f) > 1f)
            {
                return false;
            }
        
            Vector3 Side = FenceSwingOffset();
            return !Physics.SweepParkour(Owner, ArrayWaypoints[0], Side).Hit && !Physics.SweepParkour(Owner, ArrayWaypoints[0] + Side, ArrayWaypoints[1] - ArrayWaypoints[0]).Hit
                && !Physics.SweepParkour(Owner, ArrayWaypoints[1] + Side, -Side).Hit;
        }

        bool HasLanding(PhysicsManager Physics, PlayerCharacter Owner)
        {
            ParkourHit Support = Physics.SweepParkour(Owner, Landing + Vector3.UnitY * 2f, -Vector3.UnitY * 5f);
            return Support.Hit && !Support.Overlap && Support.Normal.Y >= 0.7f && Support.Fraction * 5f >= 1f;
        }

        bool HasCatchSupport(PhysicsManager Physics, PlayerCharacter Owner)
        {
            Vector3 Across = Vector3.Cross(Vector3.UnitY, Forward) * SupportHandSpacing;
            return HasLedgeTop(Physics, Owner, SupportCenter + Across) && HasLedgeTop(Physics, Owner, SupportCenter - Across) && HasLedgeTop(Physics, Owner, Landing - Vector3.UnitY);
        }

        static bool HasLedgeTop(PhysicsManager Physics, PlayerCharacter Owner, Vector3 Point)
        {
            ParkourHit Top = Physics.ProbeParkour(Owner, Point + Vector3.UnitY * 3f, -Vector3.UnitY * 6f);
            return Top.Hit && !Top.Overlap && Top.Normal.Y >= .7f && MathF.Abs(Top.Fraction * 6f - 2f) <= .8f;
        }

        internal Vector3 Tick(PhysicsManager Physics, PlayerCharacter Owner, float DeltaTime)
        {
            if (Owner.Movement.CurrentPose == Pose.Incapacitated)
            {
                Cancel("Character incapacitated");
                return Vector3.Zero;
            }
        
            if (!Owner.Movement.TraversalEquipment.Prepare(Owner, DeltaTime) && !WallCatch)
            {
                return Vector3.Zero;
            }
        
            if (FenceVault)
            {
                ParkourHit Rail = Physics.ProbeParkour(Owner, FenceHandPoint() + Vector3.UnitY * 3f, -Vector3.UnitY * 6f);
                if (!Rail.Hit || Rail.Overlap || Rail.Normal.Y < .7f || MathF.Abs(Rail.Fraction * 6f - 2f) > 1f)
                {
                    Cancel("Fence support is no longer available");
                    return Vector3.Zero;
                }
            }
        
            Elapsed += DeltaTime;
            if (Elapsed > 3f || !HasLanding(Physics, Owner))
            {
                Cancel("Landing is no longer available");
                return Vector3.Zero;
            }
        
            Vector3 Feet = Physics.GetParkourFeet(Owner);
            if (WallCatch && AnimationProgress < .5f && !HasCatchSupport(Physics, Owner))
            {
                Cancel("Ledge support was lost");
                return Vector3.Zero;
            }
            if (WallCatch && CatchSeconds < .28f)
            {
                CatchSeconds = MathF.Min(.28f, CatchSeconds + DeltaTime);
                AnimationProgress = .17f * Microsoft.Xna.Framework.MathHelper.SmoothStep(0f, 1f, CatchSeconds / .16f);
                // Rise into the grip, then let the body settle beneath the fixed hands.
                float RiseWeight = Microsoft.Xna.Framework.MathHelper.SmoothStep(0f, 1f, CatchSeconds / .10f);
                float SettleWeight = Microsoft.Xna.Framework.MathHelper.SmoothStep(0f, 1f, (CatchSeconds - .10f) / .18f);
                float Height = 1.2f * RiseWeight - 2.4f * SettleWeight;
                Vector3 Settle = Vector3.UnitY * (TakeoffStart.Y + Height - Feet.Y);
                if (Physics.SweepParkour(Owner, Feet, Settle).Hit)
                {
                    Cancel("Ledge catch was blocked");
                    return Vector3.Zero;
                }
                if (CatchSeconds >= .28f)
                {
                    TakeoffStart = Feet + Settle;
                }
                return Settle / DeltaTime;
            }
            Vector3 Offset = ArrayWaypoints[Waypoint] - Feet;
            float Distance = Offset.Length();
            float ArrivalDistance = 0.35f;
            if (Waypoint == 2)
            {
                ArrivalDistance = 0.01f;
            }
        
            if (Distance < ArrivalDistance)
            {
                Waypoint++;
                LastDistance = float.MaxValue;
                Stalled = 0;
                if (Waypoint == ArrayWaypoints.Length)
                {
                    Phase = ParkourPhase.Complete;
                    AnimationProgress = 1f;
                    return Vector3.Zero;
                }
        
                Phase = ParkourPhase.Crossing;
                if (Waypoint == 2)
                {
                    Phase = ParkourPhase.Landing;
                }
        
                Offset = ArrayWaypoints[Waypoint] - Feet;
                Distance = Offset.Length();
            }
        
            Vector3 PhaseStart = TakeoffStart;
            float AnimationStart = 0f;
            float AnimationEnd = 0.32f;
            if (WallCatch)
            {
                AnimationStart = .17f;
            }
            if (Waypoint > 0)
            {
                PhaseStart = ArrayWaypoints[Waypoint - 1];
                AnimationStart = 0.32f;
                AnimationEnd = 0.78f;
            }
        
            if (Waypoint == 2)
            {
                AnimationStart = 0.78f;
                AnimationEnd = 1f;
            }
        
            float PhaseLength = Vector3.Distance(PhaseStart, ArrayWaypoints[Waypoint]);
            float PhaseProgress = Math.Clamp(1f - Distance / Math.Max(PhaseLength, 0.0001f), 0f, 1f);
            AnimationProgress = Math.Max(AnimationProgress, AnimationStart + (AnimationEnd - AnimationStart) * PhaseProgress);
            if (Distance >= LastDistance - 0.01f)
            {
                Stalled += DeltaTime;
            }
            else
            {
                Stalled = 0;
            }
        
            LastDistance = Distance;
            if (Stalled > 0.2f)
            {
                Cancel("Movement was blocked");
                return Vector3.Zero;
            }
        
            // Load the support before accelerating through the push. Progress
            // remains distance-driven so a blocked body cannot play ahead.
            float Push = PhaseProgress * PhaseProgress * (3f - 2f * PhaseProgress);
            float Speed = 35f + 65f * Push;
            if (Phase == ParkourPhase.Crossing)
            {
                Speed = 110f - 25f * Push;
            }
        
            if (Phase == ParkourPhase.Landing)
            {
                Speed = 30f + 100f * PhaseProgress;
                if (RunningVault)
                {
                    // Give the lead foot time to take weight, compress and
                    // recover rather than accelerating through the contact.
                    Speed = PhaseLength / .40f;
                }
            }
        
            if (Kind == Traversal.LeapOver && !RunningVault)
            {
                Speed *= .65f;
            }
        
            if (Kind == Traversal.LedgeClimb)
            {
                // Each physics section owns the same fraction of the clip's
                // duration as its animation interval. Do not accelerate the
                // animation again while its poses already supply the push.
                Speed = PhaseLength / ((AnimationEnd - AnimationStart) * 2.4f);
                if (Phase == ParkourPhase.Takeoff)
                {
                    if (WallCatch)
                    {
                        Speed = PhaseLength / .60f;
                    }
                    // Give the pelvis time to reach for the ledge while the body rises.
                    float TakeoffBlend = Math.Clamp((AnimationProgress - .16f) / .07f, 0f, 1f);
                    float TakeoffEase = TakeoffBlend * TakeoffBlend * (3f - 2f * TakeoffBlend);
                    Speed *= .6f + .4f * TakeoffEase;
                }
            }
        
            if (FenceVault)
            {
                float Duration = .38f;
                if (Phase == ParkourPhase.Crossing)
                {
                    Duration = .65f;
                }
        
                if (Phase == ParkourPhase.Landing)
                {
                    Duration = .40f;
                }
        
                if (RunningVault && Phase != ParkourPhase.Landing)
                {
                    Duration *= .78f;
                }
        
                Speed = PhaseLength / Duration;
            }
        
            Vector3 Step = Offset * (Math.Min(Distance, Speed * DeltaTime) / Math.Max(Distance, 0.00001f));
            if (Physics.SweepParkour(Owner, Feet, Step).Hit)
            {
                Cancel("Movement was blocked");
                return Vector3.Zero;
            }
        
            if ((RunningVault || FenceVault) && Phase == ParkourPhase.Crossing)
            {
                Vector3 Side = Vector3.Cross(Vector3.UnitY, Forward) * 24f;
                if (FenceVault)
                {
                    Side = FenceSwingOffset();
                }
        
                if (Physics.SweepParkour(Owner, Feet, Side).Hit || Physics.SweepParkour(Owner, Feet + Side, Step).Hit)
                {
                    Cancel("Side vault space was blocked");
                    return Vector3.Zero;
                }
            }
        
            return Step / DeltaTime;
        }

        internal void Rebase(Vector3 Offset)
        {
            Landing += Offset;
            SupportCenter += Offset;
            LedgeCenter += Offset;
            TakeoffStart += Offset;
            for (int W = 0; W < ArrayWaypoints.Length; W++)
            {
                ArrayWaypoints[W] += Offset;
            }
        }

        public void Cancel(string Reason)
        {
            if (IsActive)
            {
                StopReason = Reason;
                Phase = ParkourPhase.Cancelled;
            }
        }
    }
}
