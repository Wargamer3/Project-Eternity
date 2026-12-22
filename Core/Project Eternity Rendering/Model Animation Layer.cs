using System.Collections.Generic;

namespace ProjectEternity.Core.Rendering
{
    /// <summary>
    /// An animation a model plays on some of its nodes, over the one it plays on all of them.
    /// </summary>
    public sealed class ModelAnimationLayer
    {
        public readonly int AnimationIndex;
        // The nodes the layer moves.
        public readonly List<int> ListNodeIndex;
        public double Seconds;
        // 0 leaves the animation under the layer alone, 1 hides it on the layer's nodes.
        public float Weight;

        public ModelAnimationLayer(int AnimationIndex, List<int> ListNodeIndex)
        {
            this.AnimationIndex = AnimationIndex;
            this.ListNodeIndex = ListNodeIndex;
        }
    }
}
