using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;
using SharpGLTF.Runtime;
using SharpGLTF.Transforms;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The body of a character while a scene poses it. The scene says which animations it shows; the skeleton takes the pose when something reads it or when the
    /// body is drawn. Without an animation, the body keeps the pose it had when the scene took it.
    /// </summary>
    public sealed class SceneBody : IPosedModel
    {
        private readonly LifeSimModel Body;
        private readonly AffineTransform[] ArrayTakenPose;
        private readonly SparseWeight8[] ArrayTakenMorph;
        // The pose being built, before the next animation blends into it.
        private readonly AffineTransform[] ArrayBuiltPose;
        private readonly SparseWeight8[] ArrayBuiltMorph;
        private readonly List<int> ListAllNodeIndex;
        private int _SelectedAnimationIndex;
        private double _AnimationSeconds;
        // The samples the pose is built from; null while a single animation plays.
        private List<Animated3DModel.AnimationPoseSample> ListPoseSample;
        private List<ModelAnimationLayer> ListAnimationLayer;
        private IReadOnlyDictionary<int, Texture2D> DicTextureByMaterial;
        private bool HasPose;

        public IReadOnlyList<string> AnimationNames
        {
            get
            {
                return Body.AnimationNames;
            }
        }

        public int SelectedAnimationIndex
        {
            get
            {
                return _SelectedAnimationIndex;
            }
        }

        public string ActiveAnimationName
        {
            get
            {
                if (_SelectedAnimationIndex < 0)
                {
                    return null;
                }

                return Body.AnimationNames[_SelectedAnimationIndex];
            }
        }

        public double AnimationSeconds
        {
            get
            {
                return _AnimationSeconds;
            }
        }

        // StartingClip: the animation the body goes on with until the scene gives it another; empty to keep the pose it has now.
        public SceneBody(LifeSimModel Body, string StartingClip)
        {
            this.Body = Body;
            IReadOnlyList<NodeInstance> ListNode = Body.Armature.LogicalNodes;
            ArrayTakenPose = new AffineTransform[ListNode.Count];
            ArrayTakenMorph = new SparseWeight8[ListNode.Count];
            ArrayBuiltPose = new AffineTransform[ListNode.Count];
            ArrayBuiltMorph = new SparseWeight8[ListNode.Count];
            ListAllNodeIndex = new List<int>(ListNode.Count);
            for (int N = 0; N < ListNode.Count; N++)
            {
                ArrayTakenPose[N] = ListNode[N].LocalTransform.GetDecomposed();
                ArrayTakenMorph[N] = ListNode[N].MorphWeights;
                ListAllNodeIndex.Add(N);
            }

            _SelectedAnimationIndex = GetAnimationIndex(StartingClip);
        }

        // -1 for an animation the body doesn't have.
        private int GetAnimationIndex(string Name)
        {
            for (int A = 0; A < Body.AnimationNames.Count; A++)
            {
                if (Body.AnimationNames[A] == Name)
                {
                    return A;
                }
            }

            return -1;
        }

        public double AnimationDuration(string Name)
        {
            return Body.AnimationDuration(Name);
        }

        public void PlayAnimation(string Name)
        {
            int AnimationIndex = GetAnimationIndex(Name);
            if (AnimationIndex == _SelectedAnimationIndex)
            {
                return;
            }

            SelectAnimation(AnimationIndex);
        }

        public void StopAnimation()
        {
            if (_SelectedAnimationIndex >= 0)
            {
                SelectAnimation(-1);
            }
        }

        private void SelectAnimation(int AnimationIndex)
        {
            _SelectedAnimationIndex = AnimationIndex;
            _AnimationSeconds = 0;
            ListPoseSample = null;
            HasPose = false;
        }

        public void SetAnimationSeconds(double Seconds)
        {
            if (ListPoseSample != null)
            {
                ListPoseSample = null;
                HasPose = false;
            }

            if (_SelectedAnimationIndex < 0)
            {
                return;
            }

            double ClipSeconds = Math.Min(Math.Max(0, Seconds), Body.AnimationDuration(ActiveAnimationName));
            if (ClipSeconds != _AnimationSeconds)
            {
                _AnimationSeconds = ClipSeconds;
                HasPose = false;
            }
        }

        public void SetAnimationPoseSequence(List<Animated3DModel.AnimationPoseSample> ListPoseSample)
        {
            this.ListPoseSample = ListPoseSample;
            Animated3DModel.AnimationPoseSample LastSample = ListPoseSample[ListPoseSample.Count - 1];
            _SelectedAnimationIndex = GetAnimationIndex(LastSample.Clip);
            _AnimationSeconds = LastSample.Seconds;
            HasPose = false;
        }

        public ModelAnimationLayer CreateAnimationLayer(string AnimationName, List<int> ListNodeIndex)
        {
            return new ModelAnimationLayer(GetAnimationIndex(AnimationName), ListNodeIndex);
        }

        public void SetAnimationLayers(List<ModelAnimationLayer> ListLayer)
        {
            ListAnimationLayer = ListLayer;
            HasPose = false;
        }

        public List<int> GetAttachedNodes(List<string> ListNodeName)
        {
            return ArmatureNodes.GetAttachedNodes(Body.Armature, ListNodeName);
        }

        public List<string> GetNodeNames()
        {
            return ArmatureNodes.GetNodeNames(Body.Armature);
        }

        public int GetHoldingNode(int NodeIndex)
        {
            return ArmatureNodes.GetHoldingNode(Body.Armature, NodeIndex);
        }

        public Matrix GetNodeModelTransform(int NodeIndex)
        {
            Pose();
            System.Numerics.Matrix4x4 Node = Body.Armature.LogicalNodes[NodeIndex].ModelMatrix;
            return new Matrix(
                Node.M11, Node.M12, Node.M13, Node.M14,
                Node.M21, Node.M22, Node.M23, Node.M24,
                Node.M31, Node.M32, Node.M33, Node.M34,
                Node.M41, Node.M42, Node.M43, Node.M44);
        }

        public List<string> GetMaterialNames()
        {
            return Body.GetMaterialNames();
        }

        public void SetMaterialTextures(IReadOnlyDictionary<int, Texture2D> DicTexture)
        {
            DicTextureByMaterial = DicTexture;
            Body.ShowMaterialTextures(DicTexture);
        }

        // The world draws every material of a body at the opacity and texture position of its file.
        public void SetMaterialSamples(IReadOnlyDictionary<int, ModelMaterialSample> DicSample)
        {
        }

        /// <summary>
        /// Gives the skeleton the pose of the scene, even when it already had it: what followed the last one, such as the hair, starts again from it.
        /// </summary>
        public void Show()
        {
            HasPose = false;
            Pose();
            if (DicTextureByMaterial != null)
            {
                Body.ShowMaterialTextures(DicTextureByMaterial);
            }
        }

        private void Pose()
        {
            if (HasPose)
            {
                return;
            }

            HasPose = true;
            if (ListPoseSample == null)
            {
                PoseAnimation(_SelectedAnimationIndex, _AnimationSeconds);
            }
            else
            {
                foreach (Animated3DModel.AnimationPoseSample PoseSample in ListPoseSample)
                {
                    BlendAnimation(GetAnimationIndex(PoseSample.Clip), PoseSample.Seconds, PoseSample.Weight, ListAllNodeIndex);
                }
            }

            if (ListAnimationLayer == null)
            {
                return;
            }

            foreach (ModelAnimationLayer Layer in ListAnimationLayer)
            {
                if (Layer.Weight > 0)
                {
                    BlendAnimation(Layer.AnimationIndex, Layer.Seconds, Layer.Weight, Layer.ListNodeIndex);
                }
            }
        }

        // Blends an animation into the pose the skeleton has, on those nodes only.
        private void BlendAnimation(int AnimationIndex, double Seconds, float Weight, List<int> ListNodeIndex)
        {
            IReadOnlyList<NodeInstance> ListNode = Body.Armature.LogicalNodes;
            for (int N = 0; N < ListNode.Count; N++)
            {
                ArrayBuiltPose[N] = ListNode[N].LocalTransform.GetDecomposed();
                ArrayBuiltMorph[N] = ListNode[N].MorphWeights;
            }

            PoseAnimation(AnimationIndex, Seconds);
            foreach (int NodeIndex in ListNodeIndex)
            {
                ArrayBuiltPose[NodeIndex] = ArmatureNodes.BlendPoses(ArrayBuiltPose[NodeIndex], ListNode[NodeIndex].LocalTransform.GetDecomposed(), Weight);
                ArrayBuiltMorph[NodeIndex] = SparseWeight8.InterpolateLinear(ArrayBuiltMorph[NodeIndex], ListNode[NodeIndex].MorphWeights, Weight);
            }

            SetPose(ArrayBuiltPose, ArrayBuiltMorph);
        }

        private void PoseAnimation(int AnimationIndex, double Seconds)
        {
            Body.PoseAnimation(AnimationIndex, Seconds);
            if (AnimationIndex < 0)
            {
                SetPose(ArrayTakenPose, ArrayTakenMorph);
            }
        }

        private void SetPose(AffineTransform[] ArrayPose, SparseWeight8[] ArrayMorph)
        {
            IReadOnlyList<NodeInstance> ListNode = Body.Armature.LogicalNodes;
            for (int N = 0; N < ListNode.Count; N++)
            {
                ListNode[N].LocalTransform = ArrayPose[N];
                ListNode[N].MorphWeights = ArrayMorph[N];
            }
        }
    }
}
