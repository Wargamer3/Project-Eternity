using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Rendering
{
    /// <summary>
    /// A model something outside of it poses and dresses, whichever renderer draws it: its animations, its nodes and its materials.
    /// </summary>
    public interface IPosedModel
    {
        IReadOnlyList<string> AnimationNames { get; }
        // -1 while the model keeps the pose of its file.
        int SelectedAnimationIndex { get; }
        string ActiveAnimationName { get; }
        double AnimationSeconds { get; }

        double AnimationDuration(string Name);

        void PlayAnimation(string Name);

        void StopAnimation();

        void SetAnimationSeconds(double Seconds);

        /// <summary>
        /// Poses the model through several samples: each one blends with its weight into the pose left by those before it. A sample without a clip is the pose of the file.
        /// </summary>
        void SetAnimationPoseSequence(List<Animated3DModel.AnimationPoseSample> ListPoseSample);

        ModelAnimationLayer CreateAnimationLayer(string AnimationName, List<int> ListNodeIndex);

        /// <summary>
        /// Plays animations on parts of the model over the one it plays, in the order of the list; null removes them.
        /// </summary>
        void SetAnimationLayers(List<ModelAnimationLayer> ListLayer);

        /// <summary>
        /// The nodes with those names and everything attached to them, or the whole model when no name is given.
        /// </summary>
        List<int> GetAttachedNodes(List<string> ListNodeName);

        /// <summary>
        /// The names nodes can be asked by, each node followed by those attached to it.
        /// </summary>
        List<string> GetNodeNames();

        /// <summary>
        /// The node another one is attached to; -1 for a node of its own.
        /// </summary>
        int GetHoldingNode(int NodeIndex);

        /// <summary>
        /// Where a node is in the model with the pose the model has now.
        /// </summary>
        Matrix GetNodeModelTransform(int NodeIndex);

        /// <summary>
        /// The name of each material, in the order the textures and samples below number them.
        /// </summary>
        List<string> GetMaterialNames();

        /// <summary>
        /// Shows other textures on some materials; null shows the model's own again.
        /// </summary>
        void SetMaterialTextures(IReadOnlyDictionary<int, Texture2D> DicTexture);

        /// <summary>
        /// Moves the texture or changes the opacity of some materials; null gives them back their own.
        /// </summary>
        void SetMaterialSamples(IReadOnlyDictionary<int, ModelMaterialSample> DicSample);
    }
}
