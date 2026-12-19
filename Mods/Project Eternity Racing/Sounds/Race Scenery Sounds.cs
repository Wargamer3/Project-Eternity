using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Sounds;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The sounds the scenery file places: its positional emitters' auto played sources start with the scenery, as the original's ambient sounds,
    /// at their gain and pitch. Its global emitters hold the scenery's music, which starts with the race, heard by the player unplaced.
    /// The scenery file holds Unreal's coordinates as (X, Z, Y), so its locations are taken back to the simulation's axes.
    /// The sounds it starts are loaded with the race.
    /// </summary>
    public class RaceScenerySounds
    {
        private readonly RaceSounds Sounds;
        private readonly List<SceneryAudioEmitter> ListEmitter;
        private readonly List<SoundCuePlayback> ListAmbientSound;
        private readonly List<SoundCuePlayback> ListMusic;

        public RaceScenerySounds(RaceSounds Sounds, SceneryGlbDocument SceneryDocument)
        {
            this.Sounds = Sounds;

            ListEmitter = new SceneryAudioReader(SceneryDocument).GetListEmitter();
            ListAmbientSound = new List<SoundCuePlayback>();
            ListMusic = new List<SoundCuePlayback>();
            LoadSounds();
        }

        private void LoadSounds()
        {
            foreach (SceneryAudioEmitter LoadedEmitter in ListEmitter)
            {
                foreach (SceneryAudioSource LoadedSource in LoadedEmitter.ListSource)
                {
                    if (LoadedSource.IsAutoPlayed || !LoadedEmitter.IsPositional)
                    {
                        Sounds.Device.LoadCue(LoadedSource.AudioFilePath);
                    }
                }
            }
        }

        public void StartAmbientSounds()
        {
            foreach (SceneryAudioEmitter AmbientEmitter in ListEmitter)
            {
                if (!AmbientEmitter.IsPositional)
                {
                    continue;
                }

                foreach (SceneryAudioSource AmbientSource in AmbientEmitter.ListSource)
                {
                    if (AmbientSource.IsAutoPlayed)
                    {
                        SoundCuePlayback NewSound = CreateSound(AmbientSource);
                        NewSound.Location = new Vector3(AmbientEmitter.Location.X, AmbientEmitter.Location.Z, AmbientEmitter.Location.Y);
                        NewSound.Play();
                        ListAmbientSound.Add(NewSound);
                    }
                }
            }
        }

        /// <summary>
        /// Starts the music of the scenery's global emitters, as the original starts its level's music once the countdown is over.
        /// </summary>
        public void StartMusic()
        {
            foreach (SceneryAudioEmitter MusicEmitter in ListEmitter)
            {
                if (MusicEmitter.IsPositional)
                {
                    continue;
                }

                foreach (SceneryAudioSource MusicSource in MusicEmitter.ListSource)
                {
                    SoundCuePlayback NewSound = CreateSound(MusicSource);
                    NewSound.IsSpatialized = false;
                    NewSound.Play();
                    ListMusic.Add(NewSound);
                }
            }
        }

        /// <summary>
        /// Stops the scenery's sounds, as the map takes another scenery.
        /// </summary>
        public void Stop()
        {
            foreach (SoundCuePlayback AmbientSound in ListAmbientSound)
            {
                AmbientSound.Stop();
            }

            foreach (SoundCuePlayback Music in ListMusic)
            {
                Music.Stop();
            }
        }

        /// <summary>
        /// The cue of the scenery's music, null without one, which the end of the race fades out.
        /// </summary>
        public SoundCue GetMusicCue()
        {
            if (ListMusic.Count == 0)
            {
                return null;
            }

            return ListMusic[0].Cue;
        }

        private SoundCuePlayback CreateSound(SceneryAudioSource PlayedSource)
        {
            SoundCuePlayback NewSound = Sounds.Device.CreateSound(Sounds.Device.LoadCue(PlayedSource.AudioFilePath));
            NewSound.VolumeMultiplier = PlayedSource.Gain;
            NewSound.PitchMultiplier = PlayedSource.PitchMultiplier;
            return NewSound;
        }
    }
}
