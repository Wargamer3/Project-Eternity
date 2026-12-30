using System;
using System.Collections.Generic;
using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.CollisionDetection;
using BepuPhysics.Constraints;
using BepuPhysics.Trees;
using BepuUtilities;
using BepuUtilities.Memory;
using Physics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal struct TraversalSurfaceHit : IRayHitHandler
    {
        public CollidableReference Collider;
        public bool Hit;
        public float Distance;
        public Vector3 Normal;

        public bool AllowTest(CollidableReference Collidable)
        {
            return Collidable.Equals(Collider);
        }

        public bool AllowTest(CollidableReference Collidable, int ChildIndex)
        {
            return true;
        }

        public void OnRayHit(in RayData Ray, ref float MaximumT, float T, in Vector3 HitNormal, CollidableReference Collidable, int ChildIndex)
        {
            Hit = true;
            Distance = T;
            Normal = HitNormal;
            MaximumT = T;
        }
    }

    /// <summary>
    /// Bepu 2 world for characters and placed solids. Map triangles are the floor.
    /// </summary>
    public class PhysicsManager : IDisposable
    {
        private const float TimeStep = 1f / 60f;

        internal const int ForestCellSize = 256;
        readonly Dictionary<MapInfo, HashSet<Microsoft.Xna.Framework.Point>> DicForestCells;

        public const float CharacterRadius = 8f;
        internal const float CharacterLength = 1.70f * PracticeMath.UnitsPerMeter;
        private const float CharacterMass = 20f;
        // The most force a character's legs push its body with along the ground, to speed it up or to brake it.
        private const float CharacterHorizontalForce = 3000f;
        // On a roof most of the usual one only holds the body up on the slope.
        private const float RoofHorizontalForce = 6500f;
        internal const float CharacterMargin = 1f;
        // How far from the middle of a body the wall beside it is at most.
        public const float WallReach = CharacterRadius + CharacterMargin + 3f;
        private const float CharacterCenter = CharacterLength * 0.5f;
        // How tall the body is crouched and on its belly: it goes under the lowest ceilings the paths cross that way.
        private const float CrouchedLength = NavMeshLimits.CrouchHeight - CharacterMargin * 2f;
        private const float LyingLength = NavMeshLimits.CrawlHeight - CharacterMargin * 2f;
        internal const float CharacterStepHeight = 10f;
        // Boards with worn edges stand along the ridge of a roof, over the feet of a body that comes up its slope.
        private const float RoofStepHeight = 13f;
        private const float RoofStepReach = 2.5f;
        // The ground of a foot is looked for from this much above the feet, that far down: on a steep roof, one foot is much lower than the other.
        private const float FootLift = 12f;
        private const float FootDrop = 44f;
        private const float DeepestStep = 16f;
        private const float LevelGround = .87f;
        // How fast a body goes down on what it lands on when it slides on it, in units a second.
        private const float SlowestSlide = 6f;
        // The steepest slope a body stands on.
        private const float SteepestSlope = MathF.PI * 0.3f;
        private const float SteepestRoof = MathF.PI * 0.36f;
        // How much of its normal points up in the steepest surface that carries a foot: the tiles of a roof aren't even.
        private const float SteepestFoothold = .5f;
        // How far inside the ground the body of a standing creature can be, in world units.
        private const float RestingDepth = 1f;
        private static readonly Vector3[] ArrayWallDirection;

        private BufferPool Pool;
        private Simulation PhysicSimulation;
        private CharacterControllers Characters;
        private readonly Dictionary<PlayerCharacter, BodyHandle> DicBodyByCharacter;
        // How tall the body of each of them is now.
        private readonly Dictionary<PlayerCharacter, float> DicLengthByCharacter;
        // The creature each creature shares its space with, for those that share one.
        private readonly Dictionary<PlayerCharacter, PlayerCharacter> DicSharerByCreature;
        private readonly Dictionary<PlayerCharacter, Vector2> Commanded;
        private readonly HashSet<PlayerCharacter> Steered;
        private StaticHandle[] MapMeshHandles;
        private int MapMeshCount;
        private List<StaticHandle> ListSolidHandle;
        private int SolidStamp;
        private bool IsActive;
        private bool IsDisposed;
        private readonly Dictionary<MapInfo, List<StaticHandle>> DicTerrainMeshHandleByChunk;
        private readonly Dictionary<MapInfo, List<StaticHandle>> DicScatteredSolidHandleByChunk;
        private readonly Dictionary<TreeTrunkCollider, TrunkHull> DicTrunkHulls;
        private RoofShapes Roofs;
        private readonly List<WaitingRoofs> ListWaitingRoofs;
        private readonly Dictionary<MapInfo, int> ChunkSolidStamp;
        private readonly Dictionary<Structure, List<StaticHandle>> DicSolidHandleByStructure;
        private readonly Dictionary<Structure, int> StructureSolidStamp;
        // What each building was when its solids were last compared. Every change of a piece raises the revision of its building.
        private readonly Dictionary<Structure, int> DicCheckedStateByStructure;
        // The cells that hold trees next to someone in the chunk being compared.
        private readonly HashSet<Microsoft.Xna.Framework.Point> SetChunkCell;
        private readonly Dictionary<MapInfo, SimOrigin.Frame> ChunkFrames;
        private readonly Dictionary<Structure, SimOrigin.Frame> StructureFrames;
        private readonly Dictionary<PlayerCharacter, SimOrigin.Frame> BodyFrames;
        private readonly List<MapInfo> RebaseChunks;
        private readonly List<Structure> RebaseStructures;
        private readonly List<PlayerCharacter> RebasePeople;
        private readonly List<Structure> ListNearStructure;
        private readonly List<Structure> ListFarStructure;
        private readonly HashSet<Structure> NearStructure;
        // The solids of the spell barriers of the encounter, kept with the standing sections and the chunk shift they were added with.
        private readonly Dictionary<SpellBarrier, BarrierSolids> DicSolidsByBarrier;
        private readonly List<SpellBarrier> ListGoneBarrier;

        static PhysicsManager()
        {
            const float Diagonal = .70710678f;
            ArrayWallDirection = new Vector3[]
            {
                Vector3.UnitX, -Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitZ,
                new Vector3(Diagonal, 0f, Diagonal), new Vector3(Diagonal, 0f, -Diagonal),
                new Vector3(-Diagonal, 0f, Diagonal), new Vector3(-Diagonal, 0f, -Diagonal),
            };
        }

        public PhysicsManager()
        {
            DicForestCells = new Dictionary<MapInfo, HashSet<Microsoft.Xna.Framework.Point>>();
            DicBodyByCharacter = new Dictionary<PlayerCharacter, BodyHandle>();
            DicLengthByCharacter = new Dictionary<PlayerCharacter, float>();
            DicSharerByCreature = new Dictionary<PlayerCharacter, PlayerCharacter>();
            Commanded = new Dictionary<PlayerCharacter, Vector2>();
            Steered = new HashSet<PlayerCharacter>();
            DicTerrainMeshHandleByChunk = new Dictionary<MapInfo, List<StaticHandle>>();
            DicScatteredSolidHandleByChunk = new Dictionary<MapInfo, List<StaticHandle>>();
            DicTrunkHulls = new Dictionary<TreeTrunkCollider, TrunkHull>();
            ListWaitingRoofs = new List<WaitingRoofs>();
            ListSolidHandle = new List<StaticHandle>();
            ChunkSolidStamp = new Dictionary<MapInfo, int>();
            DicSolidHandleByStructure = new Dictionary<Structure, List<StaticHandle>>();
            StructureSolidStamp = new Dictionary<Structure, int>();
            DicCheckedStateByStructure = new Dictionary<Structure, int>();
            SetChunkCell = new HashSet<Microsoft.Xna.Framework.Point>();
            ChunkFrames = new Dictionary<MapInfo, SimOrigin.Frame>();
            StructureFrames = new Dictionary<Structure, SimOrigin.Frame>();
            BodyFrames = new Dictionary<PlayerCharacter, SimOrigin.Frame>();
            RebaseChunks = new List<MapInfo>();
            RebaseStructures = new List<Structure>();
            RebasePeople = new List<PlayerCharacter>();
            ListNearStructure = new List<Structure>();
            ListFarStructure = new List<Structure>();
            NearStructure = new HashSet<Structure>();
            DicSolidsByBarrier = new Dictionary<SpellBarrier, BarrierSolids>();
            ListGoneBarrier = new List<SpellBarrier>();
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

            foreach (PlayerCharacter CharacterToReset in DicBodyByCharacter.Keys)
            {
                CharacterToReset.Movement.WallRun.Reset();
                CharacterToReset.Movement.WallBrace.Reset();
                if (CharacterToReset.Movement.Parkour != null)
                {
                    CharacterToReset.Movement.Parkour.Cancel("Physics world reset");
                    CharacterToReset.Movement.Parkour.Driving = false;
                }
                CharacterToReset.Movement.BodyPhysics = null;
            }

            DicBodyByCharacter.Clear();
            DicLengthByCharacter.Clear();
            Commanded.Clear();
            Steered.Clear();
            DicTerrainMeshHandleByChunk.Clear();
            DicScatteredSolidHandleByChunk.Clear();
            DicForestCells.Clear();
            ListWaitingRoofs.Clear();
            Roofs = null;
            ChunkSolidStamp.Clear();
            DicSolidHandleByStructure.Clear();
            StructureSolidStamp.Clear();
            DicCheckedStateByStructure.Clear();
            DicSolidsByBarrier.Clear();
            ChunkFrames.Clear();
            StructureFrames.Clear();
            BodyFrames.Clear();
            MapMeshHandles = null;
            MapMeshCount = 0;
            ListSolidHandle = new List<StaticHandle>();
            SolidStamp = 0;
            if (IsActive)
            {
                foreach (TrunkHull CachedHull in DicTrunkHulls.Values)
                {
                    CachedHull.Shape.Dispose(Pool);
                }
                DicTrunkHulls.Clear();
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
            foreach (List<StaticHandle> ListTerrainMeshHandle in DicTerrainMeshHandleByChunk.Values)
            {
                foreach (StaticHandle ActiveHandle in ListTerrainMeshHandle)
                {
                    Terrain.Add(ActiveHandle.Value);
                }
            }

            foreach (List<StaticHandle> ListScatteredSolidHandle in DicScatteredSolidHandleByChunk.Values)
            {
                foreach (StaticHandle ActiveHandle in ListScatteredSolidHandle)
                {
                    Scattered.Add(ActiveHandle.Value);
                }
            }

            foreach (List<StaticHandle> ListStructureSolidHandle in DicSolidHandleByStructure.Values)
            {
                foreach (StaticHandle ActiveHandle in ListStructureSolidHandle)
                {
                    Built.Add(ActiveHandle.Value);
                }
            }

            foreach (StaticHandle ActiveHandle in ListSolidHandle)
            {
                Old.Add(ActiveHandle.Value);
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

            foreach (KeyValuePair<PlayerCharacter, BodyHandle> ActiveBody in DicBodyByCharacter)
            {
                RigidPose Pose = PhysicSimulation.Bodies[ActiveBody.Value].Pose;
                ColliderOutline Outline = new ColliderOutline();
                Outline.World = Cube(new Vector3(CharacterRadius * 2f, DicLengthByCharacter[ActiveBody.Key], CharacterRadius * 2f), Pose.Orientation, Pose.Position);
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
            if (Chunk == null || !DicTerrainMeshHandleByChunk.TryGetValue(Chunk, out List<StaticHandle> ListHandles))
            {
                return;
            }

            RemoveHandles(ListHandles);
            DicTerrainMeshHandleByChunk.Remove(Chunk);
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

            Mesh Shape = PreparedGroundMesh.CreateMesh(Vertices, Indices, Shift, Pool);
            HoldChunkMesh(Chunk, Shape, new Vector3(0f, 0f, 0f));
        }

        // The ground of a chunk, already built away from the simulation. Shift places it, as it does the vertices of AddChunkMesh.
        public void AddPreparedGround(MapInfo Chunk, PreparedGroundMesh Ground, Microsoft.Xna.Framework.Vector3 Shift)
        {
            if (!IsActive)
            {
                Start();
            }

            Mesh Shape = new Mesh(new Span<byte>(Ground.GetMesh()), Pool);
            HoldChunkMesh(Chunk, Shape, new Vector3(Shift.X, Shift.Y, Shift.Z));
        }

        void HoldChunkMesh(MapInfo Chunk, Mesh Shape, Vector3 Position)
        {
            StaticHandle Handle = PhysicSimulation.Statics.Add(new StaticDescription(Position, PhysicSimulation.Shapes.Add(Shape)));
            if (!DicTerrainMeshHandleByChunk.TryGetValue(Chunk, out List<StaticHandle> ListHandles))
            {
                ListHandles = new List<StaticHandle>();
                DicTerrainMeshHandleByChunk.Add(Chunk, ListHandles);
            }

            ListHandles.Add(Handle);
            NoteChunk(Chunk);
        }

        public bool HoldsChunk(MapInfo Chunk)
        {
            return Chunk != null && DicTerrainMeshHandleByChunk.ContainsKey(Chunk);
        }

        public void DetachChunk(MapInfo Chunk)
        {
            ClearChunkMeshes(Chunk);
            ClearChunkSolids(Chunk);
        }

        public bool Drives(PlayerCharacter Who)
        {
            return Who != null && DicBodyByCharacter.ContainsKey(Who);
        }

        public void Adopt(PlayerCharacter Who)
        {
            if (Who == null || DicBodyByCharacter.ContainsKey(Who))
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

            BodyHandle Handle = AddCharacterBody(ToPhysics(Who));
            DicBodyByCharacter.Add(Who, Handle);
            DicLengthByCharacter.Add(Who, CharacterLength);
            Who.Movement.BodyPhysics = this;
            NoteBody(Who);
        }

        private BodyHandle AddCharacterBody(Vector3 Center)
        {
            Cylinder Shape = new Cylinder(CharacterRadius, CharacterLength);
            TypedIndex ShapeIndex = PhysicSimulation.Shapes.Add(Shape);
            BodyHandle Handle = PhysicSimulation.Bodies.Add(BodyDescription.CreateDynamic(
                Center,
                new BodyInertia { InverseMass = 1f / CharacterMass },
                new CollidableDescription(ShapeIndex, CharacterMargin, float.MaxValue, ContinuousDetection.Passive),
                -1f));
            ref CharacterController Character = ref Characters.AllocateCharacter(Handle);
            Character.LocalUp = new Vector3(0f, 1f, 0f);
            Character.ViewDirection = new Vector3(0f, 0f, 1f);
            Character.CosMaximumSlope = MathF.Cos(SteepestSlope);
            Character.JumpVelocity = CharacterMotion.JumpVelocity;
            Character.MaximumHorizontalForce = CharacterHorizontalForce;
            Character.MaximumVerticalForce = 8000f;
            Character.MinimumSupportDepth = CharacterRadius * -0.01f;
            Character.MinimumSupportContinuationDepth = -CharacterMargin;
            Character.MaximumStepHeight = CharacterStepHeight;
            Character.StepReach = 0f;
            Character.FootOffset = CharacterCenter;
            return Handle;
        }

        internal static void WarmTerrainContacts()
        {
            // Bepu specializes contact generation and solving on first use. Cross a terrain seam
            // during loading so a character first straddling two triangles does not compile them in play.
            using (PhysicsManager Preview = new PhysicsManager())
            {
                Microsoft.Xna.Framework.Vector3[] ArrayCorners =
                {
                    new Microsoft.Xna.Framework.Vector3(-64f, 0f, -64f),
                    new Microsoft.Xna.Framework.Vector3(64f, 4f, -64f),
                    new Microsoft.Xna.Framework.Vector3(64f, 0f, 64f),
                    new Microsoft.Xna.Framework.Vector3(-64f, 6f, 64f)
                };
                Preview.AddMapMesh(ArrayCorners, new int[] { 0, 1, 2, 0, 2, 3 });
                BodyHandle Walker = Preview.AddCharacterBody(new Vector3(-16f, CharacterCenter + 6f, 0f));
                // Exercise the first downward cylinder sweep onto a terrain mesh while the world loads.
                ref CharacterController WalkingCharacter = ref Preview.Characters.GetCharacterByBodyHandle(Walker);
                WalkingCharacter.TargetVelocity = Vector2.UnitY;
                WalkingCharacter.WasSupported = true;
                Preview.Characters.UpdateSteps();
                WalkingCharacter.TargetVelocity = Vector2.Zero;
                // A planted foot across the crease and a grazing foot at the outer edge produce different contact counts.
                Preview.CrossTerrainSeam(Walker, 16, 1, CharacterCenter);
                Preview.CrossTerrainSeam(Walker, 80, 2, CharacterCenter + 2f);
                // A populated static tree also exercises Bepu's broad-phase partitioning.
                TypedIndex BoxShape = Preview.PhysicSimulation.Shapes.Add(new Box(1f, 1f, 1f));
                for (int Z = 0; Z < 8; Z++)
                {
                    for (int X = 0; X < 8; X++)
                    {
                        Vector3 Center = new Vector3(128f + X * 8f, 0f, Z * 8f);
                        Preview.PhysicSimulation.Statics.Add(new StaticDescription(Center, BoxShape));
                    }
                }
                // The first step onto a bridge also uses a box-cylinder contact and a box sweep.
                TypedIndex DeckShape = Preview.PhysicSimulation.Shapes.Add(new Box(32f, 2f, 32f));
                Preview.PhysicSimulation.Statics.Add(new StaticDescription(new Vector3(320f, 0f, 0f), DeckShape));
                // Foot planting sweeps a sphere against both the ground mesh and the deck box.
                Preview.ProbeFootSupport(Walker, new Vector3(0f, 12f, 0f));
                Preview.ProbeFootSupport(Walker, new Vector3(320f, 12f, 0f));
                BodyReference WalkerBody = Preview.PhysicSimulation.Bodies[Walker];
                WalkerBody.Awake = true;
                WalkerBody.Pose.Position = new Vector3(320f, CharacterCenter + 0.9f, 0f);
                WalkerBody.Velocity.Linear = Vector3.Zero;
                WalkingCharacter.TargetVelocity = Vector2.UnitY;
                WalkingCharacter.WasSupported = true;
                Preview.Characters.UpdateSteps();
                // Warm the movement and step dispatch on this disposable world.
                Preview.Update();
            }
        }

        private void CrossTerrainSeam(BodyHandle Walker, int Extent, int Spacing, float CenterHeight)
        {
            BodyReference Body = PhysicSimulation.Bodies[Walker];
            for (int X = -Extent; X <= Extent; X += Spacing)
            {
                Body.Pose.Position = new Vector3(X, CenterHeight, 0f);
                Body.Velocity.Linear = Vector3.Zero;
                PhysicSimulation.Timestep(TimeStep);
            }
        }

        public void Release(PlayerCharacter Who)
        {
            if (Who == null || !IsActive || !DicBodyByCharacter.TryGetValue(Who, out BodyHandle Handle))
            {
                return;
            }

            if (Who.Movement.Parkour != null && Who.Movement.Parkour.Driving)
            {
                Who.Movement.Parkour.Cancel("Character released");
                EndParkour(Who, Handle);
            }
            DicBodyByCharacter.Remove(Who);
            DicLengthByCharacter.Remove(Who);
            BodyFrames.Remove(Who);
            DicSharerByCreature.Remove(Who);
            Commanded.Remove(Who);
            Steered.Remove(Who);
            Who.Movement.BodyPhysics = null;
            Who.Movement.WallRun.Reset();
            StopPassing(Handle);
            TypedIndex Shape = PhysicSimulation.Bodies[Handle].Collidable.Shape;
            PhysicSimulation.Shapes.Remove(Shape);
            PhysicSimulation.Bodies.Remove(Handle);
            Characters.RemoveCharacterByBodyHandle(Handle);
        }

        // How high the middle of the body is above its feet.
        private float GetCenterHeight(PlayerCharacter Who)
        {
            if (DicLengthByCharacter.TryGetValue(Who, out float Length))
            {
                return Length * .5f;
            }

            return CharacterCenter;
        }

        private static float GetLength(Pose BodyPose)
        {
            if (BodyPose == Pose.Crouch)
            {
                return CrouchedLength;
            }

            if (BodyPose == Pose.Crawl)
            {
                return LyingLength;
            }

            return CharacterLength;
        }

        // Whether nothing above the body keeps it from taking the pose where it is.
        public bool HasRoomFor(PlayerCharacter Who, Pose WantedPose)
        {
            if (!IsActive || !DicLengthByCharacter.TryGetValue(Who, out float Length))
            {
                return true;
            }

            float Rise = GetLength(WantedPose) - Length;
            if (Rise <= 0f)
            {
                return true;
            }

            ParkourHit Ceiling = new ParkourHit();
            Ceiling.Self = DicBodyByCharacter[Who];
            Ceiling.StaticOnly = true;
            Cylinder Shape = new Cylinder(CharacterRadius - .5f, Length - 1f);
            Vector3 Center = PhysicSimulation.Bodies[DicBodyByCharacter[Who]].Pose.Position + Vector3.UnitY * .5f;
            PhysicSimulation.Sweep(Shape, new RigidPose(Center), new BodyVelocity(Vector3.UnitY * Rise), 1f, Pool, ref Ceiling);
            return !Ceiling.Hit || Ceiling.Overlap;
        }

        // The body is as low as its pose, to go under what it has room for. It only gets taller again where there is room.
        private void FitBodyToPose(PlayerCharacter Who, BodyHandle Handle)
        {
            float Length = DicLengthByCharacter[Who];
            float WantedLength = GetLength(Who.Movement.CurrentPose);
            if (WantedLength == Length || !HasRoomFor(Who, Who.Movement.CurrentPose))
            {
                return;
            }

            BodyReference Body = PhysicSimulation.Bodies[Handle];
            TypedIndex PreviousShape = Body.Collidable.Shape;
            Body.Pose.Position.Y += (WantedLength - Length) * .5f;
            Body.SetShape(PhysicSimulation.Shapes.Add(new Cylinder(CharacterRadius, WantedLength)));
            PhysicSimulation.Shapes.Remove(PreviousShape);
            ref CharacterController Controller = ref Characters.GetCharacterByBodyHandle(Handle);
            Controller.FootOffset = WantedLength * .5f;
            DicLengthByCharacter[Who] = WantedLength;
            PhysicSimulation.Awakener.AwakenBody(Handle);
        }

        /// <summary>The body of the creature passes through the other creature's, until it stops passing.</summary>
        public void PassThrough(PlayerCharacter Who, PlayerCharacter PassedCreature)
        {
            if (DicBodyByCharacter.ContainsKey(Who) && DicBodyByCharacter.ContainsKey(PassedCreature))
            {
                Characters.IgnoredContacts.Add(GetBody(DicBodyByCharacter[Who]), GetBody(DicBodyByCharacter[PassedCreature]));
            }
        }

        /// <summary>The body of the creature passes through the solids of the barrier, until it stops passing.</summary>
        public void PassThrough(PlayerCharacter Who, SpellBarrier PassedBarrier)
        {
            if (!DicBodyByCharacter.ContainsKey(Who) || !DicSolidsByBarrier.ContainsKey(PassedBarrier))
            {
                return;
            }

            foreach (StaticHandle BarrierSolid in DicSolidsByBarrier[PassedBarrier].ListHandle)
            {
                Characters.IgnoredContacts.Add(GetBody(DicBodyByCharacter[Who]), new CollidableReference(BarrierSolid));
            }
        }

        /// <summary>The body of the creature meets the others and the solids again.</summary>
        public void StopPassing(PlayerCharacter Who)
        {
            if (DicBodyByCharacter.ContainsKey(Who))
            {
                StopPassing(DicBodyByCharacter[Who]);
                PlayerCharacter Sharer;
                if (DicSharerByCreature.TryGetValue(Who, out Sharer))
                {
                    PassThrough(Who, Sharer);
                }
            }
        }

        private void StopPassing(BodyHandle Handle)
        {
            Characters.IgnoredContacts.Clear(GetBody(Handle));
        }

        /// <summary>The bodies of the two creatures go through each other from now on, whatever else theirs do, as they share a space. Null: the creature shares it no longer.</summary>
        public void ShareSpace(PlayerCharacter Who, PlayerCharacter Sharer)
        {
            PlayerCharacter LastSharer;
            DicSharerByCreature.TryGetValue(Who, out LastSharer);
            if (LastSharer == Sharer)
            {
                return;
            }

            DicSharerByCreature.Remove(Who);
            if (Sharer == null)
            {
                StopPassing(Who);
                return;
            }

            DicSharerByCreature.Add(Who, Sharer);
            PassThrough(Who, Sharer);
        }

        private static CollidableReference GetBody(BodyHandle Handle)
        {
            return new CollidableReference(CollidableMobility.Dynamic, Handle);
        }

        public void Steer(PlayerCharacter Who, Microsoft.Xna.Framework.Vector3 MapDirection, float Speed)
        {
            if (Who != null && Who.Movement.Parkour != null && Who.Movement.Parkour.IsActive)
            {
                return;
            }
            if (!IsActive || !DicBodyByCharacter.TryGetValue(Who, out BodyHandle Handle))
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

        // The body takes the speed it is steered at this fast, instead of at the pace of a stroll, as a fighter that sets off, stops or dodges. One in the air keeps its speed.
        public void HastenSteps(PlayerCharacter Who, float Acceleration, float Seconds)
        {
            if (!IsActive || !DicBodyByCharacter.TryGetValue(Who, out BodyHandle Handle))
            {
                return;
            }

            ref CharacterController Character = ref Characters.GetCharacterByBodyHandle(Handle);
            if (!Character.Supported)
            {
                return;
            }

            BodyReference Body = PhysicSimulation.Bodies[Handle];
            Vector3 Change = Character.ViewDirection * Character.TargetVelocity.Y - Body.Velocity.Linear;
            Change.Y = 0f;
            float ChangeSpeed = Change.Length();
            float MaximumChange = Acceleration * Seconds;
            if (ChangeSpeed > MaximumChange)
            {
                Change *= MaximumChange / ChangeSpeed;
            }

            Body.Velocity.Linear += Change;
        }

        public float HorizontalSpeed(PlayerCharacter Who)
        {
            if (!IsActive || Who == null || !DicBodyByCharacter.TryGetValue(Who, out BodyHandle Handle))
            {
                return 0f;
            }

            Vector3 Linear = PhysicSimulation.Bodies[Handle].Velocity.Linear;
            return MathF.Sqrt(Linear.X * Linear.X + Linear.Z * Linear.Z);
        }

        // The fastest a character's body can be steered along the ground and still come to rest within the distance:
        // it moves one more step at that speed, then its legs brake it with all their force.
        public float GetStoppingSpeed(float Distance)
        {
            float Braking = CharacterHorizontalForce / CharacterMass;
            float StepBraking = Braking * TimeStep;
            return MathF.Sqrt(StepBraking * StepBraking + 2f * Braking * Distance) - StepBraking;
        }

        public bool Jump(PlayerCharacter Who)
        {
            if (Who.Movement.Jumping.Airborne && IsActive && DicBodyByCharacter.TryGetValue(Who, out BodyHandle AirHandle))
            {
                BodyReference Runner = PhysicSimulation.Bodies[AirHandle];
                if (Who.Movement.WallRun.Advance(Who, this, Runner.Velocity.Linear, Vector3.Zero, true, true, 0f, out Vector3 Push))
                {
                    Runner.Velocity.Linear = Push;
                    PhysicSimulation.Awakener.AwakenBody(AirHandle);
                    return true;
                }

                if (Who.Movement.Jumping.AirJumpsUsed >= Who.Movement.AirJumps)
                {
                    return false;
                }

                Who.Movement.Jumping.BeginAirJump();
                Runner.Velocity.Linear = new Vector3(Runner.Velocity.Linear.X, CharacterMotion.JumpVelocity, Runner.Velocity.Linear.Z);
                PhysicSimulation.Awakener.AwakenBody(AirHandle);
                return true;
            }
            if (Who.Movement.Swimming.Active || Who.Movement.Seating.Active || Who.Movement.BedRest.Active || Who.Movement.Pickup.Active || Who.Movement.HandingItem || Who.Movement.OnBike
                || Who.Combat.Incapacitated || (Who.Movement.Parkour != null
                && Who.Movement.Parkour.IsActive) || (Who.Movement.CurrentPose != Pose.Stand && Who.Movement.CurrentPose != Pose.Crouch) || !HasRoomFor(Who, Pose.Stand))
            {
                return false;
            }
            if (!IsActive || !DicBodyByCharacter.TryGetValue(Who, out BodyHandle Handle))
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

        // Throws the body up at the speed, in units per second, keeping its run. The controller is told the body jumps,
        // so its support lets go instead of holding it to the ground; the throw does not count as one of its jumps.
        public bool Launch(PlayerCharacter Who, float UpwardSpeed)
        {
            if (!IsActive || !DicBodyByCharacter.TryGetValue(Who, out BodyHandle Handle))
            {
                return false;
            }

            ref CharacterController Character = ref Characters.GetCharacterByBodyHandle(Handle);
            BodyReference Body = PhysicSimulation.Bodies[Handle];
            Body.Velocity.Linear = new Vector3(Body.Velocity.Linear.X, UpwardSpeed, Body.Velocity.Linear.Z);
            Character.TryJump = true;
            PhysicSimulation.Awakener.AwakenBody(Handle);
            return true;
        }

        // A hop: the body leaves the ground at that velocity on the map, lower than a jump.
        public bool Hop(PlayerCharacter Who, Microsoft.Xna.Framework.Vector3 Velocity)
        {
            BodyHandle Handle;
            if (!IsActive || !DicBodyByCharacter.TryGetValue(Who, out Handle))
            {
                return false;
            }

            ref CharacterController Character = ref Characters.GetCharacterByBodyHandle(Handle);
            PhysicSimulation.Bodies[Handle].Velocity.Linear = new Vector3(Velocity.X, 0f, Velocity.Y);
            Character.JumpVelocity = Velocity.Z;
            Character.TryJump = true;
            PhysicSimulation.Awakener.AwakenBody(Handle);
            return true;
        }

        // A creature without a body, as one the computer moves, is taken where it stands.
        internal Vector3 GetParkourFeet(PlayerCharacter Who)
        {
            if (!DicBodyByCharacter.ContainsKey(Who))
            {
                return ToPhysics(Who) - Vector3.UnitY * GetCenterHeight(Who);
            }

            return PhysicSimulation.Bodies[DicBodyByCharacter[Who]].Pose.Position - Vector3.UnitY * GetCenterHeight(Who);
        }

        internal bool HasGroundSupport(PlayerCharacter Who)
        {
            if (Characters.GetCharacterByBodyHandle(DicBodyByCharacter[Who]).Supported)
            {
                return true;
            }

            return GetFootGround(Who, Who.Position.X, Who.Position.Y, out GroundContact Contact) && Math.Abs(Contact.Height - Who.Position.Z) <= 2f;
        }

        internal bool GetFootGround(PlayerCharacter Who, float MapX, float MapY, out GroundContact Contact)
        {
            Contact = new GroundContact(Who.Position.Z, 0f, 0f);
            BodyHandle Handle;
            if (!IsActive || !DicBodyByCharacter.TryGetValue(Who, out Handle))
            {
                return false;
            }
        
            Vector3 Feet = GetParkourFeet(Who);
            Vector3 Start = Feet + new Vector3(MapX - Who.Position.X, FootLift, MapY - Who.Position.Y);
            ParkourHit Hit = ProbeFootSupport(Handle, Start);
            if (!Hit.Hit || Hit.Overlap || Hit.Normal.Y < SteepestFoothold)
            {
                return false;
            }
        
            float Height = Who.Position.Z + FootLift - Hit.Fraction * FootDrop - .01f / Hit.Normal.Y;
            // Level ground that far down is another floor, under the edge the body stands at.
            if (Who.Position.Z - Height > DeepestStep && Hit.Normal.Y > LevelGround)
            {
                return false;
            }

            Contact = new GroundContact(Height, -Hit.Normal.X / Hit.Normal.Y, -Hit.Normal.Z / Hit.Normal.Y);
            return true;
        }

        // How much lower than the feet of the character the ground is there: less than nothing where something stands in the way, and the highest value where it is out of the reach of a foot.
        public float GetGroundDrop(PlayerCharacter Who, float MapX, float MapY)
        {
            return GetGroundDrop(Who, new Microsoft.Xna.Framework.Vector3(MapX, MapY, Who.Position.Z));
        }

        // The same for feet at that place.
        public float GetGroundDrop(PlayerCharacter Who, Microsoft.Xna.Framework.Vector3 Place)
        {
            BodyHandle Handle;
            if (!IsActive || !DicBodyByCharacter.TryGetValue(Who, out Handle))
            {
                return 0f;
            }

            ParkourHit Hit = ProbeFootSupport(Handle, GetParkourFeet(Who) + JumpOffset(Who.Position, Place) + Vector3.UnitY * FootLift);
            if (!Hit.Hit)
            {
                return float.MaxValue;
            }

            if (Hit.Overlap)
            {
                return -FootLift;
            }

            return Hit.Fraction * FootDrop - FootLift;
        }

        private ParkourHit ProbeFootSupport(BodyHandle Handle, Vector3 Start)
        {
            ParkourHit Hit = new ParkourHit();
            Hit.Self = Handle;
            Hit.StaticOnly = true;
            PhysicSimulation.Sweep(new Sphere(.01f), new RigidPose(Start), new BodyVelocity(-Vector3.UnitY * FootDrop), 1f, Pool, ref Hit);
            return Hit;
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

        internal ParkourHit ProbeParkour(PlayerCharacter Who, Vector3 From, Vector3 Displacement, bool WallsOnly = false)
        {
            ParkourHit Hit = new ParkourHit();
            Hit.Self = DicBodyByCharacter[Who];
            Hit.StaticOnly = true;
            Hit.WallsOnly = WallsOnly;
            float Radius = 1f;
            if (WallsOnly)
            {
                Radius = .01f;
            }
            PhysicSimulation.Sweep(new Sphere(Radius), new RigidPose(From), new BodyVelocity(Displacement), 1f, Pool, ref Hit);
            return Hit;
        }

        internal float GetWallAdjacentDescent(PlayerCharacter Character, Microsoft.Xna.Framework.Vector3 From, Microsoft.Xna.Framework.Vector3 To, float Reach)
        {
            Vector3 Feet = GetParkourFeet(Character);
            Vector3 Start = Feet + JumpOffset(Character.Position, From);
            Vector3 End = Feet + JumpOffset(Character.Position, To);
            int Samples = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Vector3.Distance(Start, End) / PracticeMath.ToUnits(.25f))));
            int AdjacentSamples = 0;
            for (int S = 0; S < Samples; S++)
            {
                Vector3 Point = Vector3.Lerp(Start, End, (S + .5f) / Samples);
                foreach (Vector3 WallDirection in ArrayWallDirection)
                {
                    if (ProbeParkour(Character, Point, WallDirection * Reach, true).Hit)
                    {
                        AdjacentSamples++;
                        break;
                    }
                }
            }
            return (From.Z - To.Z) * AdjacentSamples / Samples;
        }

        internal ParkourHit SweepParkour(PlayerCharacter Who, Vector3 Feet, Vector3 Displacement, PlayerCharacter PassThrough = null)
        {
            return SweepBodyAbove(Who, Feet, 0f, Displacement, PassThrough);
        }

        // The handle of no body for a creature that has none.
        private BodyHandle GetBodyHandle(PlayerCharacter Who)
        {
            if (DicBodyByCharacter.TryGetValue(Who, out BodyHandle Handle))
            {
                return Handle;
            }

            return new BodyHandle(-1);
        }

        // Sweeps the part of the body above the height, from its feet up.
        private ParkourHit SweepBodyAbove(PlayerCharacter Who, Vector3 Feet, float SkippedHeight, Vector3 Displacement, PlayerCharacter PassThrough)
        {
            ParkourHit Hit = new ParkourHit();
            Hit.Self = GetBodyHandle(Who);
            Hit.IgnoredContacts = Characters.IgnoredContacts;
            if (PassThrough != null && DicBodyByCharacter.TryGetValue(PassThrough, out BodyHandle PassThroughBody))
            {
                Hit.AllowsPassThrough = true;
                Hit.PassThrough = PassThroughBody;
            }
            // A small inset avoids treating resting contact as an initial overlap.
            // The live, full-sized cylinder still participates in the physics step.
            float SweptLength = CharacterLength - SkippedHeight;
            Cylinder Shape = new Cylinder(CharacterRadius - 0.1f, SweptLength - 0.2f);
            Vector3 Center = Feet + Vector3.UnitY * (SkippedHeight + SweptLength * .5f);
            PhysicSimulation.Sweep(Shape, new RigidPose(Center), new BodyVelocity(Displacement), 1f, Pool, ref Hit);
            return Hit;
        }

        internal bool GetJumpGround(PlayerCharacter Who, Microsoft.Xna.Framework.Vector3 Point, out Microsoft.Xna.Framework.Vector3 Ground)
        {
            Ground = Point;
            Vector3 Offset = JumpOffset(Who.Position, Point);
            ParkourHit Hit = new ParkourHit();
            Hit.Self = DicBodyByCharacter[Who];
            Hit.StaticOnly = true;
            Vector3 Start = GetParkourFeet(Who) + Offset + Vector3.UnitY * 3f;
            PhysicSimulation.Sweep(new Sphere(.01f), new RigidPose(Start), new BodyVelocity(-Vector3.UnitY * 6f), 1f, Pool, ref Hit);
            if (!Hit.Hit || Hit.Overlap || Hit.Normal.Y < .6f)
            {
                return false;
            }
            Ground.Z += 3f - Hit.Fraction * 6f - .01f / Hit.Normal.Y;
            return true;
        }

        internal bool HasTraversalWall(PlayerCharacter Character, Microsoft.Xna.Framework.Vector3 Position, Microsoft.Xna.Framework.Vector3 Normal)
        {
            Vector3 Feet = GetParkourFeet(Character) + JumpOffset(Character.Position, Position);
            Vector3 Inward = new Vector3(-Normal.X, 0f, -Normal.Y);
            ParkourHit Wall = ProbeParkour(Character, Feet + Vector3.UnitY * .1f, Inward * (CharacterRadius + CharacterMargin + 3f), true);
            if (Wall.Hit && Vector3.Dot(Wall.Normal, -Inward) > .94f)
            {
                return true;
            }
            return Character.Combat.TemporaryStrideSupport && TraversalSurfaces.HasTemporaryWall(Character.SharedMapContex.CurrentMapInfo, Position, -Normal,
                CharacterRadius + CharacterMargin + 3f);
        }

        // How far from the middle of the body, in the direction, something stands that is higher than the lowest obstacle. The longest way when nothing does.
        public float GetRoomAhead(PlayerCharacter Character, Microsoft.Xna.Framework.Vector3 Direction, float LowestObstacle, float LongestWay)
        {
            if (!IsActive || !DicBodyByCharacter.ContainsKey(Character))
            {
                return LongestWay;
            }

            Vector3 Feet = GetParkourFeet(Character) + Vector3.UnitY * LowestObstacle;
            ParkourHit Obstacle = ProbeParkour(Character, Feet, new Vector3(Direction.X, 0f, Direction.Y) * LongestWay, true);
            if (!Obstacle.Hit || Obstacle.Overlap)
            {
                return LongestWay;
            }

            return Obstacle.Fraction * LongestWay;
        }

        // The face of a wall that way, from a point beside the middle of the body and above its feet. Normal: away from it, on the map. False when there is none.
        public bool GetWallAhead(PlayerCharacter Character, Microsoft.Xna.Framework.Vector3 Aside, float Height, Microsoft.Xna.Framework.Vector3 Direction, float LongestWay,
            out float Distance, out Microsoft.Xna.Framework.Vector3 Normal)
        {
            Distance = LongestWay;
            Normal = Microsoft.Xna.Framework.Vector3.Zero;
            if (!IsActive || !DicBodyByCharacter.ContainsKey(Character))
            {
                return false;
            }

            Vector3 Start = GetParkourFeet(Character) + new Vector3(Aside.X, Height, Aside.Y);
            ParkourHit Wall = ProbeParkour(Character, Start, new Vector3(Direction.X, 0f, Direction.Y) * LongestWay, true);
            if (!Wall.Hit || Wall.Overlap)
            {
                return false;
            }

            Distance = Wall.Fraction * LongestWay;
            Normal = Microsoft.Xna.Framework.Vector3.Normalize(new Microsoft.Xna.Framework.Vector3(Wall.Normal.X, Wall.Normal.Z, 0f));
            return true;
        }

        // The nearest face of a wall that way, anywhere between two heights above the feet: even the edge of a thin floor. Normal: away from it, on the map. False when there is none.
        public bool GetFaceAhead(PlayerCharacter Character, Microsoft.Xna.Framework.Vector3 Aside, float LowestHeight, float HighestHeight, Microsoft.Xna.Framework.Vector3 Direction,
            float LongestWay, out float Distance, out Microsoft.Xna.Framework.Vector3 Normal)
        {
            const float PoleRadius = .25f;
            Distance = LongestWay;
            Normal = Microsoft.Xna.Framework.Vector3.Zero;
            if (!IsActive || !DicBodyByCharacter.ContainsKey(Character))
            {
                return false;
            }

            ParkourHit Face = new ParkourHit();
            Face.Self = DicBodyByCharacter[Character];
            Face.StaticOnly = true;
            Face.WallsOnly = true;
            Vector3 Middle = GetParkourFeet(Character) + new Vector3(Aside.X, (LowestHeight + HighestHeight) * .5f, Aside.Y);
            Vector3 Way = new Vector3(Direction.X, 0f, Direction.Y) * LongestWay;
            PhysicSimulation.Sweep(new Cylinder(PoleRadius, HighestHeight - LowestHeight), new RigidPose(Middle), new BodyVelocity(Way), 1f, Pool, ref Face);
            if (!Face.Hit || Face.Overlap)
            {
                return false;
            }

            Normal = Microsoft.Xna.Framework.Vector3.Normalize(new Microsoft.Xna.Framework.Vector3(Face.Normal.X, Face.Normal.Z, 0f));
            Distance = Face.Fraction * LongestWay + PoleRadius / Math.Max(.3f, -Microsoft.Xna.Framework.Vector3.Dot(Normal, Direction));
            return true;
        }

        // How high what stands at a point beside the body is above its feet, looked for from the highest top down. The highest top itself when it is higher.
        public float GetTopHeight(PlayerCharacter Character, Microsoft.Xna.Framework.Vector3 Aside, float HighestTop)
        {
            if (!IsActive || !DicBodyByCharacter.ContainsKey(Character))
            {
                return 0f;
            }

            Vector3 Start = GetParkourFeet(Character) + new Vector3(Aside.X, HighestTop, Aside.Y);
            ParkourHit Top = ProbeParkour(Character, Start, -Vector3.UnitY * HighestTop);
            if (!Top.Hit)
            {
                return 0f;
            }

            if (Top.Overlap)
            {
                return HighestTop;
            }

            // The sphere that looks for it has a radius of one unit.
            return HighestTop * (1f - Top.Fraction) - 1f;
        }

        // How high the feet of the character would be above what is under the place. The longest drop when nothing is that close under it.
        public float GetDropHeight(PlayerCharacter Character, Microsoft.Xna.Framework.Vector3 Place, float LongestDrop)
        {
            ParkourHit Ground = SweepParkour(Character, GetParkourFeet(Character) + JumpOffset(Character.Position, Place), -Vector3.UnitY * LongestDrop);
            if (!Ground.Hit)
            {
                return LongestDrop;
            }

            return Ground.Fraction * LongestDrop;
        }

        // Whether nothing is where the body of the character would be with its feet at the place.
        public bool HasRoomAt(PlayerCharacter Character, Microsoft.Xna.Framework.Vector3 Place)
        {
            return !SweepParkour(Character, GetParkourFeet(Character) + JumpOffset(Character.Position, Place), Vector3.UnitY * .1f).Hit;
        }

        // Where the character can stand at the place, up to that much higher or lower. False where it can't.
        public bool GetStandingPlace(PlayerCharacter Character, Microsoft.Xna.Framework.Vector3 Place, float LongestGap, out Microsoft.Xna.Framework.Vector3 StandingPlace)
        {
            StandingPlace = Place;
            Vector3 Highest = GetParkourFeet(Character) + JumpOffset(Character.Position, Place) + Vector3.UnitY * LongestGap;
            ParkourHit Ground = SweepParkour(Character, Highest, -Vector3.UnitY * (2f * LongestGap));
            if (!Ground.Hit || Ground.Overlap || Ground.Normal.Y < MathF.Cos(SteepestSlope))
            {
                return false;
            }

            StandingPlace.Z += LongestGap - 2f * LongestGap * Ground.Fraction;
            return true;
        }

        // True when a wall is within the reach of an arm of the character at the position, on any side.
        public bool IsBesideWall(PlayerCharacter Character, Microsoft.Xna.Framework.Vector3 Position)
        {
            Vector3 Feet = GetParkourFeet(Character) + JumpOffset(Character.Position, Position) + Vector3.UnitY * .1f;
            foreach (Vector3 WallDirection in ArrayWallDirection)
            {
                ParkourHit Wall = ProbeParkour(Character, Feet, WallDirection * WallReach, true);
                if (Wall.Hit && Math.Abs(Wall.Normal.Y) < .25f)
                {
                    return true;
                }
            }

            return false;
        }

        internal bool IsTraversalStepClear(PlayerCharacter Who, Microsoft.Xna.Framework.Vector3 From, Microsoft.Xna.Framework.Vector3 To, PlayerCharacter PassThrough = null)
        {
            ParkourHit Hit = GetTraversalHit(Who, From, To, PassThrough);
            if (Hit.Hit && Hit.Overlap)
            {
                // The body of a creature that stands on a steep slope is a little inside the ground.
                Hit = GetTraversalHit(Who, From + Microsoft.Xna.Framework.Vector3.UnitZ * RestingDepth, To, PassThrough);
            }

            return !Hit.Hit || Hit.Fraction >= .999f;
        }

        public bool GetTraversalPointThroughSolids(PlayerCharacter Who, Microsoft.Xna.Framework.Vector3 To, float ThicknessFeet, float Fraction,
            out Microsoft.Xna.Framework.Vector3 Point)
        {
            Point = Who.Position;
            Vector3 Displacement = JumpOffset(Who.Position, To);
            float Distance = Displacement.Length();
            if (Distance < .01f)
            {
                return true;
            }

            float MaximumThickness = PracticeMath.ToUnits(ThicknessFeet);
            Vector3 Direction = Displacement / Distance;
            Vector3 Center = GetParkourFeet(Who) + Vector3.UnitY * CharacterCenter;
            Cylinder Shape = new Cylinder(CharacterRadius - .1f, CharacterLength - .2f);
            List<CollidableReference> ListCheckedCollider = new List<CollidableReference>();
            while (true)
            {
                ParkourHit Entrance = new ParkourHit { Self = DicBodyByCharacter[Who], ListIgnoredCollider = ListCheckedCollider };
                PhysicSimulation.Sweep(Shape, new RigidPose(Center), new BodyVelocity(Displacement), 1f, Pool, ref Entrance);
                if (!Entrance.Hit || Entrance.Fraction >= .9999f)
                {
                    Point = Microsoft.Xna.Framework.Vector3.Lerp(Who.Position, To, Fraction);
                    return true;
                }

                CollidableReference Collider = Entrance.Collider;
                if (Entrance.Overlap || Collider.Mobility != CollidableMobility.Static || IsTerrainHandle(Collider.StaticHandle))
                {
                    return false;
                }

                ParkourHit Exit = new ParkourHit { Self = Entrance.Self, LimitsCollider = true, RequiredCollider = Collider };
                PhysicSimulation.Sweep(Shape, new RigidPose(Center + Displacement), new BodyVelocity(-Displacement), 1f, Pool, ref Exit);
                if (!Exit.Hit || Exit.Overlap || Exit.Fraction * Distance < .05f)
                {
                    return false;
                }
                float Thickness = GetTraversalThickness(Collider, Center, Displacement, Direction, Distance);
                if (Thickness <= 0f)
                {
                    Vector3 ContactOffset = Entrance.Contact - Center;
                    ContactOffset -= Direction * Vector3.Dot(ContactOffset, Direction);
                    Thickness = GetTraversalThickness(Collider, Center + ContactOffset, Displacement, Direction, Distance);
                }
                if (Thickness <= 0f || Thickness > MaximumThickness + .01f)
                {
                    return false;
                }

                float ExitFraction = 1f - Exit.Fraction;
                if (Fraction >= Entrance.Fraction && Fraction <= ExitFraction + .05f / Distance)
                {
                    // Land beyond the swept collider even when the current movement step ends inside it.
                    Fraction = Math.Min(1f, ExitFraction + .05f / Distance);
                }
                ListCheckedCollider.Add(Collider);
            }
        }

        private float GetTraversalThickness(CollidableReference Collider, Vector3 Center, Vector3 Displacement, Vector3 Direction, float Distance)
        {
            TraversalSurfaceHit Front = new TraversalSurfaceHit { Collider = Collider };
            PhysicSimulation.RayCast(Center, Direction, Distance, ref Front);
            TraversalSurfaceHit Back = new TraversalSurfaceHit { Collider = Collider };
            PhysicSimulation.RayCast(Center + Displacement, -Direction, Distance, ref Back);
            if (!Front.Hit || !Back.Hit)
            {
                return 0f;
            }

            float Thickness = Distance - Front.Distance - Back.Distance;
            if (Vector3.Dot(Front.Normal, Back.Normal) < -.995f)
            {
                Thickness *= MathF.Abs(Vector3.Dot(Front.Normal, Direction));
            }
            return Thickness;
        }

        private bool IsTerrainHandle(StaticHandle Handle)
        {
            for (int M = 0; M < MapMeshCount; M++)
            {
                if (MapMeshHandles[M].Equals(Handle))
                {
                    return true;
                }
            }
            foreach (List<StaticHandle> ListTerrain in DicTerrainMeshHandleByChunk.Values)
            {
                if (ListTerrain.Contains(Handle))
                {
                    return true;
                }
            }
            return false;
        }

        internal ParkourHit GetTraversalHit(PlayerCharacter Who, Microsoft.Xna.Framework.Vector3 From, Microsoft.Xna.Framework.Vector3 To, PlayerCharacter PassThrough = null)
        {
            Vector3 Displacement = JumpOffset(From, To);
            if (Displacement.LengthSquared() < 0.0001f)
            {
                return new ParkourHit();
            }
            return SweepParkour(Who, GetParkourFeet(Who) + JumpOffset(Who.Position, From), Displacement, PassThrough);
        }

        // What the body meets when something moves it from a point of the ground to another, as a push: a slope or a step it could walk up doesn't stop it.
        internal ParkourHit GetGroundTravelHit(PlayerCharacter Who, Microsoft.Xna.Framework.Vector3 From, Microsoft.Xna.Framework.Vector3 To, PlayerCharacter PassThrough)
        {
            Vector3 Displacement = JumpOffset(From, To);
            if (Displacement.LengthSquared() < 0.0001f)
            {
                return new ParkourHit();
            }

            return SweepBodyAbove(Who, GetParkourFeet(Who) + JumpOffset(Who.Position, From), CharacterStepHeight, Displacement, PassThrough);
        }

        // Where the feet rest when the body is set down on the ground within a step of the point, as on a slope. False, and the point itself, when there is none.
        public bool GetRestingPoint(PlayerCharacter Who, Microsoft.Xna.Framework.Vector3 Point, out Microsoft.Xna.Framework.Vector3 RestingPoint)
        {
            RestingPoint = Point;
            ParkourHit Support = new ParkourHit();
            Support.Self = DicBodyByCharacter[Who];
            Support.StaticOnly = true;
            Cylinder Shape = new Cylinder(CharacterRadius - 0.1f, CharacterLength - 0.2f);
            Vector3 Start = GetParkourFeet(Who) + JumpOffset(Who.Position, Point) + Vector3.UnitY * (CharacterCenter + CharacterStepHeight);
            PhysicSimulation.Sweep(Shape, new RigidPose(Start), new BodyVelocity(-Vector3.UnitY * (CharacterStepHeight * 2f)), 1f, Pool, ref Support);
            if (!Support.Hit || Support.Overlap || Support.Normal.Y < .6f)
            {
                return false;
            }

            RestingPoint.Z += CharacterStepHeight * (1f - Support.Fraction * 2f);
            return true;
        }

        internal PlayerCharacter GetCollidingCharacter(CollidableReference Collider)
        {
            if (Collider.Mobility == CollidableMobility.Static)
            {
                return null;
            }
            foreach (KeyValuePair<PlayerCharacter, BodyHandle> BodyEntry in DicBodyByCharacter)
            {
                if (BodyEntry.Value.Equals(Collider.BodyHandle))
                {
                    return BodyEntry.Key;
                }
            }
            return null;
        }

        internal void MoveTraversalBody(PlayerCharacter Who, Microsoft.Xna.Framework.Vector3 Position)
        {
            BodyHandle Handle = DicBodyByCharacter[Who];
            Who.Position = Position;
            Who.WorldMatrix = Who.RotationMatrix * Microsoft.Xna.Framework.Matrix.CreateTranslation(Position);
            BodyReference Body = PhysicSimulation.Bodies[Handle];
            Body.Pose.Position = ToPhysics(Who);
            PhysicSimulation.Bodies.UpdateBounds(Handle);
            Body.Velocity.Linear = Vector3.Zero;
            if (Who.Movement.CurrentPose == Pose.Climb)
            {
                // The ladder controller supplies the vertical motion.
                Body.Velocity.Linear.Y = CharacterMotion.Gravity * TimeStep;
            }
            PhysicSimulation.Awakener.AwakenBody(Handle);
        }

        private static Vector3 JumpOffset(Microsoft.Xna.Framework.Vector3 From, Microsoft.Xna.Framework.Vector3 To)
        {
            return new Vector3(To.X - From.X, To.Z - From.Z, To.Y - From.Y);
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
            if (!IsActive || Who == null || Who.Movement.Body == null || Who.Movement.OnBike || Who.Movement.Seating.Active || Who.Movement.BedRest.Active
                || Who.Movement.Pickup.Active || Who.Movement.HandingItem || Who.Movement.WasInWater
                || !DicBodyByCharacter.TryGetValue(Who, out Handle) || Who.Movement.TraversalEquipment.Phase == TraversalEquipmentPhases.Drawing || (Who.Movement.Parkour != null && Who.Movement.Parkour.IsActive))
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
            BodyHandle Handle = DicBodyByCharacter[Who];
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
            Who.Animation.BeginParkourAnimation(Motion);
            PhysicSimulation.Awakener.AwakenBody(Handle);
        }

        void UpdateParkour()
        {
            foreach (KeyValuePair<PlayerCharacter, BodyHandle> CharacterBodyEntry in DicBodyByCharacter)
            {
                ParkourMotion Motion = CharacterBodyEntry.Key.Movement.Parkour;
                if (Motion == null || !Motion.Driving)
                {
                    continue;
                }
                Vector3 Velocity = Vector3.Zero;
                if (Motion.IsActive)
                {
                    Velocity = Motion.Tick(this, CharacterBodyEntry.Key, TimeStep);
                }
                if (!Motion.IsActive)
                {
                    EndParkour(CharacterBodyEntry.Key, CharacterBodyEntry.Value);
                    continue;
                }
                BodyReference Body = PhysicSimulation.Bodies[CharacterBodyEntry.Value];
                Body.Velocity.Linear = Velocity + Vector3.UnitY * (CharacterMotion.Gravity * TimeStep);
                PhysicSimulation.Awakener.AwakenBody(CharacterBodyEntry.Value);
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
            }
        }

        public void Teleport(PlayerCharacter Who)
        {
            if (!IsActive || Who == null || !DicBodyByCharacter.TryGetValue(Who, out BodyHandle Handle))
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
            Who.Movement.Dash.Reset();
            Who.Movement.Flight.Reset();
            Who.Movement.WallBrace.Reset();
            Who.Movement.WallRun.Reset();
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
            ReplaceSolids(Blocking(Furniture, Buildings), Buildings);
        }

        public void SyncChunkSolids(MapInfo Chunk)
        {
            SyncChunkSolids(Chunk, null);
        }

        // The trees of a cell and of those that touch it stand next to the people in it (ChunkSolidQuery.CollectNearby).
        private void FindCellsAround(MapInfo Chunk, HashSet<Microsoft.Xna.Framework.Point> SetCells)
        {
            SetChunkCell.Clear();
            Microsoft.Xna.Framework.Vector3 Lowest = ChunkOrigin.Shift(Chunk);
            float HighestX = Lowest.X + Chunk.MapMapContainer.SpanX;
            float HighestZ = Lowest.Z + Chunk.MapMapContainer.SpanY;
            foreach (Microsoft.Xna.Framework.Point Cell in SetCells)
            {
                bool IsBesideX = (Cell.X + 2) * ForestCellSize >= Lowest.X && (Cell.X - 1) * ForestCellSize <= HighestX;
                bool IsBesideZ = (Cell.Y + 2) * ForestCellSize >= Lowest.Z && (Cell.Y - 1) * ForestCellSize <= HighestZ;
                if (IsBesideX && IsBesideZ)
                {
                    SetChunkCell.Add(Cell);
                }
            }
        }

        internal void SyncChunkSolids(MapInfo Chunk, HashSet<Microsoft.Xna.Framework.Point> SetCells)
        {
            if (Chunk == null)
            {
                return;
            }

            // Someone who crosses a cell far from the chunk changes nothing in it.
            if (SetCells != null)
            {
                FindCellsAround(Chunk, SetCells);
                SetCells = SetChunkCell;
            }

            int Stamp = Fingerprint(Chunk.LooseFurniture, Chunk.LooseBuildings);
            if (Chunk.Scatter != null)
            {
                Stamp = Stamp * 31 + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Chunk.Scatter);
                Stamp = Stamp * 31 + Chunk.Scatter.Count;
            }

            bool Scoped = DicForestCells.TryGetValue(Chunk, out HashSet<Microsoft.Xna.Framework.Point> SetPrevious);
            bool SameArea = SetCells == null && !Scoped || Scoped && SetCells != null && SetPrevious.SetEquals(SetCells);
            if (SameArea && ChunkSolidStamp.TryGetValue(Chunk, out int Known) && Known == Stamp)
            {
                return;
            }

            ClearChunkSolids(Chunk);
            ChunkSolidStamp[Chunk] = Stamp;
            List<BoxVolume> ListSolids = new List<BoxVolume>();
            StructureWorld.Solids(Chunk.LooseFurniture, Chunk.LooseBuildings, Microsoft.Xna.Framework.Vector2.Zero, ListSolids);
            AddWalkSurfaces(Chunk.LooseBuildings, ListSolids);

            List<TreeTrunk> ListTrunks = new List<TreeTrunk>();
            if (SetCells == null)
            {
                ForestScatter.Collect(Chunk, ListSolids, ListTrunks);
            }
            else
            {
                DicForestCells[Chunk] = new HashSet<Microsoft.Xna.Framework.Point>(SetCells);
                ChunkSolidQuery.CollectNearby(Chunk, SetCells, ListSolids, ListTrunks);
            }
            Microsoft.Xna.Framework.Vector3 Shift = SimOrigin.Shift(Chunk);
            List<StaticHandle> ListHandles = AddSolids(ListSolids, Shift);
            AddPieceMeshes(Chunk.LooseBuildings, Shift, ListHandles);
            AddRoofs(Chunk.LooseBuildings, new WaitingRoofs(ListHandles, null, Chunk));
            foreach (TreeTrunk Trunk in ListTrunks)
            {
                if (!DicTrunkHulls.TryGetValue(Trunk.Collider, out TrunkHull SourceHull))
                {
                    SourceHull = new TrunkHull(Trunk, Pool);
                    DicTrunkHulls.Add(Trunk.Collider, SourceHull);
                }
                float Scale = Trunk.Scale / SourceHull.Scale;
                Matrix3x3.CreateScale(new Vector3(Scale), out Matrix3x3 Transform);
                // Each static owns its buffers so a streamed chunk can release them independently.
                ConvexHullHelper.CreateTransformedCopy(SourceHull.Shape, Transform, Pool, out ConvexHull Hull);
                Microsoft.Xna.Framework.Vector3 Origin = Trunk.Position + Shift;
                Vector3 Location = new Vector3(Origin.X, Origin.Y, Origin.Z) + SourceHull.Center * Scale;
                StaticHandle Handle = PhysicSimulation.Statics.Add(new StaticDescription(Location, PhysicSimulation.Shapes.Add(Hull)));
                ListHandles.Add(Handle);
            }
            DicScatteredSolidHandleByChunk[Chunk] = ListHandles;
            NoteChunk(Chunk);
        }

        private sealed class BarrierSolids
        {
            public readonly List<StaticHandle> ListHandle;
            public readonly int BoxCount;
            public readonly Microsoft.Xna.Framework.Vector3 Shift;
            public readonly int MoveCount;

            public BarrierSolids(List<StaticHandle> ListHandle, int BoxCount, Microsoft.Xna.Framework.Vector3 Shift, int MoveCount)
            {
                this.MoveCount = MoveCount;
                this.ListHandle = ListHandle;
                this.BoxCount = BoxCount;
                this.Shift = Shift;
            }
        }

        private sealed class TrunkHull
        {
            public readonly ConvexHull Shape;
            public readonly Vector3 Center;
            public readonly float Scale;

            public TrunkHull(TreeTrunk Trunk, BufferPool Pool)
            {
                Scale = Trunk.Scale;
                Vector3[] ArrayPoints = new Vector3[Trunk.Collider.ArrayVertices.Length];
                for (int P = 0; P < ArrayPoints.Length; P++)
                {
                    Microsoft.Xna.Framework.Vector3 Point = Trunk.Collider.ArrayVertices[P] * Scale;
                    ArrayPoints[P] = new Vector3(Point.X, Point.Y, Point.Z);
                }
                Shape = new ConvexHull(ArrayPoints, Pool, out Center);
            }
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
            foreach (Structure ActiveStructure in DicSolidHandleByStructure.Keys)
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

        /// <summary>
        /// Keeps the solids of the spell barriers standing in the encounter: a barrier raised since the last update gets them, one whose section fell or whose chunk
        /// moved gets them again, and one gone loses them.
        /// </summary>
        public void SyncBarriers(List<SpellBarrier> ListBarrier)
        {
            ListGoneBarrier.Clear();
            foreach (SpellBarrier KnownBarrier in DicSolidsByBarrier.Keys)
            {
                if (!ListBarrier.Contains(KnownBarrier))
                {
                    ListGoneBarrier.Add(KnownBarrier);
                }
            }

            foreach (SpellBarrier GoneBarrier in ListGoneBarrier)
            {
                RemoveHandles(DicSolidsByBarrier[GoneBarrier].ListHandle);
                DicSolidsByBarrier.Remove(GoneBarrier);
            }

            foreach (SpellBarrier StandingBarrier in ListBarrier)
            {
                List<BoxVolume> ListBox = StandingBarrier.GetSolidBoxes();
                Microsoft.Xna.Framework.Vector3 Shift = SimOrigin.Shift(StandingBarrier.Frame);
                BarrierSolids Known;
                if (DicSolidsByBarrier.TryGetValue(StandingBarrier, out Known))
                {
                    if (Known.BoxCount == ListBox.Count && Known.Shift == Shift && Known.MoveCount == StandingBarrier.MoveCount)
                    {
                        continue;
                    }

                    RemoveHandles(Known.ListHandle);
                }

                DicSolidsByBarrier[StandingBarrier] = new BarrierSolids(AddSolids(ListBox, Shift), ListBox.Count, Shift, StandingBarrier.MoveCount);
            }
        }

        public bool HoldsStructure(Structure Owner)
        {
            return Owner != null && DicSolidHandleByStructure.ContainsKey(Owner);
        }

        void SyncStructure(Structure Owner)
        {
            int State = Owner.Revision * 31 + Owner.Count;
            int CheckedState;
            if (DicCheckedStateByStructure.TryGetValue(Owner, out CheckedState) && CheckedState == State)
            {
                return;
            }

            int Stamp = Fingerprint(Owner.Furniture, Owner.Buildings);
            if (StructureSolidStamp.TryGetValue(Owner, out int Known) && Known == Stamp)
            {
                DicCheckedStateByStructure[Owner] = State;
                return;
            }

            ClearStructureSolids(Owner);
            StructureSolidStamp[Owner] = Stamp;
            DicCheckedStateByStructure[Owner] = State;
            List<BoxVolume> ListSolids = new List<BoxVolume>();
            StructureWorld.Solids(Owner.Furniture, Owner.Buildings, Microsoft.Xna.Framework.Vector2.Zero, ListSolids);
            AddWalkSurfaces(Owner.Buildings, ListSolids);
            Microsoft.Xna.Framework.Vector3 Shift = SimOrigin.Shift(Owner.OriginX, Owner.OriginY);
            List<StaticHandle> ListHandles = AddSolids(ListSolids, Shift);
            AddPieceMeshes(Owner.Buildings, Shift, ListHandles);
            AddRoofs(Owner.Buildings, new WaitingRoofs(ListHandles, Owner, null));
            DicSolidHandleByStructure[Owner] = ListHandles;
            NoteStructure(Owner);
        }

        void ClearStructureSolids(Structure Owner)
        {
            if (DicSolidHandleByStructure.TryGetValue(Owner, out List<StaticHandle> ListHandles))
            {
                RemoveHandles(ListHandles);
                DicSolidHandleByStructure.Remove(Owner);
            }

            StructureSolidStamp.Remove(Owner);
            DicCheckedStateByStructure.Remove(Owner);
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

        void AddPieceMeshes(IList<BuildingItem> Buildings, Microsoft.Xna.Framework.Vector3 Shift, List<StaticHandle> ListHandles)
        {
            if (Buildings == null)
            {
                return;
            }

            foreach (BuildingItem Piece in Buildings)
            {
                if (Piece == null)
                {
                    continue;
                }

                int WalkCount = Piece.WalkTriangleCount();
                if (WalkCount > 0 && Piece.Kind == BuildingKind.Floor)
                {
                    ListHandles.Add(AddPieceMesh(Piece.WalkTriangles(), WalkCount, Shift));
                }

                int SolidCount = Piece.SolidTriangleCount();
                if (SolidCount > 0)
                {
                    ListHandles.Add(AddPieceMesh(Piece.SolidTriangles(), SolidCount, Shift));
                }
            }
        }

        StaticHandle AddPieceMesh(IEnumerable<PieceTriangle> Faces, int Count, Microsoft.Xna.Framework.Vector3 Shift)
        {
            Pool.Take(Count * 2, out Buffer<Triangle> Triangles);
            int T = 0;
            foreach (PieceTriangle Face in Faces)
            {
                Vector3 A = new Vector3(Face.A.X + Shift.X, Face.A.Z + Shift.Y, Face.A.Y + Shift.Z);
                Vector3 B = new Vector3(Face.B.X + Shift.X, Face.B.Z + Shift.Y, Face.B.Y + Shift.Z);
                Vector3 C = new Vector3(Face.C.X + Shift.X, Face.C.Z + Shift.Y, Face.C.Y + Shift.Z);
                Triangles[T++] = new Triangle(A, B, C);
                Triangles[T++] = new Triangle(A, C, B);
            }

            Mesh Shape = new Mesh(Triangles, Vector3.One, Pool);
            return PhysicSimulation.Statics.Add(new StaticDescription(Vector3.Zero, PhysicSimulation.Shapes.Add(Shape)));
        }

        private void AddRoofs(IList<BuildingItem> Buildings, WaitingRoofs NewRoofs)
        {
            if (Buildings == null)
            {
                return;
            }

            foreach (BuildingItem Piece in Buildings)
            {
                if (RoofShapes.IsRoof(Piece))
                {
                    NewRoofs.ListRoof.Add(Piece);
                }
            }

            if (NewRoofs.ListRoof.Count > 0)
            {
                ListWaitingRoofs.Add(NewRoofs);
            }
        }

        // A body is on the roof, as one whose game was saved there: it would fall through it.
        private bool IsAnyoneOver(BuildingItem Roof, Microsoft.Xna.Framework.Vector3 Shift)
        {
            float Reach = new Vector2(Roof.Width, Roof.Length).Length() * .5f + CharacterRadius;
            foreach (BodyHandle Handle in DicBodyByCharacter.Values)
            {
                Vector3 Center = PhysicSimulation.Bodies[Handle].Pose.Position;
                Vector2 Offset = new Vector2(Center.X - Shift.X - Roof.Position.X, Center.Z - Shift.Z - Roof.Position.Y);
                if (Center.Y - Shift.Y > Roof.Position.Z && Offset.LengthSquared() < Reach * Reach)
                {
                    return true;
                }
            }

            return false;
        }

        // The roofs whose models have been read get solid. Only one new shape is made at a time: each takes a few milliseconds.
        private void PlaceRoofs()
        {
            for (int W = ListWaitingRoofs.Count - 1; W >= 0; W--)
            {
                WaitingRoofs OwnerRoofs = ListWaitingRoofs[W];
                for (int R = OwnerRoofs.ListRoof.Count - 1; R >= 0; R--)
                {
                    BuildingItem Roof = OwnerRoofs.ListRoof[R];
                    if (!Roofs.IsReady(Roof) && !IsAnyoneOver(Roof, OwnerRoofs.GetShift()))
                    {
                        continue;
                    }

                    OwnerRoofs.ListHandle.Add(Roofs.Place(Roof, OwnerRoofs.GetShift()));
                    OwnerRoofs.ListRoof.RemoveAt(R);
                }

                if (OwnerRoofs.ListRoof.Count == 0)
                {
                    ListWaitingRoofs.RemoveAt(W);
                }
            }
        }

        void ClearChunkSolids(MapInfo Chunk)
        {
            if (Chunk == null || !DicScatteredSolidHandleByChunk.TryGetValue(Chunk, out List<StaticHandle> ListHandles))
            {
                ChunkSolidStamp.Remove(Chunk);
                return;
            }

            RemoveHandles(ListHandles);
            DicForestCells.Remove(Chunk);
            DicScatteredSolidHandleByChunk.Remove(Chunk);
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
                if (!Roofs.IsShared(ShapeIndex))
                {
                    PhysicSimulation.Shapes.RemoveAndDispose(ShapeIndex, Pool);
                }
            }

            for (int W = ListWaitingRoofs.Count - 1; W >= 0; W--)
            {
                if (ListWaitingRoofs[W].ListHandle == Handles)
                {
                    ListWaitingRoofs.RemoveAt(W);
                }
            }
        }

        public void Rebase()
        {
            if (!IsActive)
            {
                return;
            }

            RebaseChunks.Clear();
            foreach (MapInfo Chunk in DicTerrainMeshHandleByChunk.Keys)
            {
                RebaseChunks.Add(Chunk);
            }

            foreach (MapInfo Chunk in DicScatteredSolidHandleByChunk.Keys)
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
                    if (DicTerrainMeshHandleByChunk.TryGetValue(Chunk, out List<StaticHandle> ListMeshes))
                    {
                        Slide(ListMeshes, Step);
                    }

                    if (DicScatteredSolidHandleByChunk.TryGetValue(Chunk, out List<StaticHandle> ListSolids))
                    {
                        Slide(ListSolids, Step);
                    }
                }

                ChunkFrames[Chunk] = Next;
            }

            RebaseStructures.Clear();
            foreach (Structure Owner in DicSolidHandleByStructure.Keys)
            {
                RebaseStructures.Add(Owner);
            }

            for (int R = 0; R < RebaseStructures.Count; R++)
            {
                Structure Owner = RebaseStructures[R];
                SimOrigin.Frame Next = SimOrigin.Of(Owner.OriginX, Owner.OriginY);
                if (StructureFrames.TryGetValue(Owner, out SimOrigin.Frame Prev) && !Prev.Same(Next) && DicSolidHandleByStructure.TryGetValue(Owner, out List<StaticHandle> ListHandles))
                {
                    Slide(ListHandles, SimOrigin.Move(Prev, Next));
                }

                StructureFrames[Owner] = Next;
            }

            RebasePeople.Clear();
            foreach (PlayerCharacter CharacterToRebase in DicBodyByCharacter.Keys)
            {
                RebasePeople.Add(CharacterToRebase);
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
                if (Who != null && BodyFrames.TryGetValue(Who, out SimOrigin.Frame Prev) && !Prev.Same(Next) && DicBodyByCharacter.TryGetValue(Who, out BodyHandle Handle))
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
            if (Chunk == null || DicTerrainMeshHandleByChunk.ContainsKey(Chunk) || DicScatteredSolidHandleByChunk.ContainsKey(Chunk))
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

            PlaceRoofs();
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
            Roofs = new RoofShapes(PhysicSimulation, Pool);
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
                        ListSolids.AddRange(Box.CollisionVolumes());
                    }
                }
            }

            if (Buildings != null)
            {
                for (int B = 0; B < Buildings.Count; B++)
                {
                    BuildingItem Box = Buildings[B];
                    if (Box == null)
                    {
                        continue;
                    }
                    if (Box.BlocksBody())
                    {
                        ListSolids.Add(Box.Body);
                    }
                    if (Box.BlocksWithModel())
                    {
                        ListSolids.AddRange(Box.ModelSolids());
                    }
                }
            }

            AddWalkSurfaces(Buildings, ListSolids);
            return ListSolids;
        }

        static void AddWalkSurfaces(IList<BuildingItem> Buildings, List<BoxVolume> Solids)
        {
            if (Buildings == null)
            {
                return;
            }

            foreach (BuildingItem Building in Buildings)
            {
                if (Building == null)
                {
                    continue;
                }

                if (Building.Kind == BuildingKind.Stairs)
                {
                    Solids.AddRange(Building.ModelSolids());
                }
                else
                {
                    Solids.AddRange(Building.FloorSurfaces());
                }
            }
        }

        private void ReplaceSolids(List<BoxVolume> Solids, IList<BuildingItem> Buildings)
        {
            RemoveHandles(ListSolidHandle);
            ListSolidHandle = AddSolids(Solids, Microsoft.Xna.Framework.Vector3.Zero);
            AddPieceMeshes(Buildings, Microsoft.Xna.Framework.Vector3.Zero, ListSolidHandle);
            AddRoofs(Buildings, new WaitingRoofs(ListSolidHandle, null, null));
        }

        void Drive()
        {
            Microsoft.Xna.Framework.Vector2 Gust = WindPush.GetSlideVelocity(Climate.Now.Wind);
            bool Windy = Gust != Microsoft.Xna.Framework.Vector2.Zero;
            Vector2 Wind;
            if (Windy)
            {
                Wind = new Vector2(Gust.X, Gust.Y);
            }
            else
            {
                Wind = Vector2.Zero;
            }
            foreach (KeyValuePair<PlayerCharacter, BodyHandle> CharacterBodyEntry in DicBodyByCharacter)
            {
                PlayerCharacter Who = CharacterBodyEntry.Key;
                if (Who == null)
                {
                    continue;
                }

                FitBodyToPose(Who, CharacterBodyEntry.Value);
                if (Who.Movement.Parkour != null && Who.Movement.Parkour.IsActive)
                {
                    Who.Movement.WallRun.Reset();
                    Who.Movement.WallBrace.Reset();
                    Characters.GetCharacterByBodyHandle(CharacterBodyEntry.Value).TargetVelocity = Vector2.Zero;
                    continue;
                }

                // Its hands hold it on a wall: only its climb moves it.
                if (Who.Movement.GroundMoves.Climb.IsOnWall())
                {
                    Who.Movement.WallRun.Reset();
                    Who.Movement.WallBrace.Reset();
                    Characters.GetCharacterByBodyHandle(CharacterBodyEntry.Value).TargetVelocity = Vector2.Zero;
                    PhysicSimulation.Bodies[CharacterBodyEntry.Value].Velocity.Linear = Vector3.UnitY * (CharacterMotion.Gravity * TimeStep);
                    PhysicSimulation.Awakener.AwakenBody(CharacterBodyEntry.Value);
                    continue;
                }

                if (Who.Movement.Seating.Active || Who.Movement.BedRest.Active || Who.Movement.Pickup.Active || Who.Movement.HandingItem)
                {
                    Who.Movement.WallRun.Reset();
                    Who.Movement.WallBrace.Reset();
                    Characters.GetCharacterByBodyHandle(CharacterBodyEntry.Value).TargetVelocity = Vector2.Zero;
                    BodyReference SeatedBody = PhysicSimulation.Bodies[CharacterBodyEntry.Value];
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

                if (Who.Movement.Dash.Active)
                {
                    Who.Movement.WallRun.Reset();
                    ref CharacterController Dasher = ref Characters.GetCharacterByBodyHandle(CharacterBodyEntry.Value);
                    BodyReference DashBody = PhysicSimulation.Bodies[CharacterBodyEntry.Value];
                    Microsoft.Xna.Framework.Vector2 DashDirection = Who.Movement.Dash.Direction;
                    Dasher.ViewDirection = new Vector3(DashDirection.X, 0f, DashDirection.Y);
                    Dasher.TargetVelocity = new Vector2(0f, Who.Movement.Dash.UnitsPerSecond);
                    DashBody.Velocity.Linear = new Vector3(DashDirection.X, 0f, DashDirection.Y) * Who.Movement.Dash.UnitsPerSecond;
                    Who.Movement.Dash.Advance(TimeStep);
                    PhysicSimulation.Awakener.AwakenBody(CharacterBodyEntry.Value);
                    continue;
                }

                if (Who.Movement.Flight.Active)
                {
                    Who.Movement.WallRun.Reset();
                    ref CharacterController Flyer = ref Characters.GetCharacterByBodyHandle(CharacterBodyEntry.Value);
                    BodyReference FlightBody = PhysicSimulation.Bodies[CharacterBodyEntry.Value];
                    Vector3 Forward = Flyer.ViewDirection;
                    Vector3 Right = new Vector3(Forward.Z, 0f, -Forward.X);
                    Vector3 Desired = Right * Base.X + Forward * Base.Y;
                    FlightBody.Velocity.Linear = new Vector3(Desired.X, Who.Movement.Flight.GetVerticalSpeed(), Desired.Z);
                    Flyer.TargetVelocity = Base;
                    Who.Movement.Flight.Advance(TimeStep);
                    PhysicSimulation.Awakener.AwakenBody(CharacterBodyEntry.Value);
                    continue;
                }

                if (Who.Movement.Swimming.Active)
                {
                    Who.Movement.WallRun.Reset();
                    ref CharacterController Swimmer = ref Characters.GetCharacterByBodyHandle(CharacterBodyEntry.Value);
                    BodyReference SwimBody = PhysicSimulation.Bodies[CharacterBodyEntry.Value];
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
                    PhysicSimulation.Awakener.AwakenBody(CharacterBodyEntry.Value);
                    continue;
                }

                if (!JumpMotion.UsesGroundBody(Who))
                {
                    Who.Movement.Jumping.Reset();
                }
                if (Who.Movement.Jumping.AdvanceLaunch(TimeStep))
                {
                    ref CharacterController Jumper = ref Characters.GetCharacterByBodyHandle(CharacterBodyEntry.Value);
                    if (Jumper.Supported)
                    {
                        Jumper.JumpVelocity = CharacterMotion.JumpVelocity;
                        Jumper.TryJump = true;
                        PhysicSimulation.Awakener.AwakenBody(CharacterBodyEntry.Value);
                    }
                }
                ref CharacterController AirCharacter = ref Characters.GetCharacterByBodyHandle(CharacterBodyEntry.Value);
                if (!AirCharacter.Supported && JumpMotion.UsesGroundBody(Who))
                {
                    BodyReference AirBody = PhysicSimulation.Bodies[CharacterBodyEntry.Value];
                    Vector3 Forward = AirCharacter.ViewDirection;
                    Vector3 Right = new Vector3(Forward.Z, 0f, -Forward.X);
                    Vector3 Desired = Right * Base.X + Forward * Base.Y;
                    Vector3 Velocity = AirBody.Velocity.Linear;
                    Microsoft.Xna.Framework.Vector2 AirVelocity = CharacterMotion.GetAirVelocity(new Microsoft.Xna.Framework.Vector2(Velocity.X, Velocity.Z), new Microsoft.Xna.Framework.Vector2(Desired.X, Desired.Z), Who.Movement.BaseMoveSpeed, TimeStep);
                    AirBody.Velocity.Linear = new Vector3(AirVelocity.X, Velocity.Y, AirVelocity.Y);
                }
                BodyReference MovingBody = PhysicSimulation.Bodies[CharacterBodyEntry.Value];
                Vector3 BraceForward = AirCharacter.ViewDirection;
                Vector3 BraceRight = new Vector3(BraceForward.Z, 0f, -BraceForward.X);
                Vector3 Wish = BraceRight * Base.X + BraceForward * Base.Y;
                if (Who.Movement.WallRun.Advance(Who, this, MovingBody.Velocity.Linear, Wish, !AirCharacter.Supported, false, TimeStep, out Vector3 WallVelocity))
                {
                    MovingBody.Velocity.Linear = WallVelocity;
                    AirCharacter.TargetVelocity = Vector2.Zero;
                    Who.Movement.WallBrace.Reset();
                    bool HasFreeHands = Who.Movement.TraversalEquipment.Phase == TraversalEquipmentPhases.Idle || Who.Movement.TraversalEquipment.IsWorn;
                    if (Who.Movement.WallRun.ReachingForLedge && Who.Movement.Body.CanLedgeClimb && HasFreeHands)
                    {
                        ParkourMotion Catch = ParkourMotion.Detect(this, Who, -Who.Movement.WallRun.Normal, true);
                        if (Catch != null)
                        {
                            Who.Movement.WallRun.Reset();
                            Who.Movement.Jumping.Reset();
                            BeginParkour(Who, Catch);
                        }
                    }
                    continue;
                }
                Who.Movement.WallBrace.ObservePhysics(this, Who, MovingBody.Velocity.Linear, BraceRight * Base.X + BraceForward * Base.Y, AirCharacter.Supported, TimeStep);
                Who.Movement.WallClearance.ObservePhysics(this, Who, MovingBody.Velocity.Linear);
                Base *= Who.Movement.WallBrace.MovementScale;
                Who.Movement.Locomotion.DesiredSpeed = Base.Length();
                Vector2 Nudge = Vector2.Zero;
                if (Windy && !Climate.Roof(Who))
                {
                    ref CharacterController Character = ref Characters.GetCharacterByBodyHandle(CharacterBodyEntry.Value);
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
                    Nudge = new Vector2(Across, Along);
                    Character.TargetVelocity = Base + Nudge;
                }
                else
                {
                    ref CharacterController Character = ref Characters.GetCharacterByBodyHandle(CharacterBodyEntry.Value);
                    Character.TargetVelocity = Base;
                }
            }

            Steered.Clear();
        }

        void CarryCharacters()
        {
            foreach (KeyValuePair<PlayerCharacter, BodyHandle> CharacterBodyEntry in DicBodyByCharacter)
            {
                PlayerCharacter Who = CharacterBodyEntry.Key;
                if (Who == null)
                {
                    continue;
                }
                if (Who.Combat.CombatEncounter != null && (Who.Combat.CombatEncounter.IsSurfaceStriding(Who) || OverworldEncounter.IsHoldingFlight(Who)))
                {
                    continue;
                }
        
                if ((Who.Movement.Parkour != null && Who.Movement.Parkour.IsActive) || Who.Movement.GroundMoves.Climb.IsOnWall())
                {
                    continue;
                }
        
        
                BodyReference Body = PhysicSimulation.Bodies[CharacterBodyEntry.Value];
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
                float Height = Center.Y - GetCenterHeight(Who);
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
                    Moved = WaterPlace.Move(Map.Water, Feet, WaterPlace.SwimBody, WaterPlace.CharacterDensity, Who.Movement.WasInWater, TimeStep, Map.Heights, Shift, Who);
                }
                else
                {
                    Moved = new WaterShift();
                }
                bool OceanWater = false;
                if (!Moved.InWater && Sea)
                {
                    Moved = Ocean.Drift(Feet, Shift, Map.Heights, TimeStep, Who);
                    OceanWater = true;
                }
                if (Moved.InWater && Who.Combat.CombatEncounter != null)
                {
                    // In a fight, only actions move a combatant: the water still floats it, but its current does not carry it away.
                    Moved.Position.X = Feet.X;
                    Moved.Position.Y = Feet.Y;
                }
        
                if (Moved.InWater && OceanWater && Map.Landscape != null)
                {
                    // The sea of an open dungeon floor brings back whoever swims away from it, in a fight or not.
                    Microsoft.Xna.Framework.Vector2 Current = Map.Landscape.GetCurrent(new Microsoft.Xna.Framework.Vector2(Moved.Position.X + Shift.X, Moved.Position.Y + Shift.Z));
                    Moved.Position.X += Current.X * TimeStep;
                    Moved.Position.Y += Current.Y * TimeStep;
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
                    if (Map.Heights != null && Map.Heights.SampleGround(Moved.Position.X, Moved.Position.Y, Height + HeightField.StandClearance, out float Bank, out _, out _))
                    {
                        Moved.Position.Z = Math.Max(Moved.Position.Z, Bank);
                    }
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
                if (Moved.InWater)
                {
                    Who.Movement.Wetness.Dip(Moved.Surface - Moved.Position.Z);
                }

                Microsoft.Xna.Framework.Vector3 NotedShift = ChunkOrigin.Shift(Landed);
                Microsoft.Xna.Framework.Vector2 After = new Microsoft.Xna.Framework.Vector2(MovedX - NotedShift.X, MovedZ - NotedShift.Z);
                if (Landed.Tracks != null)
                {
                    Landed.Tracks.Note(Who, After, Moved.InWater, Moved.Surface, WaterPlace.SwimmerHalfWidth, WaterPlace.SwimmerHalfWidth, false, NotedShift);
                }
        
        
                Body.Pose.Position = ToPhysics(Who);
                NoteBody(Who);
                if (Moved.InWater)
                {
                    Body.Velocity.Linear = new Vector3(Body.Velocity.Linear.X, 0f, Body.Velocity.Linear.Z);
                }
        
                PhysicSimulation.Awakener.AwakenBody(CharacterBodyEntry.Value);
            }
        }

        void ReadCharacters()
        {
            foreach (KeyValuePair<PlayerCharacter, BodyHandle> CharacterBodyEntry in DicBodyByCharacter)
            {
                OverworldEncounter Encounter = CharacterBodyEntry.Key.Combat.CombatEncounter;
                bool SurfaceStriding = false;
                bool Flying = false;
                bool MovingAsPair = false;
                if (Encounter != null)
                {
                    MovingAsPair = Encounter.HoldPairedMovementForPhysics(CharacterBodyEntry.Key, this);
                    if (!MovingAsPair)
                    {
                        Encounter.HoldAirEndpointForPhysics(CharacterBodyEntry.Key, this);
                        SurfaceStriding = Encounter.HoldSurfaceStrideForPhysics(CharacterBodyEntry.Key, this);
                        Flying = Encounter.HoldFlightForPhysics(CharacterBodyEntry.Key, this);
                    }
                }
                bool TerrainSupport = false;
                BodyReference Body = PhysicSimulation.Bodies[CharacterBodyEntry.Value];
                Vector3 Center = Body.Pose.Position;
                float WorldX;
                float WorldY;
                WorldOf(CharacterBodyEntry.Key, Center, out WorldX, out WorldY);
                float CenterHeight = GetCenterHeight(CharacterBodyEntry.Key);
                float Height = Center.Y - CenterHeight;
                MapInfo Under = ChunkCross.At(WorldX, WorldY);
                if (Under != null && !Under.ViewReady)
                {
                    Under.Physics = this;
                    WorldStream.OpenView(Under);
                }

                if (!MovingAsPair && !Flying && !SurfaceStriding && Under != null && Under.Heights != null && Under.MapMapContainer != null)
                {
                    float LocalX = WorldX - Under.MapMapContainer.OffsetX;
                    float LocalY = WorldY - Under.MapMapContainer.OffsetY;
                    bool HasGround = Under.Heights.SampleGround(LocalX, LocalY, Height + HeightField.StandClearance, out float Ground, out _, out _);
                    if (HasGround && Height < Ground - 1f && !WaterPlace.Over(Under, LocalX, LocalY, Ground))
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
                        Center.Y = Height + CenterHeight;
                        Body.Pose.Position = Center;
                        Vector3 Velocity = Body.Velocity.Linear;
                        if (Velocity.Y < 0f)
                        {
                            Velocity.Y = 0f;
                            Body.Velocity.Linear = Velocity;
                        }
                    }
                }
                if (CharacterBodyEntry.Key.SharedMapContex == null)
                {
                    CharacterBodyEntry.Key.Position = new Microsoft.Xna.Framework.Vector3(WorldX, WorldY, Height);
                }
                else
                {
                    ChunkCross.Settle(CharacterBodyEntry.Key, WorldX, WorldY, Height);
                }
                ref CharacterController ContactCharacter = ref Characters.GetCharacterByBodyHandle(CharacterBodyEntry.Value);
                CharacterBodyEntry.Key.Movement.StepFollow.Advance(TimeStep);
                if (ContactCharacter.StepReach > 0f)
                {
                    CharacterBodyEntry.Key.Movement.StepFollow.Add(new Microsoft.Xna.Framework.Vector3(ContactCharacter.Stepped.X, ContactCharacter.Stepped.Y, ContactCharacter.Stepped.Z));
                    CharacterBodyEntry.Key.Movement.StepFollow.FollowClearance(CharacterBodyEntry.Key.Rendering.GetGroundClearance());
                }
                else
                {
                    CharacterBodyEntry.Key.Movement.StepFollow.ForgetClearance();
                }

                FollowRoof(CharacterBodyEntry.Key, ref ContactCharacter);
                if (!MovingAsPair)
                {
                    bool WasAirborne = CharacterBodyEntry.Key.Movement.Jumping.Airborne;
                    CharacterBodyEntry.Key.Movement.Jumping.Observe(CharacterBodyEntry.Key, ContactCharacter.Supported || TerrainSupport || SurfaceStriding, Body.Velocity.Linear.Y, TimeStep);
                    if (WasAirborne && ContactCharacter.Supported && Body.Velocity.Linear.Y < -SlowestSlide)
                    {
                        StopSlide(CharacterBodyEntry.Value);
                    }
                }
                if (CharacterBodyEntry.Key.Combat.CombatEncounter != null)
                {
                    if (!Flying)
                    {
                        ObserveCombatLanding(CharacterBodyEntry.Key, ContactCharacter.Supported || TerrainSupport);
                    }
                    CharacterBodyEntry.Key.Combat.GetActiveStance();
                }
            }
        }

        // The tiles of a steep roof aren't even: a body that stands on it, or lands on it, keeps its feet on their edges too.
        private void FollowRoof(PlayerCharacter Who, ref CharacterController Character)
        {
            CollidableReference Ground = Character.Support;
            bool HasGround = Character.Supported;
            if (!HasGround)
            {
                ParkourHit Hit = ProbeFootSupport(DicBodyByCharacter[Who], GetParkourFeet(Who) + Vector3.UnitY * FootLift);
                HasGround = Hit.Hit;
                Ground = Hit.Collider;
            }

            Character.CosMaximumSlope = MathF.Cos(SteepestSlope);
            float HorizontalForce = CharacterHorizontalForce;
            float StepHeight = CharacterStepHeight;
            Character.StepReach = 0f;
            if (HasGround && Ground.Mobility == CollidableMobility.Static && Roofs.IsShared(PhysicSimulation.Statics.GetDirectReference(Ground.StaticHandle).Shape))
            {
                Character.CosMaximumSlope = MathF.Cos(SteepestRoof);
                HorizontalForce = RoofHorizontalForce;
                StepHeight = RoofStepHeight;
                Character.StepReach = RoofStepReach;
            }

            // A body something else moves has none.
            if (Character.MaximumHorizontalForce > 0f)
            {
                Character.MaximumHorizontalForce = HorizontalForce;
                Character.MaximumStepHeight = StepHeight;
            }
        }

        // The slope a body falls on turns its fall into a slide: only the speed the character walks at is left.
        private void StopSlide(BodyHandle Handle)
        {
            ref CharacterController Character = ref Characters.GetCharacterByBodyHandle(Handle);
            Vector3 Forward = Character.ViewDirection;
            Vector3 Right = new Vector3(Forward.Z, 0f, -Forward.X);
            PhysicSimulation.Bodies[Handle].Velocity.Linear = Right * Character.TargetVelocity.X + Forward * Character.TargetVelocity.Y;
        }

        private static void ObserveCombatLanding(PlayerCharacter Character, bool Supported)
        {
            float Height = Character.Position.Z;
            if (Character.Movement.CurrentPose == Pose.Climb || (Character.Movement.Parkour != null && Character.Movement.Parkour.IsActive))
            {
                Character.Combat.Fall.Reset(Character, Height);
                return;
            }

            float WaterDepth = 0f;
            MapInfo Area = Character.SharedMapContex.CurrentMapInfo;
            if (Area != null && Area.Water.Count > 0)
            {
                WaterSample Water = WaterPlace.Sample(Area.Water, Character.Position, CharacterLength, Area.Heights);
                if (Water.Hit && Height <= Water.Surface)
                {
                    Supported = true;
                    Height = Water.Surface;
                    WaterDepth = Math.Max(0f, Water.Surface - Water.Bed);
                }
            }
            Character.Combat.Fall.Observe(Character, Height, Supported, WaterDepth);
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
                if (Volume != null && Volume.Footprint(LocalX, LocalY, out Surface, out Flow) && Surface > Ground - 0.5f && !WaterVolume.UnderBed(Map.Heights, LocalX, LocalY, Surface, Ground))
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
            return new Vector3(Feet.X + Shift.X, Feet.Z + GetCenterHeight(Who), Feet.Y + Shift.Z);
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

                foreach (BoxVolume Solid in Box.CollisionVolumes())
                {
                    Hash = StampVolume(Hash, Solid);
                }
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
                if (Box.Model != null)
                {
                    Hash = Hash * 31 + Box.Model.GetHashCode(StringComparison.OrdinalIgnoreCase);
                    Hash = Hash * 31 + Box.ModelShift.GetHashCode();
                }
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
