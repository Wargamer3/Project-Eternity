using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Plays the dungeon's sound requests through FMOD from the WAV files the import wrote: one per number of the floor's sound set, one per
    /// special sound. The files already play at their pitch and default volume. Each instance (a number with a voice) keeps its channel, so playing
    /// it again starts it over and stopping or moving it reaches it. A file with a sample loop plays its loop until it is stopped.
    /// FMOD cannot play louder than the file, so a positional sound the camera hears above full volume plays at full volume.
    /// </summary>
    public class DungeonSoundPlayer
    {
        private const int VoicesPerSound = 256;
        private const int RiffHeaderSize = 12;
        private const int ChunkHeaderSize = 8;
        private const int SampleChunkLoopStart = 44;
        private const int SampleChunkLoopEnd = 48;

        /// <summary>
        /// Sound files that were asked for and not found, once each.
        /// </summary>
        public readonly List<string> ListMissingSound;

        private readonly FMOD.System SoundSystem;
        private readonly Dictionary<string, FMOD.Sound> DicSoundByPath;
        private readonly Dictionary<int, FMOD.Channel> DicChannelByInstance;

        /// <summary>
        /// The set the other numbers play from (SndSoundLoad): the dungeon's, or its boss floor's.
        /// </summary>
        public int SoundSet;

        /// <summary>
        /// The second player's camera: a sound is heard by the nearer of the two.
        /// </summary>
        public bool HasSecondCamera;
        public Vector3 SecondCameraPosition;
        public Vector3 SecondCameraRight;

        public DungeonSoundPlayer(FMOD.System SoundSystem, int SoundSet)
        {
            this.SoundSystem = SoundSystem;
            this.SoundSet = SoundSet;
            HasSecondCamera = false;
            SecondCameraPosition = Vector3.Zero;
            SecondCameraRight = Vector3.UnitX;
            ListMissingSound = new List<string>();
            DicSoundByPath = new Dictionary<string, FMOD.Sound>();
            DicChannelByInstance = new Dictionary<int, FMOD.Channel>();
        }

        /// <summary>
        /// Plays, stops and moves what the tick asked for, in order, as heard from the camera, then forgets the requests.
        /// </summary>
        public void PlayRequests(DungeonSounds Sounds, Vector3 CameraPosition, Vector3 CameraRight)
        {
            foreach (DungeonSoundRequest ActiveRequest in Sounds.ListRequest)
            {
                int Instance = ActiveRequest.SoundNumber * VoicesPerSound + ActiveRequest.Voice;

                switch (ActiveRequest.Kind)
                {
                    case DungeonSoundRequest.RequestKinds.Play:
                        Play(GetSoundPath(ActiveRequest.SoundNumber, ActiveRequest.VoiceSet), Instance, ActiveRequest, CameraPosition, CameraRight, false);
                        break;

                    case DungeonSoundRequest.RequestKinds.PlaySilent:
                        Play(GetSoundPath(ActiveRequest.SoundNumber, ActiveRequest.VoiceSet), Instance, ActiveRequest, CameraPosition, CameraRight, true);
                        break;

                    case DungeonSoundRequest.RequestKinds.PlaySpecial:
                        Play(BrightSkyContent.GetSpecialSoundPath(ActiveRequest.SoundNumber), -1 - Instance, ActiveRequest, CameraPosition, CameraRight, false);
                        break;

                    case DungeonSoundRequest.RequestKinds.Stop:
                        StopInstance(Instance);
                        break;

                    case DungeonSoundRequest.RequestKinds.StopSpecial:
                        StopInstance(-1 - Instance);
                        break;

                    case DungeonSoundRequest.RequestKinds.PlaceSpecial:
                        if (DicChannelByInstance.ContainsKey(-1 - Instance))
                        {
                            SetVolumePan(DicChannelByInstance[-1 - Instance], ActiveRequest, CameraPosition, CameraRight);
                        }
                        break;

                    case DungeonSoundRequest.RequestKinds.Place:
                        if (DicChannelByInstance.ContainsKey(Instance))
                        {
                            SetVolumePan(DicChannelByInstance[Instance], ActiveRequest, CameraPosition, CameraRight);
                        }
                        break;

                    case DungeonSoundRequest.RequestKinds.Mix:
                        MixInstance(Instance, ActiveRequest, CameraPosition, CameraRight);
                        break;

                    case DungeonSoundRequest.RequestKinds.Silence:
                        if (DicChannelByInstance.ContainsKey(Instance))
                        {
                            DicChannelByInstance[Instance].setVolume(0f);
                        }
                        break;
                }
            }

            Sounds.ClearRequests();
        }

        /// <summary>
        /// 400 to 499 play from the voice set of the character that spoke (SndVoiceLoad(cur_chara)).
        /// </summary>
        private string GetSoundPath(int SoundNumber, int VoiceSet)
        {
            if (BrightSkyContent.IsVoiceSound(SoundNumber))
            {
                return BrightSkyContent.GetVoicePath(VoiceSet, SoundNumber);
            }

            return BrightSkyContent.GetSoundPath(SoundSet, SoundNumber);
        }

        /// <summary>
        /// Every sound stops (SndStopAllSe, when a floor starts).
        /// </summary>
        public void StopAll()
        {
            foreach (FMOD.Channel ActiveChannel in DicChannelByInstance.Values)
            {
                ActiveChannel.stop();
            }

            DicChannelByInstance.Clear();
        }

        /// <summary>
        /// Stops every sound and lets go of the files.
        /// </summary>
        public void Release()
        {
            foreach (FMOD.Channel ActiveChannel in DicChannelByInstance.Values)
            {
                ActiveChannel.stop();
            }

            foreach (FMOD.Sound ActiveSound in DicSoundByPath.Values)
            {
                if (ActiveSound.hasHandle())
                {
                    ActiveSound.release();
                }
            }

            DicChannelByInstance.Clear();
            DicSoundByPath.Clear();
        }

        private void Play(string SoundPath, int Instance, DungeonSoundRequest ActiveRequest, Vector3 CameraPosition, Vector3 CameraRight, bool IsSilent)
        {
            FMOD.Sound ActiveSound = GetSound(SoundPath);
            if (!ActiveSound.hasHandle())
            {
                return;
            }

            StopInstance(Instance);

            FMOD.Channel NewChannel;
            if (SoundSystem.playSound(ActiveSound, new FMOD.ChannelGroup(), true, out NewChannel) != FMOD.RESULT.OK)
            {
                return;
            }

            SetVolumePan(NewChannel, ActiveRequest, CameraPosition, CameraRight);
            if (IsSilent)
            {
                NewChannel.setVolume(0f);
            }

            NewChannel.setPaused(false);
            DicChannelByInstance[Instance] = NewChannel;
        }

        private void SetVolumePan(FMOD.Channel ActiveChannel, DungeonSoundRequest ActiveRequest, Vector3 CameraPosition, Vector3 CameraRight)
        {
            float Volume = 1f;
            float Pan = 0f;
            if (ActiveRequest.IsPositional && HasSecondCamera
                && Vector3.Distance(ActiveRequest.Position, SecondCameraPosition) < Vector3.Distance(ActiveRequest.Position, CameraPosition))
            {
                DungeonSounds.GetVolumePan(ActiveRequest.Position, SecondCameraPosition, SecondCameraRight, ActiveRequest.Near, ActiveRequest.Far, out Volume, out Pan);
            }
            else if (ActiveRequest.IsPositional)
            {
                DungeonSounds.GetVolumePan(ActiveRequest.Position, CameraPosition, CameraRight, ActiveRequest.Near, ActiveRequest.Far, out Volume, out Pan);
            }

            ActiveChannel.setVolume(MathHelper.Clamp(Volume, 0f, 1f));
            ActiveChannel.setPan(Pan);
        }

        /// <summary>
        /// SndSePlay(number, 0, 0) unless the instance plays, then SndSetSeVolf and SndSetSePanf with the request's volume and pan.
        /// </summary>
        private void MixInstance(int Instance, DungeonSoundRequest ActiveRequest, Vector3 CameraPosition, Vector3 CameraRight)
        {
            bool IsPlaying = false;
            if (DicChannelByInstance.ContainsKey(Instance))
            {
                DicChannelByInstance[Instance].isPlaying(out IsPlaying);
            }

            if (!IsPlaying)
            {
                Play(GetSoundPath(ActiveRequest.SoundNumber, ActiveRequest.VoiceSet), Instance, ActiveRequest, CameraPosition, CameraRight, true);
            }

            if (!DicChannelByInstance.ContainsKey(Instance))
            {
                return;
            }

            DicChannelByInstance[Instance].setVolume(MathHelper.Clamp(ActiveRequest.Volume, 0f, 1f));
            DicChannelByInstance[Instance].setPan(MathHelper.Clamp(ActiveRequest.Pan, -1f, 1f));
        }

        private void StopInstance(int Instance)
        {
            if (!DicChannelByInstance.ContainsKey(Instance))
            {
                return;
            }

            DicChannelByInstance[Instance].stop();
            DicChannelByInstance.Remove(Instance);
        }

        /// <summary>
        /// The file loaded once, or one without a handle when it is not there or FMOD cannot read it.
        /// </summary>
        private FMOD.Sound GetSound(string SoundPath)
        {
            if (DicSoundByPath.ContainsKey(SoundPath))
            {
                return DicSoundByPath[SoundPath];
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
            if (GetWaveLoop(File.ReadAllBytes(SoundPath), out LoopStart, out LoopEnd))
            {
                NewSound.setMode(FMOD.MODE.LOOP_NORMAL);
                NewSound.setLoopPoints(LoopStart, FMOD.TIMEUNIT.PCM, LoopEnd, FMOD.TIMEUNIT.PCM);
            }

            DicSoundByPath.Add(SoundPath, NewSound);
            return NewSound;
        }

        /// <summary>
        /// The first loop of a WAV file's smpl chunk, in samples. False when the file has none.
        /// </summary>
        public static bool GetWaveLoop(byte[] ArrayWave, out uint LoopStart, out uint LoopEnd)
        {
            LoopStart = 0;
            LoopEnd = 0;
            int ChunkStart = RiffHeaderSize;

            while (ChunkStart + ChunkHeaderSize <= ArrayWave.Length)
            {
                string ChunkName = Encoding.ASCII.GetString(ArrayWave, ChunkStart, 4);
                int ChunkSize = BitConverter.ToInt32(ArrayWave, ChunkStart + 4);
                if (ChunkName == "smpl" && ChunkSize >= SampleChunkLoopEnd + 4 && ChunkStart + ChunkHeaderSize + ChunkSize <= ArrayWave.Length)
                {
                    LoopStart = BitConverter.ToUInt32(ArrayWave, ChunkStart + ChunkHeaderSize + SampleChunkLoopStart);
                    LoopEnd = BitConverter.ToUInt32(ArrayWave, ChunkStart + ChunkHeaderSize + SampleChunkLoopEnd);
                    return true;
                }

                if (ChunkSize < 0)
                {
                    return false;
                }

                ChunkStart += ChunkHeaderSize + ChunkSize + (ChunkSize & 1);
            }

            return false;
        }
    }
}
