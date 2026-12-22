using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Plays the tracks of ActionMusic through FMOD, each streamed from the WAV file the import wrote for its bank's entry on its own channel,
    /// looping between the points of the file's smpl chunk.
    /// </summary>
    public class ActionMusicPlayer
    {
        private class PlayedTrack
        {
            public ActionMusicTrack Track;
            public int StartCount;
            public FMOD.Channel Channel;
        }

        /// <summary>
        /// Music files that were asked for and not found, once each.
        /// </summary>
        public readonly List<string> ListMissingMusic;

        private readonly FMOD.System SoundSystem;
        private readonly Dictionary<string, FMOD.Sound> DicStreamByPath;
        private readonly List<PlayedTrack> ListPlayedTrack;

        public ActionMusicPlayer(FMOD.System SoundSystem, ActionMusic Music)
        {
            this.SoundSystem = SoundSystem;
            ListMissingMusic = new List<string>();
            DicStreamByPath = new Dictionary<string, FMOD.Sound>();
            ListPlayedTrack = new List<PlayedTrack>();
            foreach (ActionMusicTrack ActiveTrack in Music.ListTrack)
            {
                PlayedTrack NewTrack = new PlayedTrack();
                NewTrack.Track = ActiveTrack;
                NewTrack.StartCount = 0;
                NewTrack.Channel = new FMOD.Channel();
                ListPlayedTrack.Add(NewTrack);
            }
        }

        /// <summary>
        /// Makes what plays match the tracks.
        /// </summary>
        public void Play()
        {
            foreach (PlayedTrack ActivePlayed in ListPlayedTrack)
            {
                ActionMusicTrack ActiveTrack = ActivePlayed.Track;
                if (!ActiveTrack.IsPlaying || ActivePlayed.StartCount != ActiveTrack.StartCount)
                {
                    StopChannel(ActivePlayed.Channel);
                    ActivePlayed.Channel = new FMOD.Channel();
                }

                if (ActiveTrack.IsPlaying && ActivePlayed.StartCount != ActiveTrack.StartCount)
                {
                    ActivePlayed.StartCount = ActiveTrack.StartCount;
                    ActivePlayed.Channel = Start(BrightSky2Content.GetSoundPath(ActiveTrack.Bank, ActiveTrack.SoundNumber), ActiveTrack.IsLooping);
                }

                if (ActivePlayed.Channel.hasHandle())
                {
                    ActivePlayed.Channel.setVolume(Math.Max(0f, Math.Min(1f, ActiveTrack.Volume)));
                    ActivePlayed.Channel.setPan(ActiveTrack.Pan);
                    ActivePlayed.Channel.setPaused(ActiveTrack.IsPaused);
                }
            }
        }

        /// <summary>
        /// Stops the tracks and lets go of the files.
        /// </summary>
        public void Release()
        {
            foreach (PlayedTrack ActivePlayed in ListPlayedTrack)
            {
                StopChannel(ActivePlayed.Channel);
                ActivePlayed.Channel = new FMOD.Channel();
            }

            foreach (FMOD.Sound ActiveStream in DicStreamByPath.Values)
            {
                if (ActiveStream.hasHandle())
                {
                    ActiveStream.release();
                }
            }

            DicStreamByPath.Clear();
        }

        private FMOD.Channel Start(string StreamPath, bool IsLooping)
        {
            FMOD.Sound ActiveStream = GetStream(StreamPath, IsLooping);
            FMOD.Channel NewChannel;
            if (!ActiveStream.hasHandle() || SoundSystem.playSound(ActiveStream, new FMOD.ChannelGroup(), true, out NewChannel) != FMOD.RESULT.OK)
            {
                return new FMOD.Channel();
            }

            return NewChannel;
        }

        private static void StopChannel(FMOD.Channel ActiveChannel)
        {
            if (ActiveChannel.hasHandle())
            {
                ActiveChannel.stop();
            }
        }

        /// <summary>
        /// The file opened once as a stream, or one without a handle when it is not there or FMOD cannot read it.
        /// </summary>
        private FMOD.Sound GetStream(string StreamPath, bool IsLooping)
        {
            FMOD.Sound OpenedStream;
            if (DicStreamByPath.TryGetValue(StreamPath, out OpenedStream))
            {
                return OpenedStream;
            }

            FMOD.MODE LoopMode = FMOD.MODE.LOOP_OFF;
            if (IsLooping)
            {
                LoopMode = FMOD.MODE.LOOP_NORMAL;
            }

            FMOD.Sound NewStream;
            if (!File.Exists(StreamPath) || SoundSystem.createSound(StreamPath, FMOD.MODE._2D | FMOD.MODE.CREATESTREAM | LoopMode, out NewStream) != FMOD.RESULT.OK)
            {
                ListMissingMusic.Add(StreamPath);
                NewStream = new FMOD.Sound();
            }
            else
            {
                uint LoopStart;
                uint LoopEnd;
                if (IsLooping && DungeonSoundPlayer.GetWaveLoop(DungeonMusicPlayer.ReadWaveHeader(StreamPath), out LoopStart, out LoopEnd))
                {
                    NewStream.setLoopPoints(LoopStart, FMOD.TIMEUNIT.PCM, LoopEnd, FMOD.TIMEUNIT.PCM);
                }
            }

            DicStreamByPath.Add(StreamPath, NewStream);
            return NewStream;
        }
    }
}
