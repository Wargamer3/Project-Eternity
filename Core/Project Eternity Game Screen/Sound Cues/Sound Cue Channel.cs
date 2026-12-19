using System;
using FMOD;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// The FMOD channel a sound file plays on, given each update what Unreal Engine 3's Xbox voice receives: the volume clamped to [0, 1],
    /// the pitch clamped to [0.5, 2] as a share of the file's own sample rate, the pan, and the share of the high frequencies clamped to [0.01, 1].
    /// That share is an XAudio2 low-pass Frequency, 2 sin(pi * cutoff / sample rate), so a share below 1 puts a resonant low-pass filter of that cutoff,
    /// at a Q of 1, on the channel; a whole share leaves the sound unfiltered. The channel starts paused and plays from its first update.
    /// </summary>
    public class SoundCueChannel
    {
        public const float MinPitch = 0.5f;
        public const float MaxPitch = 2f;
        public const float MinHighFrequencyGain = 0.01f;
        public const float FilterResonance = 1f;

        private readonly FMOD.System SoundSystem;
        private readonly Channel ActiveChannel;
        private readonly float BaseFrequency;
        private DSP LowPassFilter;
        private bool HasLowPassFilter;
        private bool IsUnpaused;

        public SoundCueChannel(FMOD.System SoundSystem, Channel ActiveChannel, float BaseFrequency)
        {
            this.SoundSystem = SoundSystem;
            this.ActiveChannel = ActiveChannel;
            this.BaseFrequency = BaseFrequency;
            HasLowPassFilter = false;
            IsUnpaused = false;
        }

        public bool IsPlaying()
        {
            bool IsChannelPlaying;
            ActiveChannel.isPlaying(out IsChannelPlaying);
            return IsChannelPlaying;
        }

        public void Update(float Volume, float Pitch, float Pan, float HighFrequencyGain)
        {
            ActiveChannel.setVolume(Math.Min(Math.Max(Volume, 0f), 1f));
            ActiveChannel.setFrequency(BaseFrequency * Math.Min(Math.Max(Pitch, MinPitch), MaxPitch));
            ActiveChannel.setPan(Pan);
            UpdateLowPassFilter(Math.Min(Math.Max(HighFrequencyGain, MinHighFrequencyGain), 1f));
            if (!IsUnpaused)
            {
                ActiveChannel.setPaused(false);
                IsUnpaused = true;
            }
        }

        public void SetPaused(bool IsPaused)
        {
            if (IsUnpaused)
            {
                ActiveChannel.setPaused(IsPaused);
            }
        }

        public void Stop()
        {
            if (HasLowPassFilter)
            {
                ActiveChannel.removeDSP(LowPassFilter);
                LowPassFilter.release();
                HasLowPassFilter = false;
            }

            ActiveChannel.stop();
        }

        private void UpdateLowPassFilter(float HighFrequencyGain)
        {
            if (HighFrequencyGain >= 1f)
            {
                if (HasLowPassFilter)
                {
                    LowPassFilter.setBypass(true);
                }

                return;
            }

            if (!HasLowPassFilter)
            {
                SoundSystem.createDSPByType(DSP_TYPE.LOWPASS, out LowPassFilter);
                LowPassFilter.setParameterFloat((int)DSP_LOWPASS.RESONANCE, FilterResonance);
                ActiveChannel.addDSP(CHANNELCONTROL_DSP_INDEX.HEAD, LowPassFilter);
                HasLowPassFilter = true;
            }

            float Cutoff = (float)(Math.Asin(HighFrequencyGain * 0.5) * BaseFrequency / Math.PI);
            LowPassFilter.setParameterFloat((int)DSP_LOWPASS.CUTOFF, Cutoff);
            LowPassFilter.setBypass(false);
        }
    }
}
