using System;
using System.Collections.Generic;
using System.IO;
using FMOD;
using ProjectEternity.Core;
using ProjectEternity.GameScreens;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.Core.Scene
{
    public sealed class CinematicAudio
    {
        private readonly string ContentRoot;
        private readonly List<FMODSound> ListPlayingSound;
        private readonly Dictionary<string, NamedSound> DicNamedSound;
        private readonly List<string> ListFinishedSound;
        // Sound effects and voices decoded once when their scene loads; each play gets its own channel of them. Music streams instead.
        private readonly Dictionary<string, FMODSound> DicLoadedSoundByPath;
        // The mouth movements of the voices heard with a portrait, or in scenes where a model has mouth textures; null for a voice whose samples can't be read.
        private readonly Dictionary<string, VoiceMouthMovement> DicMouthMovementByVoice;
        private FMODSound PlayingMusic;
        private FMODSound PreviousMusic;
        private uint PreviousMusicPosition;
        // The name the game gave the music the scene took over; the game checks it before starting a theme again.
        private string PreviousMusicName = "";
        private float MusicVolume;
        private float FadeStartVolume;
        private float FadeTargetVolume;
        private double FadeDuration;
        private double FadeElapsed;
        private bool StopWhenFadeEnds;

        public CinematicAudio(string ContentRoot)
        {
            this.ContentRoot = ContentRoot;
            ListPlayingSound = new List<FMODSound>();
            DicNamedSound = new Dictionary<string, NamedSound>(StringComparer.Ordinal);
            ListFinishedSound = new List<string>();
            DicLoadedSoundByPath = new Dictionary<string, FMODSound>(StringComparer.OrdinalIgnoreCase);
            DicMouthMovementByVoice = new Dictionary<string, VoiceMouthMovement>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Decodes the scene's sound effects, voices, dialogue confirm sounds and button sounds, so their cues do not read files while the scene plays.
        /// </summary>
        public void LoadSounds(CinematicScene Scene)
        {
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                LoadCueSounds(SceneTimeline.ListAudio);
                foreach (SceneButtonPrompt Prompt in SceneTimeline.ListButtonPrompt)
                {
                    GetLoadedSound(Prompt.PressSoundPath);
                }

                foreach (SceneDialogue DialogueCue in SceneTimeline.ListDialogue)
                {
                    GetLoadedSound(DialogueCue.ConfirmSoundPath);
                    foreach (SceneDialoguePage DialoguePage in DialogueCue.ListPage)
                    {
                        GetLoadedSound(DialoguePage.VoicePath);
                        if (Scene.ListMouthTexture.Count > 0 || Scene.ListWorldModel.Count > 0 || DialoguePage.PortraitAnimationPath.Length > 0)
                        {
                            GetMouthMovement(DialoguePage.VoicePath);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// The mouth movement of a voice, read from its sound once; null when there is no voice to hear.
        /// </summary>
        public VoiceMouthMovement GetMouthMovement(string VoicePath)
        {
            VoiceMouthMovement MouthMovement;
            if (DicMouthMovementByVoice.TryGetValue(VoicePath, out MouthMovement))
            {
                return MouthMovement;
            }

            FMODSound LoadedVoice = GetLoadedSound(VoicePath);
            if (LoadedVoice == null)
            {
                return null;
            }

            float[] ArrayLoudness = LoadedVoice.GetLoudness(Convert.ToInt32(Timeline.FramesPerSeconds));
            if (ArrayLoudness.Length > 0)
            {
                MouthMovement = new VoiceMouthMovement(ArrayLoudness);
            }

            DicMouthMovementByVoice.Add(VoicePath, MouthMovement);
            return MouthMovement;
        }

        private void LoadCueSounds(List<SceneAudio> ListAudio)
        {
            foreach (SceneAudio AudioCue in ListAudio)
            {
                if (AudioCue.Operation == SceneAudio.Operations.Sound)
                {
                    GetLoadedSound(AudioCue.SoundPath);
                }
            }
        }

        public void ReleaseSounds()
        {
            foreach (FMODSound LoadedSound in DicLoadedSoundByPath.Values)
            {
                SoundSystem.ReleaseSound(LoadedSound);
            }

            DicLoadedSoundByPath.Clear();
        }

        public void PlayCues(List<SceneAudio> ListAudio, int Frame)
        {
            foreach (SceneAudio AudioCue in ListAudio)
            {
                if (AudioCue.Frame == Frame)
                {
                    PlayCue(AudioCue);
                }
            }
        }

        /// <summary>
        /// Plays the cues of a frame passed over quickly: music, looping sounds and fades still change, sounds heard once stay silent.
        /// </summary>
        public void PlaySkippedCues(List<SceneAudio> ListAudio, int Frame)
        {
            foreach (SceneAudio AudioCue in ListAudio)
            {
                if (AudioCue.Frame != Frame)
                {
                    continue;
                }

                if (AudioCue.Operation == SceneAudio.Operations.Sound && (string.IsNullOrEmpty(AudioCue.InstanceName) || !AudioCue.Loop))
                {
                    // A silent sound still takes the place of the one playing under its name.
                    StopNamedSound(AudioCue.InstanceName);
                }
                else
                {
                    PlayCue(AudioCue);
                }
            }
        }

        /// <summary>
        /// Starts the sounds whose cues came before a frame reached without playing up to it, each from the scene clock's position.
        /// </summary>
        public void PlaySoundsAtFrame(List<SceneAudio> ListAudio, int Frame)
        {
            PlayNamedAudioAtFrame(ListAudio, Frame, SceneAudio.Operations.Sound);
            foreach (SceneAudio AudioCue in ListAudio)
            {
                if (string.IsNullOrEmpty(AudioCue.InstanceName) && AudioCue.Operation == SceneAudio.Operations.Sound && AudioCue.Frame < Frame)
                {
                    PlaySoundFrom(AudioCue.SoundPath, AudioCue.Volume, GetMillisecondsBetween(AudioCue.Frame, Frame));
                }
            }
        }

        public void PlayMusicAtFrame(List<SceneAudio> ListAudio, int Frame)
        {
            PlayNamedAudioAtFrame(ListAudio, Frame, SceneAudio.Operations.StartMusic);
            List<SceneAudio> ListEarlierMusicCue = new List<SceneAudio>();
            int MusicStartFrame = -1;
            foreach (SceneAudio AudioCue in ListAudio)
            {
                if (string.IsNullOrEmpty(AudioCue.InstanceName) && AudioCue.Frame < Frame && AudioCue.Operation == SceneAudio.Operations.StartMusic && AudioCue.Frame >= MusicStartFrame)
                {
                    MusicStartFrame = AudioCue.Frame;
                }
            }

            if (MusicStartFrame < 0)
            {
                return;
            }

            foreach (SceneAudio AudioCue in ListAudio)
            {
                if (string.IsNullOrEmpty(AudioCue.InstanceName) && AudioCue.Frame >= MusicStartFrame && AudioCue.Frame < Frame && AudioCue.Operation != SceneAudio.Operations.Sound)
                {
                    ListEarlierMusicCue.Add(AudioCue);
                }
            }

            // Scene files store cues in frame order. The editor also plays unsaved cue lists.
            int PreviousFrame = MusicStartFrame;
            for (int F = MusicStartFrame; F < Frame; F++)
            {
                foreach (SceneAudio AudioCue in ListEarlierMusicCue)
                {
                    if (AudioCue.Frame == F)
                    {
                        UpdateFade((F - PreviousFrame) / Timeline.FramesPerSeconds);
                        PlayCue(AudioCue);
                        PreviousFrame = F;
                    }
                }
            }

            UpdateFade((Frame - PreviousFrame) / Timeline.FramesPerSeconds);
            if (PlayingMusic != null)
            {
                PlayingMusic.SetPosition(GetMillisecondsBetween(MusicStartFrame, Frame));
            }
        }

        private void PlayCue(SceneAudio AudioCue)
        {
            if (!string.IsNullOrEmpty(AudioCue.InstanceName))
            {
                PlayNamedCue(AudioCue);
                return;
            }
            switch (AudioCue.Operation)
            {
                case SceneAudio.Operations.Sound:
                    PlaySound(AudioCue.SoundPath, AudioCue.Volume);
                    break;

                case SceneAudio.Operations.StartMusic:
                    StartMusic(AudioCue);
                    break;

                case SceneAudio.Operations.FadeMusic:
                    FadeMusic(AudioCue.Duration, AudioCue.Volume, false);
                    break;

                case SceneAudio.Operations.StopMusic:
                    FadeMusic(AudioCue.Duration, 0f, true);
                    break;
            }
        }

        public void PlaySound(string SoundPath, float Volume)
        {
            PlaySoundFrom(SoundPath, Volume, 0);
        }

        private void PlaySoundFrom(string SoundPath, float Volume, uint StartMilliseconds)
        {
            FMODSound SoundToPlay = CreatePlayableSound(SoundPath);
            if (SoundToPlay != null && StartMilliseconds < SoundToPlay.GetLengthInMilliseconds())
            {
                SoundToPlay.SetLoop(false);
                SoundToPlay.Play(Volume);
                SoundToPlay.SetPosition(StartMilliseconds);
                ListPlayingSound.Add(SoundToPlay);
            }
        }

        private static uint GetMillisecondsBetween(int StartFrame, int Frame)
        {
            return Convert.ToUInt32((Frame - StartFrame) * 1000d / Timeline.FramesPerSeconds);
        }

        /// <summary>
        /// A sound with its own channel that plays the decoded file, or null when there is no audio or no file.
        /// </summary>
        public FMODSound CreatePlayableSound(string SoundPath)
        {
            FMODSound LoadedSound = GetLoadedSound(SoundPath);
            if (LoadedSound == null)
            {
                return null;
            }

            return new FMODSound(LoadedSound);
        }

        private FMODSound GetLoadedSound(string SoundPath)
        {
            if (GameScreen.FMODSystem == null || !SoundSystem.AudioFound || string.IsNullOrEmpty(SoundPath))
            {
                return null;
            }

            if (DicLoadedSoundByPath.TryGetValue(SoundPath, out FMODSound LoadedSound))
            {
                return LoadedSound;
            }

            string AudioFile = ContentPaths.GetReadPath(Path.Combine(ContentRoot, SoundPath));
            if (File.Exists(AudioFile))
            {
                LoadedSound = new FMODSound(GameScreen.FMODSystem, AudioFile);
            }

            DicLoadedSoundByPath.Add(SoundPath, LoadedSound);
            return LoadedSound;
        }

        // Music is streamed: a whole track decoded at once stalls the scene for seconds when its cue starts it.
        private FMODSound OpenMusic(string SoundPath)
        {
            if (GameScreen.FMODSystem == null || !SoundSystem.AudioFound || string.IsNullOrEmpty(SoundPath))
            {
                return null;
            }

            string AudioFile = ContentPaths.GetReadPath(Path.Combine(ContentRoot, SoundPath));
            if (!File.Exists(AudioFile))
            {
                return null;
            }

            return new FMODSound(GameScreen.FMODSystem, AudioFile, FMODSound.LoadingModes.Stream);
        }

        private void StartMusic(SceneAudio AudioCue)
        {
            FMODSound MusicToPlay = OpenMusic(AudioCue.SoundPath);
            if (MusicToPlay == null)
            {
                return;
            }

            SoundSystem AudioSystem = GameScreen.FMODSystem;
            if (PlayingMusic != null)
            {
                StopMusic();
            }
            else if (AudioSystem.sndActiveBGM != null && AudioSystem.sndActiveBGM.IsPlaying())
            {
                PreviousMusic = AudioSystem.sndActiveBGM;
                PreviousMusicPosition = AudioSystem.GetPosition(PreviousMusic);
                PreviousMusicName = AudioSystem.sndActiveBGMName;
            }

            PlayingMusic = MusicToPlay;
            PlayingMusic.SetLoop(AudioCue.Loop);
            PlayingMusic.PlayAsBGM();
            AudioSystem.sndActiveBGMName = AudioCue.SoundPath;
            SetMusicVolume(AudioCue.Volume);
        }

        private void FadeMusic(int Duration, float TargetVolume, bool StopAtEnd)
        {
            if (PlayingMusic == null)
            {
                return;
            }

            FadeStartVolume = MusicVolume;
            FadeTargetVolume = TargetVolume;
            FadeDuration = Duration / Timeline.FramesPerSeconds;
            FadeElapsed = 0;
            StopWhenFadeEnds = StopAtEnd;
            if (FadeDuration <= 0)
            {
                SetMusicVolume(TargetVolume);
                if (StopAtEnd)
                {
                    StopMusic();
                }
            }
        }

        public void Update(double ElapsedSeconds)
        {
            for (int S = ListPlayingSound.Count - 1; S >= 0; S--)
            {
                FMODSound PlayingSound = ListPlayingSound[S];
                if (!PlayingSound.IsPlaying())
                {
                    SoundSystem.ReleaseSound(PlayingSound);
                    ListPlayingSound.RemoveAt(S);
                }
            }

            UpdateNamedSounds(ElapsedSeconds);
            UpdateFade(ElapsedSeconds);
        }

        private void UpdateFade(double ElapsedSeconds)
        {
            if (PlayingMusic == null || FadeDuration <= 0)
            {
                return;
            }

            FadeElapsed = Math.Min(FadeDuration, FadeElapsed + ElapsedSeconds);
            float FadeProgress = Convert.ToSingle(FadeElapsed / FadeDuration);
            SetMusicVolume(FadeStartVolume + (FadeTargetVolume - FadeStartVolume) * FadeProgress);
            if (FadeElapsed >= FadeDuration)
            {
                FadeDuration = 0;
                if (StopWhenFadeEnds)
                {
                    StopMusic();
                }
            }
        }

        private void SetMusicVolume(float Volume)
        {
            MusicVolume = Volume;
            if (PlayingMusic.IsPlaying())
            {
                PlayingMusic.SetVolume(Volume);
            }
        }

        private void StopMusic()
        {
            PlayingMusic.Stop();
            if (GameScreen.FMODSystem.sndActiveBGM == PlayingMusic)
            {
                GameScreen.FMODSystem.sndActiveBGM = null;
                GameScreen.FMODSystem.sndActiveBGMName = string.Empty;
            }
            SoundSystem.ReleaseSound(PlayingMusic);
            PlayingMusic = null;
            FadeDuration = 0;
        }

        private void PlayNamedCue(SceneAudio AudioCue)
        {
            if (AudioCue.Operation == SceneAudio.Operations.Sound || AudioCue.Operation == SceneAudio.Operations.StartMusic)
            {
                bool IsMusic = AudioCue.Operation == SceneAudio.Operations.StartMusic;
                FMODSound SourceSound;
                if (IsMusic)
                {
                    SourceSound = OpenMusic(AudioCue.SoundPath);
                }
                else
                {
                    SourceSound = CreatePlayableSound(AudioCue.SoundPath);
                }

                if (SourceSound == null)
                {
                    return;
                }
                StopNamedSound(AudioCue.InstanceName);
                if (IsMusic && PreviousMusic == null && PlayingMusic == null && !HasNamedMusic())
                {
                    FMODSound BackgroundMusic = GameScreen.FMODSystem.sndActiveBGM;
                    if (BackgroundMusic != null && BackgroundMusic.IsPlaying())
                    {
                        PreviousMusic = BackgroundMusic;
                        PreviousMusicPosition = GameScreen.FMODSystem.GetPosition(BackgroundMusic);
                        PreviousMusicName = GameScreen.FMODSystem.sndActiveBGMName;
                        BackgroundMusic.Stop();
                    }
                }
                SourceSound.SetLoop(AudioCue.Loop);
                SourceSound.Play(AudioCue.Volume);
                DicNamedSound.Add(AudioCue.InstanceName, new NamedSound(SourceSound, AudioCue.Volume, AudioCue.Frame, IsMusic, AudioCue.Loop));
                if (IsMusic)
                {
                    GameScreen.FMODSystem.sndActiveBGM = SourceSound;
                    GameScreen.FMODSystem.sndActiveBGMName = AudioCue.SoundPath;
                }
                return;
            }
            if (!DicNamedSound.TryGetValue(AudioCue.InstanceName, out NamedSound TargetSound))
            {
                return;
            }
            TargetSound.FadeStartVolume = TargetSound.Volume;
            TargetSound.FadeTargetVolume = AudioCue.Volume;
            TargetSound.StopWhenFadeEnds = AudioCue.Operation == SceneAudio.Operations.StopSound || AudioCue.Operation == SceneAudio.Operations.StopMusic;
            if (TargetSound.StopWhenFadeEnds)
            {
                TargetSound.FadeTargetVolume = 0;
            }
            TargetSound.FadeDuration = Math.Max(0, AudioCue.Duration) / Timeline.FramesPerSeconds;
            TargetSound.FadeElapsed = 0;
            if (TargetSound.FadeDuration == 0)
            {
                TargetSound.Volume = TargetSound.FadeTargetVolume;
                TargetSound.Sound.SetVolume(TargetSound.Volume);
                if (TargetSound.StopWhenFadeEnds)
                {
                    StopNamedSound(AudioCue.InstanceName);
                }
            }
        }

        private bool HasNamedMusic()
        {
            foreach (NamedSound PlayingSound in DicNamedSound.Values)
            {
                if (PlayingSound.IsMusic)
                {
                    return true;
                }
            }
            return false;
        }

        private void StopNamedSound(string InstanceName)
        {
            if (DicNamedSound.Remove(InstanceName, out NamedSound PlayingSound))
            {
                if (GameScreen.FMODSystem.sndActiveBGM == PlayingSound.Sound)
                {
                    GameScreen.FMODSystem.sndActiveBGM = null;
                    GameScreen.FMODSystem.sndActiveBGMName = string.Empty;
                }
                if (PlayingSound.Sound.IsPlaying())
                {
                    PlayingSound.Sound.Stop();
                }
                SoundSystem.ReleaseSound(PlayingSound.Sound);
            }
        }

        private void UpdateNamedSounds(double ElapsedSeconds)
        {
            ListFinishedSound.Clear();
            foreach (KeyValuePair<string, NamedSound> SoundInstance in DicNamedSound)
            {
                NamedSound PlayingSound = SoundInstance.Value;
                if (!PlayingSound.Sound.IsPlaying())
                {
                    ListFinishedSound.Add(SoundInstance.Key);
                    continue;
                }
                if (PlayingSound.FadeDuration > 0)
                {
                    PlayingSound.FadeElapsed = Math.Min(PlayingSound.FadeDuration, PlayingSound.FadeElapsed + ElapsedSeconds);
                    float Progress = Convert.ToSingle(PlayingSound.FadeElapsed / PlayingSound.FadeDuration);
                    PlayingSound.Volume = PlayingSound.FadeStartVolume + (PlayingSound.FadeTargetVolume - PlayingSound.FadeStartVolume) * Progress;
                    PlayingSound.Sound.SetVolume(PlayingSound.Volume);
                    if (PlayingSound.FadeElapsed >= PlayingSound.FadeDuration)
                    {
                        PlayingSound.FadeDuration = 0;
                        if (PlayingSound.StopWhenFadeEnds)
                        {
                            ListFinishedSound.Add(SoundInstance.Key);
                        }
                    }
                }
            }
            foreach (string InstanceName in ListFinishedSound)
            {
                StopNamedSound(InstanceName);
            }
            ListFinishedSound.Clear();
        }

        private void PlayNamedAudioAtFrame(List<SceneAudio> ListAudio, int Frame, SceneAudio.Operations StartOperation)
        {
            HashSet<string> SetStartedName = new HashSet<string>(StringComparer.Ordinal);
            foreach (SceneAudio AudioCue in ListAudio)
            {
                if (!string.IsNullOrEmpty(AudioCue.InstanceName) && AudioCue.Operation == StartOperation && AudioCue.Frame < Frame)
                {
                    SetStartedName.Add(AudioCue.InstanceName);
                }
            }
            int PreviousFrame = 0;
            for (int F = 0; F < Frame; F++)
            {
                foreach (SceneAudio AudioCue in ListAudio)
                {
                    if (AudioCue.Frame == F && SetStartedName.Contains(AudioCue.InstanceName))
                    {
                        UpdateNamedSounds((F - PreviousFrame) / Timeline.FramesPerSeconds);
                        PlayNamedCue(AudioCue);
                        PreviousFrame = F;
                    }
                }
            }
            UpdateNamedSounds((Frame - PreviousFrame) / Timeline.FramesPerSeconds);
            ListFinishedSound.Clear();
            foreach (KeyValuePair<string, NamedSound> SoundInstance in DicNamedSound)
            {
                NamedSound PlayingSound = SoundInstance.Value;
                if (!SetStartedName.Contains(SoundInstance.Key))
                {
                    continue;
                }

                uint Position = GetMillisecondsBetween(PlayingSound.StartFrame, Frame);
                uint Length = PlayingSound.Sound.GetLengthInMilliseconds();
                if (PlayingSound.Loop && Length > 0)
                {
                    // A looping sound plays its intro once, then repeats the region between its loop points.
                    uint LoopStart = PlayingSound.Sound.GetLoopStartInMilliseconds();
                    uint LoopEnd = PlayingSound.Sound.GetLoopEndInMilliseconds();
                    if (Position > LoopEnd && LoopEnd > LoopStart)
                    {
                        Position = LoopStart + (Position - LoopStart) % (LoopEnd - LoopStart);
                    }

                    PlayingSound.Sound.SetPosition(Position);
                }
                else if (Position < Length)
                {
                    PlayingSound.Sound.SetPosition(Position);
                }
                else
                {
                    ListFinishedSound.Add(SoundInstance.Key);
                }
            }

            foreach (string InstanceName in ListFinishedSound)
            {
                StopNamedSound(InstanceName);
            }
            ListFinishedSound.Clear();
        }

        private sealed class NamedSound
        {
            public readonly FMODSound Sound;
            public readonly int StartFrame;
            public readonly bool IsMusic;
            public readonly bool Loop;
            public float Volume;
            public float FadeStartVolume;
            public float FadeTargetVolume;
            public double FadeDuration;
            public double FadeElapsed;
            public bool StopWhenFadeEnds;

            public NamedSound(FMODSound Sound, float Volume, int StartFrame, bool IsMusic, bool Loop)
            {
                this.Sound = Sound;
                this.Volume = Volume;
                this.StartFrame = StartFrame;
                this.IsMusic = IsMusic;
                this.Loop = Loop;
            }
        }

        public void StopAll()
        {
            foreach (FMODSound PlayingSound in ListPlayingSound)
            {
                PlayingSound.Stop();
                SoundSystem.ReleaseSound(PlayingSound);
            }
            ListPlayingSound.Clear();
            ListFinishedSound.Clear();
            foreach (string InstanceName in DicNamedSound.Keys)
            {
                ListFinishedSound.Add(InstanceName);
            }
            foreach (string InstanceName in ListFinishedSound)
            {
                StopNamedSound(InstanceName);
            }
            ListFinishedSound.Clear();

            if (PlayingMusic != null)
            {
                StopMusic();
            }

            if (PreviousMusic != null)
            {
                if (GameScreen.FMODSystem.sndActiveBGM == null)
                {
                    PreviousMusic.PlayAsBGM();
                    PreviousMusic.SetPosition(PreviousMusicPosition);
                    GameScreen.FMODSystem.sndActiveBGMName = PreviousMusicName;
                }
                PreviousMusic = null;
                PreviousMusicName = string.Empty;
            }
        }
    }
}
