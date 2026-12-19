using System.Collections.Generic;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// One node of a cue's graph. A node keeps only what the cue file gives it; each playing sound gets its own playback of the node,
    /// which keeps what the node draws as the sound starts and what it does as it plays.
    /// </summary>
    public abstract class SoundCueNode
    {
        public enum NodeTypes : byte { Wave, Attenuation, Looping, Mixer, Random, Modulator, ContinuousModulator, Delay, Oscillator, InputRange }

        /// <summary>
        /// Indexes of the children in the cue's node list, -1 for a missing child.
        /// </summary>
        public readonly List<int> ListChildIndex;

        protected SoundCueNode()
        {
            ListChildIndex = new List<int>();
        }

        public abstract SoundCueNodePlayback CreatePlayback(SoundCuePlayback ActiveSound);
    }
}
