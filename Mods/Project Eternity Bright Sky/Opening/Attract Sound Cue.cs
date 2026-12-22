namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the attract movie sounds at a frame of a camera: the sounds that start, the one that takes a volume and the ones that stop, then the
    /// ticks before the next cue can be heard.
    /// </summary>
    public class AttractSoundCue
    {
        public const int NoSound = -1;

        public readonly int CameraNumber;
        public readonly int Frame;
        public readonly int Wait;
        public readonly int[] ArraySound;
        public int[] ArrayStoppedSound;
        public int MixedSound;
        public float MixedVolume;

        public AttractSoundCue(int CameraNumber, int Frame, int Wait, int[] ArraySound)
        {
            this.CameraNumber = CameraNumber;
            this.Frame = Frame;
            this.Wait = Wait;
            this.ArraySound = ArraySound;
            ArrayStoppedSound = new int[0];
            MixedSound = NoSound;
            MixedVolume = 0f;
        }
    }
}
