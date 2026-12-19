using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public readonly struct ChunkSurfaceHit
    {
        public readonly MapInfo Chunk;
        public readonly Vector3 WorldPosition;
        public readonly Vector3 Normal;
        public readonly float Distance;
        public readonly bool Solid;
        public readonly FurnitureItem Furniture;
        public readonly BuildingItem Building;
        internal readonly int? ScatterIndex;
        public Vector3 LocalPosition => WorldPosition - ChunkOrigin.Shift(Chunk);

        public ChunkSurfaceHit(MapInfo Chunk, Vector3 WorldPosition, Vector3 Normal, float Distance)
        {
            this.Chunk = Chunk;
            this.WorldPosition = WorldPosition;
            this.Normal = Normal;
            this.Distance = Distance;
            Solid = false;
            ScatterIndex = null;
            Furniture = null;
            Building = null;
        }

        public ChunkSurfaceHit(MapInfo Chunk, Vector3 WorldPosition, Vector3 Normal, float Distance, FurnitureItem Furniture, BuildingItem Building)
            : this(Chunk, WorldPosition, Normal, Distance, Furniture, Building, null)
        {
        }

        internal ChunkSurfaceHit(MapInfo Chunk, Vector3 WorldPosition, Vector3 Normal, float Distance, FurnitureItem Furniture, BuildingItem Building, int? ScatterIndex)
        {
            this.ScatterIndex = ScatterIndex;
            this.Chunk = Chunk;
            this.WorldPosition = WorldPosition;
            this.Normal = Normal;
            this.Distance = Distance;
            Solid = true;
            this.Furniture = Furniture;
            this.Building = Building;
        }
    }

    public static class ChunkSurfaceQuery
    {
        sealed class MeshTree
        {
            public int[] Indices;
            public BoundsTree Tree;
        }

        struct TriangleVisitor : IBoundsRayVisitor
        {
            public MapInfo Chunk;
            public Ray Local;
            public Vector3[] Vertices;
            public int[] Indices;
            public bool Found;
            public ChunkSurfaceHit Hit;

            public void Visit(int Item, ref float Best)
            {
                int First = Item * 3;
                TestRayTriangle(Chunk, Local, Vertices[Indices[First]], Vertices[Indices[First + 1]], Vertices[Indices[First + 2]], ref Best, ref Found, ref Hit);
            }
        }

        // Chunk meshes are replaced, never edited in place, so the vertex array identity is the cache key.
        static readonly ConditionalWeakTable<Vector3[], MeshTree> MeshTrees;

        static ChunkSurfaceQuery()
        {
            MeshTrees = new ConditionalWeakTable<Vector3[], MeshTree>();
        }


        public static bool TryRay(IList<MapInfo> Chunks, Ray Ray, float MaximumDistance, out ChunkSurfaceHit Hit)
        {
            Ray = ValidatedRay(Ray, MaximumDistance);
            Hit = new ChunkSurfaceHit();
            if (Chunks == null)
            {
                return false;
            }

            float Best = MaximumDistance;
            bool Found = false;
            foreach (MapInfo ActiveChunk in Chunks)
            {
                if (ActiveChunk == null)
                {
                    continue;
                }

                Ray Local = new Ray(Ray.Position - ChunkOrigin.Shift(ActiveChunk), Ray.Direction);
                HeightField Field = ActiveChunk.Heights;
                if (Field != null && Field.PhysicsVertices != null && Field.PhysicsIndices != null)
                {
                    if (IsRegular(Field))
                    {
                        TestHeightField(ActiveChunk, Local, Field, ref Best, ref Found, ref Hit);
                    }
                    else
                    {
                        TestMesh(ActiveChunk, Local, Field.PhysicsVertices, Field.PhysicsIndices, ref Best, ref Found, ref Hit);
                    }
                }

                if (ActiveChunk.MeshVertices != null && ActiveChunk.MeshIndices != null)
                {
                    TestMesh(ActiveChunk, Local, ActiveChunk.MeshVertices, ActiveChunk.MeshIndices, ref Best, ref Found, ref Hit);
                }

                if (ActiveChunk.Kind == GroundKind.Grid && ActiveChunk.MapMapContainer != null && ActiveChunk.MapMapContainer.ActiveMap != null)
                {
                    NavSourceGeometry Floors = GridNavGeometry.Build(ActiveChunk.MapMapContainer.ActiveMap);
                    foreach (NavTriangle ActiveTriangle in Floors.Triangles)
                    {
                        TestRayTriangle(ActiveChunk, Local, Render(ActiveTriangle.A), Render(ActiveTriangle.B), Render(ActiveTriangle.C), ref Best, ref Found, ref Hit);
                    }
                }
            }

            return Found;
        }

        internal static Ray ValidatedRay(Ray Ray, float MaximumDistance)
        {
            if (!Finite(Ray.Position.X) || !Finite(Ray.Position.Y) || !Finite(Ray.Position.Z) || !Finite(Ray.Direction.X) || !Finite(Ray.Direction.Y) || !Finite(Ray.Direction.Z)
                || !Finite(Ray.Direction.LengthSquared()) || Ray.Direction.LengthSquared() <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(Ray));
            }

            if (!Finite(MaximumDistance) || MaximumDistance < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(MaximumDistance));
            }

            Ray.Direction.Normalize();
            return Ray;
        }

        internal static void TestMesh(MapInfo Chunk, Ray Local, Vector3[] Vertices, int[] Indices, ref float Best, ref bool Found, ref ChunkSurfaceHit Hit)
        {
            if (Vertices.Length == 0 || Indices.Length < 3)
            {
                return;
            }

            TriangleVisitor Visitor = new TriangleVisitor();
            Visitor.Chunk = Chunk;
            Visitor.Local = Local;
            Visitor.Vertices = Vertices;
            Visitor.Indices = Indices;
            Visitor.Found = Found;
            Visitor.Hit = Hit;
            TreeOf(Vertices, Indices).Raycast(Local, ref Best, ref Visitor);
            Found = Visitor.Found;
            Hit = Visitor.Hit;
        }

        static BoundsTree TreeOf(Vector3[] Vertices, int[] Indices)
        {
            if (MeshTrees.TryGetValue(Vertices, out MeshTree Known) && ReferenceEquals(Known.Indices, Indices))
            {
                return Known.Tree;
            }

            BoundingBox[] ArrayTriangles = new BoundingBox[Indices.Length / 3];
            for (int T = 0; T < ArrayTriangles.Length; T++)
            {
                Vector3 A = Vertices[Indices[T * 3]];
                Vector3 B = Vertices[Indices[T * 3 + 1]];
                Vector3 C = Vertices[Indices[T * 3 + 2]];
                ArrayTriangles[T] = Padded(Vector3.Min(A, Vector3.Min(B, C)), Vector3.Max(A, Vector3.Max(B, C)));
            }

            MeshTree Built = new MeshTree();
            Built.Indices = Indices;
            Built.Tree = new BoundsTree(ArrayTriangles);
            MeshTrees.AddOrUpdate(Vertices, Built);
            return Built.Tree;
        }

        // Keeps box culling from rejecting edge hits that the triangle test accepts within its tolerance.
        internal static BoundingBox Padded(Vector3 Min, Vector3 Max)
        {
            Vector3 Pad = new Vector3(0.001f);
            return new BoundingBox(Min - Pad, Max + Pad);
        }

        static bool IsRegular(HeightField Field)
        {
            return Field.SamplesX >= 2 && Field.SamplesZ >= 2 && Field.Spacing > 0.01f && Field.PhysicsVertices.Length == Field.SamplesX * Field.SamplesZ;
        }

        // Walks only the cells under the ray, nearest first, so cost follows the ray length instead of the field size.
        static void TestHeightField(MapInfo Chunk, Ray Local, HeightField Field, ref float Best, ref bool Found, ref ChunkSurfaceHit Hit)
        {
            int QuadsX = Field.SamplesX - 1;
            int QuadsZ = Field.SamplesZ - 1;
            float Spacing = Field.Spacing;
            float Enter = 0f;
            float Leave = Best;
            if (!ClipSlab(Local.Position.X, Local.Direction.X, QuadsX * Spacing, ref Enter, ref Leave) || !ClipSlab(Local.Position.Z, Local.Direction.Z, QuadsZ * Spacing, ref Enter, ref Leave))
            {
                return;
            }

            float StartX = Local.Position.X + Local.Direction.X * Enter;
            float StartZ = Local.Position.Z + Local.Direction.Z * Enter;
            int CellX = Math.Clamp((int)Math.Floor(StartX / Spacing), 0, QuadsX - 1);
            int CellZ = Math.Clamp((int)Math.Floor(StartZ / Spacing), 0, QuadsZ - 1);
            int StepX;
            if (Local.Direction.X > 0f)
            {
                StepX = 1;
            }
            else
 if (Local.Direction.X < 0f)
                {
                    StepX = -1;
                }
                else
                {
                    StepX = 0;
                }
            int StepZ;
            if (Local.Direction.Z > 0f)
            {
                StepZ = 1;
            }
            else
 if (Local.Direction.Z < 0f)
                {
                    StepZ = -1;
                }
                else
                {
                    StepZ = 0;
                }
            float NextX;
            if (StepX == 0)
            {
                NextX = float.PositiveInfinity;
            }
            else
            {
                NextX = ((CellX + (Convert.ToInt32(StepX > 0))) * Spacing - Local.Position.X) / Local.Direction.X;
            }
            float NextZ;
            if (StepZ == 0)
            {
                NextZ = float.PositiveInfinity;
            }
            else
            {
                NextZ = ((CellZ + (Convert.ToInt32(StepZ > 0))) * Spacing - Local.Position.Z) / Local.Direction.Z;
            }
            float DeltaX;
            if (StepX == 0)
            {
                DeltaX = float.PositiveInfinity;
            }
            else
            {
                DeltaX = Spacing / Math.Abs(Local.Direction.X);
            }
            float DeltaZ;
            if (StepZ == 0)
            {
                DeltaZ = float.PositiveInfinity;
            }
            else
            {
                DeltaZ = Spacing / Math.Abs(Local.Direction.Z);
            }
            Vector3[] ArrayVertices = Field.PhysicsVertices;
            while (true)
            {
                int A = Field.Index(CellX, CellZ);
                int B = Field.Index(CellX + 1, CellZ);
                int C = Field.Index(CellX, CellZ + 1);
                int D = Field.Index(CellX + 1, CellZ + 1);
                TestRayTriangle(Chunk, Local, ArrayVertices[A], ArrayVertices[C], ArrayVertices[B], ref Best, ref Found, ref Hit);
                TestRayTriangle(Chunk, Local, ArrayVertices[B], ArrayVertices[C], ArrayVertices[D], ref Best, ref Found, ref Hit);
                float Next = Math.Min(NextX, NextZ);
                if (Next > Leave || Next > Best)
                {
                    return;
                }

                if (NextX <= NextZ)
                {
                    CellX += StepX;
                    NextX += DeltaX;
                }
                else
                {
                    CellZ += StepZ;
                    NextZ += DeltaZ;
                }

                if (CellX < 0 || CellZ < 0 || CellX >= QuadsX || CellZ >= QuadsZ)
                {
                    return;
                }
            }
        }

        static bool ClipSlab(float Origin, float Direction, float Size, ref float Enter, ref float Leave)
        {
            if (Direction == 0f)
            {
                return Origin >= 0f && Origin <= Size;
            }

            float Near = (0f - Origin) / Direction;
            float Far = (Size - Origin) / Direction;
            if (Near > Far)
            {
                float Swap = Near;
                Near = Far;
                Far = Swap;
            }

            Enter = Math.Max(Enter, Near);
            Leave = Math.Min(Leave, Far);
            return Enter <= Leave;
        }

        static void TestRayTriangle(MapInfo Chunk, Ray Local, Vector3 A, Vector3 B, Vector3 C, ref float Best, ref bool Found, ref ChunkSurfaceHit Hit)
        {
            if (HitTriangle(Local, A, B, C, ref Best, out Vector3 Normal))
            {
                Found = true;
                Hit = new ChunkSurfaceHit(Chunk, Local.Position + Local.Direction * Best + ChunkOrigin.Shift(Chunk), Normal, Best);
            }
        }

        internal static bool HitTriangle(Ray Local, Vector3 A, Vector3 B, Vector3 C, ref float Best, out Vector3 Normal)
        {
            Normal = Vector3.Zero;
            Vector3 AB = B - A;
            Vector3 AC = C - A;
            Vector3 P = Vector3.Cross(Local.Direction, AC);
            float Determinant = Vector3.Dot(AB, P);
            if (Math.Abs(Determinant) < 0.000001f)
            {
                return false;
            }

            Vector3 T = Local.Position - A;
            float U = Vector3.Dot(T, P) / Determinant;
            Vector3 Q = Vector3.Cross(T, AB);
            float V = Vector3.Dot(Local.Direction, Q) / Determinant;
            if (U < -0.00001f || V < -0.00001f || U + V > 1.00001f)
            {
                return false;
            }

            float Distance = Vector3.Dot(AC, Q) / Determinant;
            if (Distance < 0f || Distance > Best)
            {
                return false;
            }

            Normal = Vector3.Normalize(Vector3.Cross(AB, AC));
            if (Vector3.Dot(Normal, Local.Direction) > 0f)
            {
                Normal = -Normal;
            }

            Best = Distance;
            return true;
        }

        // Geometry only: a hit is neither proof of traversability nor character knowledge.
        public static bool TryBelow(MapInfo Chunk, Vector3 WorldPosition, float MaximumDrop, out ChunkSurfaceHit Hit)
        {
            if (!Finite(WorldPosition.X) || !Finite(WorldPosition.Y) || !Finite(WorldPosition.Z))
            {
                throw new ArgumentOutOfRangeException(nameof(WorldPosition));
            }

            if (!Finite(MaximumDrop) || MaximumDrop < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(MaximumDrop));
            }

            Hit = new ChunkSurfaceHit();
            if (Chunk == null)
            {
                return false;
            }

            Vector3 Local = WorldPosition - ChunkOrigin.Shift(Chunk);
            float Best = MaximumDrop;
            bool Found = false;
            if (Chunk.Heights != null && Chunk.Heights.SampleGround(Local.X, Local.Z, Local.Y, out float Height, out float SlopeX, out float SlopeZ))
            {
                float Drop = Local.Y - Height;
                if (Drop >= 0f && Drop <= Best)
                {
                    Found = true;
                    Best = Drop;
                    Hit = new ChunkSurfaceHit(Chunk, new Vector3(WorldPosition.X, Height, WorldPosition.Z), Vector3.Normalize(new Vector3(-SlopeX, 1f, -SlopeZ)), Drop);
                }
            }

            if (Chunk.MeshVertices != null && Chunk.MeshIndices != null)
            {
                TestMesh(Chunk, new Ray(Local, Vector3.Down), Chunk.MeshVertices, Chunk.MeshIndices, ref Best, ref Found, ref Hit);
            }

            if (Chunk.Kind == GroundKind.Grid && Chunk.MapMapContainer != null && Chunk.MapMapContainer.ActiveMap != null)
            {
                // Reuse authored floor/slope rules; do not invent a floor for an unloaded grid.
                NavSourceGeometry Floors = GridNavGeometry.Build(Chunk.MapMapContainer.ActiveMap);
                foreach (NavTriangle ActiveTriangle in Floors.Triangles)
                {
                    TestRayTriangle(Chunk, new Ray(Local, Vector3.Down), Render(ActiveTriangle.A), Render(ActiveTriangle.B), Render(ActiveTriangle.C), ref Best, ref Found, ref Hit);
                }
            }

            return Found;
        }

        static Vector3 Render(Vector3 Simulation)
        {
            return new Vector3(Simulation.X, Simulation.Z, Simulation.Y);
        }

        static bool Finite(float Value)
        {
            return !float.IsNaN(Value) && !float.IsInfinity(Value);
        }
    }
}
