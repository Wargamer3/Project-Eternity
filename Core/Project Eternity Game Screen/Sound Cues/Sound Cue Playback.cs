using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// One sound playing a cue, as Unreal Engine 3's AudioComponent plays it: where it is and how fast its owner moves, its own volume and pitch multipliers,
    /// the named parameters the game sets on it, and the playbacks of the cue's nodes. Each update its play time advances, then its first node is parsed;
    /// the sound ends once no node plays or waits to play, or once a fade out ends.
    /// Its sound files multiply what the nodes give them by the cue's and the sound's multipliers, the cue's group volume and the device's volumes;
    /// their pitch is also shifted by the Doppler effect of the sound's owner moving against the listener, which music and sounds without an owner skip.
    /// </summary>
    public class SoundCuePlayback
    {
        public readonly SoundCue Cue;
        public readonly SoundCueDevice Device;
        private readonly Dictionary<string, float> DicParameterByName;
        private readonly List<SoundCueWavePlayback> ListWavePlayback;
        private readonly SoundCueNodePlayback FirstNodePlayback;

        /// <summary>
        /// Where the sound is, in the units of the cue's radii.
        /// </summary>
        public Vector3 Location;

        /// <summary>
        /// The velocity of the sound's owner, for the Doppler effect.
        /// </summary>
        public Vector3 Velocity;

        /// <summary>
        /// Whether the sound belongs to a moving thing, whose Velocity shifts its pitch. A sound played at a place has no owner.
        /// </summary>
        public bool HasOwner;

        /// <summary>
        /// Whether the cue's attenuation applies, false for a sound heard as it is, such as a ship's own sounds for its pilot.
        /// </summary>
        public bool IsSpatialized;

        public float VolumeMultiplier;
        public float PitchMultiplier;

        /// <summary>
        /// Seconds since the sound started.
        /// </summary>
        public float PlaybackTime;

        /// <summary>
        /// Counts the updates, so a sound file can tell whether the last update parsed it.
        /// </summary>
        public int UpdateIndex;

        private float DopplerFactor;
        private bool IsFadingOut;
        private float FadeOutStartTime;
        private float FadeOutStopTime;
        private float FadeOutTargetVolume;
        private bool IsPlaying;
        private bool IsFinished;

        public SoundCuePlayback(SoundCue Cue, SoundCueDevice Device)
        {
            this.Cue = Cue;
            this.Device = Device;
            DicParameterByName = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            ListWavePlayback = new List<SoundCueWavePlayback>();
            Location = Vector3.Zero;
            Velocity = Vector3.Zero;
            HasOwner = false;
            IsSpatialized = true;
            VolumeMultiplier = 1f;
            PitchMultiplier = 1f;
            PlaybackTime = 0f;
            UpdateIndex = 0;
            DopplerFactor = 1f;
            IsFadingOut = false;
            IsPlaying = false;
            IsFinished = false;
            if (Cue.HasFirstNode)
            {
                FirstNodePlayback = Cue.FirstNode.CreatePlayback(this);
            }
        }

        public bool IsActive
        {
            get
            {
                return IsPlaying && !IsFinished;
            }
        }

        /// <summary>
        /// Starts the sound, unless it already plays. A sound stopped this frame, which the device still holds, starts over in its place.
        /// </summary>
        public void Play()
        {
            if (IsActive)
            {
                return;
            }

            if (FirstNodePlayback != null)
            {
                FirstNodePlayback.Reset();
            }

            IsFinished = false;
            IsFadingOut = false;
            PlaybackTime = 0f;
            if (!IsPlaying)
            {
                Device.Play(this);
            }
        }

        public void Stop()
        {
            foreach (SoundCueWavePlayback ActiveWave in ListWavePlayback)
            {
                ActiveWave.Stop();
            }

            IsFinished = true;
        }

        /// <summary>
        /// Fades the sound's volume to TargetVolume over Duration seconds of play time, then ends it.
        /// </summary>
        public void FadeOut(float Duration, float TargetVolume)
        {
            if (Duration <= 0f)
            {
                Stop();
                return;
            }

            IsFadingOut = true;
            FadeOutStartTime = PlaybackTime;
            FadeOutStopTime = PlaybackTime + Duration;
            FadeOutTargetVolume = TargetVolume;
        }

        public bool IsFadingOutNow()
        {
            return IsFadingOut;
        }

        public void SetParameter(string ParameterName, float ParameterValue)
        {
            DicParameterByName[ParameterName] = ParameterValue;
        }

        public bool HasParameter(string ParameterName)
        {
            return DicParameterByName.ContainsKey(ParameterName);
        }

        public float GetParameter(string ParameterName)
        {
            return DicParameterByName[ParameterName];
        }

        public float GetRandomShare()
        {
            return Device.GetRandomShare();
        }

        /// <summary>
        /// What multiplies the volume the nodes give a sound file: the fade, the cue's and the sound's multipliers, the cue's group volume and the device's volumes.
        /// </summary>
        public float GetVolumeMultiplier()
        {
            return GetFadeOutVolume() * Cue.VolumeMultiplier * VolumeMultiplier * Cue.GroupVolume * Device.GetOutputVolume(Cue);
        }

        /// <summary>
        /// What multiplies the pitch the nodes give a sound file: the cue's and the sound's multipliers and the Doppler effect.
        /// </summary>
        public float GetPitchMultiplier()
        {
            return Cue.PitchMultiplier * PitchMultiplier * DopplerFactor;
        }

        public void AddWavePlayback(SoundCueWavePlayback WavePlayback)
        {
            ListWavePlayback.Add(WavePlayback);
        }

        public void SetPaused(bool IsPaused)
        {
            foreach (SoundCueWavePlayback ActiveWave in ListWavePlayback)
            {
                ActiveWave.SetPaused(IsPaused);
            }
        }

        /// <summary>
        /// Called by the device as it starts the sound.
        /// </summary>
        public void MarkPlaying()
        {
            IsPlaying = true;
        }

        /// <summary>
        /// Called by the device as it drops the sound.
        /// </summary>
        public void MarkStopped()
        {
            IsPlaying = false;
        }

        /// <summary>
        /// Advances the play time, parses the cue's nodes, stops the sound files this update left out, and ends the sound once nothing plays or waits to play.
        /// </summary>
        public void Update(float DeltaTime)
        {
            if (IsFinished)
            {
                return;
            }

            PlaybackTime += DeltaTime;
            if (FirstNodePlayback == null || (IsFadingOut && PlaybackTime > FadeOutStopTime))
            {
                Stop();
                return;
            }

            ++UpdateIndex;
            DopplerFactor = GetDopplerFactor();
            bool IsNodeActive = FirstNodePlayback.Parse(new SoundCueParseState(1f, 1f));
            foreach (SoundCueWavePlayback ActiveWave in ListWavePlayback)
            {
                ActiveWave.StopWhenNotParsed();
            }

            if (!IsNodeActive)
            {
                Stop();
            }
        }

        public bool IsDone()
        {
            return IsFinished;
        }

        private float GetFadeOutVolume()
        {
            if (!IsFadingOut)
            {
                return 1f;
            }

            if (PlaybackTime > FadeOutStopTime)
            {
                return FadeOutTargetVolume;
            }

            float FadeShare = (PlaybackTime - FadeOutStartTime) / (FadeOutStopTime - FadeOutStartTime);
            if (FadeOutTargetVolume < 1f)
            {
                return 1f - Math.Min(Math.Max(FadeShare * (1f - FadeOutTargetVolume), 0f), 1f);
            }

            if (FadeOutTargetVolume > 1f)
            {
                return 1f + Math.Min(Math.Max(FadeShare * (FadeOutTargetVolume - 1f), 0f), 1f);
            }

            return 1f;
        }

        /// <summary>
        /// The pitch factor of the owner moving against the listener: c / (c + DopplerScale * radial speed), with c the speed of sound
        /// and the radial speed positive as they move apart.
        /// </summary>
        private float GetDopplerFactor()
        {
            if (!HasOwner || Cue.IsMusic)
            {
                return 1f;
            }

            SoundCueListener Listener = Device.Listener;
            Vector3 ListenerDirection = Location - Listener.Position;
            float ListenerDistance = ListenerDirection.Length();
            if (ListenerDistance <= SoundCueDevice.MinDopplerDistance)
            {
                return 1f;
            }

            float RadialSpeed = Vector3.Dot(ListenerDirection, Velocity - Listener.Velocity) / ListenerDistance;
            return SoundCueDevice.SpeedOfSound / (SoundCueDevice.SpeedOfSound + Cue.GroupDopplerScale * RadialSpeed);
        }
    }
}
