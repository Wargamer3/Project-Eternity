using System;
using System.Collections.Generic;
using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuUtilities.Memory;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The solid surfaces of the roofs and the ceilings: the triangles their models draw. The pieces that have the same model at the same size share one, and its model is read in the background.
    public sealed class RoofShapes
    {
        private readonly Simulation PhysicSimulation;
        private readonly BufferPool Pool;
        private readonly Dictionary<string, TypedIndex> DicShapeByPiece;
        private readonly HashSet<uint> SetSharedShape;

        public RoofShapes(Simulation PhysicSimulation, BufferPool Pool)
        {
            this.PhysicSimulation = PhysicSimulation;
            this.Pool = Pool;
            DicShapeByPiece = new Dictionary<string, TypedIndex>();
            SetSharedShape = new HashSet<uint>();
        }

        // Whether the piece is solid only by what its model draws: a roof that has no solids of its own.
        public static bool IsRoof(BuildingItem Piece)
        {
            if (Piece == null || Piece.Kind != BuildingKind.Roof || string.IsNullOrEmpty(Piece.Model) || Piece.ModelMeters <= 0f)
            {
                return false;
            }

            return !Piece.HasModelCollision() && Piece.SolidTriangleCount() == 0;
        }

        public bool HasShape(BuildingItem Roof)
        {
            return DicShapeByPiece.ContainsKey(GetName(Roof));
        }

        public bool IsShared(TypedIndex ShapeIndex)
        {
            return SetSharedShape.Contains(ShapeIndex.Packed);
        }

        // Its model has been read, and its shape is made the first time.
        public StaticHandle Place(BuildingItem Roof, Xna.Vector3 Shift)
        {
            string Name = GetName(Roof);
            TypedIndex ShapeIndex;
            if (!DicShapeByPiece.TryGetValue(Name, out ShapeIndex))
            {
                ShapeIndex = PhysicSimulation.Shapes.Add(CreateShape(Roof));
                DicShapeByPiece.Add(Name, ShapeIndex);
                SetSharedShape.Add(ShapeIndex.Packed);
            }

            Vector3 Place = new Vector3(Roof.Position.X + Shift.X, Roof.Position.Z + Shift.Y, Roof.Position.Y + Shift.Z);
            Quaternion Heading = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -Roof.Angle);
            return PhysicSimulation.Statics.Add(new StaticDescription(new RigidPose(Place, Heading), ShapeIndex));
        }

        // How high the surface its model draws is over the place, which is among the pieces of its building. False where the roof has a hole. Its model has been read.
        public static bool GetTop(BuildingItem Roof, float X, float Y, out float Top)
        {
            float Start = Roof.Position.Z + Roof.Height + PracticeMath.UnitsPerMeter;
            float Distance = Roof.Height + 2f * PracticeMath.UnitsPerMeter;
            Xna.Vector3 Normal;
            bool HasTop = GetHit(Roof, new Xna.Ray(new Xna.Vector3(X, Start, Y), Xna.Vector3.Down), ref Distance, out Normal);
            Top = Start - Distance;
            return HasTop;
        }

        // Shortens Distance to where a ray among the pieces of its building, with its height on Y, first meets the surface its model draws. Its model has been read.
        public static bool GetHit(BuildingItem Roof, Xna.Ray Local, ref float Distance, out Xna.Vector3 Normal)
        {
            Xna.Matrix ToModel = Xna.Matrix.Invert(PlacedBoxDraw.ModelPose(Roof.Model, Roof.ModelMeters, Roof.ModelShift, Roof.Body, Xna.Vector3.Zero, false));
            Xna.Ray ModelRay = new Xna.Ray(Xna.Vector3.Transform(Local.Position, ToModel), Xna.Vector3.TransformNormal(Local.Direction, ToModel));
            Xna.Vector3 ModelNormal;
            if (!ModelFaces.GetHit(Roof.Model, ModelRay, ref Distance, out ModelNormal))
            {
                Normal = Xna.Vector3.Zero;
                return false;
            }

            Normal = Xna.Vector3.Normalize(Xna.Vector3.TransformNormal(ModelNormal, Xna.Matrix.Transpose(ToModel)));
            return true;
        }

        // Around its own place, before its heading.
        private Mesh CreateShape(BuildingItem Roof)
        {
            BoxVolume Unplaced = Roof.Body;
            Unplaced.Position = Xna.Vector3.Zero;
            Unplaced.Angle = 0f;
            Xna.Matrix ModelPose = PlacedBoxDraw.ModelPose(Roof.Model, Roof.ModelMeters, Roof.ModelShift, Unplaced, Xna.Vector3.Zero, false);
            PieceTriangle[] ArrayFace = ModelFaces.GetFaces(Roof.Model);
            Buffer<Triangle> Triangles;
            Pool.Take(Math.Max(1, ArrayFace.Length * 2), out Triangles);
            for (int F = 0; F < ArrayFace.Length; F++)
            {
                Vector3 First = GetCorner(ArrayFace[F].A, ModelPose);
                Vector3 Second = GetCorner(ArrayFace[F].B, ModelPose);
                Vector3 Third = GetCorner(ArrayFace[F].C, ModelPose);
                // Solid from both sides.
                Triangles[F * 2] = new Triangle(First, Second, Third);
                Triangles[F * 2 + 1] = new Triangle(First, Third, Second);
            }

            return new Mesh(Triangles, Vector3.One, Pool);
        }

        private static Vector3 GetCorner(Xna.Vector3 Corner, Xna.Matrix ModelPose)
        {
            Xna.Vector3 Placed = Xna.Vector3.Transform(Corner, ModelPose);
            return new Vector3(Placed.X, Placed.Y, Placed.Z);
        }

        private static string GetName(BuildingItem Roof)
        {
            return string.Join("|", Roof.Model, Roof.Width, Roof.Height, Roof.Length, Roof.ModelShift, Roof.Pitch, Roof.Roll);
        }
    }
}
