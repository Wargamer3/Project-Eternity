using System.IO;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// Multiplies the volume or pitch of its children by a sine of the sound's play time, as Unreal Engine 3's SoundNodeOscillator does:
    /// Center + Amplitude * sin(Offset + Frequency * PlaybackTime * pi), its four values drawn once as it starts.
    /// </summary>
    public class SoundCueOscillatorNode : SoundCueNode
    {
        public readonly bool ModulatesVolume;
        public readonly bool ModulatesPitch;
        public readonly SoundCueValue Amplitude;
        public readonly SoundCueValue Frequency;
        public readonly SoundCueValue Offset;
        public readonly SoundCueValue Center;

        public SoundCueOscillatorNode(BinaryReader BR)
        {
            ModulatesVolume = BR.ReadBoolean();
            ModulatesPitch = BR.ReadBoolean();
            Amplitude = new SoundCueValue(BR);
            Frequency = new SoundCueValue(BR);
            Offset = new SoundCueValue(BR);
            Center = new SoundCueValue(BR);
        }

        public override SoundCueNodePlayback CreatePlayback(SoundCuePlayback ActiveSound)
        {
            return new SoundCueOscillatorPlayback(ActiveSound, this);
        }

    }
}
