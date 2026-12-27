using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using SharpGLTF.Transforms;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Which way the head of a body faces. The bones of two bodies don't have the same axes, so it is read once from the body at rest, which looks straight ahead.
    /// </summary>
    public sealed class HeadDirection
    {
        private readonly NodeInstance Head;
        // In the axes of the bone.
        private readonly Vector3 Forward;
        private readonly Vector3 Up;
        private readonly Vector3 Left;

        private HeadDirection(NodeInstance Head, Vector3 RestForward, Vector3 RestUp, Vector3 RestLeft)
        {
            this.Head = Head;
            Forward = GetBoneDirection(Head.ModelMatrix, RestForward);
            Up = GetBoneDirection(Head.ModelMatrix, RestUp);
            Left = GetBoneDirection(Head.ModelMatrix, RestLeft);
        }

        private static Vector3 GetBoneDirection(Matrix4x4 RestBone, Vector3 RestDirection)
        {
            Matrix4x4.Decompose(RestBone, out _, out Quaternion RestRotation, out _);
            return Vector3.Transform(RestDirection, Quaternion.Inverse(RestRotation));
        }

        // Null for a body without a human skeleton. The body keeps its pose.
        public static HeadDirection Read(LifeSimModel Body)
        {
            IReadOnlyList<NodeInstance> ListNode = Body.Armature.LogicalNodes;
            int HeadIndex = SeatMotion.Find(ListNode, "Head");
            int HipsIndex = SeatMotion.Find(ListNode, "Hips");
            int LeftArmIndex = SeatMotion.Find(ListNode, "LeftArm");
            int RightArmIndex = SeatMotion.Find(ListNode, "RightArm");
            if (HeadIndex < 0 || HipsIndex < 0 || LeftArmIndex < 0 || RightArmIndex < 0)
            {
                return null;
            }

            List<AffineTransform> ListOwnPose = new List<AffineTransform>(ListNode.Count);
            List<SparseWeight8> ListOwnMorph = new List<SparseWeight8>(ListNode.Count);
            foreach (NodeInstance PosedNode in ListNode)
            {
                ListOwnPose.Add(PosedNode.LocalTransform);
                ListOwnMorph.Add(PosedNode.MorphWeights);
            }

            Body.Armature.SetPoseTransforms();
            Vector3 RestUp = GetStandingAxis(ListNode[HeadIndex].ModelMatrix.Translation - ListNode[HipsIndex].ModelMatrix.Translation);
            Vector3 Shoulders = ListNode[LeftArmIndex].ModelMatrix.Translation - ListNode[RightArmIndex].ModelMatrix.Translation;
            Vector3 RestForward = Vector3.Normalize(Vector3.Cross(Shoulders, RestUp));
            HeadDirection Direction = new HeadDirection(ListNode[HeadIndex], RestForward, RestUp, Vector3.Cross(RestUp, RestForward));
            for (int N = 0; N < ListNode.Count; N++)
            {
                ListNode[N].LocalTransform = ListOwnPose[N];
                ListNode[N].MorphWeights = ListOwnMorph[N];
            }

            return Direction;
        }

        // The axis the body stands along: its back can lean, even at rest, and not every model has the same axis up.
        private static Vector3 GetStandingAxis(Vector3 Spine)
        {
            Vector3 Length = Vector3.Abs(Spine);
            if (Length.Y >= Length.X && Length.Y >= Length.Z)
            {
                return Vector3.UnitY * MathF.Sign(Spine.Y);
            }

            if (Length.Z >= Length.X)
            {
                return Vector3.UnitZ * MathF.Sign(Spine.Z);
            }

            return Vector3.UnitX * MathF.Sign(Spine.X);
        }

        // How far a point is from where the head faces, in degrees: X to its left, Y up. World: where the body stands.
        public Vector2 GetAngles(Matrix4x4 World, Vector3 Point)
        {
            Matrix4x4 HeadWorld = Head.ModelMatrix * World;
            Vector3 Way = Point - HeadWorld.Translation;
            float Ahead = Vector3.Dot(Way, Vector3.Normalize(Vector3.TransformNormal(Forward, HeadWorld)));
            float Aside = Vector3.Dot(Way, Vector3.Normalize(Vector3.TransformNormal(Left, HeadWorld)));
            float Above = Vector3.Dot(Way, Vector3.Normalize(Vector3.TransformNormal(Up, HeadWorld)));
            float Yaw = MathF.Atan2(Aside, Ahead);
            float Pitch = MathF.Atan2(Above, MathF.Sqrt(Ahead * Ahead + Aside * Aside));
            return new Vector2(Yaw, Pitch) * (180f / MathF.PI);
        }
    }
}
