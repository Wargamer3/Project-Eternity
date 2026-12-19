using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// Plays the child whose range holds the sound's InputFloat parameter, 0 when the sound does not set it, as Fatal Inertia's FISoundNodeInputRangeBased does:
    /// child C plays from its start level up to the next child's, the last one from its level up. Below the first level, nothing plays.
    /// Fatal Inertia sets InputFloat to the strength of the impact a collision sound plays for.
    /// </summary>
    public class SoundCueInputRangeNode : SoundCueNode
    {
        public const string InputLevelParameter = "InputFloat";

        public readonly List<float> ListStartLevel;

        public SoundCueInputRangeNode(BinaryReader BR)
        {
            ListStartLevel = new List<float>();
            int LevelCount = BR.ReadInt32();
            for (int L = 0; L < LevelCount; ++L)
            {
                ListStartLevel.Add(BR.ReadSingle());
            }
        }

        public override SoundCueNodePlayback CreatePlayback(SoundCuePlayback ActiveSound)
        {
            return new SoundCueInputRangePlayback(ActiveSound, this);
        }

        /// <summary>
        /// The child whose range holds InputLevel, -1 when none does.
        /// </summary>
        public int GetChildIndex(float InputLevel)
        {
            for (int L = 0; L < ListStartLevel.Count; ++L)
            {
                if (ListStartLevel[L] <= InputLevel && (L == ListStartLevel.Count - 1 || InputLevel < ListStartLevel[L + 1]))
                {
                    return L;
                }
            }

            return -1;
        }
    }
}
