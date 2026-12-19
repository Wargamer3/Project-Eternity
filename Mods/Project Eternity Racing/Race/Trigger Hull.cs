using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A convex piece of a volume that detects the ships without blocking them, in world units: its corners, their bounds,
    /// and the planes of its faces with their normals pointing out of the piece. A brush volume, such as a water body, is made of such pieces,
    /// often turned on their own axes and with sloped tops, so the box that bounds a piece's corners is far larger than the piece.
    /// </summary>
    public class TriggerHull
    {
        /// <summary>
        /// Distance in world units within which a corner lies on a face's plane.
        /// </summary>
        private const float PlaneTolerance = 0.01f;

        public readonly List<Vector3> ListWorldPoint;
        public readonly BoundingBox Bounds;
        public readonly List<Vector3> ListFaceNormal;
        public readonly List<float> ListFaceDistance;

        public TriggerHull(List<Vector3> ListWorldPoint)
        {
            this.ListWorldPoint = ListWorldPoint;

            Bounds = BoundingBox.CreateFromPoints(ListWorldPoint);
            ListFaceNormal = new List<Vector3>();
            ListFaceDistance = new List<float>();

            AddFaces();
        }

        /// <summary>
        /// Whether the place, in world units, is inside the piece.
        /// </summary>
        public bool IsInside(Vector3 WorldPosition)
        {
            for (int F = 0; F < ListFaceNormal.Count; ++F)
            {
                if (Vector3.Dot(ListFaceNormal[F], WorldPosition) > ListFaceDistance[F])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// The highest point of the piece on the line through the place along the up direction, in world units. False when the line misses the piece.
        /// </summary>
        public bool GetTopPoint(Vector3 WorldPosition, Vector3 WorldUp, out Vector3 TopPoint)
        {
            float LowestDistance = float.MinValue;
            float HighestDistance = float.MaxValue;

            TopPoint = WorldPosition;
            for (int F = 0; F < ListFaceNormal.Count; ++F)
            {
                float UpRate = Vector3.Dot(ListFaceNormal[F], WorldUp);
                float DistanceLeft = ListFaceDistance[F] - Vector3.Dot(ListFaceNormal[F], WorldPosition);

                if (UpRate > 0f)
                {
                    HighestDistance = MathHelper.Min(HighestDistance, DistanceLeft / UpRate);
                }
                else if (UpRate < 0f)
                {
                    LowestDistance = MathHelper.Max(LowestDistance, DistanceLeft / UpRate);
                }
                else if (DistanceLeft < 0f)
                {
                    return false;
                }
            }

            if (LowestDistance > HighestDistance)
            {
                return false;
            }

            TopPoint = WorldPosition + WorldUp * HighestDistance;

            return true;
        }

        /// <summary>
        /// Every plane through three corners with no corner beyond it is a face. Corners on a shared plane give it once.
        /// </summary>
        private void AddFaces()
        {
            for (int P = 0; P < ListWorldPoint.Count; ++P)
            {
                for (int Q = P + 1; Q < ListWorldPoint.Count; ++Q)
                {
                    for (int R = Q + 1; R < ListWorldPoint.Count; ++R)
                    {
                        Vector3 Normal = Vector3.Cross(ListWorldPoint[Q] - ListWorldPoint[P], ListWorldPoint[R] - ListWorldPoint[P]);
                        float NormalLength = Normal.Length();
                        if (NormalLength < PlaneTolerance)
                        {
                            continue;
                        }

                        Normal /= NormalLength;
                        float Distance = Vector3.Dot(Normal, ListWorldPoint[P]);

                        if (IsOutsideOfEveryCorner(Normal, Distance))
                        {
                            AddFace(Normal, Distance);
                        }
                        else if (IsOutsideOfEveryCorner(-Normal, -Distance))
                        {
                            AddFace(-Normal, -Distance);
                        }
                    }
                }
            }
        }

        private bool IsOutsideOfEveryCorner(Vector3 Normal, float Distance)
        {
            foreach (Vector3 Corner in ListWorldPoint)
            {
                if (Vector3.Dot(Normal, Corner) - Distance > PlaneTolerance)
                {
                    return false;
                }
            }

            return true;
        }

        private void AddFace(Vector3 Normal, float Distance)
        {
            for (int F = 0; F < ListFaceNormal.Count; ++F)
            {
                if (Vector3.Dot(ListFaceNormal[F], Normal) > 0.9999f && MathHelper.Distance(ListFaceDistance[F], Distance) < PlaneTolerance)
                {
                    return;
                }
            }

            ListFaceNormal.Add(Normal);
            ListFaceDistance.Add(Distance);
        }
    }
}
