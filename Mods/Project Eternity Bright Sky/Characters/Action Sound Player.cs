using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Plays Dark Cloud 2's sound requests through FMOD from the WAV files the import wrote, one to each entry of a bank (Sounds/<bank>/se<n>.wav),
    /// already at their pitch and default volume. Each instance (a bank's entry with a voice) keeps its channel, so playing it again starts it over
    /// and stopping or moving it reaches it. A file with a sample loop plays its loop until it is stopped, as a key-on the driver never keys off:
    /// a few of the game's sounds hold for good that way (the death effect's tail). As on the PS2's sound chip, where a core has 24 voices,
    /// a sound that starts while 24 are playing takes the voice of the one playing longest.
    /// FMOD cannot play louder than the file, so a positional sound heard above full volume plays at full volume.
    /// </summary>
    public class ActionSoundPlayer
    {
        /// <summary>
        /// Sound files that were asked for and not found, once each.
        /// </summary>
        public readonly List<string> ListMissingSound;

        /// <summary>
        /// The voices of one SPU2 core.
        /// </summary>
        public const int VoiceLimit = 24;

        private readonly FMOD.System SoundSystem;
        private readonly Dictionary<string, FMOD.Sound> DicSoundByPath;
        private readonly Dictionary<string, FMOD.Channel> DicChannelByInstance;
        private readonly List<string> ListPlayingInstance;
        private const int SideCount = 2;

        public ActionSoundPlayer(FMOD.System SoundSystem)
        {
            this.SoundSystem = SoundSystem;
            ListMissingSound = new List<string>();
            DicSoundByPath = new Dictionary<string, FMOD.Sound>();
            DicChannelByInstance = new Dictionary<string, FMOD.Channel>();
            ListPlayingInstance = new List<string>();
        }

        /// <summary>
        /// Plays, stops and moves what the ticks asked for, in order, then forgets the requests.
        /// </summary>
        public void PlayRequests(ActionSounds Sounds)
        {
            foreach (ActionSoundRequest ActiveRequest in Sounds.ListRequest)
            {
                string Instance = ActiveRequest.InstanceKey;

                switch (ActiveRequest.Kind)
                {
                    case ActionSoundRequest.RequestKinds.Play:
                        Play(Instance, ActiveRequest, Sounds);
                        break;

                    case ActionSoundRequest.RequestKinds.Stop:
                        StopInstance(Instance);
                        break;

                    case ActionSoundRequest.RequestKinds.Place:
                        if (DicChannelByInstance.ContainsKey(Instance))
                        {
                            SetVolumePan(DicChannelByInstance[Instance], ActiveRequest, Sounds);
                        }
                        break;
                }
            }

            Sounds.ClearRequests();
        }

        /// <summary>
        /// Every sound stops (sndStopAllSe, when a floor starts).
        /// </summary>
        public void StopAll()
        {
            foreach (FMOD.Channel ActiveChannel in DicChannelByInstance.Values)
            {
                ActiveChannel.stop();
            }

            DicChannelByInstance.Clear();
            ListPlayingInstance.Clear();
        }

        /// <summary>
        /// Stops every sound and lets go of the files.
        /// </summary>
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
        }

        private void Play(string Instance, ActionSoundRequest ActiveRequest, ActionSounds Sounds)
        {
            FMOD.Sound ActiveSound = GetSound(BrightSky2Content.GetSoundPath(ActiveRequest.Bank, ActiveRequest.SoundNumber));
            if (!ActiveSound.hasHandle())
            {
                return;
            }

            StopInstance(Instance);
            ForgetEndedInstances();
            if (ListPlayingInstance.Count >= VoiceLimit)
            {
                StopInstance(ListPlayingInstance[0]);
            }

            FMOD.Channel NewChannel;
            if (SoundSystem.playSound(ActiveSound, new FMOD.ChannelGroup(), true, out NewChannel) != FMOD.RESULT.OK)
            {
                return;
            }

            SetVolumePan(NewChannel, ActiveRequest, Sounds);
            NewChannel.setPaused(false);
            DicChannelByInstance[Instance] = NewChannel;
            ListPlayingInstance.Add(Instance);
        }

        /// <summary>
        /// The instances whose sound came to its end give their voice back.
        /// </summary>
        private void ForgetEndedInstances()
        {
            for (int P = ListPlayingInstance.Count - 1; P >= 0; --P)
            {
                string Instance = ListPlayingInstance[P];
                bool IsPlaying = false;
                DicChannelByInstance[Instance].isPlaying(out IsPlaying);
                if (!IsPlaying)
                {
                    DicChannelByInstance.Remove(Instance);
                    ListPlayingInstance.RemoveAt(P);
                }
            }
        }

        /// <summary>
        /// CSound::SetStereoMode: in mono both speakers play the two sides together.
        /// </summary>
        public void SetMono(bool IsMono)
        {
            FMOD.ChannelGroup MasterGroup;
            SoundSystem.getMasterChannelGroup(out MasterGroup);
            float[] ArrayLevel = { 1f, 0f, 0f, 1f };
            if (IsMono)
            {
                ArrayLevel = new float[] { 0.5f, 0.5f, 0.5f, 0.5f };
            }

            MasterGroup.setMixMatrix(ArrayLevel, SideCount, SideCount, SideCount);
        }

        private static void SetVolumePan(FMOD.Channel ActiveChannel, ActionSoundRequest ActiveRequest, ActionSounds Sounds)
        {
            float Volume = 1f;
            float Pan = 0f;
            if (ActiveRequest.IsPositional)
            {
                Sounds.GetVolumePan(ActiveRequest.Position, ActiveRequest.Near, ActiveRequest.Far, out Volume, out Pan);
            }

            ActiveChannel.setVolume(MathHelper.Clamp(Volume, 0f, 1f));
            ActiveChannel.setPan(Pan);
        }

        private void StopInstance(string Instance)
        {
            FMOD.Channel ActiveChannel;
            if (!DicChannelByInstance.TryGetValue(Instance, out ActiveChannel))
            {
                return;
            }

            ActiveChannel.stop();
            DicChannelByInstance.Remove(Instance);
            ListPlayingInstance.Remove(Instance);
        }

        /// <summary>
        /// The file loaded once, or one without a handle when it is not there or FMOD cannot read it.
        /// </summary>
        private FMOD.Sound GetSound(string SoundPath)
        {
            FMOD.Sound LoadedSound;
            if (DicSoundByPath.TryGetValue(SoundPath, out LoadedSound))
            {
                return LoadedSound;
            }

            FMOD.Sound NewSound;
            if (!File.Exists(SoundPath) || SoundSystem.createSound(SoundPath, FMOD.MODE._2D | FMOD.MODE.CREATESAMPLE | FMOD.MODE.LOOP_OFF, out NewSound) != FMOD.RESULT.OK)
            {
                ListMissingSound.Add(SoundPath);
                DicSoundByPath.Add(SoundPath, new FMOD.Sound());
                return new FMOD.Sound();
            }

            uint LoopStart;
            uint LoopEnd;
            if (DungeonSoundPlayer.GetWaveLoop(File.ReadAllBytes(SoundPath), out LoopStart, out LoopEnd))
            {
                NewSound.setMode(FMOD.MODE.LOOP_NORMAL);
                NewSound.setLoopPoints(LoopStart, FMOD.TIMEUNIT.PCM, LoopEnd, FMOD.TIMEUNIT.PCM);
            }

            DicSoundByPath.Add(SoundPath, NewSound);
            return NewSound;
        }
    }
}
