using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The neck of a character: it turns the head toward what its face looks at, over what its animation does. Everything that hangs from it turns with it.
    /// </summary>
    public sealed class StageNeck
    {
        private const string NeckJointName = "k_kubi";
        private const string HeadJointName = "head";
        // How far a head turns, in degrees.
        private const float LargestYaw = 65;
        private const float LargestPitch = 35;
        private const float SmallestTurn = 0.0001f;

        private readonly IPosedModel Skeleton;
        private readonly int NeckNodeIndex;
        private readonly int HeadNodeIndex;
        private readonly bool[] ArrayIsTurned;
        // The way the face looks and its top, as the head has them before any animation.
        private readonly Vector3 FaceWay;
        private readonly Vector3 FaceTop;
        // What the neck adds to the joints it holds, in the model.
        private Matrix Turn;

        public bool IsTurned { get; private set; }

        public StageNeck(IPosedModel Skeleton)
        {
            this.Skeleton = Skeleton;
            Turn = Matrix.Identity;
            NeckNodeIndex = -1;
            HeadNodeIndex = -1;
            ArrayIsTurned = new bool[0];
            List<string> ListNodeName = Skeleton.GetNodeNames();
            if (!ListNodeName.Contains(NeckJointName) || !ListNodeName.Contains(HeadJointName))
            {
                return;
            }

            List<int> ListTurnedNode = Skeleton.GetAttachedNodes(new List<string>() { NeckJointName });
            NeckNodeIndex = ListTurnedNode[0];
            HeadNodeIndex = Skeleton.GetAttachedNodes(new List<string>() { HeadJointName })[0];
            foreach (int TurnedNodeIndex in ListTurnedNode)
            {
                if (TurnedNodeIndex >= ArrayIsTurned.Length)
                {
                    Array.Resize(ref ArrayIsTurned, TurnedNodeIndex + 1);
                }

                ArrayIsTurned[TurnedNodeIndex] = true;
            }

            // A model looks along its Z axis.
            Matrix FromHead = Matrix.Invert(Skeleton.GetNodeModelTransform(HeadNodeIndex));
            FaceWay = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitZ, FromHead));
            FaceTop = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, FromHead));
        }

        /// <summary>
        /// Turns the head as much as a face asks for, over the pose the skeleton has now. World: where the model stands. Tells whether the head moved.
        /// </summary>
        public bool TurnHead(SceneFacePose Face, Matrix World)
        {
            float Part = Face.HeadPart * Face.LookPart;
            bool WasTurned = IsTurned;
            Matrix FormerTurn = Turn;
            IsTurned = false;
            Turn = Matrix.Identity;
            if (NeckNodeIndex < 0 || Part <= 0)
            {
                return WasTurned;
            }

            Matrix HeadPose = Skeleton.GetNodeModelTransform(HeadNodeIndex);
            Vector3 Way = Vector3.Normalize(Vector3.TransformNormal(FaceWay, HeadPose));
            Vector3 Top = Vector3.Normalize(Vector3.TransformNormal(FaceTop, HeadPose));
            Vector3 Left = Vector3.Cross(Top, Way);
            Vector3 LookWay = Vector3.Transform(Face.LookPoint, Matrix.Invert(World)) - HeadPose.Translation;
            float Ahead = Vector3.Dot(LookWay, Way);
            float Aside = Vector3.Dot(LookWay, Left);
            float Yaw = MathHelper.ToDegrees(MathF.Atan2(Aside, Ahead));
            float Pitch = MathHelper.ToDegrees(MathF.Atan2(Vector3.Dot(LookWay, Top), new Vector2(Aside, Ahead).Length()));
            Yaw = MathHelper.ToRadians(Math.Clamp(Yaw, -LargestYaw, LargestYaw) * Part);
            Pitch = MathHelper.ToRadians(Math.Clamp(Pitch, -LargestPitch, LargestPitch) * Part);
            if (Math.Abs(Yaw) + Math.Abs(Pitch) < SmallestTurn)
            {
                return WasTurned;
            }

            IsTurned = true;
            Matrix SideTurn = Matrix.CreateFromAxisAngle(Top, Yaw);
            Matrix UpTurn = Matrix.CreateFromAxisAngle(-Vector3.TransformNormal(Left, SideTurn), Pitch);
            Vector3 NeckPlace = Skeleton.GetNodeModelTransform(NeckNodeIndex).Translation;
            Turn = Matrix.CreateTranslation(-NeckPlace) * SideTurn * UpTurn * Matrix.CreateTranslation(NeckPlace);
            return !WasTurned || Turn != FormerTurn;
        }

        /// <summary>
        /// Forgets the scene before.
        /// </summary>
        public void Rest()
        {
            IsTurned = false;
            Turn = Matrix.Identity;
        }

        /// <summary>
        /// Where a joint is in the model, once the head is turned.
        /// </summary>
        public Matrix GetNodeModelTransform(int NodeIndex)
        {
            Matrix Pose = Skeleton.GetNodeModelTransform(NodeIndex);
            if (IsTurned && NodeIndex >= 0 && NodeIndex < ArrayIsTurned.Length && ArrayIsTurned[NodeIndex])
            {
                return Pose * Turn;
            }

            return Pose;
        }
    }
}
