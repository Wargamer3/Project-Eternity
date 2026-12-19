using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // The three directions a cloud of points spreads along, widest first, found from its covariance, and how far it reaches along each
    // from the middle of its box.
    public sealed class TreeCardFrame
    {
        const int Sweeps = 12;

        public readonly Vector3[] ArrayAxes;
        public readonly float[] ArrayHalfSizes;
        public readonly Vector3 Middle;

        public TreeCardFrame(List<Vector3> ListPoints)
        {
            ArrayAxes = new Vector3[3];
            ArrayHalfSizes = new float[3];
            Vector3 Mean = Vector3.Zero;
            foreach (Vector3 Point in ListPoints)
            {
                Mean += Point;
            }
            Mean /= Math.Max(1, ListPoints.Count);

            double[,] ArrayCovariance = new double[3, 3];
            foreach (Vector3 Point in ListPoints)
            {
                Vector3 Offset = Point - Mean;
                double[] ArrayOffset = new double[] { Offset.X, Offset.Y, Offset.Z };
                for (int R = 0; R < 3; R++)
                {
                    for (int C = 0; C < 3; C++)
                    {
                        ArrayCovariance[R, C] += ArrayOffset[R] * ArrayOffset[C];
                    }
                }
            }

            double[,] ArrayVectors = new double[3, 3];
            double[] ArrayValues = new double[3];
            GetEigen(ArrayCovariance, ArrayVectors, ArrayValues);
            int[] ArrayOrder = new int[] { 0, 1, 2 };
            double[] ArraySortedValues = new double[] { ArrayValues[0], ArrayValues[1], ArrayValues[2] };
            Array.Sort(ArraySortedValues, ArrayOrder);
            for (int A = 0; A < 3; A++)
            {
                int Column = ArrayOrder[2 - A];
                ArrayAxes[A] = Vector3.Normalize(new Vector3(Convert.ToSingle(ArrayVectors[0, Column]), Convert.ToSingle(ArrayVectors[1, Column]), Convert.ToSingle(ArrayVectors[2, Column])));
            }
            ArrayAxes[2] = Vector3.Normalize(Vector3.Cross(ArrayAxes[0], ArrayAxes[1]));
            ArrayAxes[1] = Vector3.Normalize(Vector3.Cross(ArrayAxes[2], ArrayAxes[0]));

            Vector3 Least = new Vector3(float.MaxValue);
            Vector3 Most = new Vector3(float.MinValue);
            foreach (Vector3 Point in ListPoints)
            {
                Vector3 Along = new Vector3(Vector3.Dot(Point - Mean, ArrayAxes[0]), Vector3.Dot(Point - Mean, ArrayAxes[1]), Vector3.Dot(Point - Mean, ArrayAxes[2]));
                Least = Vector3.Min(Least, Along);
                Most = Vector3.Max(Most, Along);
            }
            Vector3 BoxMiddle = (Least + Most) * 0.5f;
            Middle = Mean + ArrayAxes[0] * BoxMiddle.X + ArrayAxes[1] * BoxMiddle.Y + ArrayAxes[2] * BoxMiddle.Z;
            ArrayHalfSizes[0] = (Most.X - Least.X) * 0.5f;
            ArrayHalfSizes[1] = (Most.Y - Least.Y) * 0.5f;
            ArrayHalfSizes[2] = (Most.Z - Least.Z) * 0.5f;
        }

        // Jacobi rotations on a symmetric 3x3 matrix: its eigenvectors end in the columns of ArrayVectors.
        static void GetEigen(double[,] ArrayMatrix, double[,] ArrayVectors, double[] ArrayValues)
        {
            double[,] ArrayWork = new double[3, 3];
            for (int R = 0; R < 3; R++)
            {
                for (int C = 0; C < 3; C++)
                {
                    ArrayWork[R, C] = ArrayMatrix[R, C];
                    ArrayVectors[R, C] = 0;
                }
                ArrayVectors[R, R] = 1;
            }

            for (int S = 0; S < Sweeps; S++)
            {
                for (int P = 0; P < 2; P++)
                {
                    for (int Q = P + 1; Q < 3; Q++)
                    {
                        if (Math.Abs(ArrayWork[P, Q]) < 1e-18)
                        {
                            continue;
                        }

                        double Theta = (ArrayWork[Q, Q] - ArrayWork[P, P]) / (2.0 * ArrayWork[P, Q]);
                        double Tangent = Math.Sign(Theta) / (Math.Abs(Theta) + Math.Sqrt(Theta * Theta + 1.0));
                        if (Theta == 0)
                        {
                            Tangent = 1.0;
                        }
                        double Cosine = 1.0 / Math.Sqrt(Tangent * Tangent + 1.0);
                        double Sine = Tangent * Cosine;
                        for (int K = 0; K < 3; K++)
                        {
                            double KP = ArrayWork[K, P];
                            double KQ = ArrayWork[K, Q];
                            ArrayWork[K, P] = Cosine * KP - Sine * KQ;
                            ArrayWork[K, Q] = Sine * KP + Cosine * KQ;
                        }
                        for (int K = 0; K < 3; K++)
                        {
                            double PK = ArrayWork[P, K];
                            double QK = ArrayWork[Q, K];
                            ArrayWork[P, K] = Cosine * PK - Sine * QK;
                            ArrayWork[Q, K] = Sine * PK + Cosine * QK;
                        }
                        for (int K = 0; K < 3; K++)
                        {
                            double KP = ArrayVectors[K, P];
                            double KQ = ArrayVectors[K, Q];
                            ArrayVectors[K, P] = Cosine * KP - Sine * KQ;
                            ArrayVectors[K, Q] = Sine * KP + Cosine * KQ;
                        }
                    }
                }
            }

            for (int D = 0; D < 3; D++)
            {
                ArrayValues[D] = ArrayWork[D, D];
            }
        }
    }
}
