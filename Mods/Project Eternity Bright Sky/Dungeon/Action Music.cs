using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The music of a Dark Cloud 2 floor, a tick at a time. The floor's music gives way to the battle music while a monster is near
    /// (BattleAreaBGMCtrl): it fades out in 20 ticks once one is within 340 and stands paused, the battle music starts at full volume, fades out in
    /// 60 ticks once none is nearer than 400, and the floor's music goes on from where it stood, back in 30 ticks. The ambience (PlayEnvBGM)
    /// plays through it all, as do the map's sound sources (PlayMapSeSrc): each kind plays once, at the volumes all its sources add up to.
    /// </summary>
    public class ActionMusic
    {
        private enum Phases { Map, FadeOutMap, Battle, FadeOutBattle, FadeInMap }

        public const float BattleStartDistance = 340f;
        public const float BattleEndDistance = 400f;
        private const float MapFadeOutStep = 0.05f;
        private const float BattleFadeOutStep = 1f / 60f;
        private const float MapFadeInStep = 1f / 30f;

        /// <summary>
        /// sound_info's banks: the music BG_ and its number, the battle music, the ambience whose entry is the time of the day (0 for the day), and
        /// the sound sources, one bank to a kind.
        /// </summary>
        private const string MusicBankStart = "BG_";
        private const string BattleMusicBank = "EV_200_000";
        private const string FloorAmbienceBank = "SR_110";
        private const int AmbienceDay = 0;
        private const string SourceBankStart = "OB_";
        private const string BankNumberFormat = "000";
        public const int NoMusic = -1;

        /// <summary>
        /// se_src_play: at most four kinds of sound sources at once, each heard from 0.01.
        /// </summary>
        private const int SourceTrackCount = 4;
        private const int NoSource = -1;
        private const float QuietestSource = 0.01f;

        public readonly List<ActionMusicTrack> ListTrack;
        private readonly ActionMusicTrack MapTrack;
        private readonly ActionMusicTrack BattleTrack;
        private readonly ActionMusicTrack AmbienceTrack;
        private readonly ActionMusicTrack JingleTrack;
        private readonly ActionMusicTrack[] ArraySourceTrack;
        private readonly int[] ArraySourceKind;
        private readonly List<int> ListHeardKind;
        private readonly List<float> ListHeardVolume;
        private readonly List<float> ListHeardPan;
        private readonly List<float> ListHeardWeight;

        private Phases Phase;
        private float BattleVolume;
        private int MusicNumber;

        /// <summary>
        /// The music of the place while a menu plays its own.
        /// </summary>
        private int KeptMusicNumber;
        private int KeptPieceNumber;
        private float KeptVolume;
        private float KeptAmbienceVolume;
        private bool IsKeptPaused;

        /// <summary>
        /// DNG_PAUSE_BATTLE_MUSIC: an event holds the music as it is.
        /// </summary>
        public bool IsBattlePaused;

        /// <summary>
        /// The bank of the place's ambience, empty for a quiet place.
        /// </summary>
        public string AmbienceBank;

        /// <summary>
        /// _FADE_OUT_BGM: the volume the floor's music loses each tick, 0 while it does not fade.
        /// </summary>
        private float FadeOutStep;
        private bool IsMusicPaused;

        public ActionMusic()
        {
            MapTrack = new ActionMusicTrack(true);
            BattleTrack = new ActionMusicTrack(true);
            AmbienceTrack = new ActionMusicTrack(true);
            JingleTrack = new ActionMusicTrack(false);
            ListTrack = new List<ActionMusicTrack>();
            ListTrack.Add(MapTrack);
            ListTrack.Add(BattleTrack);
            ListTrack.Add(AmbienceTrack);
            ListTrack.Add(JingleTrack);
            ArraySourceTrack = new ActionMusicTrack[SourceTrackCount];
            ArraySourceKind = new int[SourceTrackCount];
            for (int S = 0; S < SourceTrackCount; ++S)
            {
                ArraySourceTrack[S] = new ActionMusicTrack(true);
                ArraySourceKind[S] = NoSource;
                ListTrack.Add(ArraySourceTrack[S]);
            }

            ListHeardKind = new List<int>();
            ListHeardVolume = new List<float>();
            ListHeardPan = new List<float>();
            ListHeardWeight = new List<float>();
            Phase = Phases.Map;
            BattleVolume = 0f;
            MusicNumber = NoMusic;
            KeptMusicNumber = NoMusic;
            KeptPieceNumber = 0;
            KeptVolume = 1f;
            KeptAmbienceVolume = 1f;
            IsKeptPaused = false;
            IsBattlePaused = false;
            AmbienceBank = FloorAmbienceBank;
            FadeOutStep = 0f;
            IsMusicPaused = false;
        }

        /// <summary>
        /// A floor starts: its music starts unless it already plays (_GET_BGM_NO), without a battle, over the ambience. NoMusic
        /// leaves the ambience alone.
        /// </summary>
        public void StartFloor(int FloorMusicNumber)
        {
            Phase = Phases.Map;
            BattleVolume = 0f;
            IsBattlePaused = false;
            BattleTrack.Stop();
            JingleTrack.Stop();
            if (FloorMusicNumber == NoMusic)
            {
                StopMusic();
            }
            else if (MusicNumber != FloorMusicNumber)
            {
                PlayMusic(FloorMusicNumber);
            }
            else
            {
                MapTrack.IsPaused = false;
                MapTrack.Volume = 1f;
            }

            AmbienceTrack.Volume = 1f;
            if (AmbienceBank == string.Empty)
            {
                AmbienceTrack.Stop();
            }
            else if (!AmbienceTrack.IsPlaying || AmbienceTrack.Bank != AmbienceBank)
            {
                AmbienceTrack.Start(AmbienceBank, AmbienceDay, 1f);
            }
        }

        /// <summary>
        /// _SND_SET_ENV_VOL: how loud the ambience is, until the next place.
        /// </summary>
        public void SetAmbienceVolume(float Volume)
        {
            AmbienceTrack.Volume = Volume;
        }

        /// <summary>
        /// _PLAY_ENV_BGM and _STOP_ENV_BGM: a sound of the place's ambience.
        /// </summary>
        public void PlayAmbience(int Entry)
        {
            if (!AmbienceTrack.IsPlaying || AmbienceTrack.Bank != AmbienceBank || AmbienceTrack.SoundNumber != Entry)
            {
                AmbienceTrack.Start(AmbienceBank, Entry, 1f);
            }
        }

        public void StopAmbience()
        {
            AmbienceTrack.Stop();
        }

        /// <summary>
        /// _SET_BGM_VOL: the floor's music at Rate of its volume, until the next one.
        /// </summary>
        public void ScaleMusicVolume(float Rate)
        {
            MapTrack.Volume *= Rate;
        }

        /// <summary>
        /// _LOAD_BGM and _PLAY_BGM.
        /// </summary>
        public void PlayMusic(int NewMusicNumber)
        {
            PlayMusic(NewMusicNumber, 0);
        }

        /// <summary>
        /// _PLAY_BGM with the piece of the bank to play.
        /// </summary>
        public void PlayMusic(int NewMusicNumber, int PieceNumber)
        {
            FadeOutStep = 0f;
            if (IsMusicPaused && NewMusicNumber == MusicNumber)
            {
                IsMusicPaused = false;
                MapTrack.IsPaused = false;
                return;
            }

            IsMusicPaused = false;
            MusicNumber = NewMusicNumber;
            MapTrack.Start(MusicBankStart + NewMusicNumber.ToString(BankNumberFormat), PieceNumber, 1f);
        }

        /// <summary>
        /// _STOP_BGM.
        /// </summary>
        public void StopMusic()
        {
            MapTrack.Stop();
            BattleTrack.Stop();
            IsMusicPaused = false;
            FadeOutStep = 0f;
            MusicNumber = NoMusic;
        }

        /// <summary>
        /// A menu with a music of its own (GetActiveBgmStatus): the place's is kept for its end.
        /// </summary>
        public void StartMenuMusic(int MenuMusicNumber)
        {
            KeptMusicNumber = MusicNumber;
            KeptPieceNumber = MapTrack.SoundNumber;
            KeptVolume = MapTrack.Volume;
            IsKeptPaused = MapTrack.IsPaused;
            BattleTrack.IsPaused = true;
            PlayMusic(MenuMusicNumber);
        }

        /// <summary>
        /// SetActiveBgmStatus: the place's music starts again.
        /// </summary>
        public void EndMenuMusic()
        {
            BattleTrack.IsPaused = false;
            if (KeptMusicNumber == NoMusic)
            {
                StopMusic();
                return;
            }

            PlayMusic(KeptMusicNumber, KeptPieceNumber);
            MapTrack.Volume = KeptVolume;
            MapTrack.IsPaused = IsKeptPaused;
        }

        /// <summary>
        /// StopEnvSoundMenu and ReStartEnvSoundMenu: a movie or a page of the Help plays without the ambience and the sound sources of the place.
        /// </summary>
        public void HoldAmbience(bool IsHeld)
        {
            AmbienceTrack.IsPaused = IsHeld;
            foreach (ActionMusicTrack SourceTrack in ArraySourceTrack)
            {
                SourceTrack.IsPaused = IsHeld;
            }
        }

        /// <summary>
        /// The aquarium's quiet (MenuAquaInit): the place's music at Rate of its volume, without its ambience.
        /// </summary>
        public void StartQuiet(float Rate)
        {
            KeptVolume = MapTrack.Volume;
            KeptAmbienceVolume = AmbienceTrack.Volume;
            MapTrack.Volume = KeptVolume * Rate;
            AmbienceTrack.Volume = 0f;
        }

        public void EndQuiet()
        {
            MapTrack.Volume = KeptVolume;
            AmbienceTrack.Volume = KeptAmbienceVolume;
        }

        /// <summary>
        /// _SND_PAUSE_BGM: playing the same music again takes it from where it stood.
        /// </summary>
        public void PauseMusic()
        {
            IsMusicPaused = true;
            MapTrack.IsPaused = true;
        }

        /// <summary>
        /// _FADE_OUT_BGM: the music dies away over the ticks.
        /// </summary>
        public void FadeOutMusic(int TickCount)
        {
            FadeOutStep = 1f / TickCount;
        }

        /// <summary>
        /// The music's fade, once a tick of a story event.
        /// </summary>
        public void StepFadeOut()
        {
            if (FadeOutStep <= 0f)
            {
                return;
            }

            MapTrack.Volume -= FadeOutStep;
            if (MapTrack.Volume <= 0f)
            {
                StopMusic();
            }
        }

        /// <summary>
        /// The floor's music back to its full volume, over any battle's.
        /// </summary>
        public void ResetBattle()
        {
            Phase = Phases.Map;
            BattleVolume = 0f;
            BattleTrack.Stop();
            MapTrack.IsPaused = false;
            MapTrack.Volume = 1f;
        }

        /// <summary>
        /// The floor cleared: the battle music and the floor's stop (_SND_SE_STOP, _STOP_BGM) for a jingle.
        /// </summary>
        public void PlayJingle(string Bank)
        {
            BattleTrack.Stop();
            MapTrack.Stop();
            JingleTrack.Start(Bank, 0, 1f);
        }

        public void StopJingle()
        {
            JingleTrack.Stop();
        }

        public void StopAll()
        {
            foreach (ActionMusicTrack ActiveTrack in ListTrack)
            {
                ActiveTrack.Stop();
            }

            for (int S = 0; S < SourceTrackCount; ++S)
            {
                ArraySourceKind[S] = NoSource;
            }

            MusicNumber = NoMusic;
        }

        /// <summary>
        /// BattleAreaBGMCtrl, each tick: MonsterDistance is how far the nearest monster is; a boss floor keeps its music.
        /// </summary>
        public void StepBattle(float MonsterDistance, bool IsBossFloor)
        {
            if (IsBattlePaused || IsBossFloor)
            {
                return;
            }

            switch (Phase)
            {
                case Phases.Map:
                    if (MonsterDistance <= BattleStartDistance)
                    {
                        Phase = Phases.FadeOutMap;
                    }

                    break;

                case Phases.Battle:
                    if (MonsterDistance >= BattleEndDistance)
                    {
                        Phase = Phases.FadeOutBattle;
                    }

                    break;

                case Phases.FadeOutMap:
                    BattleVolume = Math.Min(1f, BattleVolume + MapFadeOutStep);
                    MapTrack.Volume = 1f - BattleVolume;
                    if (BattleVolume >= 1f)
                    {
                        Phase = Phases.Battle;
                        BattleTrack.Start(BattleMusicBank, 0, 1f);
                        MapTrack.IsPaused = true;
                    }

                    break;

                case Phases.FadeOutBattle:
                    BattleVolume = Math.Max(0f, BattleVolume - BattleFadeOutStep);
                    BattleTrack.Volume = BattleVolume;
                    if (BattleVolume <= 0f)
                    {
                        Phase = Phases.FadeInMap;
                        BattleTrack.Stop();
                        MapTrack.IsPaused = false;
                        MapTrack.Volume = 0f;
                    }

                    break;

                case Phases.FadeInMap:
                    MapTrack.Volume = Math.Min(1f, MapTrack.Volume + MapFadeInStep);
                    if (MapTrack.Volume >= 1f)
                    {
                        Phase = Phases.Map;
                    }

                    break;
            }
        }

        /// <summary>
        /// PlayMapSeSrc and SoundStep, each tick: every source heard from the microphone, its volume and pan by its own distances, added up by kind.
        /// </summary>
        public void StepSources(List<GridPlacedSound> ListSound, ActionSounds Sounds)
        {
            ListHeardKind.Clear();
            ListHeardVolume.Clear();
            ListHeardPan.Clear();
            ListHeardWeight.Clear();
            foreach (GridPlacedSound ActiveSound in ListSound)
            {
                float Volume;
                float Pan;
                Sounds.GetVolumePan(ActiveSound.Position, ActiveSound.Near, ActiveSound.Far, out Volume, out Pan);
                if (Volume <= QuietestSource)
                {
                    continue;
                }

                int Heard = ListHeardKind.IndexOf(ActiveSound.SoundKind);
                if (Heard < 0)
                {
                    ListHeardKind.Add(ActiveSound.SoundKind);
                    ListHeardVolume.Add(Volume);
                    ListHeardPan.Add(Pan * Volume);
                    if (ActiveSound.IsNearestHeard)
                    {
                        ListHeardWeight.Add(1f);
                    }
                    else
                    {
                        ListHeardWeight.Add(Volume);
                    }
                }
                else if (ActiveSound.IsNearestHeard)
                {
                    ListHeardVolume[Heard] = Math.Max(ListHeardVolume[Heard], Volume);
                    ListHeardPan[Heard] += Pan * Volume;
                    ListHeardWeight[Heard] += 1f;
                }
                else
                {
                    ListHeardVolume[Heard] += Volume;
                    ListHeardPan[Heard] += Pan * Volume;
                    ListHeardWeight[Heard] += Volume;
                }
            }

            for (int S = 0; S < SourceTrackCount; ++S)
            {
                if (ArraySourceKind[S] != NoSource && !ListHeardKind.Contains(ArraySourceKind[S]))
                {
                    ArraySourceTrack[S].Stop();
                    ArraySourceKind[S] = NoSource;
                }
            }

            for (int H = 0; H < ListHeardKind.Count; ++H)
            {
                int SourceIndex = Array.IndexOf(ArraySourceKind, ListHeardKind[H]);
                if (SourceIndex < 0)
                {
                    SourceIndex = Array.IndexOf(ArraySourceKind, NoSource);
                    if (SourceIndex < 0)
                    {
                        continue;
                    }

                    ArraySourceKind[SourceIndex] = ListHeardKind[H];
                    ArraySourceTrack[SourceIndex].Start(SourceBankStart + ListHeardKind[H].ToString(BankNumberFormat), 0, 0f);
                }

                ArraySourceTrack[SourceIndex].Volume = Math.Min(1f, ListHeardVolume[H]);
                ArraySourceTrack[SourceIndex].Pan = MathHelper.Clamp(ListHeardPan[H] / ListHeardWeight[H], -1f, 1f);
            }
        }
    }
}
