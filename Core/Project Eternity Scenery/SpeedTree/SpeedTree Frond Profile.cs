using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The cross-section an extruded frond sweeps along its branch (8288CE88): the profile curve laid across the frond's width in its YZ plane,
    /// mirrored about its middle, with a normal and a binormal at each point.
    /// </summary>
    public sealed class SpeedTreeFrondProfile
    {
        private const float HalfPi = 1.5707964f;
        private const float MirrorScale = -1f;
        private const float AngleBlend = 0.5f;

        public readonly List<Vector3> ListPoint;
        public readonly List<Vector3> ListNormal;
        public readonly List<Vector3> ListBinormal;

        public SpeedTreeFrondProfile()
        {
            ListPoint = new List<Vector3>();
            ListNormal = new List<Vector3>();
            ListBinormal = new List<Vector3>();
        }

        /// <summary>
        /// Builds the profile of a frond of FrondWidth: SegmentCount points from one edge to the middle, each raised by the curve's value there less its value at the edge,
        /// then the same points mirrored to the other edge. Each evaluation of the curve draws from Random.
        /// </summary>
        public void Compute(SpeedTreeBezierSpline Profile, int SegmentCount, float FrondWidth, SpeedTreeRandom Random)
        {
            ListPoint.Clear();
            ListNormal.Clear();
            ListBinormal.Clear();
            float EdgeHeight = Profile.Evaluate(0f, false, Random) * FrondWidth;
            for (int P = 0; P < SegmentCount; ++P)
            {
                float Across = 1f - Convert.ToSingle(P) / (Convert.ToSingle(SegmentCount) - 1f);
                float Side = -(FrondWidth * Across);
                float Height = Profile.Evaluate(Across, false, Random) * FrondWidth - EdgeHeight;
                ListPoint.Add(new Vector3(0f, Side, Height));
            }

            for (int P = SegmentCount - 2; P >= 0; --P)
            {
                Vector3 MirroredPoint = ListPoint[P];
                ListPoint.Add(new Vector3(MirroredPoint.X, MirroredPoint.Y * MirrorScale, MirroredPoint.Z));
            }

            for (int P = 0; P < ListPoint.Count; ++P)
            {
                float NormalAngle = GetNormalAngle(P, SegmentCount);
                float NormalCosine = Convert.ToSingle(Math.Cos(NormalAngle));
                float NormalSine = Convert.ToSingle(Math.Sin(NormalAngle));
                ListNormal.Add(SpeedTreeVector.Normalize(new Vector3(0f, NormalCosine, NormalSine)));
                float BinormalAngle = HalfPi + NormalAngle;
                float BinormalCosine = Convert.ToSingle(Math.Cos(BinormalAngle));
                float BinormalSine = Convert.ToSingle(Math.Sin(BinormalAngle));
                ListBinormal.Add(SpeedTreeVector.Normalize(new Vector3(0f, -BinormalCosine, -BinormalSine)));
            }
        }

        /// <summary>
        /// The angle of the normal at point P in the YZ plane: straight up at the middle, square to the segment at either edge,
        /// and square to the mean direction of the two segments in between.
        /// </summary>
        private float GetNormalAngle(int P, int SegmentCount)
        {
            if (P == SegmentCount - 1)
            {
                return HalfPi;
            }

            if (P == 0)
            {
                return HalfPi + GetSegmentAngle(ListPoint[0], ListPoint[1]);
            }

            if (P == ListPoint.Count - 1)
            {
                return HalfPi + GetSegmentAngle(ListPoint[P - 1], ListPoint[P]);
            }

            float NextAngle = GetSegmentAngle(ListPoint[P], ListPoint[P + 1]);
            float PreviousAngle = GetSegmentAngle(ListPoint[P - 1], ListPoint[P]);
            return (PreviousAngle + NextAngle) * AngleBlend + HalfPi;
        }

        /// <summary>
        /// The direction from Start to End in the YZ plane (828017A0, atan2 in double precision).
        /// </summary>
        private static float GetSegmentAngle(Vector3 Start, Vector3 End)
        {
            float Across = End.Y - Start.Y;
            float Up = End.Z - Start.Z;
            return Convert.ToSingle(Math.Atan2(Up, Across));
        }
    }
}
