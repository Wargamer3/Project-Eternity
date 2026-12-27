using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One thing asked of the sound driver during a tick: play a sound of the floor's set, loud or silent, or a special sound, stop one, move one
    /// that plays or silence it.
    /// A sound plays as an instance, its number with a voice (the game's SE id): the same instance played again starts over, and Stop and Place
    /// reach the instance playing, as do PlaySilent's later Place and Silence. A positional request carries where the sound comes from and the distances it fades between.
    /// </summary>
    public class DungeonSoundRequest
    {
        public enum RequestKinds { Play, PlaySilent, PlaySpecial, Stop, Place, Silence, StopSpecial, PlaceSpecial, Mix }

        public readonly RequestKinds Kind;
        public readonly int SoundNumber;
        public readonly int Voice;
        public readonly bool IsPositional;
        public readonly Vector3 Position;
        public readonly float Near;
        public readonly float Far;

        /// <summary>
        /// A Mix request's volume and pan, which the caller worked out.
        /// </summary>
        public readonly float Volume;
        public readonly float Pan;

        /// <summary>
        /// Whose voice a voice's number plays.
        /// </summary>
        public int VoiceSet;

        public DungeonSoundRequest(RequestKinds Kind, int SoundNumber, int Voice)
        {
            this.Kind = Kind;
            this.SoundNumber = SoundNumber;
            this.Voice = Voice;
            IsPositional = false;
            Position = Vector3.Zero;
            Near = 0f;
            Far = 0f;
            Volume = 1f;
            Pan = 0f;
            VoiceSet = 0;
        }

        public DungeonSoundRequest(RequestKinds Kind, int SoundNumber, int Voice, float Volume, float Pan)
        {
            this.Kind = Kind;
            this.SoundNumber = SoundNumber;
            this.Voice = Voice;
            IsPositional = false;
            Position = Vector3.Zero;
            Near = 0f;
            Far = 0f;
            this.Volume = Volume;
            this.Pan = Pan;
            VoiceSet = 0;
        }

        public DungeonSoundRequest(RequestKinds Kind, int SoundNumber, int Voice, Vector3 Position, float Near, float Far)
        {
            this.Kind = Kind;
            this.SoundNumber = SoundNumber;
            this.Voice = Voice;
            IsPositional = true;
            this.Position = Position;
            this.Near = Near;
            this.Far = Far;
            Volume = 1f;
            Pan = 0f;
            VoiceSet = 0;
        }
    }
}
