using System;
using System.IO;
using System.Threading;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The sounds of the opening, its storybook and its name entry (CSnd and the OpPlay functions of game/title/opening.cpp): the sounds of one
    /// list by program and key, on the ports the game gives them, with one looping music and one looping ambience. SOUND_FADE lowers every port
    /// tick by tick from the volume it has. Without a sound system nothing plays.
    /// </summary>
    public class OpeningSounds
    {
        /// <summary>
        /// The game's sound ports: a scene's own ambience (TITLE), the actions (DEFAULT), the menus and the special ones.
        /// </summary>
        public enum Ports { Scene = 15, Effect = 14, Menu = 13, Special = 12 }

        private const float FullPortVolume = 256f;
        private const float MusicFadeDivisor = 2f;
        private const float NoVolume = 0f;

        /// <summary>
        /// A looping music or ambience: its stream, the volume it started at on the game's scale, the one it has, and what a tick adds.
        /// </summary>
        private class LoopingStream
        {
            public string Path;
            public FMOD.Channel Channel;
            public float StartVolume;
            public float Volume;
            public float FadeStep;
        }

        private readonly FMOD.System SoundSystem;
        private readonly bool HasSoundSystem;
        private readonly Dictionary<string, FMOD.Sound> DicSoundByPath;

        /// <summary>
        /// The sounds of the lists used, read in the background and not played yet.
        /// </summary>
        private readonly Dictionary<string, FMOD.Sound> DicPreparedSoundByPath;
        private readonly Dictionary<string, FMOD.Channel> DicChannelByName;
        private readonly Dictionary<string, float> DicVolumeByName;
        private readonly LoopingStream Music;
        private readonly LoopingStream Ambience;
        private string SoundList;
        private float PortVolume;
        private float PortFadeStep;

        public readonly List<string> ListMissingSound;

        /// <summary>
        /// The files played last, newest at the end, for the tests.
        /// </summary>
        public readonly List<string> ListPlayed;

        public OpeningSounds(FMOD.SoundSystem SoundSystem)
        {
            HasSoundSystem = SoundSystem != null;
            if (HasSoundSystem)
            {
                this.SoundSystem = SoundSystem.System;
            }

            DicSoundByPath = new Dictionary<string, FMOD.Sound>();
            DicPreparedSoundByPath = new Dictionary<string, FMOD.Sound>();
            DicChannelByName = new Dictionary<string, FMOD.Channel>();
            DicVolumeByName = new Dictionary<string, float>();
            Music = CreateStream();
            Ambience = CreateStream();
            SoundList = string.Empty;
            PortVolume = FullPortVolume;
            PortFadeStep = 0f;
            ListMissingSound = new List<string>();
            ListPlayed = new List<string>();
        }

        /// <summary>
        /// LoadSoundFileFromPack and SetVol 256: the sounds are those of the list from here, the ports whole.
        /// </summary>
        public void UseList(string NewSoundList)
        {
            SoundList = NewSoundList;
            ResetPorts();
            PrepareSounds();
        }

        /// <summary>
        /// FadeCansel: the ports are whole again and nothing fades.
        /// </summary>
        public void ResetPorts()
        {
            PortVolume = FullPortVolume;
            PortFadeStep = 0f;
        }

        /// <summary>
        /// The music of a list from its start, at the volume its sequence starts at.
        /// </summary>
        public void PlayMusic(string MusicList, float StartVolume)
        {
            Play(Music, OpeningContent.GetMusicPath(MusicList), StartVolume);
        }

        public void PlayAmbience(string AmbienceList, float StartVolume)
        {
            Play(Ambience, OpeningContent.GetAmbientPath(AmbienceList), StartVolume);
        }

        /// <summary>
        /// A music by its file, such as the dungeon entrance's bgm0 the meadow ends on.
        /// </summary>
        public void PlayMusicFile(string MusicPath, float StartVolume)
        {
            Play(Music, MusicPath, StartVolume);
        }

        /// <summary>
        /// An ambience by its file, such as the attract movie's snd309.
        /// </summary>
        public void PlayAmbienceFile(string AmbiencePath, float StartVolume)
        {
            Play(Ambience, AmbiencePath, StartVolume);
        }

        /// <summary>
        /// SQ_SetVol: a share of the volume the sequence started at.
        /// </summary>
        public void SetMusicShare(float Share)
        {
            Music.Volume = Music.StartVolume * Share;
            Music.FadeStep = 0f;
        }

        public void SetAmbienceShare(float Share)
        {
            Ambience.Volume = Ambience.StartVolume * Share;
            Ambience.FadeStep = 0f;
        }

        /// <summary>
        /// CSnd.Fade on the ambience alone.
        /// </summary>
        public void FadeAmbience(float Step)
        {
            Ambience.FadeStep = Step;
        }

        public void FadeMusic(float Step)
        {
            Music.FadeStep = Step;
        }

        /// <summary>
        /// SOUND_FADE -1: every port loses Amount a tick, the music half of it.
        /// </summary>
        public void FadeAll(float Amount)
        {
            Music.FadeStep = Amount / MusicFadeDivisor;
            Ambience.FadeStep = Amount;
            PortFadeStep = Amount;
        }

        public void StopMusic()
        {
            Stop(Music);
        }

        public void StopAmbience()
        {
            Stop(Ambience);
        }

        /// <summary>
        /// The pause: the music stops, and the ambience outside the first scene; the ports go silent.
        /// </summary>
        public void Pause(bool StopsAmbience)
        {
            SetPaused(Music, true);
            if (StopsAmbience)
            {
                SetPaused(Ambience, true);
            }

            PortVolume = NoVolume;
            ApplyVolumes();
        }

        /// <summary>
        /// The pause ends (SQ_RePlay): both go on where they were, the ports whole.
        /// </summary>
        public void Resume()
        {
            SetPaused(Music, false);
            SetPaused(Ambience, false);
            PortVolume = FullPortVolume;
            ApplyVolumes();
        }

        /// <summary>
        /// OpPlayVolSE: a sound in the middle, at a share of its volume.
        /// </summary>
        public void Play(Ports Port, int Program, int Key, float Volume)
        {
            Play(Port, Program, Key, Volume, 0f);
        }

        /// <summary>
        /// OpPlayVolPanSE: a sound at a place, whole nearer than Near and silent past Far.
        /// </summary>
        public void Play(Ports Port, int Program, int Key, Vector3 Position, float Near, float Far, OpeningCamera Camera)
        {
            float Volume;
            float Pan;
            DungeonSounds.GetVolumePan(Position, Camera.Eye, Camera.Right, Near, Far, out Volume, out Pan);
            Play(Port, Program, Key, Volume, Pan);
        }

        /// <summary>
        /// OpSetVolPanSE: a playing sound takes its volume and pan from a place.
        /// </summary>
        public void Place(Ports Port, int Program, int Key, Vector3 Position, float Near, float Far, OpeningCamera Camera)
        {
            float Volume;
            float Pan;
            DungeonSounds.GetVolumePan(Position, Camera.Eye, Camera.Right, Near, Far, out Volume, out Pan);
            string Name = GetName(Port, Program, Key);
            FMOD.Channel ActiveChannel;
            if (!DicChannelByName.TryGetValue(Name, out ActiveChannel))
            {
                return;
            }

            DicVolumeByName[Name] = Volume;
            ActiveChannel.setPan(MathHelper.Clamp(Pan, -1f, 1f));
            ActiveChannel.setVolume(GetChannelVolume(Volume));
        }

        /// <summary>
        /// SE_SetVol: a playing sound's own share.
        /// </summary>
        public void SetVolume(Ports Port, int Program, int Key, float Volume)
        {
            string Name = GetName(Port, Program, Key);
            FMOD.Channel ActiveChannel;
            if (DicChannelByName.TryGetValue(Name, out ActiveChannel))
            {
                DicVolumeByName[Name] = Volume;
                ActiveChannel.setVolume(GetChannelVolume(Volume));
            }
        }

        public void Stop(Ports Port, int Program, int Key)
        {
            string Name = GetName(Port, Program, Key);
            FMOD.Channel ActiveChannel;
            if (DicChannelByName.TryGetValue(Name, out ActiveChannel))
            {
                ActiveChannel.stop();
                DicChannelByName.Remove(Name);
                DicVolumeByName.Remove(Name);
            }
        }

        /// <summary>
        /// SoundStop: every sound and the music.
        /// </summary>
        public void StopSounds()
        {
            foreach (FMOD.Channel ActiveChannel in DicChannelByName.Values)
            {
                ActiveChannel.stop();
            }

            DicChannelByName.Clear();
            DicVolumeByName.Clear();
        }

        public void StopAll()
        {
            StopSounds();
            StopMusic();
            StopAmbience();
        }

        /// <summary>
        /// CSnd.Step: the fades go on, down to silence.
        /// </summary>
        public void Step()
        {
            Music.Volume = Math.Max(NoVolume, Music.Volume + Music.FadeStep);
            Ambience.Volume = Math.Max(NoVolume, Ambience.Volume + Ambience.FadeStep);
            PortVolume = Math.Max(NoVolume, PortVolume + PortFadeStep);
            ApplyVolumes();
        }

        public void Release()
        {
            StopAll();
            foreach (FMOD.Sound ActiveSound in DicSoundByPath.Values)
            {
                if (ActiveSound.hasHandle())
                {
                    ActiveSound.release();
                }
            }

            DicSoundByPath.Clear();
            foreach (FMOD.Sound PreparedSound in DicPreparedSoundByPath.Values)
            {
                PreparedSound.release();
            }

            DicPreparedSoundByPath.Clear();
        }

        /// <summary>
        /// The game holds a list's sounds in memory from the start of its scene. Read from the disk only as they are heard, they held the picture.
        /// </summary>
        private void PrepareSounds()
        {
            string SoundFolder = OpeningContent.GetSoundFolder(SoundList);
            if (!HasSoundSystem || !Directory.Exists(SoundFolder))
            {
                return;
            }

            foreach (string SoundFile in Directory.GetFiles(SoundFolder, "*" + BrightSkyContent.SoundExtension))
            {
                string SoundPath = SoundFolder + Path.GetFileName(SoundFile);
                if (DicSoundByPath.ContainsKey(SoundPath) || DicPreparedSoundByPath.ContainsKey(SoundPath))
                {
                    continue;
                }

                FMOD.Sound PreparedSound;
                if (SoundSystem.createSound(SoundPath, FMOD.MODE._2D | FMOD.MODE.CREATESAMPLE | FMOD.MODE.LOOP_OFF | FMOD.MODE.NONBLOCKING, out PreparedSound)
                    == FMOD.RESULT.OK)
                {
                    DicPreparedSoundByPath.Add(SoundPath, PreparedSound);
                }
            }
        }

        /// <summary>
        /// A sound read in the background, waited for when it still is; without a handle when it was not or could not be.
        /// </summary>
        private FMOD.Sound TakePreparedSound(string SoundPath)
        {
            FMOD.Sound PreparedSound;
            if (!DicPreparedSoundByPath.TryGetValue(SoundPath, out PreparedSound))
            {
                return new FMOD.Sound();
            }

            DicPreparedSoundByPath.Remove(SoundPath);
            FMOD.OPENSTATE State = FMOD.OPENSTATE.LOADING;
            uint BufferedPercent;
            bool IsStarving;
            bool IsDiskBusy;
            while (State == FMOD.OPENSTATE.LOADING)
            {
                if (PreparedSound.getOpenState(out State, out BufferedPercent, out IsStarving, out IsDiskBusy) != FMOD.RESULT.OK)
                {
                    State = FMOD.OPENSTATE.ERROR;
                }

                if (State == FMOD.OPENSTATE.LOADING)
                {
                    Thread.Sleep(1);
                }
            }

            if (State == FMOD.OPENSTATE.ERROR)
            {
                PreparedSound.release();
                return new FMOD.Sound();
            }

            return PreparedSound;
        }

        private static LoopingStream CreateStream()
        {
            LoopingStream NewStream = new LoopingStream();
            NewStream.Path = string.Empty;
            NewStream.Channel = new FMOD.Channel();
            NewStream.StartVolume = 0f;
            NewStream.Volume = 0f;
            NewStream.FadeStep = 0f;
            return NewStream;
        }

        private static string GetName(Ports Port, int Program, int Key)
        {
            return Port + "/" + Program + "/" + Key;
        }

        private float GetChannelVolume(float Volume)
        {
            return MathHelper.Clamp(Volume, 0f, 1f) * PortVolume / FullPortVolume;
        }

        private void Play(Ports Port, int Program, int Key, float Volume, float Pan)
        {
            string SoundPath = OpeningContent.GetSoundPath(SoundList, Program, Key);
            ListPlayed.Add(SoundPath);
            Stop(Port, Program, Key);
            FMOD.Channel NewChannel;
            if (!Start(SoundPath, FMOD.MODE.CREATESAMPLE, FMOD.MODE.LOOP_OFF, out NewChannel))
            {
                return;
            }

            string Name = GetName(Port, Program, Key);
            DicVolumeByName[Name] = Volume;
            DicChannelByName[Name] = NewChannel;
            NewChannel.setPan(MathHelper.Clamp(Pan, -1f, 1f));
            NewChannel.setVolume(GetChannelVolume(Volume));
            NewChannel.setPaused(false);
        }

        private void Play(LoopingStream Stream, string StreamPath, float StartVolume)
        {
            Stop(Stream);
            ListPlayed.Add(StreamPath);
            Stream.Path = StreamPath;
            Stream.StartVolume = StartVolume;
            Stream.Volume = StartVolume;
            Stream.FadeStep = 0f;
            FMOD.Channel NewChannel;
            if (!Start(StreamPath, FMOD.MODE.CREATESTREAM, FMOD.MODE.LOOP_NORMAL, out NewChannel))
            {
                return;
            }

            Stream.Channel = NewChannel;
            NewChannel.setVolume(1f);
            NewChannel.setPaused(false);
        }

        private static void Stop(LoopingStream Stream)
        {
            if (Stream.Channel.hasHandle())
            {
                Stream.Channel.stop();
            }

            Stream.Channel = new FMOD.Channel();
        }

        private static void SetPaused(LoopingStream Stream, bool IsPaused)
        {
            if (Stream.Channel.hasHandle())
            {
                Stream.Channel.setPaused(IsPaused);
            }
        }

        private void ApplyVolumes()
        {
            ApplyVolume(Music);
            ApplyVolume(Ambience);
            foreach (KeyValuePair<string, FMOD.Channel> ActiveChannel in DicChannelByName)
            {
                ActiveChannel.Value.setVolume(GetChannelVolume(DicVolumeByName[ActiveChannel.Key]));
            }
        }

        private static void ApplyVolume(LoopingStream Stream)
        {
            if (Stream.Channel.hasHandle() && Stream.StartVolume > 0f)
            {
                Stream.Channel.setVolume(MathHelper.Clamp(Stream.Volume / Stream.StartVolume, 0f, 1f));
            }
        }

        /// <summary>
        /// A channel on the file, not yet let go; false without a sound system or when the file is missing.
        /// </summary>
        private bool Start(string SoundPath, FMOD.MODE CreateMode, FMOD.MODE LoopMode, out FMOD.Channel NewChannel)
        {
            NewChannel = new FMOD.Channel();
            FMOD.Sound ActiveSound = GetSound(SoundPath, CreateMode, LoopMode);
            if (!ActiveSound.hasHandle())
            {
                return false;
            }

            return SoundSystem.playSound(ActiveSound, new FMOD.ChannelGroup(), true, out NewChannel) == FMOD.RESULT.OK;
        }

        private FMOD.Sound GetSound(string SoundPath, FMOD.MODE CreateMode, FMOD.MODE LoopMode)
        {
            FMOD.Sound ActiveSound;
            if (DicSoundByPath.TryGetValue(SoundPath, out ActiveSound))
            {
                return ActiveSound;
            }

            ActiveSound = TakePreparedSound(SoundPath);
            bool IsPrepared = ActiveSound.hasHandle();
            if (!IsPrepared && !File.Exists(SoundPath))
            {
                ListMissingSound.Add(SoundPath);
            }
            else if (!IsPrepared && HasSoundSystem && SoundSystem.createSound(SoundPath, FMOD.MODE._2D | CreateMode | LoopMode, out ActiveSound) != FMOD.RESULT.OK)
            {
                ListMissingSound.Add(SoundPath);
                ActiveSound = new FMOD.Sound();
            }

            if (ActiveSound.hasHandle())
            {
                uint LoopStart;
                uint LoopEnd;
                if (DungeonSoundPlayer.GetWaveLoop(DungeonMusicPlayer.ReadWaveHeader(SoundPath), out LoopStart, out LoopEnd))
                {
                    ActiveSound.setMode(FMOD.MODE.LOOP_NORMAL);
                    ActiveSound.setLoopPoints(LoopStart, FMOD.TIMEUNIT.PCM, LoopEnd, FMOD.TIMEUNIT.PCM);
                }
            }

            DicSoundByPath.Add(SoundPath, ActiveSound);
            return ActiveSound;
        }
    }
}
