using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Rendering
{
    /// <summary>
    /// A point light placed on a node of a model, such as the fire of a torch. The node can move, and its strength can follow the animation of the model.
    /// </summary>
    public sealed class ModelPointLight
    {
        private readonly int NodeIndex;
        private readonly Vector3 Color;
        private readonly float Intensity;
        private readonly float Radius;
        private readonly List<GltfLightAnimation> ListIntensityAnimation;

        public ModelPointLight(PunctualLight Light, int NodeIndex, List<GltfLightAnimation> ListLightAnimation)
        {
            this.NodeIndex = NodeIndex;
            Color = new Vector3(Light.Color.X, Light.Color.Y, Light.Color.Z);
            Intensity = Light.Intensity;
            Radius = Light.Range;

            ListIntensityAnimation = new List<GltfLightAnimation>();
            foreach (GltfLightAnimation LightAnimation in ListLightAnimation)
            {
                if (LightAnimation.LightIndex == Light.LogicalIndex)
                {
                    ListIntensityAnimation.Add(LightAnimation);
                }
            }
        }

        /// <summary>
        /// The light as it is now, for a model drawn with that world matrix.
        /// </summary>
        public PointLight GetPointLight(Animated3DModel LitModel, Matrix World)
        {
            Matrix NodeWorld = LitModel.GetNodeModelTransform(NodeIndex) * World;
            float WorldScale = new Vector3(World.M11, World.M12, World.M13).Length();

            return new PointLight(NodeWorld.Translation, Color * GetIntensity(LitModel), Radius * WorldScale);
        }

        private float GetIntensity(Animated3DModel LitModel)
        {
            foreach (GltfLightAnimation IntensityAnimation in ListIntensityAnimation)
            {
                if (IntensityAnimation.AnimationIndex == LitModel.SelectedAnimationIndex)
                {
                    return IntensityAnimation.IntensitySampler.GetPoint(Convert.ToSingle(LitModel.AnimationSeconds));
                }
            }

            return Intensity;
        }
    }
}
