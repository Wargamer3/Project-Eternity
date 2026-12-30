using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A joint of a cloth that looks at the point at the end of its bone. In a net, the points beside that one also turn it around the bone.
    /// </summary>
    public sealed class StageClothBone
    {
        private const float Nothing = 1e-12f;
        // Two ways that are nearly opposite.
        private const float Opposite = -0.9999f;

        private readonly int HolderIndex;
        private readonly int EndIndex;
        private readonly bool HasRest;
        private readonly int[] ArrayBesideIndex;
        // At which angle around the bone each point beside is at rest, counted from two ways that make a corner with the bone.
        private readonly float[] ArrayRestAngle;
        private readonly float[] ArrayAngle;
        private Vector3 FirstCorner;
        private Vector3 SecondCorner;
        // The turn of the joint at rest, and the way of its bone.
        private Quaternion RestTurn;
        private Vector3 RestWay;
        public readonly int JointIndex;

        /// <param name="ListBesideIndex">The points beside the end of the bone; empty for a chain.</param>
        public StageClothBone(StageClothPoint StartPoint, StageClothPoint EndPoint, int EndIndex, List<int> ListBesideIndex, StageJointTree Tree)
        {
            JointIndex = StartPoint.JointIndex;
            HolderIndex = Tree.ArrayHolderIndex[JointIndex];
            this.EndIndex = EndIndex;
            HasRest = StartPoint.HasRest;
            RestTurn = StartPoint.RestTurn;
            RestWay = StartPoint.RestWay;
            ArrayBesideIndex = ListBesideIndex.ToArray();
            ArrayRestAngle = new float[ArrayBesideIndex.Length];
            ArrayAngle = new float[ArrayBesideIndex.Length];
        }

        /// <summary>
        /// Finds how the joint is at rest: as its settings say, or as the character has it when the calculation starts. RestPose: the character before any animation.
        /// </summary>
        public void Start(StageClothPoint[] ArrayPoint, StageJointPose Pose, StageJointPose RestPose, StageJointTree Tree)
        {
            StageClothPoint EndPoint = ArrayPoint[EndIndex];
            if (!HasRest)
            {
                RestTurn = Pose.GetTurn(JointIndex);
                RestWay = Pose.GetPlace(EndPoint.JointIndex);
                if (EndPoint.JointIndex == JointIndex)
                {
                    RestWay = EndPoint.Offset;
                }

                RestWay = Vector3.Transform(RestWay, RestTurn);
            }

            if (ArrayBesideIndex.Length == 0)
            {
                return;
            }

            Vector3 BoneWay = Normalize(RestWay);
            Vector3 Up = Vector3.UnitY;
            if (MathF.Abs(BoneWay.Y) >= 0.99f)
            {
                Up = Vector3.UnitZ;
            }

            FirstCorner = Normalize(Vector3.Cross(BoneWay, Up));
            SecondCorner = Normalize(Vector3.Cross(BoneWay, FirstCorner));
            Quaternion ToHolder = Quaternion.Conjugate(RestPose.GetModelTurn(Tree.ArrayHolderIndex[EndPoint.JointIndex]));
            Vector3 EndPlace = EndPoint.GetPlace(RestPose);
            for (int B = 0; B < ArrayBesideIndex.Length; B++)
            {
                Vector3 WayBeside = Vector3.Transform(ArrayPoint[ArrayBesideIndex[B]].GetPlace(RestPose) - EndPlace, ToHolder);
                ArrayRestAngle[B] = MathF.Atan2(Vector3.Dot(WayBeside, SecondCorner), Vector3.Dot(WayBeside, FirstCorner));
            }
        }

        /// <summary>
        /// Turns the joint toward its point. Its bone keeps its length.
        /// </summary>
        public void Aim(StageJointPose Pose, Vector3[] ArrayPointPlace)
        {
            Quaternion ToHolder = Quaternion.Conjugate(Pose.GetModelTurn(HolderIndex));
            Quaternion AimTurn = GetTurnBetween(RestWay, Vector3.Transform(ArrayPointPlace[EndIndex] - Pose.GetModelPlace(JointIndex), ToHolder));
            if (ArrayBesideIndex.Length > 0)
            {
                Vector3 ShownFirstCorner = Vector3.Transform(FirstCorner, AimTurn);
                Vector3 ShownSecondCorner = Vector3.Transform(SecondCorner, AimTurn);
                for (int B = 0; B < ArrayBesideIndex.Length; B++)
                {
                    Vector3 WayBeside = Vector3.Transform(ArrayPointPlace[ArrayBesideIndex[B]] - ArrayPointPlace[EndIndex], ToHolder);
                    ArrayAngle[B] = MathF.Atan2(Vector3.Dot(WayBeside, ShownSecondCorner), Vector3.Dot(WayBeside, ShownFirstCorner)) - ArrayRestAngle[B];
                }

                AimTurn *= Quaternion.CreateFromAxisAngle(Normalize(RestWay), GetMiddleAngle());
            }

            Pose.SetTurn(JointIndex, Quaternion.Normalize(AimTurn * RestTurn));
        }

        // The angle in the middle of the others, as the game finds it: counted from nothing or from half a turn, where they are the nearest.
        private float GetMiddleAngle()
        {
            float Sum = 0;
            float SquareSum = 0;
            float OtherSum = 0;
            float OtherSquareSum = 0;
            foreach (float BesideAngle in ArrayAngle)
            {
                float Angle = GetRemainder(BesideAngle + MathF.PI) - MathF.PI;
                float OtherAngle = GetRemainder(Angle) - MathF.PI;
                Sum += Angle;
                SquareSum += Angle * Angle;
                OtherSum += OtherAngle;
                OtherSquareSum += OtherAngle * OtherAngle;
            }

            if (OtherSquareSum >= SquareSum)
            {
                return Sum / ArrayAngle.Length;
            }

            return GetRemainder(OtherSum / ArrayAngle.Length + 2 * MathF.PI) - MathF.PI;
        }

        // An angle between nothing and a whole turn.
        private static float GetRemainder(float Angle)
        {
            return Angle - MathF.Floor(Angle / (2 * MathF.PI)) * 2 * MathF.PI;
        }

        // The smallest turn that brings a way on another.
        private static Quaternion GetTurnBetween(Vector3 StartWay, Vector3 EndWay)
        {
            Vector3 Start = Normalize(StartWay);
            Vector3 End = Normalize(EndWay);
            float Likeness = Vector3.Dot(Start, End);
            if (Likeness < Opposite)
            {
                Vector3 Beside = Vector3.UnitY;
                if (MathF.Abs(Start.X) < 0.9f)
                {
                    Beside = Vector3.UnitX;
                }

                return new Quaternion(Normalize(Vector3.Cross(Start, Beside)), 0);
            }

            return Quaternion.Normalize(new Quaternion(Vector3.Cross(Start, End), 1 + Likeness));
        }

        private static Vector3 Normalize(Vector3 Way)
        {
            return Way / (Way.Length() + Nothing);
        }
    }
}
