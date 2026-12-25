using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The skeleton a scene moves. It is posed by the engine and keeps what the scene asks of the materials, for the model drawn over it.
    /// </summary>
    public sealed class StagePosedModel : IPosedModel
    {
        private readonly Animated3DModel Skeleton;
        private readonly Dictionary<int, ModelMaterialSample> DicMaterialSample;
        private readonly Dictionary<int, Texture2D> DicMaterialTexture;
        // The gestures of the scene, then the shapes of the face over them.
        private readonly List<ModelAnimationLayer> ListLayer;
        private int GestureCount;

        public IReadOnlyList<string> AnimationNames => Skeleton.AnimationNames;
        public int SelectedAnimationIndex => Skeleton.SelectedAnimationIndex;
        public string ActiveAnimationName => Skeleton.ActiveAnimationName;
        public double AnimationSeconds => Skeleton.AnimationSeconds;

        public StagePosedModel(Animated3DModel Skeleton)
        {
            this.Skeleton = Skeleton;
            DicMaterialSample = new Dictionary<int, ModelMaterialSample>();
            DicMaterialTexture = new Dictionary<int, Texture2D>();
            ListLayer = new List<ModelAnimationLayer>();
        }

        /// <summary>
        /// Puts the skeleton and the materials back as they were when the model was loaded.
        /// </summary>
        public void Rest()
        {
            SetAnimationLayers(null);
            Skeleton.StopAnimation();
            DicMaterialSample.Clear();
            DicMaterialTexture.Clear();
        }

        public double AnimationDuration(string Name)
        {
            return Skeleton.AnimationDuration(Name);
        }

        public void PlayAnimation(string Name)
        {
            Skeleton.PlayAnimation(Name);
        }

        public void StopAnimation()
        {
            Skeleton.StopAnimation();
        }

        public void SetAnimationSeconds(double Seconds)
        {
            Skeleton.SetAnimationSeconds(Seconds);
        }

        public void SetAnimationPoseSequence(List<Animated3DModel.AnimationPoseSample> ListPoseSample)
        {
            Skeleton.SetAnimationPoseSequence(ListPoseSample);
        }

        public ModelAnimationLayer CreateAnimationLayer(string AnimationName, List<int> ListNodeIndex)
        {
            return Skeleton.CreateAnimationLayer(AnimationName, ListNodeIndex);
        }

        public void SetAnimationLayers(List<ModelAnimationLayer> ListGestureLayer)
        {
            ListLayer.Clear();
            GestureCount = 0;
            if (ListGestureLayer != null)
            {
                ListLayer.AddRange(ListGestureLayer);
                GestureCount = ListGestureLayer.Count;
            }

            Skeleton.SetAnimationLayers(ListLayer);
        }

        /// <summary>
        /// Shows the shapes of a face over the pose of the body and the gestures of the scene.
        /// </summary>
        public void ShowFaceLayers(List<ModelAnimationLayer> ListFaceLayer)
        {
            ListLayer.RemoveRange(GestureCount, ListLayer.Count - GestureCount);
            ListLayer.AddRange(ListFaceLayer);
            Skeleton.SetAnimationLayers(ListLayer);
        }

        public List<int> GetAttachedNodes(List<string> ListNodeName)
        {
            return Skeleton.GetAttachedNodes(ListNodeName);
        }

        public List<string> GetNodeNames()
        {
            return Skeleton.GetNodeNames();
        }

        public int GetHoldingNode(int NodeIndex)
        {
            return Skeleton.GetHoldingNode(NodeIndex);
        }

        public Matrix GetNodeModelTransform(int NodeIndex)
        {
            return Skeleton.GetNodeModelTransform(NodeIndex);
        }

        public List<string> GetMaterialNames()
        {
            return Skeleton.GetMaterialNames();
        }

        public void SetMaterialTextures(IReadOnlyDictionary<int, Texture2D> DicTexture)
        {
            DicMaterialTexture.Clear();
            if (DicTexture != null)
            {
                foreach (KeyValuePair<int, Texture2D> ReplacedTexture in DicTexture)
                {
                    DicMaterialTexture.Add(ReplacedTexture.Key, ReplacedTexture.Value);
                }
            }
        }

        public void SetMaterialSamples(IReadOnlyDictionary<int, ModelMaterialSample> DicSample)
        {
            DicMaterialSample.Clear();
            if (DicSample != null)
            {
                foreach (KeyValuePair<int, ModelMaterialSample> ChangedMaterial in DicSample)
                {
                    DicMaterialSample.Add(ChangedMaterial.Key, ChangedMaterial.Value);
                }
            }
        }

        public Vector2 GetTextureOffset(int MaterialIndex)
        {
            if (DicMaterialSample.TryGetValue(MaterialIndex, out ModelMaterialSample ChangedMaterial))
            {
                return ChangedMaterial.TextureOffset;
            }

            return Vector2.Zero;
        }

        public float GetOpacity(int MaterialIndex)
        {
            if (DicMaterialSample.TryGetValue(MaterialIndex, out ModelMaterialSample ChangedMaterial) && ChangedMaterial.ReplaceOpacity)
            {
                return ChangedMaterial.Opacity;
            }

            return 1;
        }

        /// <summary>
        /// The texture the scene shows on a material; null while the material keeps its own.
        /// </summary>
        public Texture2D GetReplacedTexture(int MaterialIndex)
        {
            DicMaterialTexture.TryGetValue(MaterialIndex, out Texture2D ReplacedTexture);
            return ReplacedTexture;
        }

        public void Dispose()
        {
            Skeleton.Dispose();
        }
    }
}
