using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Plays the dungeon's music through FMOD from the looping WAV files the import wrote: the music set DungeonMusic asks for and the sound set's
    /// battle music, each streamed from disk on its own channel, looping between the points of its smpl chunk. The battle music plays from the
    /// floor's start, silent until monsters come near. A town's or a script's ambient sequence has a third channel. The files already hold their default volume.
    /// </summary>
    public class DungeonMusicPlayer
    {
        private const int Track = 0;
        private const int WaveHeaderReadSize = 4096;

        /// <summary>
        /// Music files that were asked for and not found, once each.
        /// </summary>
        public readonly List<string> ListMissingMusic;

        private readonly FMOD.System SoundSystem;
        private readonly Dictionary<string, FMOD.Sound> DicStreamByPath;
        private FMOD.Channel MusicChannel;
        private string MusicPath;
        private FMOD.Channel BattleChannel;
        private string BattlePath;
        private FMOD.Channel AmbientChannel;
        private string AmbientPath;

        public DungeonMusicPlayer(FMOD.System SoundSystem)
        {
            this.SoundSystem = SoundSystem;
            ListMissingMusic = new List<string>();
            DicStreamByPath = new Dictionary<string, FMOD.Sound>();
            MusicChannel = new FMOD.Channel();
            MusicPath = null;
            BattleChannel = new FMOD.Channel();
            BattlePath = null;
            AmbientChannel = new FMOD.Channel();
            AmbientPath = null;
        }

        /// <summary>
        /// Makes what plays match Music: the set's file on the music channel, the battle music of SoundSet and the ambient sequence on
        /// theirs, at their volumes.
        /// </summary>
        public void Play(DungeonMusic Music, int SoundSet)
        {
            string WantedMusicPath = null;
            if (Music.MusicSet != DungeonMusic.NoMusic)
            {
                WantedMusicPath = BrightSkyContent.GetMusicPath(Music.MusicSet, Track);
            }

            if (WantedMusicPath != MusicPath)
            {
                StopChannel(MusicChannel);
                MusicChannel = Start(WantedMusicPath);
                MusicPath = WantedMusicPath;
            }

            string WantedBattlePath = BrightSkyContent.GetAmbientMusicPath(SoundSet, Track);
            if (WantedBattlePath != BattlePath)
            {
                StopChannel(BattleChannel);
                BattleChannel = Start(WantedBattlePath);
                BattlePath = WantedBattlePath;
            }

            string WantedAmbientPath = null;
            if (Music.AmbientSoundSet != DungeonMusic.NoMusic)
            {
                WantedAmbientPath = BrightSkyContent.GetAmbientMusicPath(Music.AmbientSoundSet, Music.AmbientTrack);
            }

            if (WantedAmbientPath != AmbientPath)
            {
                StopChannel(AmbientChannel);
                AmbientChannel = Start(WantedAmbientPath);
                AmbientPath = WantedAmbientPath;
            }

            SetVolume(AmbientChannel, Music.AmbientVolume);
            SetVolume(MusicChannel, Music.MusicVolume);
            SetVolume(BattleChannel, Music.BattleVolume);
        }

        /// <summary>
        /// The battle music starts over (SndAmbientPlay when a floor starts).
        /// </summary>
        public void RestartBattleMusic()
        {
            StopChannel(BattleChannel);
            BattleChannel = new FMOD.Channel();
            BattlePath = null;
        }

        /// <summary>
        /// Stops the music and lets go of the files.
        /// </summary>
        public void Release()
        {
            StopChannel(MusicChannel);
            StopChannel(BattleChannel);
            StopChannel(AmbientChannel);
            MusicChannel = new FMOD.Channel();
            BattleChannel = new FMOD.Channel();
            AmbientChannel = new FMOD.Channel();
            MusicPath = null;
            BattlePath = null;
            AmbientPath = null;

            foreach (FMOD.Sound ActiveStream in DicStreamByPath.Values)
            {
                if (ActiveStream.hasHandle())
                {
                    ActiveStream.release();
                }
            }

            DicStreamByPath.Clear();
        }

        /// <summary>
        /// The file's stream playing from its start, silent, or one without a handle when there is no such file.
        /// </summary>
        private FMOD.Channel Start(string StreamPath)
        {
            if (StreamPath == null)
            {
                return new FMOD.Channel();
            }

            FMOD.Sound ActiveStream = GetStream(StreamPath);
            if (!ActiveStream.hasHandle())
            {
                return new FMOD.Channel();
            }

            FMOD.Channel NewChannel;
            if (SoundSystem.playSound(ActiveStream, new FMOD.ChannelGroup(), true, out NewChannel) != FMOD.RESULT.OK)
            {
                return new FMOD.Channel();
            }

            NewChannel.setVolume(0f);
            NewChannel.setPaused(false);
            return NewChannel;
        }

        private static void SetVolume(FMOD.Channel ActiveChannel, float Volume)
        {
            if (ActiveChannel.hasHandle())
            {
                ActiveChannel.setVolume(Math.Max(0f, Math.Min(1f, Volume)));
            }
        }

        private static void StopChannel(FMOD.Channel ActiveChannel)
        {
            if (ActiveChannel.hasHandle())
            {
                ActiveChannel.stop();
            }
        }

        /// <summary>
        /// The file opened once as a looping stream, or one without a handle when it is not there or FMOD cannot read it.
        /// </summary>
        private FMOD.Sound GetStream(string StreamPath)
        {
            if (DicStreamByPath.ContainsKey(StreamPath))
            {
                return DicStreamByPath[StreamPath];
            }

            FMOD.Sound NewStream;
            if (!File.Exists(StreamPath) || SoundSystem.createSound(StreamPath, FMOD.MODE._2D | FMOD.MODE.CREATESTREAM | FMOD.MODE.LOOP_NORMAL,
                out NewStream) != FMOD.RESULT.OK)
            {
                ListMissingMusic.Add(StreamPath);
                DicStreamByPath.Add(StreamPath, new FMOD.Sound());
                return new FMOD.Sound();
            }

            uint LoopStart;
            uint LoopEnd;
            if (DungeonSoundPlayer.GetWaveLoop(ReadWaveHeader(StreamPath), out LoopStart, out LoopEnd))
            {
                NewStream.setLoopPoints(LoopStart, FMOD.TIMEUNIT.PCM, LoopEnd, FMOD.TIMEUNIT.PCM);
            }

            DicStreamByPath.Add(StreamPath, NewStream);
            return NewStream;
        }

        /// <summary>
        /// The start of the file, which holds its smpl chunk before its samples.
        /// </summary>
        public static byte[] ReadWaveHeader(string StreamPath)
        {
            using (FileStream Stream = File.OpenRead(StreamPath))
            {
                byte[] ArrayHeader = new byte[Math.Min(WaveHeaderReadSize, (int)Stream.Length)];
                int ReadCount = 0;
                while (ReadCount < ArrayHeader.Length)
                {
                    int Read = Stream.Read(ArrayHeader, ReadCount, ArrayHeader.Length - ReadCount);
                    if (Read <= 0)
                    {
                        break;
                    }

                    ReadCount += Read;
                }

                return ArrayHeader;
            }
        }
    }
}
