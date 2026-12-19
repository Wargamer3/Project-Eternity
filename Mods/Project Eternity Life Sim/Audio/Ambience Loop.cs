using System;
using FMOD;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One looping sound whose gain eases toward a target, so it fades in, out and between levels instead of jumping.
    public class AmbienceLoop
    {
        public readonly string SoundPath;
        public readonly FMODSound Sound;
        public float TargetGain;
        float Gain;

        public AmbienceLoop(string SoundPath, FMODSound Sound)
        {
            this.SoundPath = SoundPath;
            this.Sound = Sound;
        }

        // Eases the gain toward the target, a full swing taking FadeSeconds, and plays the loop at the gain times Level.
        // A loop whose channel FMOD gave to another sound starts again.
        public void Advance(float Seconds, float FadeSeconds, float Level)
        {
            float Step = Seconds / FadeSeconds;
            if (Gain < TargetGain)
            {
                Gain = Math.Min(TargetGain, Gain + Step);
            }
            else
            {
                Gain = Math.Max(TargetGain, Gain - Step);
            }

            float Volume = Math.Min(1f, Gain * Level);
            if (Volume <= 0f)
            {
                Sound.Stop();
                return;
            }

            if (Sound.IsPlaying())
            {
                Sound.SetVolume(Volume);
            }
            else
            {
                Sound.Play(Volume);
            }
        }

        public bool IsSilent()
        {
            return Gain <= 0f && TargetGain <= 0f;
        }

        public void Stop()
        {
            Sound.Stop();
            Gain = 0f;
            TargetGain = 0f;
        }
    }
}
