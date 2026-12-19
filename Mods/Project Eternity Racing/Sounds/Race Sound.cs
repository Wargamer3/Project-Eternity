using Microsoft.Xna.Framework;
using ProjectEternity.Core.Sounds;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A sound the race starts and stops again, such as a loop that follows a ship or a projectile, as the original keeps an audio component.
    /// A sound made without a cue plays nothing.
    /// </summary>
    public class RaceSound
    {
        private readonly SoundCuePlayback Playback;

        public RaceSound()
        {
            Playback = null;
        }

        public RaceSound(SoundCuePlayback Playback)
        {
            this.Playback = Playback;
        }

        public bool IsPlaying()
        {
            return Playback != null && Playback.IsActive;
        }

        /// <summary>
        /// Starts the sound, unless it already plays.
        /// </summary>
        public void Play()
        {
            if (Playback != null)
            {
                Playback.Play();
            }
        }

        public void Stop()
        {
            if (IsPlaying())
            {
                Playback.Stop();
            }
        }

        /// <summary>
        /// Fades the sound to TargetVolume over Duration seconds, then stops it, unless it already fades.
        /// </summary>
        public void FadeOut(float Duration, float TargetVolume)
        {
            if (IsPlaying() && !Playback.IsFadingOutNow())
            {
                Playback.FadeOut(Duration, TargetVolume);
            }
        }

        public void SetParameter(string ParameterName, float ParameterValue)
        {
            if (Playback != null && ParameterName.Length > 0)
            {
                Playback.SetParameter(ParameterName, ParameterValue);
            }
        }

        /// <summary>
        /// Places the sound on its owner, at Location with the owner's Velocity, in simulation units.
        /// </summary>
        public void MoveTo(Vector3 Location, Vector3 Velocity)
        {
            if (Playback != null)
            {
                Playback.Location = Location;
                Playback.Velocity = Velocity;
                Playback.HasOwner = true;
            }
        }
    }
}
