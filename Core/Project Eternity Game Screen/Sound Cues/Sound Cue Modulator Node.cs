using System.IO;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// Multiplies the volume and pitch of its children by values drawn once as it starts, as Unreal Engine 3's SoundNodeModulator does.
    /// </summary>
    public class SoundCueModulatorNode : SoundCueNode
    {
        public readonly SoundCueValue Volume;
        public readonly SoundCueValue Pitch;

        public SoundCueModulatorNode(BinaryReader BR)
        {
            Volume = new SoundCueValue(BR);
            Pitch = new SoundCueValue(BR);
        }

        public override SoundCueNodePlayback CreatePlayback(SoundCuePlayback ActiveSound)
        {
            return new SoundCueModulatorPlayback(ActiveSound, this);
        }

    }
}
