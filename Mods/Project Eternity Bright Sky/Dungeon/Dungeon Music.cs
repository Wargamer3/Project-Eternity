using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the dungeon's music does, one tick at a time: which music set plays (SndBgmLoad and SndBgmPlay: asking for the set already playing
    /// changes nothing, so the floors' music carries on from floor to floor) and how loud it and the battle music laid over it are, as shares of
    /// their default volumes. The battle music (the sound set's ambient sequence, started silent on each floor) follows BtBattleMusic_Excg:
    /// once a monster comes within 100, it rises 1/30 a tick up to 0.9 while the nearest monster stays nearer than 110, then falls 1/30 a tick,
    /// and below 0.1 it goes silent until a monster comes within 100 again. The floors' music plays at what the battle music leaves (1 - its volume).
    /// A fade lowers the music to silence over its ticks (SndBgmFadeOut) and then starts the next set; a fade in (SndBgmFadeIn) stops it and
    /// brings the music back up to what the battle music leaves over its ticks. A map's script may also play a sequence of the sound set's ambient
    /// port by itself (_PLAY_AMB_BGM), such as the night the ending closes on, and the towns play the one of the hour (EdAmbientPlay).
    /// </summary>
    public class DungeonMusic
    {
        public const float BattleStartDistance = 100f;
        public const float BattleEndDistance = 110f;
        public const float BattleVolumeStep = 1f / 30f;
        public const float BattleMaximumVolume = 0.9f;
        public const float BattleStopVolume = 0.1f;
        public const float NoMonsterDistance = 10000f;
        public const int NoMusic = -1;

        /// <summary>
        /// The music set playing, or NoMusic.
        /// </summary>
        public int MusicSet;

        /// <summary>
        /// The music set's volume, as a share of its default volume.
        /// </summary>
        public float MusicVolume;

        /// <summary>
        /// The battle music's volume, as a share of its default volume.
        /// </summary>
        public float BattleVolume;

        /// <summary>
        /// BtBattleMusic_Flag: a monster came within 100 and the battle music has not gone silent since.
        /// </summary>
        public bool IsBattleOn;

        /// <summary>
        /// SndAmbientPlay from a town or a script: the sound set and its ambient sequence playing, or NoMusic, and its volume as a share of its default one.
        /// </summary>
        public int AmbientSoundSet;
        public int AmbientTrack;
        public float AmbientVolume;

        private int FadeTicksLeft;
        private float FadeStep;
        private int NextMusicSet;
        private int RiseTicksLeft;
        private float RiseStep;

        public bool IsFading
        {
            get
            {
                return FadeTicksLeft > 0;
            }
        }

        public DungeonMusic()
        {
            MusicSet = NoMusic;
            MusicVolume = 1f;
            BattleVolume = 0f;
            IsBattleOn = false;
            AmbientSoundSet = NoMusic;
            AmbientTrack = 0;
            AmbientVolume = 0f;
            FadeTicksLeft = 0;
            FadeStep = 0f;
            NextMusicSet = NoMusic;
            RiseTicksLeft = 0;
            RiseStep = 0f;
        }

        /// <summary>
        /// A floor starts: the battle music starts over, silent (BtBattleMusic_Init, SndAmbientSetVol(0)).
        /// </summary>
        public void StartFloor()
        {
            BattleVolume = 0f;
            IsBattleOn = false;
        }

        /// <summary>
        /// BtBattleMusic_Stop: once the battle music has started, the floor's music goes back to full (SndSetBgmVolf(1)) and the battle music
        /// starts over silent (SndAmbientSetVolf(0), BtBattleMusic_Init).
        /// </summary>
        public void StopBattle()
        {
            if (!IsBattleOn)
            {
                return;
            }

            MusicVolume = 1f;
            StartFloor();
        }

        /// <summary>
        /// Plays MusicSet at its default volume, unless it is already playing. A fade under way stops.
        /// </summary>
        public void Play(int MusicSet)
        {
            FadeTicksLeft = 0;
            if (this.MusicSet == MusicSet)
            {
                return;
            }

            this.MusicSet = MusicSet;
            MusicVolume = 1f;
        }

        /// <summary>
        /// SndAmbientPlay: ambient sequence Track of SoundSet at its default volume, unless it is already playing.
        /// </summary>
        public void PlayAmbient(int SoundSet, int Track)
        {
            if (AmbientSoundSet == SoundSet && AmbientTrack == Track)
            {
                return;
            }

            AmbientSoundSet = SoundSet;
            AmbientTrack = Track;
            AmbientVolume = 1f;
        }

        /// <summary>
        /// SndAmbientSetVolf: Volume as a share of the sequence's default one, once a sequence was asked for.
        /// </summary>
        public void SetAmbientVolume(float Volume)
        {
            if (AmbientSoundSet != NoMusic)
            {
                AmbientVolume = MathHelper.Clamp(Volume, 0f, 1f);
            }
        }

        /// <summary>
        /// SndAmbientStop.
        /// </summary>
        public void StopAmbient()
        {
            AmbientSoundSet = NoMusic;
            AmbientVolume = 0f;
        }

        /// <summary>
        /// Lowers the music to silence over Ticks ticks, then plays NextMusicSet.
        /// </summary>
        public void FadeTo(int NextMusicSet, int Ticks)
        {
            this.NextMusicSet = NextMusicSet;
            FadeTicksLeft = Math.Max(1, Ticks);
            FadeStep = MusicVolume / FadeTicksLeft;
        }

        /// <summary>
        /// SndBgmFadeIn: a fade under way stops, and the music rises to its volume over Ticks ticks (at once for none).
        /// </summary>
        public void FadeIn(int Ticks)
        {
            FadeTicksLeft = 0;
            RiseTicksLeft = Math.Max(1, Ticks);
            RiseStep = (1f - BattleVolume - MusicVolume) / RiseTicksLeft;
        }

        /// <summary>
        /// One tick of SetBattleStyle, on the floors before the boss's: NearestDistance is how far the nearest monster stands from Toan
        /// (NoMonsterDistance without monsters).
        /// </summary>
        public void UpdateBattle(float NearestDistance)
        {
            if (IsBattleOn)
            {
                if (NearestDistance >= BattleEndDistance)
                {
                    BattleVolume -= BattleVolumeStep;
                    if (BattleVolume < BattleStopVolume)
                    {
                        IsBattleOn = false;
                        BattleVolume = 0f;
                    }
                }
                else if (BattleVolume < BattleMaximumVolume)
                {
                    BattleVolume += BattleVolumeStep;
                }
            }

            if (!IsBattleOn && NearestDistance <= BattleStartDistance)
            {
                IsBattleOn = true;
            }

            BattleVolume = MathHelper.Clamp(BattleVolume, 0f, BattleMaximumVolume);
            MusicVolume = 1f - BattleVolume;
        }

        /// <summary>
        /// One tick of the fade (SndBgmFadeInOut); the next set starts once the music is silent.
        /// </summary>
        public void Update()
        {
            if (RiseTicksLeft > 0)
            {
                --RiseTicksLeft;
                MusicVolume = Math.Min(1f - BattleVolume, MusicVolume + RiseStep);
            }

            if (FadeTicksLeft <= 0)
            {
                return;
            }

            --FadeTicksLeft;
            MusicVolume = Math.Max(0f, MusicVolume - FadeStep);
            if (FadeTicksLeft == 0)
            {
                MusicSet = NoMusic;
                Play(NextMusicSet);
            }
        }
    }
}
