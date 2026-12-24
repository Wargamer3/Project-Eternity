using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Stands for the body of a character the open game lends: it has the names of its animations, parts and materials, and the pose the game last gave it.
    /// The game alone plays its animations and draws it.
    /// </summary>
    public sealed class SceneGameBody : IPosedModel
    {
        private readonly SceneViewCharacter Character;
        private Matrix[] ArrayNodeTransform;

        public IReadOnlyList<string> AnimationNames
        {
            get
            {
                return Character.ListClip;
            }
        }

        public int SelectedAnimationIndex
        {
            get
            {
                return -1;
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
                return 0;
            }
        }

        public SceneGameBody(SceneViewCharacter Character)
        {
            this.Character = Character;
            ArrayNodeTransform = new Matrix[Character.ListHoldingNode.Count];
        }

        public void SetPose(Matrix[] ArrayNodeTransform)
        {
            this.ArrayNodeTransform = ArrayNodeTransform;
        }

        public double AnimationDuration(string Name)
        {
            return Character.DicSecondsByClip[Name];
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
            return new ModelAnimationLayer(Character.ListClip.IndexOf(AnimationName), ListNodeIndex);
        }

        public void SetAnimationLayers(List<ModelAnimationLayer> ListLayer)
        {
        }

        public List<int> GetAttachedNodes(List<string> ListNodeName)
        {
            HashSet<int> SetNamedNode = new HashSet<int>();
            foreach (string NodeName in ListNodeName)
            {
                int NamedNode;
                if (Character.DicNodeIndexByName.TryGetValue(NodeName, out NamedNode))
                {
                    SetNamedNode.Add(NamedNode);
                }
            }

            // A node always comes after the one holding it.
            List<int> ListAttachedNode = new List<int>();
            for (int N = 0; N < Character.ListHoldingNode.Count; N++)
            {
                if (ListNodeName.Count == 0 || SetNamedNode.Contains(N) || ListAttachedNode.Contains(Character.ListHoldingNode[N]))
                {
                    ListAttachedNode.Add(N);
                }
            }

            return ListAttachedNode;
        }

        public List<string> GetNodeNames()
        {
            return Character.ListNodeName;
        }

        public int GetHoldingNode(int NodeIndex)
        {
            return Character.ListHoldingNode[NodeIndex];
        }

        public Matrix GetNodeModelTransform(int NodeIndex)
        {
            return ArrayNodeTransform[NodeIndex];
        }

        public List<string> GetMaterialNames()
        {
            return Character.ListMaterialName;
        }

        public void SetMaterialTextures(IReadOnlyDictionary<int, Texture2D> DicTexture)
        {
        }

        public void SetMaterialSamples(IReadOnlyDictionary<int, ModelMaterialSample> DicSample)
        {
        }
    }
}
