using System;
using System.Collections.Generic;
using BepuPhysics;
using BepuPhysics.Collidables;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;
using NumericsQuaternion = System.Numerics.Quaternion;
using NumericsVector3 = System.Numerics.Vector3;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Places the scenery's static colliders in the ship world, each shape taken to the world by its shape, node and scenery transforms. A box keeps
    /// its shape while those transforms keep its axes square, and a sphere or a capsule while they also scale them alike; otherwise the shape becomes
    /// the hull of its corners or of points on its surface. Triangles are turned to face as Bepu's meshes do, and the ones without area are left out.
    /// The colliders of objects the original simulates as rigid bodies are left out. A game places the shapes of a collider elsewhere with AddPlacedCollider.
    /// </summary>
    public static class SceneryCollisionPlacement
    {
        private const float AxisTolerance = 0.001f;
        private const int SphereRingCount = 6;
        private const int SphereSegmentCount = 12;
        private const float MinimumDoubleArea = 0.000001f;

        public static void AddColliders(ShipWorld World, SceneryModel Scenery, Matrix SceneryToWorld)
        {
            foreach (SceneryCollider ActiveCollider in Scenery.ListCollider)
            {
                if (ActiveCollider.IsDynamic)
                {
                    continue;
                }

                Matrix NodeToWorld = ActiveCollider.NodeToScenery * SceneryToWorld;
                SceneryPhysicalMaterial PhysicalMaterial = ActiveCollider.PhysicalMaterial;
                foreach (SceneryCollisionShape ActiveShape in ActiveCollider.ListShape)
                {
                    AddShape(World, ActiveShape, ActiveShape.ShapeToNode * NodeToWorld, PhysicalMaterial);
                }
            }
        }

        /// <summary>
        /// Places a collider's shapes where a node at NodeToWorld would hold them, such as a track object's component.
        /// </summary>
        public static void AddPlacedCollider(ShipWorld World, SceneryCollider PlacedCollider, Matrix NodeToWorld)
        {
            foreach (SceneryCollisionShape ActiveShape in PlacedCollider.ListShape)
            {
                AddShape(World, ActiveShape, ActiveShape.ShapeToNode * NodeToWorld, PlacedCollider.PhysicalMaterial);
            }
        }

        private static void AddShape(ShipWorld World, SceneryCollisionShape ActiveShape, Matrix ShapeToWorld, SceneryPhysicalMaterial PhysicalMaterial)
        {
            Vector3 AxisScale = new Vector3(ShapeToWorld.Right.Length(), ShapeToWorld.Up.Length(), ShapeToWorld.Backward.Length());
            bool IsSquare = HasSquareAxes(ShapeToWorld);
            bool IsUniform = IsSquare && MathF.Abs(AxisScale.X - AxisScale.Y) <= AxisTolerance * AxisScale.X && MathF.Abs(AxisScale.X - AxisScale.Z) <= AxisTolerance * AxisScale.X;
            List<NumericsVector3> ListHullPoint = new List<NumericsVector3>();
            switch (ActiveShape.Shape)
            {
                case SceneryCollisionShape.Shapes.Box:
                    if (IsSquare)
                    {
                        World.AddSceneryBox(GetPose(ShapeToWorld), ToNumerics(ActiveShape.Size * AxisScale), PhysicalMaterial);
                        return;
                    }

                    AddBoxCorners(ListHullPoint, ActiveShape.Size, ShapeToWorld);
                    World.AddSceneryHull(ListHullPoint, PhysicalMaterial);
                    return;

                case SceneryCollisionShape.Shapes.Sphere:
                    if (IsUniform)
                    {
                        World.AddScenerySphere(ToNumerics(ShapeToWorld.Translation), ActiveShape.Radius * AxisScale.X, PhysicalMaterial);
                        return;
                    }

                    AddSpherePoints(ListHullPoint, Vector3.Zero, ActiveShape.Radius, ShapeToWorld);
                    World.AddSceneryHull(ListHullPoint, PhysicalMaterial);
                    return;

                case SceneryCollisionShape.Shapes.Capsule:
                    if (IsUniform)
                    {
                        World.AddSceneryCapsule(GetPose(ShapeToWorld), ActiveShape.Radius * AxisScale.X, ActiveShape.Length * AxisScale.X, PhysicalMaterial);
                        return;
                    }

                    AddSpherePoints(ListHullPoint, new Vector3(0f, ActiveShape.Length * 0.5f, 0f), ActiveShape.Radius, ShapeToWorld);
                    AddSpherePoints(ListHullPoint, new Vector3(0f, -ActiveShape.Length * 0.5f, 0f), ActiveShape.Radius, ShapeToWorld);
                    World.AddSceneryHull(ListHullPoint, PhysicalMaterial);
                    return;

                case SceneryCollisionShape.Shapes.Convex:
                    foreach (Vector3 HullPoint in ActiveShape.ArrayPoint)
                    {
                        ListHullPoint.Add(ToNumerics(Vector3.Transform(HullPoint, ShapeToWorld)));
                    }

                    World.AddSceneryHull(ListHullPoint, PhysicalMaterial);
                    return;

                default:
                    List<Triangle> ListWorldTriangle = GetWorldTriangles(ActiveShape, ShapeToWorld);
                    if (ListWorldTriangle.Count > 0)
                    {
                        World.AddSceneryMesh(ListWorldTriangle, PhysicalMaterial);
                    }

                    return;
            }
        }

        /// <summary>
        /// The triangles in world units. A triangle's front in glTF faces along its corners' AB x AC, and Bepu's meshes are solid on the side opposite
        /// it, so its corners are swapped unless the transform mirrors it.
        /// </summary>
        private static List<Triangle> GetWorldTriangles(SceneryCollisionShape ActiveShape, Matrix ShapeToWorld)
        {
            bool IsMirrored = GetDeterminant(ShapeToWorld) < 0f;
            NumericsVector3[] ArrayWorldCorner = new NumericsVector3[ActiveShape.ArrayPoint.Length];
            for (int C = 0; C < ArrayWorldCorner.Length; C++)
            {
                ArrayWorldCorner[C] = ToNumerics(Vector3.Transform(ActiveShape.ArrayPoint[C], ShapeToWorld));
            }

            List<Triangle> ListWorldTriangle = new List<Triangle>();
            uint[] ArrayIndex = ActiveShape.ArrayIndex;
            for (int I = 0; I + 2 < ArrayIndex.Length; I += 3)
            {
                NumericsVector3 CornerA = ArrayWorldCorner[ArrayIndex[I]];
                NumericsVector3 CornerB = ArrayWorldCorner[ArrayIndex[I + 1]];
                NumericsVector3 CornerC = ArrayWorldCorner[ArrayIndex[I + 2]];
                if (NumericsVector3.Cross(CornerB - CornerA, CornerC - CornerA).LengthSquared() <= MinimumDoubleArea * MinimumDoubleArea)
                {
                    continue;
                }

                if (IsMirrored)
                {
                    ListWorldTriangle.Add(new Triangle(CornerA, CornerB, CornerC));
                }
                else
                {
                    ListWorldTriangle.Add(new Triangle(CornerA, CornerC, CornerB));
                }
            }

            return ListWorldTriangle;
        }

        private static bool HasSquareAxes(Matrix ShapeToWorld)
        {
            Vector3 AxisX = Vector3.Normalize(ShapeToWorld.Right);
            Vector3 AxisY = Vector3.Normalize(ShapeToWorld.Up);
            Vector3 AxisZ = Vector3.Normalize(ShapeToWorld.Backward);

            return MathF.Abs(Vector3.Dot(AxisX, AxisY)) <= AxisTolerance && MathF.Abs(Vector3.Dot(AxisX, AxisZ)) <= AxisTolerance && MathF.Abs(Vector3.Dot(AxisY, AxisZ)) <= AxisTolerance;
        }

        private static float GetDeterminant(Matrix ShapeToWorld)
        {
            return Vector3.Dot(Vector3.Cross(ShapeToWorld.Right, ShapeToWorld.Up), ShapeToWorld.Backward);
        }

        /// <summary>
        /// The pose of a transform with square axes, without its scale. A mirroring transform turns its Z axis around, which a box, a sphere and a capsule
        /// do not see.
        /// </summary>
        private static RigidPose GetPose(Matrix ShapeToWorld)
        {
            Matrix Rotation = Matrix.Identity;
            Rotation.Right = Vector3.Normalize(ShapeToWorld.Right);
            Rotation.Up = Vector3.Normalize(ShapeToWorld.Up);
            Rotation.Backward = Vector3.Normalize(ShapeToWorld.Backward);
            if (GetDeterminant(ShapeToWorld) < 0f)
            {
                Rotation.Backward = -Rotation.Backward;
            }

            Quaternion Orientation = Quaternion.CreateFromRotationMatrix(Rotation);

            return new RigidPose(ToNumerics(ShapeToWorld.Translation), new NumericsQuaternion(Orientation.X, Orientation.Y, Orientation.Z, Orientation.W));
        }

        private static void AddBoxCorners(List<NumericsVector3> ListHullPoint, Vector3 Size, Matrix ShapeToWorld)
        {
            Vector3 HalfSize = Size * 0.5f;
            for (int C = 0; C < 8; C++)
            {
                Vector3 Corner = HalfSize;
                if ((C & 1) != 0)
                {
                    Corner.X = -Corner.X;
                }

                if ((C & 2) != 0)
                {
                    Corner.Y = -Corner.Y;
                }

                if ((C & 4) != 0)
                {
                    Corner.Z = -Corner.Z;
                }

                ListHullPoint.Add(ToNumerics(Vector3.Transform(Corner, ShapeToWorld)));
            }
        }

        /// <summary>
        /// Points on a sphere of the shape's space, in rings from pole to pole, taken to the world.
        /// </summary>
        private static void AddSpherePoints(List<NumericsVector3> ListHullPoint, Vector3 Center, float Radius, Matrix ShapeToWorld)
        {
            for (int R = 0; R <= SphereRingCount; R++)
            {
                float Latitude = MathHelper.Pi * R / SphereRingCount;
                for (int S = 0; S < SphereSegmentCount; S++)
                {
                    float Longitude = MathHelper.TwoPi * S / SphereSegmentCount;
                    Vector3 Direction = new Vector3(MathF.Sin(Latitude) * MathF.Cos(Longitude), MathF.Cos(Latitude), MathF.Sin(Latitude) * MathF.Sin(Longitude));
                    ListHullPoint.Add(ToNumerics(Vector3.Transform(Center + Direction * Radius, ShapeToWorld)));
                }
            }
        }

        private static NumericsVector3 ToNumerics(Vector3 Value)
        {
            return new NumericsVector3(Value.X, Value.Y, Value.Z);
        }
    }
}
