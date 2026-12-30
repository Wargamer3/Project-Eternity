using System;
using System.Numerics;
using System.Threading.Tasks;
using BepuPhysics.Collidables;
using BepuUtilities.Memory;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The collision mesh of a roof, built in the background from the triangles its model draws. The simulation then takes it in one copy.
    public sealed class PreparedRoofShape
    {
        private readonly PieceTriangle[] ArrayFace;
        // Around the roof's own place, before its heading.
        private readonly Xna.Matrix ModelPose;
        private readonly Task<byte[]> Building;

        // Its model has been read.
        public PreparedRoofShape(BuildingItem Roof)
        {
            BoxVolume Unplaced = Roof.Body;
            Unplaced.Position = Xna.Vector3.Zero;
            Unplaced.Angle = 0f;
            ModelPose = PlacedBoxDraw.ModelPose(Roof.Model, Roof.ModelMeters, Roof.ModelShift, Unplaced, Xna.Vector3.Zero, false);
            ArrayFace = ModelFaces.GetFaces(Roof.Model);
            Building = Task.Run(Build);
        }

        public bool IsReady()
        {
            return Building.IsCompleted;
        }

        // The mesh as Mesh writes it. Waits for it when someone stands over the roof already.
        public byte[] GetMesh()
        {
            return Building.GetAwaiter().GetResult();
        }

        private byte[] Build()
        {
            // A pool only serves one thread at a time, so the simulation's can't be used here.
            BufferPool Pool = new BufferPool();
            Buffer<Triangle> Triangles;
            Pool.Take(Math.Max(1, ArrayFace.Length * 2), out Triangles);
            for (int F = 0; F < ArrayFace.Length; F++)
            {
                Vector3 First = GetCorner(ArrayFace[F].A);
                Vector3 Second = GetCorner(ArrayFace[F].B);
                Vector3 Third = GetCorner(ArrayFace[F].C);
                // Solid from both sides.
                Triangles[F * 2] = new Triangle(First, Second, Third);
                Triangles[F * 2 + 1] = new Triangle(First, Third, Second);
            }

            Mesh Shape = new Mesh(Triangles, Vector3.One, Pool);
            byte[] ArrayMesh = new byte[Shape.GetSerializedByteCount()];
            Shape.Serialize(new Span<byte>(ArrayMesh));
            Pool.Clear();
            return ArrayMesh;
        }

        private Vector3 GetCorner(Xna.Vector3 Corner)
        {
            Xna.Vector3 Placed = Xna.Vector3.Transform(Corner, ModelPose);
            return new Vector3(Placed.X, Placed.Y, Placed.Z);
        }
    }
}
