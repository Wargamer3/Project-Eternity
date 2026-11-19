using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    public class PolygonMesh
    {
        public struct PolygonMeshCollisionResult
        {
            public Vector3 Axis;
            public float Distance;
            public bool Collided
            {
                get
                {
                    return Distance > 0;
                }
            }

            public PolygonMeshCollisionResult(Vector3 Axis, float Distance)
            {
                this.Axis = Axis;
                this.Distance = Distance;
            }
        }

        public Vector3[] ArrayVertex;
        public Vector3[] ArrayEdge;
        public Vector3[] ArrayAxis;
        public Vector3 Center;

        public PolygonMesh()
        {
            ArrayVertex = new Vector3[8]
            {
                // Calculate the position of the vertices on the top face.
                new Vector3(-1.0f, 1.0f, -1.0f),
                new Vector3(-1.0f, 1.0f, 1.0f),
                new Vector3(1.0f, 1.0f, -1.0f),
                new Vector3(1.0f, 1.0f, 1.0f),

                // Calculate the position of the vertices on the bottom face.
                new Vector3(-1.0f, -1.0f, -1.0f),
                new Vector3(-1.0f, -1.0f, 1.0f),
                new Vector3(1.0f, -1.0f, -1.0f),
                new Vector3(1.0f, -1.0f, 1.0f),
            };
            ArrayAxis = new Vector3[3]
            {
                new Vector3(1.0f, 0.0f, 0.0f),
                new Vector3(0.0f, 0.0f, 1.0f),
                new Vector3(0.0f, 1.0f, 0.0f),
            };

            ComputerCenter();
            ComputeEdges();
        }

        public PolygonMesh(Vector3[] ArrayVertex)
        {
            this.ArrayVertex = ArrayVertex;
            ComputePerpendicularAxis();

            ComputerCenter();
            ComputeEdges();
        }

        public PolygonMesh(Vector3[] ArrayVertex, Vector3[] ArrayAxis)
        {
            this.ArrayVertex = ArrayVertex;
            this.ArrayAxis = ArrayAxis;

            ComputerCenter();
            ComputeEdges();
        }

        public void ComputerCenter()
        {
            float totalX = 0;
            float totalY = 0;
            float totalZ = 0;
            for (int V = 0; V < ArrayVertex.Length; V++)
            {
                totalX += ArrayVertex[V].X;
                totalY += ArrayVertex[V].Y;
                totalZ += ArrayVertex[V].Z;
            }

            Center = new Vector3(totalX / (float)ArrayVertex.Length, totalY / (float)ArrayVertex.Length, totalZ / (float)ArrayVertex.Length);
        }

        public void ComputeEdges()
        {
            ArrayEdge = new Vector3[ArrayVertex.Length];

            for (int V = 0; V < ArrayVertex.Length; V++)
            {
                ArrayEdge[V] = Center - ArrayVertex[V];
            }
        }

        public bool ComputePerpendicularAxis()
        {
            if (ArrayVertex.Length < 3)
            {
                return false;
            }
            else
            {
                Vector3 Vertex1;
                Vector3 Vertex2;
                Vector3 Vertex3;

                ArrayAxis = new Vector3[ArrayVertex.Length];

                for (int V = 0; V < ArrayVertex.Length; V++)
                {
                    Vertex1 = ArrayVertex[V];

                    if (V + 1 >= ArrayVertex.Length)
                    {
                        Vertex2 = ArrayVertex[0];
                    }
                    else
                    {
                        Vertex2 = ArrayVertex[V + 1];
                    }


                    if (V + 2 >= ArrayVertex.Length)
                    {
                        Vertex3 = ArrayVertex[V + 2 - ArrayVertex.Length];
                    }
                    else
                    {
                        Vertex3 = ArrayVertex[V + 2];
                    }


                    Vector3 side1 = Vertex2 - Vertex1;
                    Vector3 side2 = Vertex3 - Vertex1;

                    ArrayAxis[V] = Vector3.Cross(side1, side2);
                    ArrayAxis[V].Normalize();
                }
            }

            return true;
        }

        public void Offset(float X, float Y, float Z)
        {
            for (int V = 0; V < ArrayVertex.Length; V++)
            {
                ArrayVertex[V] = new Vector3(ArrayVertex[V].X + X, ArrayVertex[V].Y + Y, ArrayVertex[V].Z + Z);
            }
            Center.X += X;
            Center.Y += Y;
            Center.Z += Z;
        }

        public void Rotate(float Yaw, float Pitch, float Roll)
        {
            Matrix Translation1 = Matrix.CreateTranslation(-Center);
            Matrix Rotation = Matrix.CreateFromYawPitchRoll(Yaw, Pitch, Roll);
            Matrix Translation2 = Matrix.CreateTranslation(Center);
            for (int V = 0; V < ArrayVertex.Length; V++)
            {
                ArrayVertex[V] = Vector3.Transform(ArrayVertex[V], Translation1 * Rotation * Translation2);
                ArrayEdge[V] = Vector3.Transform(ArrayEdge[V], Translation1 * Rotation * Translation2);
            }
            for (int A = 0; A < ArrayAxis.Length; A++)
            {
                ArrayAxis[A] = Vector3.Transform(ArrayAxis[A], Rotation);
            }
        }

        public void Scale(Vector3 ScaleValue)
        {
            Matrix Translation1 = Matrix.CreateTranslation(-Center);
            Matrix Scale = Matrix.CreateScale(ScaleValue);
            Matrix Translation2 = Matrix.CreateTranslation(Center);
            for (int V = 0; V < ArrayVertex.Length; V++)
            {
                ArrayVertex[V] = Vector3.Transform(ArrayVertex[V], Translation1 * Scale * Translation2);
            }

            ComputeEdges();
        }

        public static PolygonMeshCollisionResult PolygonCollisionSAT(PolygonMesh PolygonA, PolygonMesh PolygonB, Vector3 Speed)
        {
            bool Intersection = true;
            bool IntersectionNext = true;

            float minA = 0, maxA = 0;
            float minB = 0, maxB = 0;

            int AxisCountA = PolygonA.ArrayAxis.Length;
            int AxisCountB = PolygonB.ArrayAxis.Length;
            int EdgeCountA = PolygonA.ArrayEdge.Length;
            int EdgeCountB = PolygonB.ArrayEdge.Length;

            Vector3 Axis;
            Vector3 AxisTranslation = Vector3.Zero;
            float minIntervalDistance = float.MaxValue;
            float intervalDistance;
            Vector3[] ArrayCrossProduct = new Vector3[EdgeCountA * EdgeCountB];
            for (int E = EdgeCountA - 1; E >= 0; --E)
            {
                for (int I = EdgeCountB - 1; I >= 0; --I)
                {
                    ArrayCrossProduct[E + I * EdgeCountA] = Vector3.Cross(PolygonA.ArrayEdge[E], PolygonB.ArrayEdge[I]);
                }
            }


            for (int C = 0; C < AxisCountA + AxisCountB + ArrayCrossProduct.Length; C++)
            {
                if (C < AxisCountA)
                {
                    Axis = PolygonA.ArrayAxis[C];
                }
                else if (C < AxisCountA + AxisCountB)
                {
                    Axis = PolygonB.ArrayAxis[C - AxisCountA];
                }
                else
                {
                    Axis = ArrayCrossProduct[C - AxisCountA - AxisCountB];
                }


                ProjectPolygon(Axis, PolygonA, out minA, out maxA);
                ProjectPolygon(Axis, PolygonB, out minB, out maxB);

                if (IntervalDistance(minA, maxA, minB, maxB) >= 0)
                {
                    Intersection = false;
                }


                float AxeVitesse = Vector3.Dot(Axis, Speed);

                if (AxeVitesse < 0)
                {
                    minA += AxeVitesse;
                }
                else
                {
                    maxA += AxeVitesse;
                }


                intervalDistance = IntervalDistance(minA, maxA, minB, maxB);
                if (intervalDistance >= 0)
                {
                    IntersectionNext = false;
                }


                if (Intersection || IntersectionNext)
                {
                    intervalDistance = Math.Abs(intervalDistance);

                    if (intervalDistance < minIntervalDistance)
                    {
                        minIntervalDistance = intervalDistance;
                        AxisTranslation = Axis;

                        Vector3 p = PolygonA.Center - PolygonB.Center;
                        if (Vector3.Dot(p, AxisTranslation) < 0)
                        {
                            AxisTranslation = -AxisTranslation;
                        }
                    }
                }
            }

            if (IntersectionNext)
            {
                PolygonMeshCollisionResult CollisionResult = new PolygonMeshCollisionResult(AxisTranslation, minIntervalDistance);

                return CollisionResult;
            }


            return new PolygonMeshCollisionResult(Vector3.Zero, -1);
        }

        public static PolygonMeshCollisionResult PolygonCollisionPoint(PolygonMesh PolygonA, Vector3 PolygonB, Vector3 Speed)
        {
            bool Intersection = true;
            bool IntersectionNext = true;

            float minA = 0, maxA = 0;
            float minB = 0, maxB = 0;

            int AxisCountA = PolygonA.ArrayAxis.Length;
            int EdgeCountA = PolygonA.ArrayEdge.Length;

            Vector3 Axis;
            Vector3 AxisTranslation = Vector3.Zero;
            float minIntervalDistance = float.MaxValue;
            float intervalDistance;

            for (int A = 0; A < AxisCountA; A++)
            {
                Axis = PolygonA.ArrayAxis[A];

                ProjectPolygon(Axis, PolygonA, out minA, out maxA);
                maxB = minB = Vector3.Dot(Axis, PolygonB);

                if (IntervalDistance(minA, maxA, minB, maxB) >= 0)
                {
                    Intersection = false;
                }


                float AxeVitesse = Vector3.Dot(Axis, Speed);

                if (AxeVitesse < 0)
                {
                    minA += AxeVitesse;
                }
                else
                {
                    maxA += AxeVitesse;
                }


                intervalDistance = IntervalDistance(minA, maxA, minB, maxB);
                if (intervalDistance >= 0)
                {
                    IntersectionNext = false;
                }


                if (Intersection || IntersectionNext)
                {
                    intervalDistance = Math.Abs(intervalDistance);

                    if (intervalDistance < minIntervalDistance)
                    {
                        minIntervalDistance = intervalDistance;
                        AxisTranslation = Axis;

                        Vector3 p = PolygonA.Center - PolygonB;
                        if (Vector3.Dot(p, AxisTranslation) < 0)
                        {
                            AxisTranslation = -AxisTranslation;
                        }
                    }
                }
            }

            if (IntersectionNext)
            {
                PolygonMeshCollisionResult CollisionResult = new PolygonMeshCollisionResult(AxisTranslation, minIntervalDistance);

                return CollisionResult;
            }


            return new PolygonMeshCollisionResult(Vector3.Zero, -1);
        }

        private float DistanceToEdge(Vector3 Vertex1, Vector3 Vertex2, Vector3 Axis, Vector3 Point, out bool InsideEdge)
        {
            Vector3 Edge = Vertex2 - Vertex1;
            Edge.Normalize();
            Axis.Normalize();

            float MinValue = Vector3.Dot(Edge, Vertex1);
            float MaxValue = Vector3.Dot(Edge, Vertex2);
            float PointValue = Vector3.Dot(Edge, Point);

            if (PointValue >= MinValue && PointValue <= MaxValue)
            {
                InsideEdge = true;
                return Vector3.Dot(Axis, Point) - Vector3.Dot(Axis, Vertex1);
            }
            InsideEdge = false;
            return float.MaxValue;
        }

        public static float IntervalDistance(float MinA, float MaxA, float MinB, float MaxB)
        {
            if (MinA < MinB)
            {
                return MinB - MaxA;
            }
            else
            {
                return MinA - MaxB;
            }
        }

        public static void ProjectPolygon(Vector3 Axis, PolygonMesh Polygon, out float Min, out float Max)
        {
            float DotProduct = Vector3.Dot(Axis, Polygon.ArrayVertex[0]);
            Min = DotProduct;
            Max = DotProduct;
            for (int V = 0; V < Polygon.ArrayVertex.Length; V++)
            {
                DotProduct = Vector3.Dot(Axis, Polygon.ArrayVertex[V]);
                if (DotProduct < Min)
                {
                    Min = DotProduct;
                }
                else if (DotProduct > Max)
                {
                    Max = DotProduct;
                }
            }
        }
    }
}
