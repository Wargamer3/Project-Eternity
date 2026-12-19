using System.IO;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// Waits the time Duration draws as it starts before it plays its children, as Unreal Engine 3's SoundNodeDelay does.
    /// </summary>
    public class SoundCueDelayNode : SoundCueNode
    {
        public readonly SoundCueValue Duration;

        public SoundCueDelayNode(BinaryReader BR)
        {
            Duration = new SoundCueValue(BR);
        }

        public override SoundCueNodePlayback CreatePlayback(SoundCuePlayback ActiveSound)
        {
            return new SoundCueDelayPlayback(ActiveSound, this);
        }

    }
}
