using ProjectEternity.Core.Graphics.Importing;
using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class WallRunMotion
    {
        public enum WallRuns { None, Along, Up }

        private const float StanceFraction = .54f;
        private const float LeftStepOffset = .5f;

        public WallRuns Run { get; private set; }
        public Vector3 Normal { get; private set; }
        public bool Active { get { return Run != WallRuns.None; } }
        WallRuns LastRun;
        Vector3 Along;
        Vector3 Surface;
        float Age;
        float Blend;
        float Phase;
        float LaunchSpeed;
        bool Available;
        bool EncounterRun;
        bool Kicked;
        bool LoadingKick;
        float LoadSeconds;
        bool PushLeft;
        internal bool TurningFromWall { get { return Kicked; } }
        internal bool ReachingForLedge { get { return Run == WallRuns.Up && !LoadingKick && Age >= .075f; } }
        float KickStartYaw;
        float KickTurn;
        float TurnDuration;
        float KickSeconds;
        ArmatureInstance Rig;
        int Track;
        float Duration;
        bool[] ArrayPosed;
        readonly List<Matrix4x4> ListAirPose;
        readonly FootContact Left;
        readonly FootContact Right;

        sealed class FootContact
        {
            public bool Planted;
            public bool HasAnchor;
            public Vector3 Anchor;
            public GroundContactMask Sole;
        }

        public WallRunMotion()
        {
            ListAirPose = new List<Matrix4x4>();
            Left = new FootContact();
            Right = new FootContact();
        }

        internal void Reset()
        {
            Run = WallRuns.None;
            Blend = 0f;
            Available = false;
            EncounterRun = false;
            Kicked = false;
            LoadingKick = false;
            Left.Planted = false;
            Right.Planted = false;
        }

        internal void BeginJump(float Speed)
        {
            Reset();
            LaunchSpeed = Speed;
            Available = true;
        }

        internal bool Advance(PlayerCharacter Owner, PhysicsManager Physics, DungeonFloor Floor, Vector3 Velocity, Vector3 Wish, bool Air, bool Jump, float Seconds, out Vector3 Driven)
        {
            Driven = Velocity;
            if (EncounterRun)
            {
                return false;
            }
            if (!Owner.Movement.Body.CanJump || !Owner.Movement.Body.CanWallRun || !JumpMotion.UsesGroundBody(Owner) || Owner.Combat.Incapacitated || Owner.Movement.Sneak.Active)
            {
                Reset();
                return false;
            }
            if (!Air)
            {
                if (Owner.Movement.Jumping.Phase == JumpPhases.Grounded || Owner.Movement.Jumping.Phase == JumpPhases.Landing)
                {
                    Reset();
                }
                return false;
            }
            if (Jump && LoadingKick)
            {
                return false;
            }
            float Speed = Wish.Length();
            float BaseSpeed = Owner.Movement.BaseMoveSpeed;
            if (Kicked && Seconds > 0f)
            {
                KickSeconds += Seconds;
                float Yaw = KickStartYaw + KickTurn * SeatMotion.Smooth(KickSeconds / TurnDuration);
                if (KickSeconds > TurnDuration && Velocity.X * Velocity.X + Velocity.Z * Velocity.Z > 4f)
                {
                    float Current = ThirdPersonRig.YawOf(Owner.RotationMatrix);
                    float ToTravel = Xna.MathHelper.WrapAngle(MathF.Atan2(Velocity.X, Velocity.Z) - Current);
                    Yaw = Current + ToTravel * (1f - MathF.Exp(-12f * Seconds));
                }
                else if (KickSeconds > TurnDuration)
                {
                    Yaw = ThirdPersonRig.YawOf(Owner.RotationMatrix);
                }
                Owner.RotationMatrix = Xna.Matrix.CreateRotationY(Yaw);
            }
            bool Running = Speed >= BaseSpeed * 1.35f;
            Vector3 Forward = new Vector3(Owner.RotationMatrix.M31, 0f, Owner.RotationMatrix.M33);
            if (Speed > .01f)
            {
                Forward = Wish / Speed;
            }
            if (!Active && (!Available || !Running && !Jump))
            {
                Release(Seconds);
                return false;
            }
            Vector3 Direction = Forward;
            if (Active)
            {
                Direction = -Normal;
            }
            else if (Kicked)
            {
                // Look across the gap even when the player keeps holding movement along the corridor.
                Direction = Normal;
            }
            Vector3 Point;
            Vector3 Face;
            bool Found = Contact(Owner, Physics, Floor, Direction, out Point, out Face);
            if (!Found && !Active)
            {
                Vector3 Across = new Vector3(Forward.Z, 0f, -Forward.X);
                Found = Contact(Owner, Physics, Floor, Across, out Point, out Face) || Contact(Owner, Physics, Floor, -Across, out Point, out Face);
            }
            if (!Found || Active && Vector3.Dot(Face, Normal) < .94f || Kicked && Vector3.Dot(Face, Normal) > -.65f)
            {
                Release(Seconds);
                return false;
            }
            float Inward = -Vector3.Dot(Forward, Face);
            if (Kicked && Jump && Inward < -.25f)
            {
                Forward = Direction;
                Inward = -Vector3.Dot(Forward, Face);
            }
            Vector3 Tangent = Forward + Face * Inward;
            if (!Active)
            {
                float TravelSpeed = MathF.Sqrt(Velocity.X * Velocity.X + Velocity.Z * Velocity.Z);
                float Flight = Owner.Movement.Jumping.FlightSeconds;
                if (Kicked)
                {
                    Flight = KickSeconds;
                }
                bool Late = Velocity.Y < -22f || Flight > .65f;
                if (Inward < -.25f || !Jump && (Late || MathF.Max(LaunchSpeed, TravelSpeed) < BaseSpeed * 1.2f))
                {
                    Release(Seconds);
                    return false;
                }
                Run = WallRuns.Along;
                if (Inward > .78f)
                {
                    Run = WallRuns.Up;
                }
                LastRun = Run;
                Along = Vector3.Zero;
                if (Run == WallRuns.Along)
                {
                    Along = Vector3.Normalize(Tangent);
                }
                Normal = Face;
                Available = false;
                Kicked = false;
                Age = 0f;
                Phase = 0f;
                Left.Planted = false;
                Right.Planted = false;
                Left.HasAnchor = false;
                Right.HasAnchor = false;
            }
            Surface = Point;
            if (Jump)
            {
                LoadingKick = true;
                LoadSeconds = 0f;
                PushLeft = (Phase + LeftStepOffset) % 1f < StanceFraction;
            }
            if (LoadingKick)
            {
                LoadSeconds += Seconds;
                Blend = MathF.Min(1f, Blend + Seconds / .05f);
                if (LoadSeconds < .085f)
                {
                    Vector3 Body = new Vector3(Owner.Position.X, Owner.Position.Z, Owner.Position.Y);
                    float Distance = Vector3.Dot(Body - Point, Normal);
                    Driven = Normal * Math.Clamp((PhysicsManager.CharacterRadius - Distance) * 18f, -30f, 8f);
                    Driven += Along * BaseSpeed * .35f;
                    Driven.Y = Math.Clamp(Velocity.Y, -10f, 12f);
                    return true;
                }
                LoadingKick = false;
                Driven = Normal * BaseSpeed * 1.9f + Along * BaseSpeed * 1.15f + Vector3.UnitY * CharacterMotion.JumpVelocity * .85f;
                KickStartYaw = ThirdPersonRig.YawOf(Owner.RotationMatrix);
                KickTurn = Xna.MathHelper.WrapAngle(MathF.Atan2(Driven.X, Driven.Z) - KickStartYaw);
                TurnDuration = .10f + .11f * MathF.Abs(KickTurn) / MathF.PI;
                Kicked = true;
                KickSeconds = 0f;
                Available = true;
                Run = WallRuns.None;
                return true;
            }
            float Limit = .82f;
            if (Run == WallRuns.Up)
            {
                Limit = .52f;
            }
            if (!Running || Age >= Limit || Inward < -.3f || Run == WallRuns.Along && Vector3.Dot(Along, Forward) < .45f)
            {
                Release(Seconds);
                return false;
            }
            float Pace = Owner.Movement.WallRunPace;
            Age += Seconds;
            Phase += Seconds * 2.25f * Pace;
            Blend = MathF.Min(1f, Blend + Seconds / .09f);
            Vector3 Feet = new Vector3(Owner.Position.X, Owner.Position.Z, Owner.Position.Y);
            float Gap = Vector3.Dot(Feet - Point, Normal);
            Driven = Normal * Math.Clamp((PhysicsManager.CharacterRadius + .3f - Gap) * 12f, -18f, 18f);
            if (Run == WallRuns.Up)
            {
                Driven.Y = BaseSpeed * Pace * (2.5f - 2.1f * Age / Limit);
            }
            else
            {
                Driven += Along * Math.Clamp(Speed, BaseSpeed * 1.4f, BaseSpeed * 2.5f) * Pace;
                Driven.Y = 18f - 29f * Age / Limit;
            }
            return true;
        }

        internal void BeginEncounterRun(Xna.Vector3 WallNormal, Xna.Vector3 WallPoint, Xna.Vector3 Direction)
        {
            Reset();
            EncounterRun = true;
            Normal = new Vector3(WallNormal.X, 0f, WallNormal.Y);
            Surface = new Vector3(WallPoint.X, WallPoint.Z, WallPoint.Y);
            Along = Vector3.Normalize(new Vector3(Direction.X, Direction.Z, Direction.Y));
            Run = WallRuns.Along;
            if (Direction.Z > MathF.Sqrt(Direction.X * Direction.X + Direction.Y * Direction.Y))
            {
                Run = WallRuns.Up;
            }
            LastRun = Run;
            Phase = 0f;
            Left.HasAnchor = false;
            Right.HasAnchor = false;
        }

        internal void AdvanceEncounterRun(float Seconds)
        {
            Phase += Seconds * 2.25f;
            Blend = MathF.Min(1f, Blend + Seconds / .09f);
        }

        void Release(float Seconds)
        {
            LoadingKick = false;
            Run = WallRuns.None;
            Blend = MathF.Max(0f, Blend - Seconds / .16f);
            if (Kicked)
            {
                float Extension = SeatMotion.Smooth(KickSeconds / .055f) * (1f - SeatMotion.Smooth((KickSeconds - .055f) / .12f));
                Blend = MathF.Max(Blend, Extension);
            }
            Phase += Seconds * 1.6f;
        }

        static bool Contact(PlayerCharacter Owner, PhysicsManager Physics, DungeonFloor Floor, Vector3 Direction, out Vector3 Point, out Vector3 Face)
        {
            Vector3 Feet = new Vector3(Owner.Position.X, Owner.Position.Z, Owner.Position.Y);
            Vector3 Chest = Feet + Vector3.UnitY * 15f;
            if (Floor != null)
            {
                if (!WallBraceMotion.GridContact(Floor, Chest, Direction, out Point, out Face))
                {
                    return false;
                }
                Vector3 Inside = Point + Face;
                float Bottom = DungeonRun.GroundAt(Floor, Inside.X, Inside.Z);
                return Chest.Y >= Bottom && Chest.Y <= Bottom + DungeonView.WallHeight;
            }
            Vector3 Start = Physics.GetParkourFeet(Owner) + Vector3.UnitY * 15f;
            Vector3 Sweep = Direction * (PhysicsManager.CharacterRadius + 5f);
            ParkourHit Hit = Physics.ProbeParkour(Owner, Start, Sweep);
            Face = Hit.Normal;
            Point = Chest + Sweep * Hit.Fraction - Face;
            if (!Hit.Hit || Hit.Overlap || MathF.Abs(Face.Y) > .15f)
            {
                return false;
            }
            Face = Vector3.Normalize(new Vector3(Face.X, 0f, Face.Z));
            return true;
        }

        internal void PoseBody(PlayerCharacter Owner)
        {
            if (Blend <= 0f || Owner.Animation.BodyModel == null)
            {
                return;
            }
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            if (Rig != Armature)
            {
                Rig = Armature;
                Left.HasAnchor = false;
                Right.HasAnchor = false;
                Left.Sole = null;
                Right.Sole = null;
                FootprintSoles Soles = GroundFootprints.GetSoles(Owner.Animation.BodyModel);
                if (Soles != null)
                {
                    Left.Sole = Soles.Left;
                    Right.Sole = Soles.Right;
                }
                ArrayPosed = new bool[ListNodes.Count];
                Track = new List<string>(Owner.Animation.BodyModel.AnimationNames).IndexOf("Locomotion Run");
                if (Track >= 0)
                {
                    Duration = Convert.ToSingle(Owner.Animation.BodyModel.AnimationDuration("Locomotion Run"));
                }
            }
            if (Track < 0)
            {
                return;
            }
            Matrix4x4 World = FootPlant.ToNumerics(Owner.Rendering.GetBodyWorld(Xna.Vector3.Zero));
            if (!Matrix4x4.Invert(World, out Matrix4x4 Inverse))
            {
                return;
            }

            ListAirPose.Clear();
            foreach (NodeInstance Bone in ListNodes)
            {
                ListAirPose.Add(Bone.LocalMatrix);
            }
            Armature.SampleMotionFrame(Track, Phase % 1f * Duration, false);
            Vector3 LocalFace = Vector3.Normalize(Vector3.TransformNormal(Normal, Inverse));
            int Hips = SeatMotion.Find(ListNodes, "Hips");
            if (Hips >= 0)
            {
                Matrix4x4 Pelvis = ListNodes[Hips].ModelMatrix;
                Vector3 Pivot = Pelvis.Translation;
                Pelvis *= Matrix4x4.CreateFromQuaternion(FootPlant.FromTo(Vector3.UnitY, Vector3.Normalize(Vector3.UnitY + LocalFace * .26f)));
                Pelvis.Translation = Pivot;
                Armature.SetModelMatrix(ListNodes[Hips].Name, Pelvis);
                Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
                ArrayPosed[Hips] = true;
                FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            }
            float Weight = SeatMotion.Smooth(Blend);
            for (int B = 0; B < ListNodes.Count; B++)
            {
                Armature.SetLocalMatrix(ListNodes[B].Name, SeatMotion.Blend(ListAirPose[B], ListNodes[B].LocalMatrix, Weight));
            }
            PoseFoot(Armature, ListNodes, "Left", Left, World, Inverse, LocalFace, LeftStepOffset);
            PoseFoot(Armature, ListNodes, "Right", Right, World, Inverse, LocalFace, 0f);
        }

        void PoseFoot(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, string Side, FootContact ContactFoot, Matrix4x4 World, Matrix4x4 Inverse, Vector3 LocalFace, float Offset)
        {
            int Foot = SeatMotion.Find(ListNodes, Side + "Foot");
            int Hip = SeatMotion.Find(ListNodes, Side + "UpLeg");
            int Knee = SeatMotion.Find(ListNodes, Side + "Leg");
            if (Foot < 0 || Hip < 0 || Knee < 0)
            {
                return;
            }
            Vector3 Joint = Vector3.Transform(ListNodes[Hip].ModelMatrix.Translation, World);
            Vector3 Middle = Vector3.Transform(ListNodes[Knee].ModelMatrix.Translation, World);
            Matrix4x4 Pose = ListNodes[Foot].ModelMatrix;
            Vector3 Ankle = Vector3.Transform(Pose.Translation, World);
            float Length = Vector3.Distance(Joint, Middle) + Vector3.Distance(Middle, Ankle);
            GroundContactMask Sole = ContactFoot.Sole;
            if (Sole == null)
            {
                return;
            }
            bool PushFoot = PushLeft == (Side == "Left");
            float Step = (Phase + Offset) % 1f;
            bool Stance = Step < StanceFraction;
            if (LoadingKick || Kicked)
            {
                Stance = PushFoot;
                if (!PushFoot)
                {
                    ContactFoot.Planted = false;
                    return;
                }
            }

            Vector3 Path = Along;
            if (LastRun == WallRuns.Up)
            {
                Path = Vector3.UnitY;
            }
            // A shoe's toe and sole axes come from its mesh in foot-bone space.
            if (!Matrix4x4.Decompose(Pose, out Vector3 Scale, out Quaternion Rotation, out _))
            {
                return;
            }
            Vector3 Up = Vector3.Normalize(Vector3.Transform(Sole.Up, Rotation));
            Quaternion Flat = Quaternion.Normalize(FootPlant.FromTo(Up, LocalFace) * Rotation);
            Vector3 Toe = Vector3.Transform(Sole.Forward, Flat);
            Toe = Vector3.Normalize(Toe - LocalFace * Vector3.Dot(Toe, LocalFace));
            Vector3 Aim = Vector3.Normalize(Vector3.TransformNormal(Path + Vector3.UnitY * .25f, Inverse));
            float Twist = MathF.Atan2(Vector3.Dot(LocalFace, Vector3.Cross(Toe, Aim)), Vector3.Dot(Toe, Aim));
            Quaternion Placed = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(LocalFace, Twist) * Flat);
            Vector3 SoleOffset = Vector3.TransformNormal(Vector3.Transform(Sole.Center * Scale, Placed), World);

            Vector3 Landing = Joint - Vector3.UnitY * Length * .45f + Path * Length * .36f;
            Landing -= Normal * Vector3.Dot(Landing - Surface, Normal);
            // Set the ankle within leg reach while preserving the sole's distance to the wall.
            Vector3 Center = Joint + SoleOffset;
            float Depth = Vector3.Dot(Center - Surface, Normal);
            Vector3 Projection = Center - Normal * Depth;
            float Reach = Length * .985f;
            float Radius = MathF.Sqrt(MathF.Max(0f, Reach * Reach - Depth * Depth));
            Vector3 Target = Landing;
            if (Stance && ContactFoot.Planted)
            {
                Target = ContactFoot.Anchor;
            }
            float Swing = Math.Clamp((Step - StanceFraction) / (1f - StanceFraction), 0f, 1f);
            if (!Stance && ContactFoot.HasAnchor)
            {
                Target = Vector3.Lerp(ContactFoot.Anchor, Landing, SeatMotion.Smooth(Swing));
            }
            Vector3 Across = Target - Projection;
            if (Across.LengthSquared() > Radius * Radius && Across.LengthSquared() > .000001f)
            {
                Target = Projection + Vector3.Normalize(Across) * Radius;
            }
            if (Stance)
            {
                if (!ContactFoot.Planted)
                {
                    ContactFoot.Anchor = Target;
                }
                ContactFoot.Planted = true;
                ContactFoot.HasAnchor = true;
            }
            else
            {
                Target += (Normal + Vector3.UnitY) * (Length * .18f * MathF.Sin(Swing * MathF.PI));
                ContactFoot.Planted = false;
            }
            float Weight = SeatMotion.Smooth(Blend);
            if (Kicked)
            {
                Weight = 1f - SeatMotion.Smooth(KickSeconds / .09f);
            }
            Vector3 Goal = Vector3.Lerp(Ankle, Target - SoleOffset, Weight);
            Quaternion FootRotation = Quaternion.Slerp(Rotation, Placed, Weight);
            SeatMotion.PlaceLimb(Armature, ListNodes, Side + "UpLeg", Side + "Leg", Side + "Foot", Vector3.Transform(Goal, Inverse), FootRotation, Vector3.UnitZ + LocalFace * .3f);
        }
    }
}
