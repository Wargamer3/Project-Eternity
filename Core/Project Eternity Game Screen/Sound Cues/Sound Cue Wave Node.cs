using System.IO;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// A sound file, as Unreal Engine 3's SoundNodeWave plays it: its own Volume and Pitch multiply what the nodes above give it.
    /// The cue file holds the file's path relative to the cue's folder, Volume, Pitch, the file's duration in seconds, its channel count and its sample rate.
    /// </summary>
    public class SoundCueWaveNode : SoundCueNode
    {
        public readonly string WaveFilePath;
        public readonly float Volume;
        public readonly float Pitch;
        public readonly float Duration;
        public readonly int ChannelCount;
        public readonly int SampleRate;

        public SoundCueWaveNode(BinaryReader BR, string CueFolder)
        {
            WaveFilePath = Path.GetFullPath(Path.Combine(CueFolder, BR.ReadString()));
            Volume = BR.ReadSingle();
            Pitch = BR.ReadSingle();
            Duration = BR.ReadSingle();
            ChannelCount = BR.ReadInt32();
            SampleRate = BR.ReadInt32();
        }

        public override SoundCueNodePlayback CreatePlayback(SoundCuePlayback ActiveSound)
        {
            return new SoundCueWavePlayback(ActiveSound, this);
        }

    }
}
