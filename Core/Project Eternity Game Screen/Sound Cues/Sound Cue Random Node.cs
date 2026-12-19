using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// Plays one of its children, picked by weight as the node starts, as Fatal Inertia's SoundNodeRandom does. A roll of a random share of the weights
    /// still available walks the children in order: a child is picked when its weight reaches the roll, else its weight is taken off the roll.
    /// When IsRandomizedWithoutReplacement, a child already used is not picked, though its weight is still taken off the roll, and once every child
    /// has been used, the history starts over from the child just picked. As in the original, the history belongs to the cue, shared by all its sounds.
    /// When nothing is picked, the first child plays.
    /// </summary>
    public class SoundCueRandomNode : SoundCueNode
    {
        public readonly List<float> ListWeight;
        public readonly bool IsRandomizedWithoutReplacement;
        private readonly List<bool> ListUsedChild;
        private int UsedChildCount;

        public SoundCueRandomNode(BinaryReader BR)
        {
            ListWeight = new List<float>();
            ListUsedChild = new List<bool>();
            UsedChildCount = 0;
            int WeightCount = BR.ReadInt32();
            for (int W = 0; W < WeightCount; ++W)
            {
                ListWeight.Add(BR.ReadSingle());
            }

            IsRandomizedWithoutReplacement = BR.ReadBoolean();
        }

        public override SoundCueNodePlayback CreatePlayback(SoundCuePlayback ActiveSound)
        {
            return new SoundCueRandomPlayback(ActiveSound, this);
        }

        public int PickChild(float RandomShare)
        {
            UpdateHistorySize();
            float WeightSum = 0f;
            for (int W = 0; W < ListWeight.Count; ++W)
            {
                if (!IsRandomizedWithoutReplacement || !ListUsedChild[W])
                {
                    WeightSum += ListWeight[W];
                }
            }

            float Roll = RandomShare * WeightSum;
            for (int C = 0; C < ListChildIndex.Count && C < ListWeight.Count; ++C)
            {
                if (ListWeight[C] >= Roll && (!IsRandomizedWithoutReplacement || !ListUsedChild[C]))
                {
                    if (IsRandomizedWithoutReplacement)
                    {
                        ListUsedChild[C] = true;
                        ++UsedChildCount;
                    }

                    return C;
                }

                Roll -= ListWeight[C];
            }

            return 0;
        }

        /// <summary>
        /// Once every child has been used, starts the history over with the child playing.
        /// </summary>
        public void RestartHistoryWhenSpent(int PickedChildIndex)
        {
            UpdateHistorySize();
            if (!IsRandomizedWithoutReplacement || UsedChildCount < ListUsedChild.Count)
            {
                return;
            }

            for (int C = 0; C < ListUsedChild.Count; ++C)
            {
                ListUsedChild[C] = C == PickedChildIndex;
            }

            UsedChildCount = 1;
        }

        private void UpdateHistorySize()
        {
            while (ListUsedChild.Count < ListChildIndex.Count)
            {
                ListUsedChild.Add(false);
            }

            while (ListUsedChild.Count < ListWeight.Count)
            {
                ListUsedChild.Add(false);
            }
        }
    }
}
