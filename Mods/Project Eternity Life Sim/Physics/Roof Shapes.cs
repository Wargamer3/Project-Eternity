using System;
using System.Collections.Generic;
using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuUtilities.Memory;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The solid surfaces of the roofs and the ceilings: the triangles their models draw. The pieces that have the same model at the same size share one, which is made in the background.
    public sealed class RoofShapes
    {
        private readonly Simulation PhysicSimulation;
        private readonly BufferPool Pool;
        private readonly Dictionary<string, TypedIndex> DicShapeByPiece;
        private readonly Dictionary<string, PreparedRoofShape> DicPreparedShapeByPiece;
        private readonly HashSet<uint> SetSharedShape;

        public RoofShapes(Simulation PhysicSimulation, BufferPool Pool)
        {
            this.PhysicSimulation = PhysicSimulation;
            this.Pool = Pool;
            DicShapeByPiece = new Dictionary<string, TypedIndex>();
            DicPreparedShapeByPiece = new Dictionary<string, PreparedRoofShape>();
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

        // Whether the roof can be placed without waiting. Its shape starts being made as soon as its model has been read.
        public bool IsReady(BuildingItem Roof)
        {
            string Name = GetName(Roof);
            if (DicShapeByPiece.ContainsKey(Name))
            {
                return true;
            }

            PreparedRoofShape PreparedShape;
            if (DicPreparedShapeByPiece.TryGetValue(Name, out PreparedShape))
            {
                return PreparedShape.IsReady();
            }

            if (ModelFaces.HasRead(Roof.Model))
            {
                DicPreparedShapeByPiece.Add(Name, new PreparedRoofShape(Roof));
            }

            return false;
        }

        public bool IsShared(TypedIndex ShapeIndex)
        {
            return SetSharedShape.Contains(ShapeIndex.Packed);
        }

        // Waits for its shape when it isn't ready.
        public StaticHandle Place(BuildingItem Roof, Xna.Vector3 Shift)
        {
            string Name = GetName(Roof);
            TypedIndex ShapeIndex;
            if (!DicShapeByPiece.TryGetValue(Name, out ShapeIndex))
            {
                PreparedRoofShape PreparedShape;
                if (!DicPreparedShapeByPiece.TryGetValue(Name, out PreparedShape))
                {
                    PreparedShape = new PreparedRoofShape(Roof);
                }

                DicPreparedShapeByPiece.Remove(Name);
                ShapeIndex = PhysicSimulation.Shapes.Add(new Mesh(new Span<byte>(PreparedShape.GetMesh()), Pool));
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

        private static string GetName(BuildingItem Roof)
        {
            return string.Join("|", Roof.Model, Roof.Width, Roof.Height, Roof.Length, Roof.ModelShift, Roof.Pitch, Roof.Roll);
        }
    }
}
