namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// A sound a mouth says, and the frames it lasts.
    /// </summary>
    public sealed class SceneSpokenSound
    {
        public readonly SceneFacePose.MouthSounds Sound;
        public readonly int FrameCount;

        public SceneSpokenSound(SceneFacePose.MouthSounds Sound, int FrameCount)
        {
            this.Sound = Sound;
            this.FrameCount = FrameCount;
        }

        /// <summary>
        /// The shape of the mouth for a face that has a few of them.
        /// </summary>
        public static VoiceMouthMovement.MouthShapes GetMouthShape(SceneFacePose.MouthSounds Sound)
        {
            switch (Sound)
            {
                case SceneFacePose.MouthSounds.A:
                    return VoiceMouthMovement.MouthShapes.Open;

                case SceneFacePose.MouthSounds.O:
                case SceneFacePose.MouthSounds.U:
                case SceneFacePose.MouthSounds.ShortU:
                    return VoiceMouthMovement.MouthShapes.Round;

                case SceneFacePose.MouthSounds.Silence:
                    return VoiceMouthMovement.MouthShapes.AtRest;

                case SceneFacePose.MouthSounds.M:
                case SceneFacePose.MouthSounds.F:
                case SceneFacePose.MouthSounds.Hum:
                    return VoiceMouthMovement.MouthShapes.Closed;

                default:
                    return VoiceMouthMovement.MouthShapes.HalfOpen;
            }
        }
    }
}
