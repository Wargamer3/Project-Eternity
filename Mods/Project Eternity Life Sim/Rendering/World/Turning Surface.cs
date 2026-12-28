using System;
using Microsoft.Xna.Framework;
using SharpGLTF.Animations;
using SharpGLTF.Schema2;
using SharpGLTF.Transforms;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A part of a placed model that keeps turning, such as the sails of a mill, for the copy of the model that is drawn from afar.
    /// </summary>
    public class TurningSurface
    {
        // The animation that a placed model repeats without end.
        public const string MotionName = "Moving";

        private readonly ICurveSampler<System.Numerics.Quaternion> RotationSampler;
        private readonly double Duration;
        private readonly System.Numerics.Vector3 RestScale;
        private readonly System.Numerics.Vector3 RestTranslation;
        private readonly System.Numerics.Matrix4x4 ParentWorld;
        // Takes the surface, whose points are kept in their resting place, back to the space of its node.
        private readonly System.Numerics.Matrix4x4 InverseRestWorld;

        public TurningSurface(Node TurningNode, AnimationChannel TurningChannel, double Duration)
        {
            this.Duration = Duration;
            RotationSampler = TurningChannel.GetRotationSampler().CreateCurveSampler(true);
            AffineTransform Rest = TurningNode.LocalTransform;
            RestScale = Rest.Scale;
            RestTranslation = Rest.Translation;
            ParentWorld = System.Numerics.Matrix4x4.Identity;
            if (TurningNode.VisualParent != null)
            {
                ParentWorld = TurningNode.VisualParent.WorldMatrix;
            }

            System.Numerics.Matrix4x4.Invert(TurningNode.WorldMatrix, out InverseRestWorld);
        }

        /// <summary>
        /// Gets the channel that turns the node in the motion of its model. Null for a node that stays still.
        /// </summary>
        public static AnimationChannel GetChannel(ModelRoot Root, Node MeshNode)
        {
            foreach (Animation PlacedMotion in Root.LogicalAnimations)
            {
                if (PlacedMotion.Name != MotionName)
                {
                    continue;
                }

                foreach (AnimationChannel MotionChannel in PlacedMotion.Channels)
                {
                    if (MotionChannel.TargetNode == MeshNode && MotionChannel.TargetNodePath == PropertyPath.rotation)
                    {
                        return MotionChannel;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Gets how far the surface has turned from its resting place, in the space of its model.
        /// </summary>
        public Matrix GetTurn(double Seconds)
        {
            AffineTransform Turned = new AffineTransform(RestScale, RotationSampler.GetPoint(Convert.ToSingle(Seconds % Duration)), RestTranslation);
            return InverseRestWorld * Turned.Matrix * ParentWorld;
        }
    }
}
