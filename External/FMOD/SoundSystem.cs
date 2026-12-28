using System;
using System.IO;
using System.Runtime.InteropServices;

namespace FMOD
{
    public sealed class SoundSystem : IDisposable
    {
        // What the walls around the listener give back.
        public enum EchoRooms { None, Hall, Cave, Vault }

        private readonly FMOD.System _system;
        private readonly string SoundRoot;
        private bool Closed;
        private string ErrorText;
        public Channel ChannelBGM;
        public Channel ChannelBackgroundSFX;
        public ChannelGroup ChannelGroupSFX;
        public FMODSound sndActiveBGM;
        public string sndActiveBGMName;
        public static bool AudioFound;

        public FMOD.System System
        {
            get
            {
                return _system;
            }
        }

        public string LastError
        {
            get
            {
                return ErrorText;
            }
        }

        public SoundSystem()
            : this(AppContext.BaseDirectory)
        {
        }

        public SoundSystem(string SoundRoot)
        {
            this.SoundRoot = SoundRoot;
            ErrorText = string.Empty;
            sndActiveBGMName = string.Empty;
            ChannelBGM = new Channel();
            ChannelBackgroundSFX = new Channel();
            ChannelGroupSFX = new ChannelGroup();
            AudioFound = false;
            if (!GetOperationSucceeded(Factory.System_Create(out _system), "Create audio system"))
            {
                return;
            }
            uint RuntimeVersion;
            if (!GetOperationSucceeded(_system.getVersion(out RuntimeVersion), "Read audio version"))
            {
                return;
            }
            if (RuntimeVersion != VERSION.number)
            {
                ErrorText = "The FMOD native library must match the 2.03.15 bindings.";
                return;
            }
            if (!GetOperationSucceeded(_system.init(256, INITFLAGS.CHANNEL_LOWPASS, IntPtr.Zero), "Initialize audio"))
            {
                return;
            }
            AudioFound = GetOperationSucceeded(_system.createChannelGroup("Sound effects", out ChannelGroupSFX), "Create sound effects group");
        }

        // The echo of the place, for the sounds that ask for it (FMODSound.SetEcho).
        public void SetRoom(EchoRooms Room)
        {
            if (AudioFound)
            {
                REVERB_PROPERTIES Echo = GetEcho(Room);
                GetOperationSucceeded(_system.setReverbProperties(0, ref Echo), "Set echo");
            }
        }

        private static REVERB_PROPERTIES GetEcho(EchoRooms Room)
        {
            switch (Room)
            {
                case EchoRooms.Hall:
                    return PRESET.STONEROOM();

                case EchoRooms.Cave:
                    return PRESET.CAVE();

                case EchoRooms.Vault:
                    return PRESET.CONCERTHALL();

                default:
                    return PRESET.OFF();
            }
        }

        internal bool GetOperationSucceeded(RESULT Result, string Operation)
        {
            if (Result == RESULT.OK)
            {
                return true;
            }
            ErrorText = Operation + ": " + Result.ToString() + " | " + Error.String(Result);
            global::System.Diagnostics.Debug.WriteLine(ErrorText);
            return false;
        }

        internal string GetSoundPath(string SoundPath)
        {
            if (Path.IsPathRooted(SoundPath))
            {
                return SoundPath;
            }
            return Path.Combine(SoundRoot, SoundPath);
        }

        public void ChangeBGMVolume(float Volume)
        {
            if (AudioFound && ChannelBGM.hasHandle())
            {
                GetOperationSucceeded(ChannelBGM.setVolume(Volume), "Set music volume");
            }
        }

        public uint GetPosition(FMODSound ActiveSound)
        {
            uint Position = 0;
            if (AudioFound && ActiveSound != null && ActiveSound.ActiveChannel.hasHandle())
            {
                GetOperationSucceeded(ActiveSound.ActiveChannel.getPosition(out Position, TIMEUNIT.MS), "Read sound position");
            }
            return Position;
        }

        public static void ReleaseSound(FMODSound ActiveSound)
        {
            if (ActiveSound != null)
            {
                ActiveSound.Release();
            }
        }

        public void Dispose()
        {
            if (!Closed && _system.hasHandle())
            {
                GetOperationSucceeded(_system.release(), "Release audio system");
                AudioFound = false;
                Closed = true;
            }
        }
    }

    public sealed class FMODSound
    {
        public enum LoadingModes
        {
            Memory,
            // The file is read while it plays instead of being decoded first: long music opens without a pause.
            Stream,
            // The file is read and decoded on FMOD's own thread. The sound can play once IsLoading returns false.
            Background,
            // A stream that FMOD's own thread opens, and rewinds each time it plays again. It can play once IsLoading returns false.
            BackgroundStream,
        }

        internal Channel ActiveChannel;
        private readonly SoundSystem SourceSystem;
        private Sound NativeSound;
        // A sound played from another one's loaded data shares it, and leaves its release to that one.
        private readonly bool IsSoundOwner;
        private bool Ready;
        private RESULT OperationResult;

        public bool IsReady
        {
            get
            {
                return Ready;
            }
        }

        public RESULT LastResult
        {
            get
            {
                return OperationResult;
            }
        }

        public FMODSound(SoundSystem SourceSystem, string SoundPath)
            : this(SourceSystem, SoundPath, LoadingModes.Memory)
        {
        }

        public FMODSound(SoundSystem SourceSystem, string SoundPath, LoadingModes LoadingMode)
        {
            this.SourceSystem = SourceSystem;
            ActiveChannel = new Channel();
            NativeSound = new Sound();
            IsSoundOwner = true;
            OperationResult = RESULT.ERR_UNINITIALIZED;
            MODE CreationMode = MODE.DEFAULT;
            if (LoadingMode == LoadingModes.Stream)
            {
                CreationMode = MODE.CREATESTREAM;
            }
            else if (LoadingMode == LoadingModes.Background)
            {
                CreationMode = MODE.NONBLOCKING;
            }
            else if (LoadingMode == LoadingModes.BackgroundStream)
            {
                CreationMode = MODE.CREATESTREAM | MODE.NONBLOCKING;
            }

            if (SoundSystem.AudioFound)
            {
                OperationResult = SourceSystem.System.createSound(SourceSystem.GetSoundPath(SoundPath), CreationMode, out NativeSound);
                Ready = SourceSystem.GetOperationSucceeded(OperationResult, "Load sound " + SoundPath);
            }
        }

        /// <summary>
        /// Plays SourceSound's loaded data on a channel of its own, without reading the file again. SourceSound keeps the data and releases it.
        /// </summary>
        public FMODSound(FMODSound SourceSound)
        {
            SourceSystem = SourceSound.SourceSystem;
            ActiveChannel = new Channel();
            NativeSound = SourceSound.NativeSound;
            IsSoundOwner = false;
            Ready = SourceSound.Ready;
            OperationResult = SourceSound.OperationResult;
        }

        public bool IsLoading()
        {
            if (!Ready)
            {
                return false;
            }

            OPENSTATE OpenState;
            uint PercentBuffered;
            bool IsStarving;
            bool IsDiskBusy;
            NativeSound.getOpenState(out OpenState, out PercentBuffered, out IsStarving, out IsDiskBusy);
            return OpenState == OPENSTATE.LOADING;
        }

        public void Play(float Volume = 1f)
        {
            Play(Volume, 0f, 1f);
        }

        // Pan: from -1, all on the left, to 1, all on the right. Pitch: 1 for the sound as it is, 2 for an octave higher and twice as fast.
        public void Play(float Volume, float Pan, float Pitch)
        {
            if (!Ready)
            {
                return;
            }
            OperationResult = SourceSystem.System.playSound(NativeSound, SourceSystem.ChannelGroupSFX, true, out ActiveChannel);
            if (!SourceSystem.GetOperationSucceeded(OperationResult, "Play sound"))
            {
                return;
            }
            SetVolume(Volume);
            SetPan(Pan);
            SetPitch(Pitch);
            // FMOD gives every sound the echo of the place unless it is told otherwise.
            SetEcho(0f);
            SetPaused(false);
        }

        public void SetPan(float Pan)
        {
            if (ActiveChannel.hasHandle())
            {
                OperationResult = ActiveChannel.setPan(Pan);
                SourceSystem.GetOperationSucceeded(OperationResult, "Set sound pan");
            }
        }

        // Share: from 0 for a sound in the open to 1 for one that is behind a thick wall. Its high notes go first.
        public void SetMuffling(float Share)
        {
            if (ActiveChannel.hasHandle())
            {
                OperationResult = ActiveChannel.setLowPassGain(1f - Share);
                SourceSystem.GetOperationSucceeded(OperationResult, "Muffle sound");
            }
        }

        // Share: how much of it the walls of the place give back (SoundSystem.SetRoom), 0 for a sound that isn't in the place, as music.
        public void SetEcho(float Share)
        {
            if (ActiveChannel.hasHandle())
            {
                OperationResult = ActiveChannel.setReverbProperties(0, Share);
                SourceSystem.GetOperationSucceeded(OperationResult, "Set sound echo");
            }
        }

        public void SetPitch(float Pitch)
        {
            if (ActiveChannel.hasHandle())
            {
                OperationResult = ActiveChannel.setPitch(Pitch);
                SourceSystem.GetOperationSucceeded(OperationResult, "Set sound pitch");
            }
        }

        public void PlayAsBGM()
        {
            if (!Ready)
            {
                return;
            }
            if (SourceSystem.ChannelBGM.hasHandle())
            {
                SourceSystem.ChannelBGM.stop();
            }
            ChannelGroup MasterGroup;
            OperationResult = SourceSystem.System.getMasterChannelGroup(out MasterGroup);
            if (!SourceSystem.GetOperationSucceeded(OperationResult, "Get music output"))
            {
                return;
            }
            OperationResult = SourceSystem.System.playSound(NativeSound, MasterGroup, false, out SourceSystem.ChannelBGM);
            SourceSystem.GetOperationSucceeded(OperationResult, "Play music");
            ActiveChannel = SourceSystem.ChannelBGM;
            SetEcho(0f);
            SourceSystem.sndActiveBGM = this;
        }

        public void PlayAsBackgroundSFX()
        {
            if (!Ready)
            {
                return;
            }
            if (SourceSystem.ChannelBackgroundSFX.hasHandle())
            {
                SourceSystem.ChannelBackgroundSFX.stop();
            }
            OperationResult = SourceSystem.System.playSound(NativeSound, SourceSystem.ChannelGroupSFX, false, out SourceSystem.ChannelBackgroundSFX);
            SourceSystem.GetOperationSucceeded(OperationResult, "Play background sound");
            ActiveChannel = SourceSystem.ChannelBackgroundSFX;
            SetEcho(0f);
        }

        public void SetVolume(float Volume)
        {
            if (ActiveChannel.hasHandle())
            {
                OperationResult = ActiveChannel.setVolume(Volume);
                SourceSystem.GetOperationSucceeded(OperationResult, "Set sound volume");
            }
        }

        public void SetLoop(bool Loop)
        {
            if (!Ready)
            {
                return;
            }
            MODE PlaybackMode = MODE.LOOP_OFF;
            if (Loop)
            {
                PlaybackMode = MODE.LOOP_NORMAL;
            }
            OperationResult = NativeSound.setMode(PlaybackMode);
            SourceSystem.GetOperationSucceeded(OperationResult, "Set sound loop");
            if (ActiveChannel.hasHandle())
            {
                OperationResult = ActiveChannel.setMode(PlaybackMode);
                SourceSystem.GetOperationSucceeded(OperationResult, "Set active sound loop");
            }
        }

        public void SetPosition(uint Position)
        {
            if (ActiveChannel.hasHandle())
            {
                OperationResult = ActiveChannel.setPosition(Position, TIMEUNIT.MS);
                SourceSystem.GetOperationSucceeded(OperationResult, "Seek sound");
            }
        }

        public uint GetLengthInMilliseconds()
        {
            uint Length = 0;
            if (Ready)
            {
                OperationResult = NativeSound.getLength(out Length, TIMEUNIT.MS);
                SourceSystem.GetOperationSucceeded(OperationResult, "Read sound length");
            }

            return Length;
        }

        /// <summary>
        /// How loud a sound loaded in memory is during each frame, from 0 to 1. Empty for a sound whose samples can't be read.
        /// </summary>
        public float[] GetLoudness(int FramesPerSecond)
        {
            if (!Ready)
            {
                return new float[0];
            }

            SOUND_TYPE FileType;
            SOUND_FORMAT SampleFormat;
            int ChannelCount;
            int SampleBits;
            float SampleRate;
            int Priority;
            uint ByteCount;
            NativeSound.getFormat(out FileType, out SampleFormat, out ChannelCount, out SampleBits);
            NativeSound.getDefaults(out SampleRate, out Priority);
            NativeSound.getLength(out ByteCount, TIMEUNIT.PCMBYTES);
            if (SampleFormat != SOUND_FORMAT.PCM16)
            {
                return new float[0];
            }

            IntPtr Samples;
            IntPtr WrappedSamples;
            uint SampleByteCount;
            uint WrappedByteCount;
            OperationResult = NativeSound.@lock(0, ByteCount, out Samples, out WrappedSamples, out SampleByteCount, out WrappedByteCount);
            if (!SourceSystem.GetOperationSucceeded(OperationResult, "Read sound samples"))
            {
                return new float[0];
            }

            short[] ArraySample = new short[SampleByteCount / sizeof(short)];
            Marshal.Copy(Samples, ArraySample, 0, ArraySample.Length);
            NativeSound.unlock(Samples, WrappedSamples, SampleByteCount, WrappedByteCount);
            double FrameSampleCount = SampleRate * ChannelCount / FramesPerSecond;
            float[] ArrayLoudness = new float[Convert.ToInt32(Math.Ceiling(ArraySample.Length / FrameSampleCount))];
            for (int F = 0; F < ArrayLoudness.Length; F++)
            {
                int FirstSample = Convert.ToInt32(Math.Floor(F * FrameSampleCount));
                int LastSample = Math.Min(ArraySample.Length, Convert.ToInt32(Math.Floor((F + 1) * FrameSampleCount)));
                double Energy = 0;
                for (int S = FirstSample; S < LastSample; S++)
                {
                    double Sample = ArraySample[S] / 32768d;
                    Energy += Sample * Sample;
                }

                ArrayLoudness[F] = Convert.ToSingle(Math.Sqrt(Energy / Math.Max(1, LastSample - FirstSample)));
            }

            return ArrayLoudness;
        }

        // Without loop points in the file, the loop covers the whole sound.
        public uint GetLoopStartInMilliseconds()
        {
            uint LoopStart = 0;
            uint LoopEnd = 0;
            if (Ready)
            {
                OperationResult = NativeSound.getLoopPoints(out LoopStart, TIMEUNIT.MS, out LoopEnd, TIMEUNIT.MS);
                SourceSystem.GetOperationSucceeded(OperationResult, "Read sound loop points");
            }

            return LoopStart;
        }

        public uint GetLoopEndInMilliseconds()
        {
            uint LoopStart = 0;
            uint LoopEnd = 0;
            if (Ready)
            {
                OperationResult = NativeSound.getLoopPoints(out LoopStart, TIMEUNIT.MS, out LoopEnd, TIMEUNIT.MS);
                SourceSystem.GetOperationSucceeded(OperationResult, "Read sound loop points");
            }

            return LoopEnd;
        }

        public void Stop()
        {
            if (ActiveChannel.hasHandle())
            {
                OperationResult = ActiveChannel.stop();
                SourceSystem.GetOperationSucceeded(OperationResult, "Stop sound");
                ActiveChannel.clearHandle();
            }
        }

        public void SetPaused(bool Paused)
        {
            if (ActiveChannel.hasHandle())
            {
                OperationResult = ActiveChannel.setPaused(Paused);
                SourceSystem.GetOperationSucceeded(OperationResult, "Pause sound");
            }
        }

        public bool IsPlaying()
        {
            bool Playing = false;
            if (ActiveChannel.hasHandle())
            {
                OperationResult = ActiveChannel.isPlaying(out Playing);
            }
            return Playing;
        }

        internal void Release()
        {
            if (Ready)
            {
                if (IsSoundOwner)
                {
                    OperationResult = NativeSound.release();
                    SourceSystem.GetOperationSucceeded(OperationResult, "Release sound");
                }

                Ready = false;
                ActiveChannel.clearHandle();
            }
        }
    }
}
