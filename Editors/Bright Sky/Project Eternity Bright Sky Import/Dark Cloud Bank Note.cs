namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// What a key of a bank's program plays: the VAG at VagOffset in the .bd, the rate it plays at for that key, whether it loops, its gain from the
    /// program, split and sample volumes, its pan (64 is the centre) and the sample's SPU envelope registers (ADSR1 and ADSR2). A full pitch bend
    /// moves it BendRangeDown semitones down or BendRangeUp semitones up.
    /// </summary>
    public class DarkCloudBankNote
    {
        public readonly int VagOffset;
        public readonly double PlaybackRate;
        public readonly bool IsLooping;
        public readonly float Gain;
        public readonly int Pan;
        public readonly int Envelope1;
        public readonly int Envelope2;
        public readonly float BendRangeDown;
        public readonly float BendRangeUp;

        /// <summary>
        /// The sample's SPU attribute sends it to the reverb (its effect send bits).
        /// </summary>
        public readonly bool IsReverbSent;

        public DarkCloudBankNote(int VagOffset, double PlaybackRate, bool IsLooping, float Gain, int Pan, int Envelope1, int Envelope2, float BendRangeDown, float BendRangeUp,
            bool IsReverbSent)
        {
            this.VagOffset = VagOffset;
            this.PlaybackRate = PlaybackRate;
            this.IsLooping = IsLooping;
            this.Gain = Gain;
            this.Pan = Pan;
            this.Envelope1 = Envelope1;
            this.Envelope2 = Envelope2;
            this.BendRangeDown = BendRangeDown;
            this.BendRangeUp = BendRangeUp;
            this.IsReverbSent = IsReverbSent;
        }
    }
}
