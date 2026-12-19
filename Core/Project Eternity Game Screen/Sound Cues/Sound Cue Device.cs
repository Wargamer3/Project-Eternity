using System;
using System.IO;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// Plays cues on the game's FMOD system, as Unreal Engine 3's AudioDevice does: it keeps the cues and sound files it loaded, the sounds playing
    /// and the listener, and updates the sounds once a frame. A cue already playing MaxConcurrentPlayCount times does not start again.
    /// The volumes are the options' EffectsVolume and MusicVolume and the game's WorldEffectsVolume and WorldMusicVolume, such as a fade as a race starts:
    /// music plays at the two music volumes, the interface's sounds at EffectsVolume alone and the other sounds at the two effects volumes.
    /// Files longer than StreamedDuration are streamed from disk, others are loaded whole. Without an audio device, nothing plays.
    /// While the device is paused, only the interface's sounds update and play, as Unreal's device starts no source for the other sounds while the game
    /// does not tick (824EDD58 in Fatal Inertia's Xbox 360 executable); the others hold where they are and a sound started meanwhile waits.
    /// </summary>
    public class SoundCueDevice
    {
        public const float StreamedDuration = 30f;

        /// <summary>
        /// The speed of sound for the Doppler effect, in the units of the sounds' radii per second, Fatal Inertia's m_fSpeedOfSoundUU.
        /// </summary>
        public const float SpeedOfSound = 34400f;

        /// <summary>
        /// An owner closer than this to the listener gets no Doppler effect.
        /// </summary>
        public const float MinDopplerDistance = 0.0001f;

        public readonly SoundCueListener Listener;
        public float EffectsVolume;
        public float MusicVolume;
        public float WorldEffectsVolume;
        public float WorldMusicVolume;
        private bool IsPaused;
        private readonly bool IsAudioFound;
        private readonly Dictionary<string, SoundCue> DicCueByFilePath;
        private readonly Dictionary<string, Sound> DicSoundByFilePath;
        private readonly List<SoundCuePlayback> ListPlayback;
        private readonly Random RandomSource;

        public SoundCueDevice()
        {
            Listener = new SoundCueListener();
            EffectsVolume = 1f;
            MusicVolume = 1f;
            WorldEffectsVolume = 1f;
            WorldMusicVolume = 1f;
            IsPaused = false;
            IsAudioFound = GameScreen.FMODSystem != null && SoundSystem.AudioFound;
            DicCueByFilePath = new Dictionary<string, SoundCue>(StringComparer.OrdinalIgnoreCase);
            DicSoundByFilePath = new Dictionary<string, Sound>(StringComparer.OrdinalIgnoreCase);
            ListPlayback = new List<SoundCuePlayback>();
            RandomSource = new Random();
        }

        /// <summary>
        /// The cue of the file, read once.
        /// </summary>
        public SoundCue GetCue(string FilePath)
        {
            string FullPath = Path.GetFullPath(FilePath);
            SoundCue LoadedCue;
            if (!DicCueByFilePath.TryGetValue(FullPath, out LoadedCue))
            {
                LoadedCue = new SoundCue(FullPath);
                DicCueByFilePath.Add(FullPath, LoadedCue);
            }

            return LoadedCue;
        }

        public SoundCuePlayback CreateSound(SoundCue PlayedCue)
        {
            return new SoundCuePlayback(PlayedCue, this);
        }

        /// <summary>
        /// Plays the cue once at Location, a sound without an owner, as Unreal Engine 3's PlaySound at a location does.
        /// </summary>
        public SoundCuePlayback PlayAt(SoundCue PlayedCue, Vector3 Location)
        {
            SoundCuePlayback NewSound = CreateSound(PlayedCue);
            NewSound.Location = Location;
            NewSound.Play();
            return NewSound;
        }

        /// <summary>
        /// Plays the cue once as it is, without attenuation or placement, as a player hears the sounds of their own ship or ClientPlaySound.
        /// </summary>
        public SoundCuePlayback PlayUnspatialized(SoundCue PlayedCue)
        {
            SoundCuePlayback NewSound = CreateSound(PlayedCue);
            NewSound.IsSpatialized = false;
            NewSound.Location = Listener.Position;
            NewSound.Play();
            return NewSound;
        }

        /// <summary>
        /// Called by a sound as it starts.
        /// </summary>
        public void Play(SoundCuePlayback NewSound)
        {
            if (!IsAudioFound)
            {
                return;
            }

            SoundCue PlayedCue = NewSound.Cue;
            if (PlayedCue.MaxConcurrentPlayCount > 0 && PlayedCue.PlayingCount >= PlayedCue.MaxConcurrentPlayCount)
            {
                NewSound.Stop();
                return;
            }

            ++PlayedCue.PlayingCount;
            NewSound.MarkPlaying();
            ListPlayback.Add(NewSound);
        }

        public void Update(float DeltaTime)
        {
            for (int P = ListPlayback.Count - 1; P >= 0; --P)
            {
                SoundCuePlayback ActiveSound = ListPlayback[P];
                if (IsPaused && !ActiveSound.Cue.IsUISound)
                {
                    continue;
                }

                ActiveSound.Update(DeltaTime);
                if (ActiveSound.IsDone())
                {
                    --ActiveSound.Cue.PlayingCount;
                    ActiveSound.MarkStopped();
                    ListPlayback.RemoveAt(P);
                }
            }
        }

        /// <summary>
        /// The volume the device gives the cue's sounds.
        /// </summary>
        public float GetOutputVolume(SoundCue PlayedCue)
        {
            if (PlayedCue.IsMusic)
            {
                return WorldMusicVolume * MusicVolume;
            }

            if (PlayedCue.IsUISound)
            {
                return EffectsVolume;
            }

            return WorldEffectsVolume * EffectsVolume;
        }

        /// <summary>
        /// Fades out every sound of the cue playing now, as the race fades its music when every local player finished.
        /// </summary>
        public void FadeOutCue(SoundCue FadedCue, float Duration)
        {
            foreach (SoundCuePlayback ActiveSound in ListPlayback)
            {
                if (ActiveSound.Cue == FadedCue && !ActiveSound.IsFadingOutNow())
                {
                    ActiveSound.FadeOut(Duration, 0f);
                }
            }
        }

        public float GetRandomShare()
        {
            return (float)RandomSource.NextDouble();
        }

        /// <summary>
        /// Reads the cue and loads its waves, as a level loads the sounds it plays before it starts: playing the cue later reads nothing from the disk.
        /// Waves long enough to be streamed only open their stream.
        /// </summary>
        public SoundCue LoadCue(string FilePath)
        {
            SoundCue LoadedCue = GetCue(FilePath);
            foreach (SoundCueWaveNode CueWave in LoadedCue.ListWaveNode)
            {
                HasWave(CueWave);
            }

            return LoadedCue;
        }

        /// <summary>
        /// Whether the wave's file exists and FMOD reads it, loading it the first time.
        /// </summary>
        public bool HasWave(SoundCueWaveNode PlayedWave)
        {
            if (!IsAudioFound)
            {
                return false;
            }

            Sound LoadedSound;
            if (DicSoundByFilePath.TryGetValue(PlayedWave.WaveFilePath, out LoadedSound))
            {
                return LoadedSound.hasHandle();
            }

            if (!File.Exists(PlayedWave.WaveFilePath))
            {
                DicSoundByFilePath.Add(PlayedWave.WaveFilePath, new Sound());
                return false;
            }

            MODE SoundMode = MODE._2D | MODE.LOOP_OFF;
            RESULT CreateResult;
            if (PlayedWave.Duration >= StreamedDuration)
            {
                CreateResult = GameScreen.FMODSystem.System.createStream(PlayedWave.WaveFilePath, SoundMode, out LoadedSound);
            }
            else
            {
                CreateResult = GameScreen.FMODSystem.System.createSound(PlayedWave.WaveFilePath, SoundMode | MODE.CREATESAMPLE, out LoadedSound);
            }

            if (CreateResult != RESULT.OK)
            {
                LoadedSound = new Sound();
            }

            DicSoundByFilePath.Add(PlayedWave.WaveFilePath, LoadedSound);
            return LoadedSound.hasHandle();
        }

        /// <summary>
        /// Starts the wave paused on a free channel, looping it seamlessly when asked; its first update unpauses it. Call HasWave first.
        /// </summary>
        public SoundCueChannel StartWave(SoundCueWaveNode PlayedWave, bool IsSeamlessLooping)
        {
            Sound LoadedSound = DicSoundByFilePath[PlayedWave.WaveFilePath];
            Channel NewChannel;
            GameScreen.FMODSystem.System.playSound(LoadedSound, new ChannelGroup(), true, out NewChannel);
            if (IsSeamlessLooping)
            {
                NewChannel.setMode(MODE.LOOP_NORMAL);
                NewChannel.setLoopCount(-1);
            }

            float BaseFrequency;
            int DefaultPriority;
            LoadedSound.getDefaults(out BaseFrequency, out DefaultPriority);
            return new SoundCueChannel(GameScreen.FMODSystem.System, NewChannel, BaseFrequency);
        }

        /// <summary>
        /// Pauses or resumes every sound playing but the interface's; while paused, those sounds do not update or start their files.
        /// </summary>
        public void SetPaused(bool IsPaused)
        {
            this.IsPaused = IsPaused;
            foreach (SoundCuePlayback ActiveSound in ListPlayback)
            {
                if (!ActiveSound.Cue.IsUISound)
                {
                    ActiveSound.SetPaused(IsPaused);
                }
            }
        }

        /// <summary>
        /// Stops every sound and frees the sound files.
        /// </summary>
        public void Release()
        {
            foreach (SoundCuePlayback ActiveSound in ListPlayback)
            {
                ActiveSound.Stop();
                --ActiveSound.Cue.PlayingCount;
                ActiveSound.MarkStopped();
            }

            ListPlayback.Clear();
            foreach (Sound LoadedSound in DicSoundByFilePath.Values)
            {
                if (LoadedSound.hasHandle())
                {
                    LoadedSound.release();
                }
            }

            DicSoundByFilePath.Clear();
        }
    }
}
