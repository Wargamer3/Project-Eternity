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
        // Not the dice of the rules.
        static readonly Random StartDice = new Random();
        float Gain;
        // On which side it is heard, how much the walls muffle it and how much of it they give back. All 0 for a sound that is everywhere.
        float Pan;
        float Muffling;
        float Echo;

        public AmbienceLoop(string SoundPath, FMODSound Sound)
        {
            this.SoundPath = SoundPath;
            this.Sound = Sound;
        }

        // For the loop of something that stands at a place.
        public void SetPlace(float NewPan, float NewMuffling, float NewEcho)
        {
            Pan = NewPan;
            Muffling = NewMuffling;
            Echo = NewEcho;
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
                Sound.SetPan(Pan);
            }
            else if (!Sound.IsLoading())
            {
                Sound.SetLoop(true);
                Sound.Play(Volume, Pan, 1f);
                // Two loops of the same file, as those of two torches, don't say the same thing together.
                Sound.SetPosition(Convert.ToUInt32(StartDice.NextDouble() * .9d * Sound.GetLengthInMilliseconds()));
            }

            Sound.SetMuffling(Muffling);
            Sound.SetEcho(Echo);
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
