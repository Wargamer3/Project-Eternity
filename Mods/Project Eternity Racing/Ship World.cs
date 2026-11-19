using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.CollisionDetection;
using BepuPhysics.Constraints;
using BepuPhysics.Trees;
using BepuUtilities;
using BepuUtilities.Memory;
using ProjectEternity.Core.Graphics;
using XnaQuaternion = Microsoft.Xna.Framework.Quaternion;
using XnaVector3 = Microsoft.Xna.Framework.Vector3;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One Bepu world for the race. Ships are dynamic boxes. Propulsors raycast and push at their own points.
    /// </summary>
    public class ShipWorld : IDisposable
    {
        public static readonly Vector3 Gravity = new Vector3(0f, -40f, 0f);

        const float Mass = 1f;
        const float Hull = 2f;
        const float RayLength = 6f;
        const float HoverStiffness = 80f;
        const float HoverDamping = 18f;
        const float DefaultClearance = 0.2f;

        static readonly XnaVector3[] DefaultPoints =
        {
            new XnaVector3(0.7f, -1f, 0.7f),
            new XnaVector3(-0.7f, -1f, 0.7f),
            new XnaVector3(0.7f, -1f, -0.7f),
            new XnaVector3(-0.7f, -1f, -0.7f),
        };

        readonly BufferPool Pool = new BufferPool();
        readonly Simulation Simulation;
        readonly Dictionary<Vehicule, BodyHandle> Bodies = new Dictionary<Vehicule, BodyHandle>();
        bool IsDisposed;

        public ShipWorld()
        {
            Simulation = Simulation.Create(Pool, new ShipNarrowphase(), new ShipGravity(Gravity), new SolveDescription(8, 1));
        }

        public void Add(Vehicule Ship)
        {
            if (Ship == null || Bodies.ContainsKey(Ship))
            {
                return;
            }

            Box HullShape = new Box(Hull, Hull, Hull);
            TypedIndex Shape = Simulation.Shapes.Add(HullShape);
            BodyHandle Handle = Simulation.Bodies.Add(BodyDescription.CreateDynamic(
                PoseOf(Ship),
                HullShape.ComputeInertia(Mass),
                new CollidableDescription(Shape, 0.05f, 4f, ContinuousDetection.Passive),
                -1f));
            Bodies.Add(Ship, Handle);
            Ship.World = this;
        }

        public void AddTrack(Object3D Box)
        {
            if (Box == null)
            {
                return;
            }

            AddStaticBox(Box.Position, Box.Direction, Box.Size * 2f);
        }

        public void AddStaticBox(XnaVector3 Center, XnaVector3 YawPitchRoll, XnaVector3 FullSize)
        {
            Box Shape = new Box(MathF.Max(FullSize.X, 0.05f), MathF.Max(FullSize.Y, 0.05f), MathF.Max(FullSize.Z, 0.05f));
            TypedIndex Index = Simulation.Shapes.Add(Shape);
            RigidPose Pose = new RigidPose(ToNumerics(Center), ToQuaternion(YawPitchRoll));
            Simulation.Statics.Add(new StaticDescription(Pose, Index));
        }

        public void SetLinearVelocity(Vehicule Ship, XnaVector3 Velocity)
        {
            BodyReference Body = BodyOf(Ship);
            BodyVelocity Current = Body.Velocity;
            Current.Linear = ToNumerics(Velocity);
            Body.Velocity = Current;
            Body.Awake = true;
        }

        public void Drive(Vehicule Ship, float dt)
        {
            if (dt <= 0f || Ship == null || !Bodies.ContainsKey(Ship))
            {
                return;
            }

            BodyReference Body = BodyOf(Ship);
            Body.Awake = true;
            if (Ship.PoseCommanded)
            {
                Body.Pose = PoseOf(Ship);
                Body.UpdateBounds();
                Ship.PoseCommanded = false;
            }

            ApplyHover(Ship, Body, dt);

            BodyVelocity Velocity = Body.Velocity;
            Vector3 Linear = Velocity.Linear;
            Vector3 Forward = ToNumerics(Ship.Forward);
            Vector3 Up = ToNumerics(Ship.Up);
            float ForwardSpeed = Vector3.Dot(Linear, Forward);

            if (Ship.Throttle > 0f)
            {
                float Cap = Ship.Boosting ? float.PositiveInfinity : Ship.MaxSpeed;
                if (ForwardSpeed < Cap)
                {
                    float Rate = Ship.Boosting ? Ship.BrakePower : Ship.Acceleration;
                    Linear += Forward * Rate * dt;
                }
            }
            else if (Ship.Throttle < 0f)
            {
                Vector3 Vertical = Up * Vector3.Dot(Linear, Up);
                Vector3 Horizontal = Linear - Vertical;
                float Speed = Horizontal.Length();
                if (Speed > 0.0001f)
                {
                    float Drop = MathF.Min(Speed, Ship.BrakePower * dt);
                    Linear -= Horizontal / Speed * Drop;
                }
            }

            Linear *= (float)Math.Pow(Ship.Friction, dt);
            XnaVector3 Gripped = Ship.ComputeSpeedAfterLateralFriction(ToXna(Linear));
            Linear = ToNumerics(Gripped);

            float Yaw = Vector3.Dot(Velocity.Angular, Up);
            float TargetYaw = MathF.Abs(Ship.Steer) > 0f
                ? Ship.Steer * Ship.RotationMaxSpeedPerSecond
                : Yaw * (float)Math.Pow(0.15, dt);
            Vector3 PitchRoll = (Velocity.Angular - Up * Yaw) * (float)Math.Pow(0.2, dt);
            Velocity.Linear = Linear;
            Velocity.Angular = Up * TargetYaw + PitchRoll;
            Body.Velocity = Velocity;
        }

        public void Step(float dt)
        {
            if (IsDisposed)
            {
                return;
            }

            if (dt > 1f / 20f)
            {
                dt = 1f / 20f;
            }

            if (dt > 0f)
            {
                Simulation.Timestep(dt);
            }

            foreach (KeyValuePair<Vehicule, BodyHandle> Pair in Bodies)
            {
                BodyReference Body = Simulation.Bodies[Pair.Value];
                RigidPose Pose = Body.Pose;
                Vehicule Ship = Pair.Key;
                Ship.Position = ToXna(Pose.Position);
                Ship.Direction = ToYawPitchRoll(Pose.Orientation);
                Ship.Speed = ToXna(Body.Velocity.Linear);
                Ship.SnapPropulsors();
            }
        }

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }

            Simulation.Dispose();
            Pool.Clear();
            Bodies.Clear();
            IsDisposed = true;
        }

        void ApplyHover(Vehicule Ship, BodyReference Body, float dt)
        {
            RigidPose Pose = Body.Pose;
            int Count = Ship.ArrayAntiGravPropulsor.Length > 0 ? Ship.ArrayAntiGravPropulsor.Length : DefaultPoints.Length;
            float Share = -Gravity.Y / Count;
            uint Ignore = Body.CollidableReference.Packed;
            for (int i = 0; i < Count; i++)
            {
                XnaVector3 Local = Point(Ship, i);
                float Clearance = ClearanceOf(Ship, i);
                Vector3 Offset = Vector3.Transform(ToNumerics(Local), Pose.Orientation);
                Vector3 Origin = Pose.Position + Offset;
                Vector3 Down = Vector3.Transform(-Vector3.UnitY, Pose.Orientation);
                HoverRay Ray = new HoverRay { Ignore = Ignore };
                Simulation.RayCast(Origin, Down, RayLength, ref Ray);
                if (!Ray.Hit)
                {
                    continue;
                }

                Vector3 Normal = Ray.Normal;
                if (Normal.LengthSquared() < 0.0001f)
                {
                    continue;
                }

                Normal = Vector3.Normalize(Normal);
                if (Vector3.Dot(Normal, Down) > 0f)
                {
                    Normal = -Normal;
                }

                Vector3 PointVelocity;
                Body.GetVelocityForOffset(Offset, out PointVelocity);
                float Closing = Vector3.Dot(PointVelocity, Normal);
                float Error = Clearance - Ray.Distance;
                float Accel = Share + Error * HoverStiffness - Closing * HoverDamping;
                Accel = Math.Clamp(Accel, -80f, 200f);
                Body.ApplyImpulse(Normal * Accel * dt, Offset);
            }
        }

        static XnaVector3 Point(Vehicule Ship, int Index)
        {
            if (Ship.ArrayAntiGravPropulsor.Length > 0)
            {
                return Ship.ArrayAntiGravPropulsor[Index].LocalOffset;
            }

            return DefaultPoints[Index];
        }

        static float ClearanceOf(Vehicule Ship, int Index)
        {
            if (Ship.ArrayAntiGravPropulsor.Length > 0)
            {
                return Ship.ArrayAntiGravPropulsor[Index].PreferredAltitude;
            }

            return DefaultClearance;
        }

        BodyReference BodyOf(Vehicule Ship)
        {
            return Simulation.Bodies[Bodies[Ship]];
        }

        static RigidPose PoseOf(Vehicule Ship)
        {
            return new RigidPose(ToNumerics(Ship.Position), ToQuaternion(Ship.Direction));
        }

        static System.Numerics.Quaternion ToQuaternion(XnaVector3 YawPitchRoll)
        {
            XnaQuaternion Rotation = XnaQuaternion.CreateFromYawPitchRoll(YawPitchRoll.X, YawPitchRoll.Y, YawPitchRoll.Z);
            return new System.Numerics.Quaternion(Rotation.X, Rotation.Y, Rotation.Z, Rotation.W);
        }

        static XnaVector3 ToYawPitchRoll(System.Numerics.Quaternion q)
        {
            float SinPitch = 2f * (q.W * q.X - q.Y * q.Z);
            SinPitch = Math.Clamp(SinPitch, -1f, 1f);
            float Pitch = MathF.Asin(SinPitch);
            float Yaw;
            float Roll;
            if (MathF.Abs(SinPitch) > 0.999f)
            {
                Yaw = 2f * MathF.Atan2(q.Y, q.W);
                Roll = 0f;
            }
            else
            {
                Yaw = MathF.Atan2(2f * (q.W * q.Y + q.X * q.Z), 1f - 2f * (q.X * q.X + q.Y * q.Y));
                Roll = MathF.Atan2(2f * (q.W * q.Z + q.X * q.Y), 1f - 2f * (q.X * q.X + q.Z * q.Z));
            }

            return new XnaVector3(Yaw, Pitch, Roll);
        }

        static Vector3 ToNumerics(XnaVector3 Value)
        {
            return new Vector3(Value.X, Value.Y, Value.Z);
        }

        static XnaVector3 ToXna(Vector3 Value)
        {
            return new XnaVector3(Value.X, Value.Y, Value.Z);
        }

        struct HoverRay : IRayHitHandler
        {
            public uint Ignore;
            public bool Hit;
            public float Distance;
            public Vector3 Normal;

            public bool AllowTest(CollidableReference Collidable)
            {
                return Collidable.Packed != Ignore && Collidable.Mobility == CollidableMobility.Static;
            }

            public bool AllowTest(CollidableReference Collidable, int ChildIndex)
            {
                return true;
            }

            public void OnRayHit(in RayData Ray, ref float MaximumT, float T, in Vector3 Normal, CollidableReference Collidable, int ChildIndex)
            {
                if (T >= MaximumT)
                {
                    return;
                }

                MaximumT = T;
                Hit = true;
                Distance = T;
                this.Normal = Normal;
            }
        }

        struct ShipNarrowphase : INarrowPhaseCallbacks
        {
            public void Initialize(Simulation Simulation)
            {
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool AllowContactGeneration(int WorkerIndex, CollidableReference A, CollidableReference B, ref float SpeculativeMargin)
            {
                return A.Mobility == CollidableMobility.Dynamic || B.Mobility == CollidableMobility.Dynamic;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool AllowContactGeneration(int WorkerIndex, CollidablePair Pair, int ChildIndexA, int ChildIndexB)
            {
                return true;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public unsafe bool ConfigureContactManifold<TManifold>(int WorkerIndex, CollidablePair Pair, ref TManifold Manifold, out PairMaterialProperties Material) where TManifold : unmanaged, IContactManifold<TManifold>
            {
                Material = new PairMaterialProperties { FrictionCoefficient = 0.05f, MaximumRecoveryVelocity = 30f, SpringSettings = new SpringSettings(60f, 1.5f) };
                return true;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool ConfigureContactManifold(int WorkerIndex, CollidablePair Pair, int ChildIndexA, int ChildIndexB, ref ConvexContactManifold Manifold)
            {
                return true;
            }

            public void Dispose()
            {
            }
        }

        struct ShipGravity : IPoseIntegratorCallbacks
        {
            public Vector3 Gravity;
            Vector3Wide GravityDt;

            public ShipGravity(Vector3 Gravity)
            {
                this.Gravity = Gravity;
                GravityDt = default;
            }

            public void Initialize(Simulation Simulation)
            {
            }

            public readonly AngularIntegrationMode AngularIntegrationMode => AngularIntegrationMode.Nonconserving;

            public readonly bool AllowSubstepsForUnconstrainedBodies => false;

            public readonly bool IntegrateVelocityForKinematics => false;

            public void PrepareForIntegration(float Dt)
            {
                GravityDt = Vector3Wide.Broadcast(Gravity * Dt);
            }

            public void IntegrateVelocity(Vector<int> BodyIndices, Vector3Wide Position, QuaternionWide Orientation, BodyInertiaWide LocalInertia, Vector<int> IntegrationMask, int WorkerIndex, Vector<float> Dt, ref BodyVelocityWide Velocity)
            {
                Velocity.Linear += GravityDt;
            }
        }
    }
}
