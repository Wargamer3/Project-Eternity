using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The model of something the game lends to a scene only to be placed, such as a part of the map: it has no motion, and the game draws it.
    /// </summary>
    public class EditedSceneStillModel : IPosedModel
    {
        private const int NoAnimation = -1;

        private readonly List<string> ListAnimationName;

        public EditedSceneStillModel()
        {
            ListAnimationName = new List<string>();
        }

        public IReadOnlyList<string> AnimationNames
        {
            get
            {
                return ListAnimationName;
            }
        }

        public int SelectedAnimationIndex
        {
            get
            {
                return NoAnimation;
            }
        }

        public string ActiveAnimationName
        {
            get
            {
                return string.Empty;
            }
        }

        public double AnimationSeconds
        {
            get
            {
                return 0d;
            }
        }

        public double AnimationDuration(string Name)
        {
            return 0d;
        }

        public void PlayAnimation(string Name)
        {
        }

        public void StopAnimation()
        {
        }

        public void SetAnimationSeconds(double Seconds)
        {
        }

        public void SetAnimationPoseSequence(List<Animated3DModel.AnimationPoseSample> ListPoseSample)
        {
        }

        public ModelAnimationLayer CreateAnimationLayer(string AnimationName, List<int> ListNodeIndex)
        {
            return new ModelAnimationLayer(NoAnimation, ListNodeIndex);
        }

        public void SetAnimationLayers(List<ModelAnimationLayer> ListLayer)
        {
        }

        public List<int> GetAttachedNodes(List<string> ListNodeName)
        {
            return new List<int>();
        }

        public List<string> GetNodeNames()
        {
            return new List<string>();
        }

        public int GetHoldingNode(int NodeIndex)
        {
            return NoAnimation;
        }

        public Matrix GetNodeModelTransform(int NodeIndex)
        {
            return Matrix.Identity;
        }

        public List<string> GetMaterialNames()
        {
            return new List<string>();
        }

        public void SetMaterialTextures(IReadOnlyDictionary<int, Texture2D> DicTexture)
        {
        }

        public void SetMaterialSamples(IReadOnlyDictionary<int, ModelMaterialSample> DicSample)
        {
        }
    }
}
