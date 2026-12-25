using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;
using SharpGLTF.Schema2;
using SharpGLTF.Transforms;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A joint of a face. Where each shape puts it is read once, so a face shows its shapes without posing the whole body again.
    /// </summary>
    public sealed class StageFaceJoint
    {
        private readonly AffineTransform[] ArrayShapePose;
        private AffineTransform MixedPose;

        public readonly int NodeIndex;
        // What holds it: another joint of the face, or the head.
        public readonly int HoldingNodeIndex;

        public StageFaceJoint(Node FileNode, Animation FileShapes, int ShapeCount, float ShapesPerSecond, int NodeIndex, int HoldingNodeIndex)
        {
            this.NodeIndex = NodeIndex;
            this.HoldingNodeIndex = HoldingNodeIndex;
            ArrayShapePose = new AffineTransform[ShapeCount];
            NodeCurveSamplers ShapeCurves = FileNode.GetCurveSamplers(FileShapes);
            for (int S = 0; S < ShapeCount; S++)
            {
                ArrayShapePose[S] = ShapeCurves.GetLocalTransform(S / ShapesPerSecond).GetDecomposed();
            }

            MixedPose = ArrayShapePose[0];
        }

        /// <summary>
        /// Mixes a shape with those already there. ShapeFrame: its frame, between two of them for a shape on its way from one to the other; Weight: 1 hides what was there.
        /// </summary>
        public void Mix(float ShapeFrame, float Weight)
        {
            int ShapeIndex = Convert.ToInt32(MathF.Floor(ShapeFrame));
            AffineTransform ShapePose = ArrayShapePose[ShapeIndex];
            if (ShapeFrame > ShapeIndex)
            {
                ShapePose = ArmatureNodes.BlendPoses(ShapePose, ArrayShapePose[ShapeIndex + 1], ShapeFrame - ShapeIndex);
            }

            if (Weight < 1)
            {
                ShapePose = ArmatureNodes.BlendPoses(MixedPose, ShapePose, Weight);
            }

            MixedPose = ShapePose;
        }

        /// <summary>
        /// Where the mix puts the joint in the model. HoldingPose: where what holds it is.
        /// </summary>
        public Matrix GetPose(Matrix HoldingPose)
        {
            return StageModel.ReadMatrix(MixedPose.Matrix) * HoldingPose;
        }
    }
}
