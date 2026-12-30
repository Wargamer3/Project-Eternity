using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The skeleton a scene moves. It is posed by the engine and keeps what the scene asks of the materials, for the model drawn over it.
    /// </summary>
    public sealed class StagePosedModel : IPosedModel
    {
        private readonly Animated3DModel Skeleton;
        private readonly StageNeck Neck;
        // The clothes and the joints that no animation moves; null for a model without them.
        private readonly StageClothes Clothes;
        // The skeleton moved since the clothes followed it.
        private bool IsMoved;
        // Its pose comes from several clips.
        private bool HasMixedPose;
        private List<ModelAnimationLayer> ListPlayedLayer;
        private readonly Dictionary<int, ModelMaterialSample> DicMaterialSample;
        private readonly Dictionary<int, Texture2D> DicMaterialTexture;

        public IReadOnlyList<string> AnimationNames => Skeleton.AnimationNames;
        public int SelectedAnimationIndex => Skeleton.SelectedAnimationIndex;
        public string ActiveAnimationName => Skeleton.ActiveAnimationName;
        public double AnimationSeconds => Skeleton.AnimationSeconds;

        /// <param name="WornFile">The model of what the character wears, that says how it hangs. The one of the scene when they wear nothing else.</param>
        public StagePosedModel(Animated3DModel Skeleton, ModelRoot ModelFile, ModelRoot WornFile)
        {
            this.Skeleton = Skeleton;
            Neck = new StageNeck(Skeleton);
            if (StageClothes.IsIn(WornFile))
            {
                Clothes = new StageClothes(ModelFile, WornFile, Skeleton, Neck);
            }

            IsMoved = true;
            DicMaterialSample = new Dictionary<int, ModelMaterialSample>();
            DicMaterialTexture = new Dictionary<int, Texture2D>();
        }

        /// <summary>
        /// Puts the skeleton and the materials back as they were when the model was loaded.
        /// </summary>
        public void Rest()
        {
            SetAnimationLayers(null);
            StopAnimation();
            Neck.Rest();
            if (Clothes != null)
            {
                Clothes.Rest();
            }

            DicMaterialSample.Clear();
            DicMaterialTexture.Clear();
        }

        public double AnimationDuration(string Name)
        {
            return Skeleton.AnimationDuration(Name);
        }

        public void PlayAnimation(string Name)
        {
            IsMoved |= Skeleton.ActiveAnimationName != Name;
            Skeleton.PlayAnimation(Name);
        }

        public void StopAnimation()
        {
            IsMoved |= Skeleton.SelectedAnimationIndex >= 0;
            Skeleton.StopAnimation();
        }

        public void SetAnimationSeconds(double Seconds)
        {
            double FormerSeconds = Skeleton.AnimationSeconds;
            Skeleton.SetAnimationSeconds(Seconds);
            IsMoved |= HasMixedPose || Skeleton.AnimationSeconds != FormerSeconds;
            HasMixedPose = false;
        }

        public void SetAnimationPoseSequence(List<Animated3DModel.AnimationPoseSample> ListPoseSample)
        {
            Skeleton.SetAnimationPoseSequence(ListPoseSample);
            IsMoved = true;
            HasMixedPose = true;
        }

        public ModelAnimationLayer CreateAnimationLayer(string AnimationName, List<int> ListNodeIndex)
        {
            return Skeleton.CreateAnimationLayer(AnimationName, ListNodeIndex);
        }

        public void SetAnimationLayers(List<ModelAnimationLayer> ListLayer)
        {
            Skeleton.SetAnimationLayers(ListLayer);
            ListPlayedLayer = ListLayer;
            IsMoved = true;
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

        /// <summary>
        /// Turns the head toward what a face looks at. World: where the model stands.
        /// </summary>
        public void TurnHead(SceneFacePose Face, Matrix World)
        {
            IsMoved |= Neck.TurnHead(Face, World);
        }

        public Matrix GetNodeModelTransform(int NodeIndex)
        {
            if (Clothes == null || !Clothes.Moves(NodeIndex))
            {
                return Neck.GetNodeModelTransform(NodeIndex);
            }

            FollowSkeleton();
            return StageModel.ReadMatrix(Clothes.GetShownTransform(NodeIndex));
        }

        private void FollowSkeleton()
        {
            if (!IsMoved)
            {
                return;
            }

            IsMoved = false;
            if (Skeleton.SelectedAnimationIndex < 0)
            {
                Clothes.ShowPose(string.Empty, 0);
            }
            else if (HasMixedPose || HasPlayedLayer() || Neck.IsTurned)
            {
                Clothes.ShowPose(Skeleton.ActiveAnimationName, Skeleton.AnimationSeconds);
            }
            else
            {
                Clothes.ShowClip(Skeleton.ActiveAnimationName, Skeleton.AnimationSeconds);
            }
        }

        private bool HasPlayedLayer()
        {
            if (ListPlayedLayer != null)
            {
                foreach (ModelAnimationLayer Layer in ListPlayedLayer)
                {
                    if (Layer.Weight > 0)
                    {
                        return true;
                    }
                }
            }

            return false;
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
