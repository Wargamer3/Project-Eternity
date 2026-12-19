namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The loop a furniture piece plays while the listener hears it.
    public class SoundEmitterVoice
    {
        public readonly FurnitureItem Emitter;
        public readonly AmbienceLoop Loop;

        public SoundEmitterVoice(FurnitureItem Emitter, AmbienceLoop Loop)
        {
            this.Emitter = Emitter;
            this.Loop = Loop;
        }
    }
}
