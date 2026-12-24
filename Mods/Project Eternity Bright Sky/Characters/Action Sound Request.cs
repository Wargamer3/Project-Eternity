using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One thing a Dark Cloud 2 tick asks of the sound driver: play an entry of a bank (sndSePlay, or sndSePlayVPf from a position), stop it
    /// (sndSeStop), or move a playing one (sndSetSeVolf and sndSetSePanf). An entry plays as an instance, its bank and number with a voice:
    /// the same instance played again starts over, and Stop and Place reach the instance playing.
    /// </summary>
    public class ActionSoundRequest
    {
        public enum RequestKinds { Play, Stop, Place }

        public readonly RequestKinds Kind;
        public readonly string Bank;
        public readonly int SoundNumber;
        public readonly int Voice;
        public readonly bool IsPositional;
        public readonly Vector3 Position;

        /// <summary>
        /// A sound of a place is at its full volume nearer than Near, and silent farther than Far.
        /// </summary>
        public readonly float Near;
        public readonly float Far;

        public ActionSoundRequest(RequestKinds Kind, string Bank, int SoundNumber, int Voice)
        {
            this.Kind = Kind;
            this.Bank = Bank;
            this.SoundNumber = SoundNumber;
            this.Voice = Voice;
            IsPositional = false;
            Position = Vector3.Zero;
            Near = 0f;
            Far = 0f;
        }

        public ActionSoundRequest(RequestKinds Kind, string Bank, int SoundNumber, int Voice, Vector3 Position, float Near, float Far)
        {
            this.Kind = Kind;
            this.Bank = Bank;
            this.SoundNumber = SoundNumber;
            this.Voice = Voice;
            IsPositional = true;
            this.Position = Position;
            this.Near = Near;
            this.Far = Far;
        }

        /// <summary>
        /// The instance's key: its bank, number and voice.
        /// </summary>
        public string InstanceKey
        {
            get
            {
                return Bank + "/" + SoundNumber + "/" + Voice;
            }
        }

        public override string ToString()
        {
            if (IsPositional)
            {
                return Kind + " " + InstanceKey + " at " + Position;
            }

            return Kind + " " + InstanceKey;
        }
    }
}
