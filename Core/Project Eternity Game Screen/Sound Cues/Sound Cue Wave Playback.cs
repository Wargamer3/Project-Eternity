namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// A sound file as one sound plays it, as Unreal Engine 3's wave instance does: started on a channel the first time it is parsed,
    /// then given its volume, pitch, pan and high frequencies each update. Under a seamless loop the channel loops the file itself.
    /// When the file ends, it tells the closest loop above that was looping as it was parsed and stays done until that loop starts its children over;
    /// without such a loop, it is done. A file the sound does not parse in an update is stopped, and starts over if a later update parses it again.
    /// </summary>
    public class SoundCueWavePlayback : SoundCueNodePlayback
    {
        private readonly SoundCueWaveNode PlayedWave;
        private SoundCueChannel WaveChannel;
        private SoundCueLoopingPlayback LoopPlayback;
        private bool IsStarted;
        private bool IsFinished;
        private int LastParsedUpdate;

        public SoundCueWavePlayback(SoundCuePlayback ActiveSound, SoundCueWaveNode PlayedWave)
            : base(ActiveSound, PlayedWave)
        {
            this.PlayedWave = PlayedWave;
            LoopPlayback = null;
            IsStarted = false;
            IsFinished = false;
            LastParsedUpdate = -1;
            ActiveSound.AddWavePlayback(this);
        }

        public override bool Parse(SoundCueParseState ParentState)
        {
            if (IsFinished)
            {
                return false;
            }

            LastParsedUpdate = ActiveSound.UpdateIndex;
            if (IsStarted && !WaveChannel.IsPlaying())
            {
                WaveChannel.Stop();
                IsStarted = false;
                IsFinished = true;
                if (LoopPlayback != null)
                {
                    LoopPlayback.NotifyWaveFinished();
                }

                if (IsFinished)
                {
                    return false;
                }
            }

            if (!IsStarted)
            {
                if (!ActiveSound.Device.HasWave(PlayedWave))
                {
                    IsFinished = true;
                    return false;
                }

                WaveChannel = ActiveSound.Device.StartWave(PlayedWave, ParentState.IsSeamlessLooping && ParentState.LoopPlayback != null);
                IsStarted = true;
            }

            LoopPlayback = ParentState.LoopPlayback;
            float WaveVolume = ParentState.Volume * PlayedWave.Volume * ActiveSound.GetVolumeMultiplier();
            float WavePitch = ParentState.Pitch * PlayedWave.Pitch * ActiveSound.GetPitchMultiplier();
            float WavePan = 0f;
            if (ParentState.IsSpatialized && PlayedWave.ChannelCount == 1)
            {
                WavePan = ActiveSound.Device.Listener.GetPan(ActiveSound.Location);
            }

            WaveChannel.Update(WaveVolume, WavePitch, WavePan, ParentState.HighFrequencyGain);
            return true;
        }

        public override void Reset()
        {
            if (IsStarted)
            {
                WaveChannel.Stop();
            }

            IsStarted = false;
            IsFinished = false;
        }

        public override int GetWaveCount()
        {
            return 1;
        }

        public void SetPaused(bool IsPaused)
        {
            if (IsStarted)
            {
                WaveChannel.SetPaused(IsPaused);
            }
        }

        /// <summary>
        /// Stops the file when the last update did not parse it.
        /// </summary>
        public void StopWhenNotParsed()
        {
            if (IsStarted && LastParsedUpdate != ActiveSound.UpdateIndex)
            {
                WaveChannel.Stop();
                IsStarted = false;
            }
        }

        /// <summary>
        /// Stops the file for good, as the sound stops.
        /// </summary>
        public void Stop()
        {
            if (IsStarted)
            {
                WaveChannel.Stop();
            }

            IsStarted = false;
            IsFinished = true;
        }
    }
}
