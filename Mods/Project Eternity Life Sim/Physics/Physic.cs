using System;
using System.Collections.Generic;
using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.CollisionDetection;
using BepuPhysics.Constraints;
using BepuUtilities;
using BepuUtilities.Memory;
using Physics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Bepu 2 world for characters and placed solids. Map triangles are the floor.
    /// </summary>
    public class PhysicsManager : IDisposable
    {
        private const float TimeStep = 1f / 60f;

        internal const float CharacterRadius = 8f;
        internal const float CharacterLength = 40f;
        private const float CharacterMass = 20f;
        internal const float CharacterMargin = 1f;
        private const float CharacterCenter = CharacterLength * 0.5f;
        private const float CharacterStepHeight = 10f;

        private BufferPool Pool;
        private Simulation PhysicSimulation;
        private CharacterControllers Characters;
        private readonly Dictionary<PlayerCharacter, BodyHandle> CharacterBodies;
        private readonly Dictionary<PlayerCharacter, Vector2> Commanded;
        private readonly HashSet<PlayerCharacter> Steered;
        private StaticHandle[] MapMeshHandles;
        private int MapMeshCount;
        private StaticHandle[] SolidHandles;
        private int SolidCount;
        private int SolidStamp;
        private bool IsActive;
        private bool IsDisposed;
        private readonly Dictionary<MapInfo, List<StaticHandle>> ChunkMeshes;
        private readonly Dictionary<MapInfo, List<StaticHandle>> ChunkSolids;
        private readonly Dictionary<MapInfo, int> ChunkSolidStamp;
        private readonly Dictionary<Structure, List<StaticHandle>> StructureSolids;
        private readonly Dictionary<Structure, int> StructureSolidStamp;
        private readonly Dictionary<MapInfo, SimOrigin.Frame> ChunkFrames;
        private readonly Dictionary<Structure, SimOrigin.Frame> StructureFrames;
        private readonly Dictionary<PlayerCharacter, SimOrigin.Frame> BodyFrames;
        private readonly List<MapInfo> RebaseChunks;
        private readonly List<Structure> RebaseStructures;
        private readonly List<PlayerCharacter> RebasePeople;
        private readonly List<Structure> ListNearStructure;
        private readonly List<Structure> ListFarStructure;
        private readonly HashSet<Structure> NearStructure;

        public PhysicsManager()
        {
            CharacterBodies = new Dictionary<PlayerCharacter, BodyHandle>();
            Commanded = new Dictionary<PlayerCharacter, Vector2>();
            Steered = new HashSet<PlayerCharacter>();
            ChunkMeshes = new Dictionary<MapInfo, List<StaticHandle>>();
            ChunkSolids = new Dictionary<MapInfo, List<StaticHandle>>();
            ChunkSolidStamp = new Dictionary<MapInfo, int>();
            StructureSolids = new Dictionary<Structure, List<StaticHandle>>();
            StructureSolidStamp = new Dictionary<Structure, int>();
            ChunkFrames = new Dictionary<MapInfo, SimOrigin.Frame>();
            StructureFrames = new Dictionary<Structure, SimOrigin.Frame>();
            BodyFrames = new Dictionary<PlayerCharacter, SimOrigin.Frame>();
            RebaseChunks = new List<MapInfo>();
            RebaseStructures = new List<Structure>();
            RebasePeople = new List<PlayerCharacter>();
            ListNearStructure = new List<Structure>();
            ListFarStructure = new List<Structure>();
            NearStructure = new HashSet<Structure>();
        }


        public void Initialize()
        {
            Start();
        }

        public void Reset()
        {
            if (IsDisposed)
            {
                throw new ObjectDisposedException(nameof(PhysicsManager));
            }

            foreach (PlayerCharacter Who in CharacterBodies.Keys)
            {
                Who.Movement.WallBrace.Reset();
                if (Who.Movement.Parkour != null)
                {
                    Who.Movement.Parkour.Cancel("Physics world reset");
                    Who.Movement.Parkour.Driving = false;
                }
                Who.Movement.BodyPhysics = null;
            }

            CharacterBodies.Clear();
            Commanded.Clear();
            Steered.Clear();
            ChunkMeshes.Clear();
            ChunkSolids.Clear();
            ChunkSolidStamp.Clear();
            StructureSolids.Clear();
            StructureSolidStamp.Clear();
            ChunkFrames.Clear();
            StructureFrames.Clear();
            BodyFrames.Clear();
            MapMeshHandles = null;
            MapMeshCount = 0;
            SolidHandles = null;
            SolidCount = 0;
            SolidStamp = 0;
            if (IsActive)
            {
                PhysicSimulation.Dispose();
                Pool.Clear();
                PhysicSimulation = null;
                Characters = null;
                Pool = null;
                IsActive = false;
            }
        }

        public void Dispose()
        {
            if (!IsDisposed)
            {
                Reset();
                IsDisposed = true;
            }
        }

        public struct ColliderOutline
        {
            public Microsoft.Xna.Framework.Matrix World;
            public Microsoft.Xna.Framework.Color Tint;
        }

        // Debug: every collider in the simulation as a unit cube transform, terrain meshes excepted.
        public void Colliders(List<ColliderOutline> Into)
        {
            Into.Clear();
            if (!IsActive)
            {
                return;
            }

            HashSet<int> Terrain = new HashSet<int>();
            HashSet<int> Scattered = new HashSet<int>();
            HashSet<int> Built = new HashSet<int>();
            HashSet<int> Old = new HashSet<int>();
            foreach (List<StaticHandle> ListActiveHandles in ChunkMeshes.Values)
            {
                foreach (StaticHandle ActiveHandle in ListActiveHandles)
                {
                    Terrain.Add(ActiveHandle.Value);
                }
            }

            foreach (List<StaticHandle> ListScatteredHandles in ChunkSolids.Values)
            {
                foreach (StaticHandle ActiveHandle in ListScatteredHandles)
                {
                    Scattered.Add(ActiveHandle.Value);
                }
            }

            foreach (List<StaticHandle> ListStructureHandles in StructureSolids.Values)
            {
                foreach (StaticHandle ActiveHandle in ListStructureHandles)
                {
                    Built.Add(ActiveHandle.Value);
                }
            }

            for (int S = 0; S < SolidCount; S++)
            {
                Old.Add(SolidHandles[S].Value);
            }

            for (int S = 0; S < PhysicSimulation.Statics.Count; S++)
            {
                StaticHandle Handle = PhysicSimulation.Statics.IndexToHandle[S];
                StaticReference Static = PhysicSimulation.Statics[Handle];
                RigidPose Pose = Static.Pose;
                TypedIndex Shape = Static.Shape;
                ColliderOutline Outline = new ColliderOutline();
                if (Shape.Type == Box.Id)
                {
                    Box Solid = PhysicSimulation.Shapes.GetShape<Box>(Shape.Index);
                    Outline.World = Cube(new Vector3(Solid.Width, Solid.Height, Solid.Length), Pose.Orientation, Pose.Position);
                    if (Built.Contains(Handle.Value))
                    {
                        Outline.Tint = Microsoft.Xna.Framework.Color.Yellow;
                    }
                    else if (Scattered.Contains(Handle.Value))
                    {
                        Outline.Tint = Microsoft.Xna.Framework.Color.Lime;
                    }
                    else if (Old.Contains(Handle.Value))
                    {
                        Outline.Tint = Microsoft.Xna.Framework.Color.Red;
                    }
                    else
                    {
                        Outline.Tint = Microsoft.Xna.Framework.Color.White;
                    }
                }
                else if (Shape.Type == Mesh.Id)
                {
                    if (Terrain.Contains(Handle.Value))
                    {
                        continue;
                    }

                    Mesh Surface = PhysicSimulation.Shapes.GetShape<Mesh>(Shape.Index);
                    Surface.ComputeBounds(Pose.Orientation, out Vector3 Min, out Vector3 Max);
                    Outline.World = Cube(Max - Min, Quaternion.Identity, Pose.Position + (Min + Max) * 0.5f);
                    Outline.Tint = Microsoft.Xna.Framework.Color.Gray;
                }
                else
                {
                    continue;
                }

                Into.Add(Outline);
            }

            foreach (BodyHandle ActiveBody in CharacterBodies.Values)
            {
                RigidPose Pose = PhysicSimulation.Bodies[ActiveBody].Pose;
                ColliderOutline Outline = new ColliderOutline();
                Outline.World = Cube(new Vector3(CharacterRadius * 2f, CharacterLength, CharacterRadius * 2f), Pose.Orientation, Pose.Position);
                Outline.Tint = Microsoft.Xna.Framework.Color.Cyan;
                Into.Add(Outline);
            }
        }

        static Microsoft.Xna.Framework.Matrix Cube(Vector3 Size, Quaternion Orientation, Vector3 Center)
        {
            return Microsoft.Xna.Framework.Matrix.CreateScale(Size.X, Size.Y, Size.Z) * Microsoft.Xna.Framework.Matrix.CreateFromQuaternion(new Microsoft.Xna.Framework.Quaternion(Orientation.X,
                Orientation.Y, Orientation.Z, Orientation.W)) * Microsoft.Xna.Framework.Matrix.CreateTranslation(Center.X, Center.Y, Center.Z);
        }

        public void ClearMapMeshes()
        {
            if (!IsActive)
            {
                return;
            }

            for (int M = 0; M < MapMeshCount; M++)
            {
                StaticHandle Handle = MapMeshHandles[M];
                TypedIndex ShapeIndex = PhysicSimulation.Statics.GetDirectReference(Handle).Shape;
                PhysicSimulation.Statics.Remove(Handle);
                PhysicSimulation.Shapes.RemoveAndDispose(ShapeIndex, Pool);
            }

            MapMeshCount = 0;
        }

        public void AddMapMesh(Microsoft.Xna.Framework.Vector3[] Vertices, int[] Indices)
        {
            if (Vertices == null || Indices == null || Indices.Length < 3)
            {
                return;
            }

            if (!IsActive)
            {
                Start();
            }

            int SourceCount = Indices.Length / 3;
            Pool.Take(SourceCount * 2, out Buffer<Triangle> Triangles);
            for (int I = 0; I < SourceCount; I++)
            {
                int First = I * 3;
                Microsoft.Xna.Framework.Vector3 PointA = Vertices[Indices[First]];
                Microsoft.Xna.Framework.Vector3 PointB = Vertices[Indices[First + 1]];
                Microsoft.Xna.Framework.Vector3 PointC = Vertices[Indices[First + 2]];
                Vector3 A = new Vector3(PointA.X, PointA.Y, PointA.Z);
                Vector3 B = new Vector3(PointB.X, PointB.Y, PointB.Z);
                Vector3 C = new Vector3(PointC.X, PointC.Y, PointC.Z);
                // Bepu 2 triangles are one sided. The map mesh is stored double sided.
                Triangles[I * 2] = new Triangle(A, B, C);
                Triangles[I * 2 + 1] = new Triangle(A, C, B);
            }

            Mesh Shape = new Mesh(Triangles, new Vector3(1f, 1f, 1f), Pool);
            StaticHandle Handle = PhysicSimulation.Statics.Add(new StaticDescription(new Vector3(0f, 0f, 0f), PhysicSimulation.Shapes.Add(Shape)));
            if (MapMeshHandles == null || MapMeshCount == MapMeshHandles.Length)
            {
                int NewLength;
                if (MapMeshHandles == null)
                {
                    NewLength = 4;
                }
                else
                {
                    NewLength = MapMeshHandles.Length * 2;
                }
                StaticHandle[] ArrayGrown = new StaticHandle[NewLength];
                if (MapMeshHandles != null)
                {
                    Array.Copy(MapMeshHandles, ArrayGrown, MapMeshCount);
                }

                MapMeshHandles = ArrayGrown;
            }

            MapMeshHandles[MapMeshCount] = Handle;
            MapMeshCount++;
        }

        public void ClearChunkMeshes(MapInfo Chunk)
        {
            if (Chunk == null || !ChunkMeshes.TryGetValue(Chunk, out List<StaticHandle> ListHandles))
            {
                return;
            }

            RemoveHandles(ListHandles);
            ChunkMeshes.Remove(Chunk);
            ForgetChunk(Chunk);
        }

        public void AddChunkMesh(MapInfo Chunk, Microsoft.Xna.Framework.Vector3[] Vertices, int[] Indices, Microsoft.Xna.Framework.Vector3 Shift)
        {
            if (Chunk == null)
            {
                AddMapMesh(Vertices, Indices);
                return;
            }

            if (Vertices == null || Indices == null || Indices.Length < 3)
            {
                return;
            }

            if (!IsActive)
            {
                Start();
            }

            int SourceCount = Indices.Length / 3;
            Pool.Take(SourceCount * 2, out Buffer<Triangle> Triangles);
            for (int I = 0; I < SourceCount; I++)
            {
                int First = I * 3;
                Microsoft.Xna.Framework.Vector3 PointA = Vertices[Indices[First]];
                Microsoft.Xna.Framework.Vector3 PointB = Vertices[Indices[First + 1]];
                Microsoft.Xna.Framework.Vector3 PointC = Vertices[Indices[First + 2]];
                Vector3 A = new Vector3(PointA.X + Shift.X, PointA.Y + Shift.Y, PointA.Z + Shift.Z);
                Vector3 B = new Vector3(PointB.X + Shift.X, PointB.Y + Shift.Y, PointB.Z + Shift.Z);
                Vector3 C = new Vector3(PointC.X + Shift.X, PointC.Y + Shift.Y, PointC.Z + Shift.Z);
                Triangles[I * 2] = new Triangle(A, B, C);
                Triangles[I * 2 + 1] = new Triangle(A, C, B);
            }

            Mesh Shape = new Mesh(Triangles, new Vector3(1f, 1f, 1f), Pool);
            StaticHandle Handle = PhysicSimulation.Statics.Add(new StaticDescription(new Vector3(0f, 0f, 0f), PhysicSimulation.Shapes.Add(Shape)));
            if (!ChunkMeshes.TryGetValue(Chunk, out List<StaticHandle> ListHandles))
            {
                ListHandles = new List<StaticHandle>();
                ChunkMeshes.Add(Chunk, ListHandles);
            }

            ListHandles.Add(Handle);
            NoteChunk(Chunk);
        }

        public bool HoldsChunk(MapInfo Chunk)
        {
            return Chunk != null && ChunkMeshes.ContainsKey(Chunk);
        }

        public void DetachChunk(MapInfo Chunk)
        {
            ClearChunkMeshes(Chunk);
            ClearChunkSolids(Chunk);
        }

        public bool Drives(PlayerCharacter Who)
        {
            return Who != null && CharacterBodies.ContainsKey(Who);
        }

        public void Adopt(PlayerCharacter Who)
        {
            if (Who == null || CharacterBodies.ContainsKey(Who))
            {
                return;
            }

            if (Who.Movement.BodyPhysics != null && Who.Movement.BodyPhysics != this)
            {
                throw new InvalidOperationException("Release the character from its current physics world before adopting it into another.");
            }

            if (!IsActive)
            {
                Start();
            }

            Cylinder Shape = new Cylinder(CharacterRadius, CharacterLength);
            TypedIndex ShapeIndex = PhysicSimulation.Shapes.Add(Shape);
            BodyHandle Handle = PhysicSimulation.Bodies.Add(BodyDescription.CreateDynamic(
                ToPhysics(Who),
                new BodyInertia { InverseMass = 1f / CharacterMass },
                new CollidableDescription(ShapeIndex, CharacterMargin, float.MaxValue, ContinuousDetection.Passive),
                -1f));
            ref CharacterController Character = ref Characters.AllocateCharacter(Handle);
            Character.LocalUp = new Vector3(0f, 1f, 0f);
            Character.ViewDirection = new Vector3(0f, 0f, 1f);
            Character.CosMaximumSlope = MathF.Cos(MathF.PI * 0.3f);
            Character.JumpVelocity = CharacterMotion.JumpVelocity;
            Character.MaximumHorizontalForce = 3000f;
            Character.MaximumVerticalForce = 8000f;
            Character.MinimumSupportDepth = CharacterRadius * -0.01f;
            Character.MinimumSupportContinuationDepth = -CharacterMargin;
            Character.MaximumStepHeight = CharacterStepHeight;
            Character.FootOffset = CharacterCenter;
            CharacterBodies.Add(Who, Handle);
            Who.Movement.BodyPhysics = this;
            NoteBody(Who);
        }

        public void Release(PlayerCharacter Who)
        {
            if (Who == null || !IsActive || !CharacterBodies.TryGetValue(Who, out BodyHandle Handle))
            {
                return;
            }

            if (Who.Movement.Parkour != null && Who.Movement.Parkour.Driving)
            {
                Who.Movement.Parkour.Cancel("Character released");
                EndParkour(Who, Handle);
            }
            CharacterBodies.Remove(Who);
            BodyFrames.Remove(Who);
            Commanded.Remove(Who);
            Steered.Remove(Who);
            Who.Movement.BodyPhysics = null;
            TypedIndex Shape = PhysicSimulation.Bodies[Handle].Collidable.Shape;
            PhysicSimulation.Shapes.Remove(Shape);
            PhysicSimulation.Bodies.Remove(Handle);
            Characters.RemoveCharacterByBodyHandle(Handle);
        }

        public void Steer(PlayerCharacter Who, Microsoft.Xna.Framework.Vector3 MapDirection, float Speed)
        {
            if (Who != null && Who.Movement.Parkour != null && Who.Movement.Parkour.IsActive)
            {
                return;
            }
            if (!IsActive || !CharacterBodies.TryGetValue(Who, out BodyHandle Handle))
            {
                return;
            }

            ref CharacterController Character = ref Characters.GetCharacterByBodyHandle(Handle);
            BodyReference Body = PhysicSimulation.Bodies[Handle];
            Vector3 View = new Vector3(MapDirection.X, 0f, MapDirection.Y);
            float LengthSquared = View.LengthSquared();
            Vector2 Target = Vector2.Zero;
            if (LengthSquared > 1e-8f && Speed > 0f)
            {
                View /= MathF.Sqrt(LengthSquared);
                Target = new Vector2(0f, Speed);
                Character.ViewDirection = View;
            }

            Commanded[Who] = Target;
            Steered.Add(Who);
            if (!Body.Awake && Target != Character.TargetVelocity)
            {
                PhysicSimulation.Awakener.AwakenBody(Handle);
            }

            Character.TargetVelocity = Target;
        }

        public float HorizontalSpeed(PlayerCharacter Who)
        {
            if (!IsActive || Who == null || !CharacterBodies.TryGetValue(Who, out BodyHandle Handle))
            {
                return 0f;
            }

            Vector3 Linear = PhysicSimulation.Bodies[Handle].Velocity.Linear;
            return MathF.Sqrt(Linear.X * Linear.X + Linear.Z * Linear.Z);
        }

        public bool Jump(PlayerCharacter Who)
        {
            if (Who.Movement.Swimming.Active || Who.Movement.Seating.Active || Who.Movement.BedRest.Active || Who.Movement.Pickup.Active || Who.Movement.HandingItem || Who.Movement.OnBike || Who.Combat.Incapacitated || (Who.Movement.Parkour != null
                && Who.Movement.Parkour.IsActive) || (Who.Movement.CurrentPose != Pose.Stand && Who.Movement.CurrentPose != Pose.Crouch))
            {
                return false;
            }
            if (!IsActive || !CharacterBodies.TryGetValue(Who, out BodyHandle Handle))
            {
                return false;
            }

            ref CharacterController Character = ref Characters.GetCharacterByBodyHandle(Handle);
            BodyReference Body = PhysicSimulation.Bodies[Handle];
            if (!Character.Supported || Character.TryJump || Who.Movement.Jumping.Phase == JumpPhases.Preparing || Who.Movement.Jumping.Airborne)
            {
                return false;
            }

            PhysicSimulation.Awakener.AwakenBody(Handle);
            Who.Movement.Jumping.BeginJump(Who, HorizontalSpeed(Who));
            return true;
        }

        internal Vector3 GetParkourFeet(PlayerCharacter Who)
        {
            return PhysicSimulation.Bodies[CharacterBodies[Who]].Pose.Position - Vector3.UnitY * CharacterCenter;
        }

        internal bool GetFootGround(PlayerCharacter Who, float MapX, float MapY, out GroundContact Contact)
        {
            Contact = new GroundContact(Who.Position.Z, 0f, 0f);
            BodyHandle Handle;
            if (!IsActive || !CharacterBodies.TryGetValue(Who, out Handle))
            {
                return false;
            }
        
            Vector3 Feet = GetParkourFeet(Who);
            Vector3 Start = Feet + new Vector3(MapX - Who.Position.X, 12f, MapY - Who.Position.Y);
            ParkourHit Hit = new ParkourHit();
            Hit.Self = Handle;
            Hit.StaticOnly = true;
            PhysicSimulation.Sweep(new Sphere(.01f), new RigidPose(Start), new BodyVelocity(-Vector3.UnitY * 28f), 1f, Pool, ref Hit);
            if (!Hit.Hit || Hit.Overlap || Hit.Normal.Y < .6f)
            {
                return false;
            }
        
            float Height = Who.Position.Z + 12f - Hit.Fraction * 28f - .01f / Hit.Normal.Y;
            Contact = new GroundContact(Height, -Hit.Normal.X / Hit.Normal.Y, -Hit.Normal.Z / Hit.Normal.Y);
            return true;
        }

        internal Vector3 GetParkourSupportOffset(PlayerCharacter Who)
        {
            return Who.Movement.Parkour.SupportCenter - GetParkourFeet(Who);
        }

        internal Vector3 GetParkourLedgeOffset(PlayerCharacter Who)
        {
            return Who.Movement.Parkour.LedgeCenter - GetParkourFeet(Who);
        }

        internal Vector3 GetParkourLandingOffset(PlayerCharacter Who)
        {
            return Who.Movement.Parkour.Landing - GetParkourFeet(Who);
        }

        internal ParkourHit ProbeParkour(PlayerCharacter Who, Vector3 From, Vector3 Displacement)
        {
            ParkourHit Hit = new ParkourHit();
            Hit.Self = CharacterBodies[Who];
            Hit.StaticOnly = true;
            PhysicSimulation.Sweep(new Sphere(1f), new RigidPose(From), new BodyVelocity(Displacement), 1f, Pool, ref Hit);
            return Hit;
        }

        internal ParkourHit SweepParkour(PlayerCharacter Who, Vector3 Feet, Vector3 Displacement)
        {
            ParkourHit Hit = new ParkourHit();
            Hit.Self = CharacterBodies[Who];
            // A small inset avoids treating resting contact as an initial overlap.
            // The live, full-sized cylinder still participates in the physics step.
            Cylinder Shape = new Cylinder(CharacterRadius - 0.1f, CharacterLength - 0.2f);
            PhysicSimulation.Sweep(Shape, new RigidPose(Feet + Vector3.UnitY * CharacterCenter), new BodyVelocity(Displacement), 1f, Pool, ref Hit);
            return Hit;
        }

        public bool TryParkour(PlayerCharacter Who, Microsoft.Xna.Framework.Vector3 MapDirection)
        {
            ParkourMotion Motion = DetectParkour(Who, MapDirection);
            if (Motion == null)
            {
                return false;
            }
            BeginParkour(Who, Motion);
            return true;
        }

        public bool TryParkourLink(PlayerCharacter Who, PathSegment Segment)
        {
            if (Segment.Polyline.Count < 2)
            {
                return false;
            }
            Microsoft.Xna.Framework.Vector3 Goal = Segment.Polyline[Segment.Polyline.Count - 1];
            ParkourMotion Motion = DetectParkour(Who, Goal - Who.Position);
            if (Motion == null || Motion.Kind != Segment.Kind)
            {
                return false;
            }
            Vector3 Expected = GetParkourFeet(Who) + new Vector3(Goal.X - Who.Position.X, Goal.Z - Who.Position.Z, Goal.Y - Who.Position.Y);
            if (Vector3.Distance(Expected, Motion.Landing) > 12f)
            {
                return false;
            }
            BeginParkour(Who, Motion);
            return true;
        }

        ParkourMotion DetectParkour(PlayerCharacter Who, Microsoft.Xna.Framework.Vector3 MapDirection)
        {
            BodyHandle Handle;
            if (!IsActive || Who == null || Who.Movement.Body == null || Who.Movement.OnBike || Who.Movement.DungeonPose || Who.Movement.Seating.Active || Who.Movement.BedRest.Active || Who.Movement.Pickup.Active || Who.Movement.HandingItem || Who.Movement.WasInWater
                || !CharacterBodies.TryGetValue(Who, out Handle) || Who.Movement.TraversalEquipment.Phase == TraversalEquipmentPhases.Drawing || (Who.Movement.Parkour != null && Who.Movement.Parkour.IsActive))
            {
                return null;
            }
            ref CharacterController Character = ref Characters.GetCharacterByBodyHandle(Handle);
            if (!Character.Supported || Who.Movement.CurrentPose == Pose.Incapacitated || Who.Movement.CurrentPose == Pose.Sit)
            {
                return null;
            }
            Vector3 Direction = new Vector3(MapDirection.X, 0, MapDirection.Y);
            if (Direction.LengthSquared() < 0.0001f)
            {
                return null;
            }
            return ParkourMotion.Detect(this, Who, Vector3.Normalize(Direction));
        }

        void BeginParkour(PlayerCharacter Who, ParkourMotion Motion)
        {
            BodyHandle Handle = CharacterBodies[Who];
            ref CharacterController Character = ref Characters.GetCharacterByBodyHandle(Handle);
            Motion.HorizontalForce = Character.MaximumHorizontalForce;
            Motion.VerticalForce = Character.MaximumVerticalForce;
            Motion.StepHeight = Character.MaximumStepHeight;
            Character.MaximumHorizontalForce = 0;
            Character.MaximumVerticalForce = 0;
            Character.MaximumStepHeight = 0;
            Character.TargetVelocity = Vector2.Zero;
            Character.TryJump = false;
            Motion.Driving = true;
            Who.Movement.Parkour = Motion;
            Who.Movement.TraversalEquipment.Begin(Who);
            Who.Movement.CurrentPose = Pose.Climb;
            Who.RotationMatrix = Microsoft.Xna.Framework.Matrix.CreateRotationY(MathF.Atan2(Motion.Forward.X, Motion.Forward.Z));
            if (Motion.Kind == Traversal.LeapOver)
            {
                Who.Movement.CurrentPose = Pose.MidAir;
            }
            Who.Animation.PlayMotion(Motion.AnimationName, false);
            PhysicSimulation.Awakener.AwakenBody(Handle);
        }

        void UpdateParkour()
        {
            foreach (KeyValuePair<PlayerCharacter, BodyHandle> Pair in CharacterBodies)
            {
                ParkourMotion Motion = Pair.Key.Movement.Parkour;
                if (Motion == null || !Motion.Driving)
                {
                    continue;
                }
                Vector3 Velocity = Vector3.Zero;
                if (Motion.IsActive)
                {
                    Velocity = Motion.Tick(this, Pair.Key, TimeStep);
                }
                if (!Motion.IsActive)
                {
                    EndParkour(Pair.Key, Pair.Value);
                    continue;
                }
                BodyReference Body = PhysicSimulation.Bodies[Pair.Value];
                Body.Velocity.Linear = Velocity + Vector3.UnitY * (CharacterMotion.Gravity * TimeStep);
                PhysicSimulation.Awakener.AwakenBody(Pair.Value);
            }
        }

        void EndParkour(PlayerCharacter Who, BodyHandle Handle)
        {
            ParkourMotion Motion = Who.Movement.Parkour;
            ref CharacterController Character = ref Characters.GetCharacterByBodyHandle(Handle);
            Character.MaximumHorizontalForce = Motion.HorizontalForce;
            Character.MaximumVerticalForce = Motion.VerticalForce;
            Character.MaximumStepHeight = Motion.StepHeight;
            Character.TargetVelocity = Vector2.Zero;
            PhysicSimulation.Bodies[Handle].Velocity.Linear = Vector3.Zero;
            Motion.Driving = false;
            Who.Movement.TraversalEquipment.End(Who);
            if (Who.Movement.CurrentPose == Pose.Incapacitated)
            {
                return;
            }
            Who.Movement.CurrentPose = Pose.MidAir;
            if (Motion.Phase == ParkourPhase.Complete)
            {
                Who.Movement.CurrentPose = Pose.Stand;
                Who.Animation.PlayMotion("Idle", true);
            }
            else
            {
                Who.Animation.PlayMotion("Idle", true);
            }
        }

        public void Teleport(PlayerCharacter Who)
        {
            if (!IsActive || Who == null || !CharacterBodies.TryGetValue(Who, out BodyHandle Handle))
            {
                return;
            }

            if (Who.Movement.Parkour != null && Who.Movement.Parkour.Driving)
            {
                Who.Movement.Parkour.Cancel("Character teleported");
                EndParkour(Who, Handle);
            }
            BodyReference Body = PhysicSimulation.Bodies[Handle];
            Who.Movement.Jumping.Reset();
            Who.Movement.WallBrace.Reset();
            Body.Pose.Position = ToPhysics(Who);
            Body.Velocity.Linear = Vector3.Zero;
            PhysicSimulation.Awakener.AwakenBody(Handle);
        }

        public void SyncSolids(IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings)
        {
            int Stamp = Fingerprint(Furniture, Buildings);
            if (Stamp == SolidStamp)
            {
                return;
            }

            SolidStamp = Stamp;
            ReplaceSolids(Blocking(Furniture, Buildings));
        }

        public void SyncChunkSolids(MapInfo Chunk)
        {
            if (Chunk == null)
            {
                return;
            }

            int Stamp = Fingerprint(Chunk.LooseFurniture, Chunk.LooseBuildings);
            if (Chunk.Scatter != null)
            {
                Stamp = Stamp * 31 + Chunk.Scatter.Count;
                Stamp = Stamp * 31 + PictureOptions.Trees;
            }

            if (ChunkSolidStamp.TryGetValue(Chunk, out int Known) && Known == Stamp)
            {
                return;
            }

            ClearChunkSolids(Chunk);
            ChunkSolidStamp[Chunk] = Stamp;
            List<BoxVolume> ListSolids = new List<BoxVolume>();
            StructureWorld.Solids(Chunk.LooseFurniture, Chunk.LooseBuildings, Microsoft.Xna.Framework.Vector2.Zero, ListSolids);

            ForestScatter.Collect(Chunk, ListSolids);
            ChunkSolids[Chunk] = AddSolids(ListSolids, SimOrigin.Shift(Chunk));
            NoteChunk(Chunk);
        }

        /// <summary>
        /// Keeps static bodies for every structure touching the chunks and drops the rest,
        /// so a wall hanging over a chunk edge blocks on both sides.
        /// </summary>
        public void SyncStructures(StructureWorld World, IEnumerable<MapInfo> Chunks)
        {
            ListNearStructure.Clear();
            if (World != null)
            {
                World.Overlapping(Chunks, CharacterRadius * 2f, ListNearStructure);
            }

            NearStructure.Clear();
            foreach (Structure ActiveStructure in ListNearStructure)
            {
                NearStructure.Add(ActiveStructure);
                SyncStructure(ActiveStructure);
            }

            ListFarStructure.Clear();
            foreach (Structure ActiveStructure in StructureSolids.Keys)
            {
                if (!NearStructure.Contains(ActiveStructure))
                {
                    ListFarStructure.Add(ActiveStructure);
                }
            }

            foreach (Structure ActiveStructure in ListFarStructure)
            {
                ClearStructureSolids(ActiveStructure);
            }
        }

        public bool HoldsStructure(Structure Owner)
        {
            return Owner != null && StructureSolids.ContainsKey(Owner);
        }

        void SyncStructure(Structure Owner)
        {
            int Stamp = Fingerprint(Owner.Furniture, Owner.Buildings);
            if (StructureSolidStamp.TryGetValue(Owner, out int Known) && Known == Stamp)
            {
                return;
            }

            ClearStructureSolids(Owner);
            StructureSolidStamp[Owner] = Stamp;
            List<BoxVolume> ListSolids = new List<BoxVolume>();
            StructureWorld.Solids(Owner.Furniture, Owner.Buildings, Microsoft.Xna.Framework.Vector2.Zero, ListSolids);
            StructureSolids[Owner] = AddSolids(ListSolids, SimOrigin.Shift(Owner.OriginX, Owner.OriginY));
            NoteStructure(Owner);
        }

        void ClearStructureSolids(Structure Owner)
        {
            if (StructureSolids.TryGetValue(Owner, out List<StaticHandle> ListHandles))
            {
                RemoveHandles(ListHandles);
                StructureSolids.Remove(Owner);
            }

            StructureSolidStamp.Remove(Owner);
            StructureFrames.Remove(Owner);
        }

        List<StaticHandle> AddSolids(List<BoxVolume> Solids, Microsoft.Xna.Framework.Vector3 Shift)
        {
            if (!IsActive)
            {
                Start();
            }

            List<StaticHandle> ListHandles = new List<StaticHandle>();
            foreach (BoxVolume ActiveSolid in Solids)
            {
                if (ActiveSolid.Width <= 0.01f || ActiveSolid.Height <= 0.01f || ActiveSolid.Length <= 0.01f)
                {
                    continue;
                }

                Box Shape = new Box(ActiveSolid.Width, ActiveSolid.Height, ActiveSolid.Length);
                Vector3 Center = new Vector3(ActiveSolid.Position.X + Shift.X, ActiveSolid.Position.Z + ActiveSolid.Height * 0.5f + Shift.Y, ActiveSolid.Position.Y + Shift.Z);
                Quaternion Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -ActiveSolid.Angle);
                StaticHandle Handle = PhysicSimulation.Statics.Add(new StaticDescription(new RigidPose(Center, Rotation), PhysicSimulation.Shapes.Add(Shape)));
                ListHandles.Add(Handle);
            }

            return ListHandles;
        }

        void ClearChunkSolids(MapInfo Chunk)
        {
            if (Chunk == null || !ChunkSolids.TryGetValue(Chunk, out List<StaticHandle> ListHandles))
            {
                ChunkSolidStamp.Remove(Chunk);
                return;
            }

            RemoveHandles(ListHandles);
            ChunkSolids.Remove(Chunk);
            ChunkSolidStamp.Remove(Chunk);
            ForgetChunk(Chunk);
        }

        void RemoveHandles(List<StaticHandle> Handles)
        {
            if (!IsActive || Handles == null)
            {
                return;
            }

            for (int H = 0; H < Handles.Count; H++)
            {
                StaticHandle Handle = Handles[H];
                TypedIndex ShapeIndex = PhysicSimulation.Statics.GetDirectReference(Handle).Shape;
                PhysicSimulation.Statics.Remove(Handle);
                PhysicSimulation.Shapes.RemoveAndDispose(ShapeIndex, Pool);
            }
        }

        public void Rebase()
        {
            if (!IsActive)
            {
                return;
            }

            RebaseChunks.Clear();
            foreach (MapInfo Chunk in ChunkMeshes.Keys)
            {
                RebaseChunks.Add(Chunk);
            }

            foreach (MapInfo Chunk in ChunkSolids.Keys)
            {
                if (!RebaseChunks.Contains(Chunk))
                {
                    RebaseChunks.Add(Chunk);
                }
            }

            for (int R = 0; R < RebaseChunks.Count; R++)
            {
                MapInfo Chunk = RebaseChunks[R];
                SimOrigin.Frame Next = SimOrigin.Of(Chunk);
                if (ChunkFrames.TryGetValue(Chunk, out SimOrigin.Frame Prev) && !Prev.Same(Next))
                {
                    Microsoft.Xna.Framework.Vector3 Step = SimOrigin.Move(Prev, Next);
                    if (ChunkMeshes.TryGetValue(Chunk, out List<StaticHandle> ListMeshes))
                    {
                        Slide(ListMeshes, Step);
                    }

                    if (ChunkSolids.TryGetValue(Chunk, out List<StaticHandle> ListSolids))
                    {
                        Slide(ListSolids, Step);
                    }
                }

                ChunkFrames[Chunk] = Next;
            }

            RebaseStructures.Clear();
            foreach (Structure Owner in StructureSolids.Keys)
            {
                RebaseStructures.Add(Owner);
            }

            for (int R = 0; R < RebaseStructures.Count; R++)
            {
                Structure Owner = RebaseStructures[R];
                SimOrigin.Frame Next = SimOrigin.Of(Owner.OriginX, Owner.OriginY);
                if (StructureFrames.TryGetValue(Owner, out SimOrigin.Frame Prev) && !Prev.Same(Next) && StructureSolids.TryGetValue(Owner, out List<StaticHandle> ListHandles))
                {
                    Slide(ListHandles, SimOrigin.Move(Prev, Next));
                }

                StructureFrames[Owner] = Next;
            }

            RebasePeople.Clear();
            foreach (PlayerCharacter Who in CharacterBodies.Keys)
            {
                RebasePeople.Add(Who);
            }

            for (int R = 0; R < RebasePeople.Count; R++)
            {
                PlayerCharacter Who = RebasePeople[R];
                MapInfo Map;
                if (Who == null || Who.SharedMapContex == null)
                {
                    Map = null;
                }
                else
                {
                    Map = Who.SharedMapContex.CurrentMapInfo;
                }
                SimOrigin.Frame Next = SimOrigin.Of(Map);
                if (Who != null && BodyFrames.TryGetValue(Who, out SimOrigin.Frame Prev) && !Prev.Same(Next) && CharacterBodies.TryGetValue(Who, out BodyHandle Handle))
                {
                    Slide(Handle, SimOrigin.Move(Prev, Next));
                    if (Who.Movement.Parkour != null && Who.Movement.Parkour.IsActive)
                    {
                        Microsoft.Xna.Framework.Vector3 ParkourShift = SimOrigin.Move(Prev, Next);
                        Who.Movement.Parkour.Rebase(new Vector3(ParkourShift.X, ParkourShift.Y, ParkourShift.Z));
                    }
                }

                if (Who != null)
                {
                    BodyFrames[Who] = Next;
                }
            }
        }

        void NoteChunk(MapInfo Chunk)
        {
            if (Chunk == null || ChunkFrames.ContainsKey(Chunk))
            {
                return;
            }

            ChunkFrames[Chunk] = SimOrigin.Of(Chunk);
        }

        void ForgetChunk(MapInfo Chunk)
        {
            if (Chunk == null || ChunkMeshes.ContainsKey(Chunk) || ChunkSolids.ContainsKey(Chunk))
            {
                return;
            }

            ChunkFrames.Remove(Chunk);
        }

        void NoteStructure(Structure Owner)
        {
            if (Owner == null || StructureFrames.ContainsKey(Owner))
            {
                return;
            }

            StructureFrames[Owner] = SimOrigin.Of(Owner.OriginX, Owner.OriginY);
        }

        void Slide(List<StaticHandle> Handles, Microsoft.Xna.Framework.Vector3 Step)
        {
            if (Handles == null || (Step.X == 0f && Step.Z == 0f))
            {
                return;
            }

            Vector3 Delta = new Vector3(Step.X, Step.Y, Step.Z);
            for (int H = 0; H < Handles.Count; H++)
            {
                StaticReference Static = PhysicSimulation.Statics[Handles[H]];
                RigidPose Pose = Static.Pose;
                Pose.Position += Delta;
                Static.Pose = Pose;
                Static.UpdateBounds();
            }
        }

        void Slide(BodyHandle Handle, Microsoft.Xna.Framework.Vector3 Step)
        {
            if (Step.X == 0f && Step.Z == 0f)
            {
                return;
            }

            BodyReference Body = PhysicSimulation.Bodies[Handle];
            RigidPose Pose = Body.Pose;
            Pose.Position += new Vector3(Step.X, Step.Y, Step.Z);
            Body.Pose = Pose;
            Body.UpdateBounds();
        }

        public void Update()
        {
            if (!IsActive)
            {
                return;
            }

            Drive();
            UpdateParkour();
            PhysicSimulation.Timestep(TimeStep);
            Characters.UpdateSteps();
            CarryCharacters();
            ReadCharacters();
        }

        private void Start()
        {
            if (IsDisposed)
            {
                throw new ObjectDisposedException(nameof(PhysicsManager));
            }

            if (IsActive)
            {
                return;
            }

            Pool = new BufferPool();
            Characters = new CharacterControllers(Pool);
            // Map tiles are about 32 units across, so gravity is scaled up from a meter-sized -10.
            PhysicSimulation = Simulation.Create(Pool, new CharacterNarrowphaseCallbacks(Characters), new GravityIntegrator(new Vector3(0f, -CharacterMotion.Gravity, 0f)), new SolveDescription(8, 1));
            IsActive = true;
        }

        static List<BoxVolume> Blocking(IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings)
        {
            List<BoxVolume> ListSolids = new List<BoxVolume>();
            if (Furniture != null)
            {
                for (int F = 0; F < Furniture.Count; F++)
                {
                    FurnitureItem Box = Furniture[F];
                    if (Box != null && Box.BlocksBody())
                    {
                        ListSolids.Add(Box.Body);
                    }
                }
            }

            if (Buildings != null)
            {
                for (int B = 0; B < Buildings.Count; B++)
                {
                    BuildingItem Box = Buildings[B];
                    if (Box != null && Box.BlocksBody())
                    {
                        ListSolids.Add(Box.Body);
                    }
                }
            }

            return ListSolids;
        }

        private void ReplaceSolids(IList<BoxVolume> Solids)
        {
            if (!IsActive)
            {
                Start();
            }

            ClearSolids();
            if (Solids == null)
            {
                return;
            }

            for (int S = 0; S < Solids.Count; S++)
            {
                BoxVolume Placed = Solids[S];
                if (Placed.Width <= 0.01f || Placed.Height <= 0.01f || Placed.Length <= 0.01f)
                {
                    continue;
                }

                Box Shape = new Box(Placed.Width, Placed.Height, Placed.Length);
                Vector3 Center = new Vector3(Placed.Position.X, Placed.Position.Z + Placed.Height * 0.5f, Placed.Position.Y);
                Quaternion Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -Placed.Angle);
                StaticHandle Handle = PhysicSimulation.Statics.Add(new StaticDescription(new RigidPose(Center, Rotation), PhysicSimulation.Shapes.Add(Shape)));
                if (SolidHandles == null || SolidCount == SolidHandles.Length)
                {
                    int NewLength;
                    if (SolidHandles == null)
                    {
                        NewLength = 8;
                    }
                    else
                    {
                        NewLength = SolidHandles.Length * 2;
                    }
                    StaticHandle[] ArrayGrown = new StaticHandle[NewLength];
                    if (SolidHandles != null)
                    {
                        Array.Copy(SolidHandles, ArrayGrown, SolidCount);
                    }

                    SolidHandles = ArrayGrown;
                }

                SolidHandles[SolidCount] = Handle;
                SolidCount++;
            }
        }

        private void ClearSolids()
        {
            if (!IsActive)
            {
                return;
            }

            for (int S = 0; S < SolidCount; S++)
            {
                StaticHandle Handle = SolidHandles[S];
                TypedIndex ShapeIndex = PhysicSimulation.Statics.GetDirectReference(Handle).Shape;
                PhysicSimulation.Statics.Remove(Handle);
                PhysicSimulation.Shapes.RemoveAndDispose(ShapeIndex, Pool);
            }

            SolidCount = 0;
        }

        void Drive()
        {
            Microsoft.Xna.Framework.Vector2 Gust = Climate.Now.Wind;
            bool Windy = Gust.LengthSquared() >= 0.04f;
            Vector2 Wind;
            if (Windy)
            {
                Wind = new Vector2(Gust.X, Gust.Y);
            }
            else
            {
                Wind = Vector2.Zero;
            }
            foreach (KeyValuePair<PlayerCharacter, BodyHandle> Pair in CharacterBodies)
            {
                PlayerCharacter Who = Pair.Key;
                if (Who == null)
                {
                    continue;
                }
                if (Who.Movement.Parkour != null && Who.Movement.Parkour.IsActive)
                {
                    Who.Movement.WallBrace.Reset();
                    Characters.GetCharacterByBodyHandle(Pair.Value).TargetVelocity = Vector2.Zero;
                    continue;
                }

                if (Who.Movement.Seating.Active || Who.Movement.BedRest.Active || Who.Movement.Pickup.Active || Who.Movement.HandingItem)
                {
                    Who.Movement.WallBrace.Reset();
                    Characters.GetCharacterByBodyHandle(Pair.Value).TargetVelocity = Vector2.Zero;
                    BodyReference SeatedBody = PhysicSimulation.Bodies[Pair.Value];
                    SeatedBody.Velocity.Linear = new Vector3(0f, SeatedBody.Velocity.Linear.Y, 0f);
                    continue;
                }
                Vector2 Base = Vector2.Zero;
                Vector2 Held;
                if (Steered.Contains(Who) && Commanded.TryGetValue(Who, out Held))
                {
                    Base = Held;
                }
                Who.Movement.Locomotion.DesiredSpeed = Base.Length();

                if (Who.Movement.Swimming.Active)
                {
                    ref CharacterController Swimmer = ref Characters.GetCharacterByBodyHandle(Pair.Value);
                    BodyReference SwimBody = PhysicSimulation.Bodies[Pair.Value];
                    float SpeedLimit = Who.Movement.BaseMoveSpeed * .65f * Who.Movement.SwimPace;
                    Vector3 Forward = Swimmer.ViewDirection;
                    Forward.Y = 0f;
                    Forward = Vector3.Normalize(Forward);
                    Vector3 Right = new Vector3(Forward.Z, 0f, -Forward.X);
                    Vector3 Desired = Right * Base.X + Forward * Base.Y;
                    if (!Who.Movement.Body.CanSwim)
                    {
                        Desired = Vector3.Zero;
                    }
                    float Speed = Desired.Length();
                    Who.Movement.Swimming.Effort = Math.Clamp(Speed / Math.Max(1f, SpeedLimit), 0f, 1f);
                    if (Speed > SpeedLimit)
                    {
                        Desired *= SpeedLimit / Speed;
                    }
                    Vector3 Velocity = SwimBody.Velocity.Linear;
                    float Acceleration = 1f - MathF.Exp(-4f * TimeStep);
                    Velocity.X += (Desired.X - Velocity.X) * Acceleration;
                    Velocity.Z += (Desired.Z - Velocity.Z) * Acceleration;
                    Velocity.Y += CharacterMotion.Gravity * TimeStep;
                    SwimBody.Velocity.Linear = Velocity;
                    Swimmer.TargetVelocity = Vector2.Zero;
                    PhysicSimulation.Awakener.AwakenBody(Pair.Value);
                    continue;
                }

                if (!JumpMotion.UsesGroundBody(Who))
                {
                    Who.Movement.Jumping.Reset();
                }
                if (Who.Movement.Jumping.AdvanceLaunch(TimeStep))
                {
                    ref CharacterController Jumper = ref Characters.GetCharacterByBodyHandle(Pair.Value);
                    if (Jumper.Supported)
                    {
                        Jumper.TryJump = true;
                        PhysicSimulation.Awakener.AwakenBody(Pair.Value);
                    }
                }
                ref CharacterController AirCharacter = ref Characters.GetCharacterByBodyHandle(Pair.Value);
                if (!AirCharacter.Supported && JumpMotion.UsesGroundBody(Who))
                {
                    BodyReference AirBody = PhysicSimulation.Bodies[Pair.Value];
                    Vector3 Forward = AirCharacter.ViewDirection;
                    Vector3 Right = new Vector3(Forward.Z, 0f, -Forward.X);
                    Vector3 Desired = Right * Base.X + Forward * Base.Y;
                    Vector3 Velocity = AirBody.Velocity.Linear;
                    Microsoft.Xna.Framework.Vector2 AirVelocity = CharacterMotion.GetAirVelocity(new Microsoft.Xna.Framework.Vector2(Velocity.X, Velocity.Z), new Microsoft.Xna.Framework.Vector2(Desired.X, Desired.Z), Who.Movement.BaseMoveSpeed, TimeStep);
                    AirBody.Velocity.Linear = new Vector3(AirVelocity.X, Velocity.Y, AirVelocity.Y);
                }
                BodyReference MovingBody = PhysicSimulation.Bodies[Pair.Value];
                Vector3 BraceForward = AirCharacter.ViewDirection;
                Vector3 BraceRight = new Vector3(BraceForward.Z, 0f, -BraceForward.X);
                Who.Movement.WallBrace.ObservePhysics(this, Who, MovingBody.Velocity.Linear, BraceRight * Base.X + BraceForward * Base.Y, AirCharacter.Supported, TimeStep);
                Base *= Who.Movement.WallBrace.MovementScale;
                Who.Movement.Locomotion.DesiredSpeed = Base.Length();
                Vector2 Nudge = Vector2.Zero;
                if (Windy && !Climate.Roof(Who))
                {
                    ref CharacterController Character = ref Characters.GetCharacterByBodyHandle(Pair.Value);
                    Vector3 Forward = Character.ViewDirection;
                    Forward.Y = 0f;
                    if (Forward.LengthSquared() < 1e-4f)
                    {
                        Forward = new Vector3(0f, 0f, 1f);
                    }
                    else
                    {
                        Forward = Vector3.Normalize(Forward);
                    }

                    Vector3 Right = new Vector3(Forward.Z, 0f, -Forward.X);
                    float Along = Wind.X * Forward.X + Wind.Y * Forward.Z;
                    float Across = Wind.X * Right.X + Wind.Y * Right.Z;
                    Nudge = new Vector2(Across, Along) * 0.12f;
                    Character.TargetVelocity = Base + Nudge;
                }
                else
                {
                    ref CharacterController Character = ref Characters.GetCharacterByBodyHandle(Pair.Value);
                    Character.TargetVelocity = Base;
                }
            }

            Steered.Clear();
        }

        void CarryCharacters()
        {
            foreach (KeyValuePair<PlayerCharacter, BodyHandle> Pair in CharacterBodies)
            {
                PlayerCharacter Who = Pair.Key;
                if (Who == null)
                {
                    continue;
                }
        
                if (Who.Movement.Parkour != null && Who.Movement.Parkour.IsActive)
                {
                    continue;
                }
        
        
                BodyReference Body = PhysicSimulation.Bodies[Pair.Value];
                Vector3 Center = Body.Pose.Position;
                float WorldX;
                float WorldZ;
                WorldOf(Who, Center, out WorldX, out WorldZ);
                MapInfo Map = ChunkCross.At(WorldX, WorldZ);
                if (Map == null && Who.SharedMapContex != null)
                {
                    Map = Who.SharedMapContex.CurrentMapInfo;
                }
        
        
                if (Map == null)
                {
                    continue;
                }
        
        
                Microsoft.Xna.Framework.Vector3 Shift = ChunkOrigin.Shift(Map);
                float Height = Center.Y - CharacterCenter;
                Microsoft.Xna.Framework.Vector3 Feet = new Microsoft.Xna.Framework.Vector3(WorldX - Shift.X, WorldZ - Shift.Z, Height);
                bool Inland = Who.Movement.WasInWater || (Map.Water != null && Map.Water.Count > 0);
                bool Sea = Ocean.Covers(Map.Heights, Feet.X, Feet.Y);
                if (!Inland && !Sea)
                {
                    continue;
                }
        
        
                WaterShift Moved;
                if (Inland)
                {
                    Moved = WaterPlace.Move(Map.Water, Feet, WaterPlace.SwimBody, WaterPlace.CharacterDensity, Who.Movement.WasInWater, TimeStep, Map.Heights);
                }
                else
                {
                    Moved = new WaterShift();
                }
                bool OceanWater = false;
                if (!Moved.InWater && Sea)
                {
                    Moved = Ocean.Drift(Feet, Shift, Map.Heights, TimeStep);
                    OceanWater = true;
                }
        
                if (Moved.InWater && !OceanWater)
                {
                    Moved.Position.Z = Microsoft.Xna.Framework.MathHelper.Lerp(Height, Moved.Position.Z, 1f - MathF.Exp(-6f * TimeStep));
                }
        
                Who.Movement.Swimming.UpdateWater(Who, Map, Moved);
                if (!Who.Movement.Swimming.Active && (Who.Movement.Jumping.Airborne || Who.Movement.Jumping.Phase == JumpPhases.Rising))
                {
                    Who.Movement.WasInWater = Moved.InWater;
                    continue;
                }
        
                if (!Who.Movement.WasInWater && !Moved.InWater)
                {
                    continue;
                }
        
        
                if (Who.Movement.WasInWater && !Moved.InWater)
                {
                    Moved.Position.Z = Math.Max(Moved.Position.Z, HeightField.Feet(Map, Moved.Position.X, Moved.Position.Y));
                }
        
        
                float MovedX = Moved.Position.X + Shift.X;
                float MovedZ = Moved.Position.Y + Shift.Z;
                MapInfo Landed;

                MapInfo SelectedMapInfo = ChunkCross.At(MovedX, MovedZ);

                if (SelectedMapInfo != null)
                {
                    Landed = SelectedMapInfo;
                }
                else
                {
                    Landed = Map;
                }
                if (!Landed.ViewReady)
                {
                    Landed.Physics = this;
                    WorldStream.OpenView(Landed);
                }
        
        
                if (Who.SharedMapContex != null)
                {
                    ChunkCross.Settle(Who, MovedX, MovedZ, Moved.Position.Z);
                }
                else
                {
                    Who.Position = Moved.Position;
                }
        
        
                Who.Movement.WasInWater = Moved.InWater;
                float Above;
                if (Moved.InWater)
                {
                    Above = Moved.Surface - Moved.Position.Z;
                }
                else
                {
                    Above = 0f;
                }
                WaterPlace.Soak(ref Who.Movement.WetLine, ref Who.Movement.WetAmount, Moved.InWater, Above, TimeStep);
                Microsoft.Xna.Framework.Vector3 NotedShift = ChunkOrigin.Shift(Landed);
                Microsoft.Xna.Framework.Vector2 After = new Microsoft.Xna.Framework.Vector2(MovedX - NotedShift.X, MovedZ - NotedShift.Z);
                if (Landed.Tracks != null)
                {
                    Landed.Tracks.Note(Who, After, Moved.InWater, false, TimeStep, NotedShift);
                }
        
        
                Body.Pose.Position = ToPhysics(Who);
                NoteBody(Who);
                if (Moved.InWater)
                {
                    Body.Velocity.Linear = new Vector3(Body.Velocity.Linear.X, 0f, Body.Velocity.Linear.Z);
                }
        
                PhysicSimulation.Awakener.AwakenBody(Pair.Value);
            }
        }

        void ReadCharacters()
        {
            foreach (KeyValuePair<PlayerCharacter, BodyHandle> Pair in CharacterBodies)
            {
                bool TerrainSupport = false;
                BodyReference Body = PhysicSimulation.Bodies[Pair.Value];
                Vector3 Center = Body.Pose.Position;
                float WorldX;
                float WorldY;
                WorldOf(Pair.Key, Center, out WorldX, out WorldY);
                float Height = Center.Y - CharacterCenter;
                MapInfo Under = ChunkCross.At(WorldX, WorldY);
                if (Under != null && !Under.ViewReady)
                {
                    Under.Physics = this;
                    WorldStream.OpenView(Under);
                }

                if (Under != null && Under.Heights != null && Under.MapMapContainer != null)
                {
                    float LocalX = WorldX - Under.MapMapContainer.OffsetX;
                    float LocalY = WorldY - Under.MapMapContainer.OffsetY;
                    float Ground = HeightField.Feet(Under, LocalX, LocalY);
                    if (Height < Ground - 1f && !WaterPlace.Over(Under, LocalX, LocalY))
                    {
                        TerrainSupport = true;
                        float HeightAdjustment;

                        if (Wading(Under, LocalX, LocalY, Ground))
                        {
                            HeightAdjustment = 0.2f;
                        }
                        else
                        {
                            HeightAdjustment = HeightField.StandClearance;
                        }

                        Height = Ground + (HeightAdjustment);
                        Center.Y = Height + CharacterCenter;
                        Body.Pose.Position = Center;
                        Vector3 Velocity = Body.Velocity.Linear;
                        if (Velocity.Y < 0f)
                        {
                            Velocity.Y = 0f;
                            Body.Velocity.Linear = Velocity;
                        }
                    }
                }
                if (Pair.Key.SharedMapContex == null)
                {
                    Pair.Key.Position = new Microsoft.Xna.Framework.Vector3(WorldX, WorldY, Height);
                }
                else
                {
                    ChunkCross.Settle(Pair.Key, WorldX, WorldY, Height);
                }
                ref CharacterController ContactCharacter = ref Characters.GetCharacterByBodyHandle(Pair.Value);
                Pair.Key.Movement.Jumping.Observe(Pair.Key, ContactCharacter.Supported || TerrainSupport, Body.Velocity.Linear.Y, TimeStep);
            }
        }

        static bool Wading(MapInfo Map, float LocalX, float LocalY, float Ground)
        {
            if (Map == null || Map.Water == null)
            {
                return false;
            }

            for (int W = 0; W < Map.Water.Count; W++)
            {
                WaterVolume Volume = Map.Water[W];
                float Surface;
                Microsoft.Xna.Framework.Vector2 Flow;
                if (Volume != null && Volume.Footprint(LocalX, LocalY, out Surface, out Flow) && Surface > Ground - 0.5f)
                {
                    return true;
                }
            }

            return false;
        }

        Vector3 ToPhysics(PlayerCharacter Who)
        {
            Microsoft.Xna.Framework.Vector3 Feet = Who.Position;
            MapInfo Map;
            if (Who.SharedMapContex == null)
            {
                Map = null;
            }
            else
            {
                Map = Who.SharedMapContex.CurrentMapInfo;
            }
            Microsoft.Xna.Framework.Vector3 Shift = SimOrigin.Shift(Map);
            return new Vector3(Feet.X + Shift.X, Feet.Z + CharacterCenter, Feet.Y + Shift.Z);
        }

        void NoteBody(PlayerCharacter Who)
        {
            if (Who == null)
            {
                return;
            }

            MapInfo Map;
            if (Who.SharedMapContex == null)
            {
                Map = null;
            }
            else
            {
                Map = Who.SharedMapContex.CurrentMapInfo;
            }
            BodyFrames[Who] = SimOrigin.Of(Map);
        }

        void WorldOf(PlayerCharacter Who, Vector3 Center, out float WorldX, out float WorldZ)
        {
            SimOrigin.Frame Basis;
            if (Who == null || !BodyFrames.TryGetValue(Who, out Basis))
            {
                MapInfo Map;
                if (Who == null || Who.SharedMapContex == null)
                {
                    Map = null;
                }
                else
                {
                    Map = Who.SharedMapContex.CurrentMapInfo;
                }
                Basis = SimOrigin.Of(Map);
            }

            WorldX = Center.X - Basis.Park + (float)Basis.X;
            WorldZ = Center.Z + (float)Basis.Z;
        }

        static int Fingerprint(IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings)
        {
            unchecked
            {
                int Hash = 17;
                Hash = StampFurniture(Hash, Furniture);
                Hash = StampBuildings(Hash, Buildings);
                return Hash;
            }
        }

        static int StampFurniture(int Hash, IList<FurnitureItem> Boxes)
        {
            if (Boxes == null)
            {
                return Hash;
            }

            Hash = Hash * 31 + Boxes.Count;
            for (int B = 0; B < Boxes.Count; B++)
            {
                FurnitureItem Box = Boxes[B];
                if (Box == null)
                {
                    continue;
                }

                Hash = StampVolume(Hash, Box.Body);
                Hash = Hash * 31 + (int)Box.Kind;
            }

            return Hash;
        }

        static int StampBuildings(int Hash, IList<BuildingItem> Boxes)
        {
            if (Boxes == null)
            {
                return Hash;
            }

            Hash = Hash * 31 + Boxes.Count;
            for (int B = 0; B < Boxes.Count; B++)
            {
                BuildingItem Box = Boxes[B];
                if (Box == null)
                {
                    continue;
                }

                Hash = StampVolume(Hash, Box.Body);
                Hash = Hash * 31 + (int)Box.Kind;
            }

            return Hash;
        }

        static int StampVolume(int Hash, BoxVolume Box)
        {
            Hash = Hash * 31 + Box.Position.GetHashCode();
            Hash = Hash * 31 + Box.Width.GetHashCode();
            Hash = Hash * 31 + Box.Height.GetHashCode();
            Hash = Hash * 31 + Box.Length.GetHashCode();
            return Hash * 31 + Box.Angle.GetHashCode();
        }

        private struct GravityIntegrator : IPoseIntegratorCallbacks
        {
            public Vector3 Gravity;
            private Vector3Wide GravityWideDt;

            public readonly AngularIntegrationMode AngularIntegrationMode => AngularIntegrationMode.Nonconserving;

            public readonly bool AllowSubstepsForUnconstrainedBodies => false;

            public readonly bool IntegrateVelocityForKinematics => false;

            public GravityIntegrator(Vector3 Gravity)
            {
                this.Gravity = Gravity;
                GravityWideDt = default;
            }

            public void Initialize(Simulation Simulation)
            {
            }

            public void PrepareForIntegration(float Dt)
            {
                GravityWideDt = Vector3Wide.Broadcast(Gravity * Dt);
            }

            public void IntegrateVelocity(System.Numerics.Vector<int> BodyIndices, Vector3Wide Position, QuaternionWide Orientation, BodyInertiaWide LocalInertia,
                System.Numerics.Vector<int> IntegrationMask, int WorkerIndex, System.Numerics.Vector<float> Dt, ref BodyVelocityWide Velocity)
            {
                Velocity.Linear += GravityWideDt;
            }
        }
    }
}
