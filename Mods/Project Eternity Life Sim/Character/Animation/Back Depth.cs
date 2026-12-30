using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How far behind the joints of its thighs the skin of a body is, measured on the body itself: one that lies on its back rests on it.
    public static class BackDepth
    {
        // What is measured around the joint, in meters of the model: a slice of the buttocks, beside the middle where a tail would be.
        private const float SliceMeters = .08f;
        private const float InsideMeters = .03f;
        private const float OutsideMeters = .14f;
        private const float FarthestMeters = .3f;
        // A few points stick out of the others, as the edge of a belt.
        private const float LooseShare = .1f;

        // In units of the model, or the usual depth for a body without the joints. Leaves the body in its bind pose.
        public static float Measure(LifeSimModel BodyModel, float UsualDepth)
        {
            BodyModel.Armature.SetPoseTransforms();
            bool HasHips = GetPlace(BodyModel, "Hips", out Vector3 Hips);
            bool HasThigh = GetPlace(BodyModel, "LeftUpLeg", out Vector3 Thigh);
            bool HasFoot = GetPlace(BodyModel, "LeftFoot", out Vector3 Foot);
            bool HasToes = GetPlace(BodyModel, "LeftToeBase", out Vector3 Toes);
            if (!HasHips || !HasThigh || !HasFoot || !HasToes)
            {
                return UsualDepth;
            }

            float Behind = -MathF.Sign(Toes.Z - Foot.Z);
            List<float> ListDepth = new List<float>();
            foreach (Xna.Vector3 Point in GetSlice(BodyModel, Hips.X, Thigh))
            {
                float Aside = MathF.Abs(Point.X - Hips.X) / ClipWay.BodyUnitsPerMeter;
                float Depth = (Point.Z - Thigh.Z) * Behind;
                bool IsInSlice = MathF.Abs(Point.Y - Thigh.Y) < SliceMeters * ClipWay.BodyUnitsPerMeter && Aside > InsideMeters && Aside < OutsideMeters;
                if (IsInSlice && Depth > 0f && Depth < FarthestMeters * ClipWay.BodyUnitsPerMeter)
                {
                    ListDepth.Add(Depth);
                }
            }

            if (ListDepth.Count == 0)
            {
                return UsualDepth;
            }

            ListDepth.Sort();
            return ListDepth[Convert.ToInt32(MathF.Floor((ListDepth.Count - 1) * (1f - LooseShare)))];
        }

        private static List<Xna.Vector3> GetSlice(LifeSimModel BodyModel, float MiddleX, Vector3 Thigh)
        {
            Xna.Vector3 Center = new Xna.Vector3(MiddleX, Thigh.Y, Thigh.Z);
            Xna.Vector3 Reach = new Xna.Vector3(OutsideMeters, SliceMeters, FarthestMeters) * ClipWay.BodyUnitsPerMeter;
            List<Xna.Vector3> ListPoint = new List<Xna.Vector3>();
            BodyModel.CopyBodyContactTriangles(ListPoint, Xna.Matrix.Identity, new Xna.BoundingBox(Center - Reach, Center + Reach));
            return ListPoint;
        }

        private static bool GetPlace(LifeSimModel BodyModel, string JointName, out Vector3 Place)
        {
            foreach (NodeInstance Joint in BodyModel.Armature.LogicalNodes)
            {
                if (Joint.Name != null && Joint.Name.EndsWith(":" + JointName, StringComparison.Ordinal))
                {
                    Place = Joint.ModelMatrix.Translation;
                    return true;
                }
            }

            Place = Vector3.Zero;
            return false;
        }
    }
}
