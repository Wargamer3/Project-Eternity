using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// Plays all its children at once, each at its own volume, as Unreal Engine 3's SoundNodeMixer does.
    /// </summary>
    public class SoundCueMixerNode : SoundCueNode
    {
        public readonly List<float> ListInputVolume;

        public SoundCueMixerNode(BinaryReader BR)
        {
            ListInputVolume = new List<float>();
            int VolumeCount = BR.ReadInt32();
            for (int V = 0; V < VolumeCount; ++V)
            {
                ListInputVolume.Add(BR.ReadSingle());
            }
        }

        public override SoundCueNodePlayback CreatePlayback(SoundCuePlayback ActiveSound)
        {
            return new SoundCueMixerPlayback(ActiveSound, this);
        }

        public float GetInputVolume(int ChildIndex)
        {
            if (ChildIndex >= ListInputVolume.Count)
            {
                return 1f;
            }

            return ListInputVolume[ChildIndex];
        }
    }
}
