using System;
using System.Threading.Tasks;
using BepuPhysics.Collidables;
using BepuUtilities.Memory;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The collision mesh of a chunk's ground, built in the background while the player walks up to the chunk. The simulation then takes it in one copy.
    public sealed class PreparedGroundMesh
    {
        // The ground the mesh was built from. The ground gets new vertices each time it changes.
        private readonly Microsoft.Xna.Framework.Vector3[] ArrayVertices;
        private readonly int[] ArrayIndices;
        private readonly Task<byte[]> Building;

        public PreparedGroundMesh(HeightField Ground)
        {
            ArrayVertices = Ground.PhysicsVertices;
            ArrayIndices = Ground.PhysicsIndices;
            Building = Task.Run(Build);
        }

        public bool IsMadeFrom(HeightField Ground)
        {
            return Ground != null && Ground.PhysicsVertices == ArrayVertices && Ground.PhysicsIndices == ArrayIndices;
        }

        // The mesh as Mesh writes it, in the chunk's own space. Waits for it when the player got there first.
        public byte[] GetMesh()
        {
            return Building.GetAwaiter().GetResult();
        }

        private byte[] Build()
        {
            // A pool only serves one thread at a time, so the simulation's can't be used here.
            BufferPool Pool = new BufferPool();
            Mesh Ground = CreateMesh(ArrayVertices, ArrayIndices, Microsoft.Xna.Framework.Vector3.Zero, Pool);
            byte[] ArrayMesh = new byte[Ground.GetSerializedByteCount()];
            Ground.Serialize(new Span<byte>(ArrayMesh));
            Pool.Clear();
            return ArrayMesh;
        }

        // Each triangle goes in twice, once for each side, because a mesh only stops what comes from the front.
        public static Mesh CreateMesh(Microsoft.Xna.Framework.Vector3[] ArrayVertices, int[] ArrayIndices, Microsoft.Xna.Framework.Vector3 Shift, BufferPool Pool)
        {
            int TriangleCount = ArrayIndices.Length / 3;
            Pool.Take(TriangleCount * 2, out Buffer<Triangle> Triangles);
            for (int T = 0; T < TriangleCount; T++)
            {
                System.Numerics.Vector3 A = GetCorner(ArrayVertices[ArrayIndices[T * 3]], Shift);
                System.Numerics.Vector3 B = GetCorner(ArrayVertices[ArrayIndices[T * 3 + 1]], Shift);
                System.Numerics.Vector3 C = GetCorner(ArrayVertices[ArrayIndices[T * 3 + 2]], Shift);
                Triangles[T * 2] = new Triangle(A, B, C);
                Triangles[T * 2 + 1] = new Triangle(A, C, B);
            }

            return new Mesh(Triangles, System.Numerics.Vector3.One, Pool);
        }

        private static System.Numerics.Vector3 GetCorner(Microsoft.Xna.Framework.Vector3 Corner, Microsoft.Xna.Framework.Vector3 Shift)
        {
            return new System.Numerics.Vector3(Corner.X + Shift.X, Corner.Y + Shift.Y, Corner.Z + Shift.Z);
        }
    }
}
