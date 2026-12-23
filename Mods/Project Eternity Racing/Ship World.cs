using System;
using System.Collections.Generic;
using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuUtilities;
using BepuUtilities.Memory;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scenery;
using XnaQuaternion = Microsoft.Xna.Framework.Quaternion;
using XnaVector3 = Microsoft.Xna.Framework.Vector3;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One Bepu world for the race. Ships are dynamic bodies driven by their ShipSimulation, the track is static: the map's boxes and the scenery's shapes.
    /// After each step, the part of a ship's velocity change that neither its forces nor gravity explain came from contacts; it is the ship's impact.
    /// A ship being reset has no impact. The contacts of the step then start the ships' collision effects, with the scenery material or the ship they hit.
    /// </summary>
    public class ShipWorld : IDisposable
    {
        /// <summary>
        /// Gravity along the simulation's up axis, in simulation units.
        /// </summary>
        public const float GravityZ = -1920f;

        private const float MaximumStep = 0.04f;
        /// <summary>
        /// Contact friction of a wreck and of the map's boxes, which have the engine's default physical material in the original.
        /// </summary>
        private const float WreckFriction = 0.7f;
        private const float TrackBoxFriction = 0.7f;

        private readonly BufferPool Pool;
        private readonly Simulation PhysicsSimulation;
        private readonly List<Vehicule> ListVehicule;
        private readonly AIConstants AI;
        private readonly Vector3 WorldGravity;
        private readonly List<Vector3> ListVelocityBeforeStep;
        /// <summary>
        /// Each ship's impact in the last step, in simulation units, in the order of the ships.
        /// </summary>
        private readonly List<float> ListImpactImpulse;
        private readonly CollidableProperty<float> DicFrictionByCollidable;
        private readonly ShipContactLog ContactLog;
        /// <summary>
        /// The body that collides with nothing, the time attack's ghost.
        /// </summary>
        public readonly ShipIgnoredBody IgnoredBody;
        private readonly Dictionary<StaticHandle, SceneryPhysicalMaterial> DicPhysicalMaterialByStatic;
        private readonly List<StaticHandle> ListSceneryStatic;
        private readonly List<TypedIndex> ListSceneryShape;
        private readonly List<StaticHandle> ListTrackBoxStatic;
        private readonly List<TypedIndex> ListTrackBoxShape;
        /// <summary>
        /// The convex shape of each volume piece tested so far, built at its first test and kept until the scenery or the track objects change,
        /// and the center Bepu moved the shape's points around, in world units.
        /// </summary>
        private readonly Dictionary<TriggerHull, ConvexHull> DicConvexHullByTriggerHull;
        private readonly Dictionary<TriggerHull, Vector3> DicHullCenterByTriggerHull;
        /// <summary>
        /// How many of the scenery's statics and shapes are its own; those after them are the track objects', which a new track replaces.
        /// </summary>
        private int OwnSceneryStaticCount = 0;
        private int OwnSceneryShapeCount = 0;
        /// <summary>
        /// Where the local players' views are, in simulation units, set before each step: the ships' collision effects and the water's splashes
        /// only start near one of them.
        /// </summary>
        public readonly List<Vector3> ListViewLocation;
        /// <summary>
        /// The world's time dilation, set before each step: a step's real time is its seconds divided by it.
        /// </summary>
        public float WorldTimeDilation = 1f;

        public ShipWorld()
        {
            Pool = new BufferPool();
            ListVehicule = new List<Vehicule>();
            ListViewLocation = new List<Vector3>();
            AI = new AIConstants();
            ListVelocityBeforeStep = new List<Vector3>();
            ListImpactImpulse = new List<float>();
            DicFrictionByCollidable = new CollidableProperty<float>(Pool);
            ContactLog = new ShipContactLog();
            IgnoredBody = new ShipIgnoredBody();
            DicPhysicalMaterialByStatic = new Dictionary<StaticHandle, SceneryPhysicalMaterial>();
            ListSceneryStatic = new List<StaticHandle>();
            ListSceneryShape = new List<TypedIndex>();
            ListTrackBoxStatic = new List<StaticHandle>();
            ListTrackBoxShape = new List<TypedIndex>();
            DicConvexHullByTriggerHull = new Dictionary<TriggerHull, ConvexHull>();
            DicHullCenterByTriggerHull = new Dictionary<TriggerHull, Vector3>();

            WorldGravity = ShipSimulationSpace.ToWorldUnits(new Vector3(0f, 0f, GravityZ));
            PhysicsSimulation = Simulation.Create(Pool, new ShipNarrowPhaseCallbacks(DicFrictionByCollidable, ContactLog, IgnoredBody), new ShipPoseIntegratorCallbacks(WorldGravity), new SolveDescription(8, 1));
        }

        public void Add(Vehicule Ship, RacingVehicle Vehicle, RacingCraft Craft)
        {
            Ship.Simulation = new ShipSimulation(this, GetPose(Ship), Vehicle, Craft);
            Ship.BasePrediction = new ShipBasePrediction(Ship.Simulation, AI);
            ListVehicule.Add(Ship);
        }

        /// <summary>
        /// The hull box is the single child of a compound so it can sit off the body's center of mass.
        /// </summary>
        public BodyHandle AddShipBody(RigidPose StartPose, PhysicsConstants ShipPhysics, Vector3 WorldHullSize, Vector3 WorldHullCenter)
        {
            TypedIndex BoxShapeIndex = PhysicsSimulation.Shapes.Add(new Box(WorldHullSize.X, WorldHullSize.Y, WorldHullSize.Z));
            Buffer<CompoundChild> ArrayHullChild;
            Pool.Take(1, out ArrayHullChild);
            ArrayHullChild[0].LocalPose = new RigidPose(WorldHullCenter);
            ArrayHullChild[0].ShapeIndex = BoxShapeIndex;
            TypedIndex HullShapeIndex = PhysicsSimulation.Shapes.Add(new Compound(ArrayHullChild));
            CollidableDescription HullCollidable = new CollidableDescription(HullShapeIndex, 0.05f, 4f, ContinuousDetection.Passive);

            BodyHandle ShipBody = PhysicsSimulation.Bodies.Add(BodyDescription.CreateDynamic(StartPose, GetBodyInertia(ShipPhysics), HullCollidable, -1f));
            DicFrictionByCollidable.Allocate(ShipBody) = ShipPhysics.HullFriction;

            return ShipBody;
        }

        /// <summary>
        /// A loose box with the given mass, centered on the pose and leaving at the velocity. The size is the box's full size on the pose's axes, in world units.
        /// </summary>
        public BodyHandle AddWreckBody(RigidPose WreckPose, Vector3 WorldSize, float Mass, Vector3 LinearVelocity)
        {
            Box WreckShape = new Box(WorldSize.X, WorldSize.Y, WorldSize.Z);
            TypedIndex WreckShapeIndex = PhysicsSimulation.Shapes.Add(WreckShape);
            CollidableDescription WreckCollidable = new CollidableDescription(WreckShapeIndex, 0.05f, 4f, ContinuousDetection.Passive);
            BodyDescription WreckDescription = BodyDescription.CreateDynamic(WreckPose, new BodyVelocity(LinearVelocity), WreckShape.ComputeInertia(Mass), WreckCollidable, -1f);

            BodyHandle WreckBody = PhysicsSimulation.Bodies.Add(WreckDescription);
            DicFrictionByCollidable.Allocate(WreckBody) = WreckFriction;

            return WreckBody;
        }

        public void AddTrack(Object3D Box)
        {
            AddStaticBox(Box.Position, Box.Direction, Box.Size * 2f);
        }

        public void AddStaticBox(XnaVector3 Center, XnaVector3 YawPitchRoll, XnaVector3 FullSize)
        {
            Box Shape = new Box(MathF.Max(FullSize.X, 0.05f), MathF.Max(FullSize.Y, 0.05f), MathF.Max(FullSize.Z, 0.05f));
            TypedIndex ShapeIndex = PhysicsSimulation.Shapes.Add(Shape);
            RigidPose Pose = new RigidPose(ToNumerics(Center), ToQuaternion(YawPitchRoll));
            StaticHandle TrackBox = PhysicsSimulation.Statics.Add(new StaticDescription(Pose, ShapeIndex));
            DicFrictionByCollidable.Allocate(TrackBox) = TrackBoxFriction;
            ListTrackBoxStatic.Add(TrackBox);
            ListTrackBoxShape.Add(ShapeIndex);
        }

        /// <summary>
        /// Takes the map's boxes out of the world, before the editor places them again.
        /// </summary>
        public void RemoveTrackBoxes()
        {
            foreach (StaticHandle TrackBox in ListTrackBoxStatic)
            {
                PhysicsSimulation.Statics.Remove(TrackBox);
            }

            foreach (TypedIndex TrackBoxShape in ListTrackBoxShape)
            {
                PhysicsSimulation.Shapes.RecursivelyRemoveAndDispose(TrackBoxShape, Pool);
            }

            ListTrackBoxStatic.Clear();
            ListTrackBoxShape.Clear();
        }

        /// <summary>
        /// A box of the scenery, centered on the pose. The size is the box's full size on the pose's axes, in world units.
        /// </summary>
        public void AddSceneryBox(RigidPose WorldPose, Vector3 WorldSize, SceneryPhysicalMaterial PhysicalMaterial)
        {
            AddSceneryStatic(PhysicsSimulation.Shapes.Add(new Box(WorldSize.X, WorldSize.Y, WorldSize.Z)), WorldPose, PhysicalMaterial);
        }

        public void AddScenerySphere(Vector3 WorldCenter, float WorldRadius, SceneryPhysicalMaterial PhysicalMaterial)
        {
            AddSceneryStatic(PhysicsSimulation.Shapes.Add(new Sphere(WorldRadius)), new RigidPose(WorldCenter), PhysicalMaterial);
        }

        /// <summary>
        /// A capsule of the scenery along the pose's Y axis, the length running between the centres of its half spheres, in world units.
        /// </summary>
        public void AddSceneryCapsule(RigidPose WorldPose, float WorldRadius, float WorldLength, SceneryPhysicalMaterial PhysicalMaterial)
        {
            AddSceneryStatic(PhysicsSimulation.Shapes.Add(new Capsule(WorldRadius, WorldLength)), WorldPose, PhysicalMaterial);
        }

        /// <summary>
        /// The convex hull of points of the scenery, in world units.
        /// </summary>
        public void AddSceneryHull(List<Vector3> ListWorldPoint, SceneryPhysicalMaterial PhysicalMaterial)
        {
            Vector3 HullCenter;
            ConvexHull Hull = CreateConvexHull(ListWorldPoint, out HullCenter);
            AddSceneryStatic(PhysicsSimulation.Shapes.Add(Hull), new RigidPose(HullCenter), PhysicalMaterial);
        }

        /// <summary>
        /// Triangles of the scenery in world units, solid on the side opposite their corners' AB x AC, as Bepu's meshes are.
        /// </summary>
        public void AddSceneryMesh(List<Triangle> ListWorldTriangle, SceneryPhysicalMaterial PhysicalMaterial)
        {
            Buffer<Triangle> ArrayTriangle;
            Pool.Take(ListWorldTriangle.Count, out ArrayTriangle);
            for (int T = 0; T < ListWorldTriangle.Count; T++)
            {
                ArrayTriangle[T] = ListWorldTriangle[T];
            }

            AddSceneryStatic(PhysicsSimulation.Shapes.Add(new Mesh(ArrayTriangle, Vector3.One, Pool)), new RigidPose(Vector3.Zero), PhysicalMaterial);
        }

        /// <summary>
        /// Makes the scenery's shapes added so far its own: the shapes added after them belong to the track objects until RemoveTrackObjects.
        /// </summary>
        public void StartTrackObjectShapes()
        {
            OwnSceneryStaticCount = ListSceneryStatic.Count;
            OwnSceneryShapeCount = ListSceneryShape.Count;
        }

        /// <summary>
        /// Takes the track objects' shapes out of the world, before another track's objects are placed.
        /// </summary>
        public void RemoveTrackObjects()
        {
            for (int S = OwnSceneryStaticCount; S < ListSceneryStatic.Count; ++S)
            {
                PhysicsSimulation.Statics.Remove(ListSceneryStatic[S]);
                DicPhysicalMaterialByStatic.Remove(ListSceneryStatic[S]);
            }

            for (int S = OwnSceneryShapeCount; S < ListSceneryShape.Count; ++S)
            {
                PhysicsSimulation.Shapes.RecursivelyRemoveAndDispose(ListSceneryShape[S], Pool);
            }

            ListSceneryStatic.RemoveRange(OwnSceneryStaticCount, ListSceneryStatic.Count - OwnSceneryStaticCount);
            ListSceneryShape.RemoveRange(OwnSceneryShapeCount, ListSceneryShape.Count - OwnSceneryShapeCount);
            RemoveTriggerHullShapes();
        }

        /// <summary>
        /// Takes the scenery's shapes out of the world, with its track objects', before another scenery is placed.
        /// </summary>
        public void RemoveScenery()
        {
            foreach (StaticHandle SceneryStatic in ListSceneryStatic)
            {
                PhysicsSimulation.Statics.Remove(SceneryStatic);
                DicPhysicalMaterialByStatic.Remove(SceneryStatic);
            }

            foreach (TypedIndex SceneryShape in ListSceneryShape)
            {
                PhysicsSimulation.Shapes.RecursivelyRemoveAndDispose(SceneryShape, Pool);
            }

            ListSceneryStatic.Clear();
            ListSceneryShape.Clear();
            OwnSceneryStaticCount = 0;
            OwnSceneryShapeCount = 0;
            RemoveTriggerHullShapes();
        }

        /// <summary>
        /// Lets go of the volume pieces' shapes, built again at their next test.
        /// </summary>
        private void RemoveTriggerHullShapes()
        {
            foreach (ConvexHull TriggerHullShape in DicConvexHullByTriggerHull.Values)
            {
                TriggerHullShape.Dispose(Pool);
            }

            DicConvexHullByTriggerHull.Clear();
            DicHullCenterByTriggerHull.Clear();
        }

        /// <summary>
        /// Distance in simulation units from the location to the closest local player's view.
        /// </summary>
        public float GetDistanceToNearestView(Vector3 Location)
        {
            float NearestDistance = float.MaxValue;
            foreach (Vector3 ViewLocation in ListViewLocation)
            {
                NearestDistance = MathF.Min(NearestDistance, Vector3.Distance(Location, ViewLocation));
            }

            return NearestDistance;
        }

        public BodyReference GetBody(BodyHandle Handle)
        {
            return PhysicsSimulation.Bodies[Handle];
        }

        /// <summary>
        /// Each physical material of the scenery's colliders, once.
        /// </summary>
        public List<SceneryPhysicalMaterial> GetListSceneryMaterial()
        {
            List<SceneryPhysicalMaterial> ListSceneryMaterial = new List<SceneryPhysicalMaterial>();
            foreach (SceneryPhysicalMaterial StaticMaterial in DicPhysicalMaterialByStatic.Values)
            {
                if (!ListSceneryMaterial.Contains(StaticMaterial))
                {
                    ListSceneryMaterial.Add(StaticMaterial);
                }
            }

            return ListSceneryMaterial;
        }

        /// <summary>
        /// Casts against the track only. Direction must be normalized; distances are in world units.
        /// </summary>
        public bool CastGroundRay(Vector3 Origin, Vector3 Direction, float MaximumDistance, out Vector3 HitPosition)
        {
            GroundRayHitHandler RayHit = new GroundRayHitHandler();
            PhysicsSimulation.RayCast(Origin, Direction, MaximumDistance, ref RayHit);
            HitPosition = Origin + Direction * RayHit.Distance;

            return RayHit.HasHit;
        }

        /// <summary>
        /// Casts against the track only, as CastGroundRay does, and gives the physical material of the static it hits, null when it has none.
        /// </summary>
        public bool CastGroundRay(Vector3 Origin, Vector3 Direction, float MaximumDistance, out Vector3 HitPosition, out SceneryPhysicalMaterial HitMaterial)
        {
            GroundRayHitHandler RayHit = new GroundRayHitHandler();
            PhysicsSimulation.RayCast(Origin, Direction, MaximumDistance, ref RayHit);
            HitPosition = Origin + Direction * RayHit.Distance;
            HitMaterial = null;
            if (RayHit.HasHit)
            {
                DicPhysicalMaterialByStatic.TryGetValue(RayHit.HitCollidable.StaticHandle, out HitMaterial);
            }

            return RayHit.HasHit;
        }

        /// <summary>
        /// Casts against the scenery and the map's boxes, through what the track objects block the ships with. Direction must be normalized; distances are in world units.
        /// </summary>
        public bool CastMapGroundRay(Vector3 Origin, Vector3 Direction, float MaximumDistance, out Vector3 HitPosition)
        {
            List<StaticHandle> ListTrackObjectStatic = ListSceneryStatic.GetRange(OwnSceneryStaticCount, ListSceneryStatic.Count - OwnSceneryStaticCount);
            MapGroundRayHitHandler RayHit = new MapGroundRayHitHandler(ListTrackObjectStatic);
            PhysicsSimulation.RayCast(Origin, Direction, MaximumDistance, ref RayHit);
            HitPosition = Origin + Direction * RayHit.Distance;

            return RayHit.HasHit;
        }

        /// <summary>
        /// A convex hull for sweeps, from points around a shape's origin in world units. Bepu centers the hull on its points' center, given back as HullCenter.
        /// The hull lives in the world's pool, which is cleared with the world.
        /// </summary>
        public ConvexHull CreateConvexHull(List<Vector3> ListPoint, out Vector3 HullCenter)
        {
            Vector3[] ArrayPoint = ListPoint.ToArray();

            return new ConvexHull(ArrayPoint, Pool, out HullCenter);
        }

        /// <summary>
        /// Sweeps the hull from the pose at the velocity for the duration in seconds, against what the hit handler allows. Velocities are in world units.
        /// </summary>
        public void SweepConvexHull(ConvexHull Shape, RigidPose StartPose, BodyVelocity Velocity, float Duration, ref ProjectileSweepHitHandler SweepHit)
        {
            PhysicsSimulation.Sweep(Shape, StartPose, Velocity, Duration, Pool, ref SweepHit);
        }

        /// <summary>
        /// Sweeps the sphere from the pose at the velocity for the duration in seconds, against what the hit handler allows. Velocities are in world units.
        /// </summary>
        public void SweepSphere(Sphere Shape, RigidPose StartPose, BodyVelocity Velocity, float Duration, ref ProjectileSweepHitHandler SweepHit)
        {
            PhysicsSimulation.Sweep(Shape, StartPose, Velocity, Duration, Pool, ref SweepHit);
        }

        /// <summary>
        /// Moves the ship to the pose and holds it there, kinematic and still, until RestoreShipDynamics.
        /// </summary>
        public void TeleportShip(Vehicule Ship, RigidPose WorldPose)
        {
            BodyReference ShipBody = GetBody(Ship.Simulation.Body);
            ShipBody.BecomeKinematic();
            ShipBody.Pose = WorldPose;
            ShipBody.Velocity = new BodyVelocity();
            ShipBody.UpdateBounds();
            ShipBody.Awake = true;
        }

        /// <summary>
        /// Gives a teleported ship its mass back. It starts still.
        /// </summary>
        public void RestoreShipDynamics(Vehicule Ship)
        {
            BodyReference ShipBody = GetBody(Ship.Simulation.Body);
            ShipBody.SetLocalInertia(GetBodyInertia(Ship.Simulation.Physics));
            ShipBody.Velocity = new BodyVelocity();
            ShipBody.Awake = true;
        }

        /// <summary>
        /// Whether a box at the pose overlaps the track or a ship other than the excluded one. The size is the box's full size on the pose's axes, in world units.
        /// </summary>
        public bool IsBoxBlocked(RigidPose WorldPose, Vector3 WorldSize, BodyHandle ExcludedBody)
        {
            BoxOverlapHitHandler Overlap = new BoxOverlapHitHandler(ExcludedBody);
            PhysicsSimulation.Sweep(new Box(WorldSize.X, WorldSize.Y, WorldSize.Z), WorldPose, new BodyVelocity(), 1f, Pool, ref Overlap);

            return Overlap.IsBlocked;
        }

        /// <summary>
        /// Whether a box at the pose overlaps the target body. The size is the box's full size on the pose's axes, in world units.
        /// </summary>
        public bool IsBoxOverlappingBody(RigidPose WorldPose, Vector3 WorldSize, BodyHandle TargetBody)
        {
            BodyOverlapHitHandler Overlap = new BodyOverlapHitHandler(TargetBody);
            PhysicsSimulation.Sweep(new Box(WorldSize.X, WorldSize.Y, WorldSize.Z), WorldPose, new BodyVelocity(), 1f, Pool, ref Overlap);

            return Overlap.IsOverlapping;
        }

        /// <summary>
        /// Whether the box of a track object, the unit cube scaled, rotated and moved like a collision box, overlaps the target body.
        /// </summary>
        public bool IsObjectBoxOverlappingBody(Object3D Box, BodyHandle TargetBody)
        {
            RigidPose BoxPose = new RigidPose(ToNumerics(Box.Position), ToQuaternion(Box.Direction));

            return IsBoxOverlappingBody(BoxPose, ToNumerics(Box.Size * 2f), TargetBody);
        }

        public bool IsTriggerBoxOverlappingBody(TriggerBox Box, BodyHandle TargetBody)
        {
            RigidPose BoxPose = new RigidPose(ToNumerics(Box.Center), new Quaternion(Box.Orientation.X, Box.Orientation.Y, Box.Orientation.Z, Box.Orientation.W));

            return IsBoxOverlappingBody(BoxPose, ToNumerics(Box.HalfSize * 2f), TargetBody);
        }

        /// <summary>
        /// Whether the convex piece overlaps the target body. Only a body within the piece's bounds is tested against its shape, built at the piece's first test.
        /// </summary>
        public bool IsTriggerHullOverlappingBody(TriggerHull Hull, BodyHandle TargetBody)
        {
            BoundingBox BodyBounds = GetBody(TargetBody).BoundingBox;
            if (BodyBounds.Max.X < Hull.Bounds.Min.X || BodyBounds.Min.X > Hull.Bounds.Max.X || BodyBounds.Max.Y < Hull.Bounds.Min.Y || BodyBounds.Min.Y > Hull.Bounds.Max.Y
                || BodyBounds.Max.Z < Hull.Bounds.Min.Z || BodyBounds.Min.Z > Hull.Bounds.Max.Z)
            {
                return false;
            }

            if (!DicConvexHullByTriggerHull.ContainsKey(Hull))
            {
                AddTriggerHullShape(Hull);
            }

            BodyOverlapHitHandler Overlap = new BodyOverlapHitHandler(TargetBody);
            PhysicsSimulation.Sweep(DicConvexHullByTriggerHull[Hull], new RigidPose(DicHullCenterByTriggerHull[Hull]), new BodyVelocity(), 1f, Pool, ref Overlap);

            return Overlap.IsOverlapping;
        }

        private void AddTriggerHullShape(TriggerHull Hull)
        {
            List<Vector3> ListPoint = new List<Vector3>();
            foreach (XnaVector3 WorldPoint in Hull.ListWorldPoint)
            {
                ListPoint.Add(ToNumerics(WorldPoint));
            }

            Vector3 HullCenter;
            DicConvexHullByTriggerHull.Add(Hull, CreateConvexHull(ListPoint, out HullCenter));
            DicHullCenterByTriggerHull.Add(Hull, HullCenter);
        }

        public void Step(float DeltaTime)
        {
            if (DeltaTime > MaximumStep)
            {
                DeltaTime = MaximumStep;
            }

            if (DeltaTime <= 0f)
            {
                return;
            }

            foreach (Vehicule SimulatedVehicule in ListVehicule)
            {
                SimulatedVehicule.Simulation.Tick(DeltaTime, DeltaTime / WorldTimeDilation);
                SimulatedVehicule.BasePrediction.Update();
            }

            ListVelocityBeforeStep.Clear();
            foreach (Vehicule SimulatedVehicule in ListVehicule)
            {
                ListVelocityBeforeStep.Add(GetBody(SimulatedVehicule.Simulation.Body).Velocity.Linear);
            }

            ContactLog.Clear();
            PhysicsSimulation.Timestep(DeltaTime);

            ListImpactImpulse.Clear();
            for (int V = 0; V < ListVehicule.Count; ++V)
            {
                Vehicule SimulatedVehicule = ListVehicule[V];
                ListImpactImpulse.Add(0f);
                if (SimulatedVehicule.Simulation.IsBeingReset)
                {
                    continue;
                }

                BodyReference ShipBody = GetBody(SimulatedVehicule.Simulation.Body);
                Vector3 ContactVelocityChange = ShipBody.Velocity.Linear - ListVelocityBeforeStep[V] - WorldGravity * DeltaTime;
                ListImpactImpulse[V] = SimulatedVehicule.Simulation.Physics.Mass * ShipSimulationSpace.ToSimulationUnits(ContactVelocityChange).Length();
                SimulatedVehicule.Simulation.OnImpact(ListImpactImpulse[V]);
            }

            StartCollisionEffects(DeltaTime);

            foreach (Vehicule SimulatedVehicule in ListVehicule)
            {
                BodyReference ShipBody = GetBody(SimulatedVehicule.Simulation.Body);
                SimulatedVehicule.Position = ToXna(ShipBody.Pose.Position);
                SimulatedVehicule.Direction = GetYawPitchRoll(ShipBody.Pose.Orientation);
                SimulatedVehicule.Speed = ToXna(ShipBody.Velocity.Linear);
            }
        }

        public void Dispose()
        {
            PhysicsSimulation.Dispose();
            Pool.Clear();
            ListVehicule.Clear();
        }

        private void AddSceneryStatic(TypedIndex ShapeIndex, RigidPose WorldPose, SceneryPhysicalMaterial PhysicalMaterial)
        {
            StaticHandle SceneryStatic = PhysicsSimulation.Statics.Add(new StaticDescription(WorldPose, ShapeIndex));
            DicFrictionByCollidable.Allocate(SceneryStatic) = PhysicalMaterial.Friction;
            DicPhysicalMaterialByStatic.Add(SceneryStatic, PhysicalMaterial);
            ListSceneryStatic.Add(SceneryStatic);
            ListSceneryShape.Add(ShapeIndex);
        }

        /// <summary>
        /// Every contact of a ship's body in the step may start the ship's collision effect, in the order the narrow phase logged them.
        /// </summary>
        private void StartCollisionEffects(float DeltaTime)
        {
            foreach (Vehicule SimulatedVehicule in ListVehicule)
            {
                SimulatedVehicule.Simulation.CollisionEffects.Update(DeltaTime);
            }

            foreach (ShipContact LoggedContact in ContactLog.ListContact)
            {
                Vector3 ContactPosition = GetCollidablePosition(LoggedContact.A) + LoggedContact.OffsetFromA;
                for (int V = 0; V < ListVehicule.Count; ++V)
                {
                    if (IsShipBody(LoggedContact.A, ListVehicule[V]))
                    {
                        StartCollisionEffect(V, LoggedContact.B, ContactPosition, LoggedContact.Normal);
                    }
                    else if (IsShipBody(LoggedContact.B, ListVehicule[V]))
                    {
                        StartCollisionEffect(V, LoggedContact.A, ContactPosition, LoggedContact.Normal);
                    }
                }
            }
        }

        /// <summary>
        /// A ship being reset or blown up starts no effect. The relative speed is the two bodies' after the step, a static's being zero.
        /// </summary>
        private void StartCollisionEffect(int ShipIndex, CollidableReference HitCollidable, Vector3 ContactPosition, Vector3 ContactNormal)
        {
            ShipSimulation CollidingSimulation = ListVehicule[ShipIndex].Simulation;
            if (CollidingSimulation.IsBeingReset || CollidingSimulation.Damage.State == ShipDamage.DamageStates.Sploded)
            {
                return;
            }

            Vector3 HitVelocity = Vector3.Zero;
            SceneryPhysicalMaterial HitMaterial = null;
            Vehicule HitShip = null;
            if (HitCollidable.Mobility == CollidableMobility.Static)
            {
                DicPhysicalMaterialByStatic.TryGetValue(HitCollidable.StaticHandle, out HitMaterial);
            }
            else
            {
                HitVelocity = GetBody(HitCollidable.BodyHandle).Velocity.Linear;
                HitShip = GetShip(HitCollidable);
            }

            Vector3 ShipVelocity = GetBody(CollidingSimulation.Body).Velocity.Linear;
            float RelativeSpeed = ShipSimulationSpace.ToSimulationUnits(ShipVelocity - HitVelocity).Length();
            Vector3 SimulationContact = ShipSimulationSpace.ToSimulationUnits(ContactPosition);
            if (CollidingSimulation.CollisionEffects.CanStartEffect(RelativeSpeed, CollidingSimulation.Physics.Mass, GetDistanceToNearestView(SimulationContact)))
            {
                Vector3 SimulationNormal = Vector3.Normalize(ShipSimulationSpace.ToSimulationAxes(ContactNormal));
                CollidingSimulation.CollisionEffects.StartEffect(new ShipCollisionEffect(SimulationContact, SimulationNormal, ShipSimulationSpace.ToSimulationUnits(ShipVelocity), RelativeSpeed,
                    ListImpactImpulse[ShipIndex], HitMaterial, HitShip));
            }
        }

        private static bool IsShipBody(CollidableReference TouchingCollidable, Vehicule SimulatedVehicule)
        {
            return TouchingCollidable.Mobility != CollidableMobility.Static && TouchingCollidable.BodyHandle == SimulatedVehicule.Simulation.Body;
        }

        /// <summary>
        /// The ship whose body the collidable is, null for a wreck.
        /// </summary>
        private Vehicule GetShip(CollidableReference HitCollidable)
        {
            foreach (Vehicule SimulatedVehicule in ListVehicule)
            {
                if (IsShipBody(HitCollidable, SimulatedVehicule))
                {
                    return SimulatedVehicule;
                }
            }

            return null;
        }

        private Vector3 GetCollidablePosition(CollidableReference TouchingCollidable)
        {
            if (TouchingCollidable.Mobility == CollidableMobility.Static)
            {
                return PhysicsSimulation.Statics[TouchingCollidable.StaticHandle].Pose.Position;
            }

            return GetBody(TouchingCollidable.BodyHandle).Pose.Position;
        }

        /// <summary>
        /// Body X is simulation Y, body Y is simulation -Z and body Z is simulation -X.
        /// </summary>
        private static BodyInertia GetBodyInertia(PhysicsConstants ShipPhysics)
        {
            BodyInertia HullInertia = new BodyInertia();
            HullInertia.InverseMass = 1f / ShipPhysics.Mass;
            HullInertia.InverseInertiaTensor.XX = 1f / ShipPhysics.PitchInertia;
            HullInertia.InverseInertiaTensor.YY = 1f / ShipPhysics.YawInertia;
            HullInertia.InverseInertiaTensor.ZZ = 1f / ShipPhysics.RollInertia;

            return HullInertia;
        }

        private static RigidPose GetPose(Vehicule Ship)
        {
            return new RigidPose(ToNumerics(Ship.Position), ToQuaternion(Ship.Direction));
        }

        private static Quaternion ToQuaternion(XnaVector3 YawPitchRoll)
        {
            XnaQuaternion Rotation = XnaQuaternion.CreateFromYawPitchRoll(YawPitchRoll.X, YawPitchRoll.Y, YawPitchRoll.Z);

            return new Quaternion(Rotation.X, Rotation.Y, Rotation.Z, Rotation.W);
        }

        private static XnaVector3 GetYawPitchRoll(Quaternion Orientation)
        {
            float SinPitch = Math.Clamp(2f * (Orientation.W * Orientation.X - Orientation.Y * Orientation.Z), -1f, 1f);
            float Pitch = MathF.Asin(SinPitch);
            if (MathF.Abs(SinPitch) > 0.999f)
            {
                return new XnaVector3(2f * MathF.Atan2(Orientation.Y, Orientation.W), Pitch, 0f);
            }

            float Yaw = MathF.Atan2(2f * (Orientation.W * Orientation.Y + Orientation.X * Orientation.Z), 1f - 2f * (Orientation.X * Orientation.X + Orientation.Y * Orientation.Y));
            float Roll = MathF.Atan2(2f * (Orientation.W * Orientation.Z + Orientation.X * Orientation.Y), 1f - 2f * (Orientation.X * Orientation.X + Orientation.Z * Orientation.Z));

            return new XnaVector3(Yaw, Pitch, Roll);
        }

        private static Vector3 ToNumerics(XnaVector3 Value)
        {
            return new Vector3(Value.X, Value.Y, Value.Z);
        }

        private static XnaVector3 ToXna(Vector3 Value)
        {
            return new XnaVector3(Value.X, Value.Y, Value.Z);
        }
    }
}
