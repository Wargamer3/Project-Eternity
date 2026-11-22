using System;
using System.IO;

namespace FMOD
{
    public sealed class SoundSystem : IDisposable
    {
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
            if (!GetOperationSucceeded(_system.init(64, INITFLAGS.NORMAL, IntPtr.Zero), "Initialize audio"))
            {
                return;
            }
            AudioFound = GetOperationSucceeded(_system.createChannelGroup("Sound effects", out ChannelGroupSFX), "Create sound effects group");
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
        internal Channel ActiveChannel;
        private readonly SoundSystem SourceSystem;
        private Sound NativeSound;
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
        {
            this.SourceSystem = SourceSystem;
            ActiveChannel = new Channel();
            NativeSound = new Sound();
            OperationResult = RESULT.ERR_UNINITIALIZED;
            if (SoundSystem.AudioFound)
            {
                OperationResult = SourceSystem.System.createSound(SourceSystem.GetSoundPath(SoundPath), MODE.DEFAULT, out NativeSound);
                Ready = SourceSystem.GetOperationSucceeded(OperationResult, "Load sound " + SoundPath);
            }
        }

        public void Play(float Volume = 1f)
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
            SetPaused(false);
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
                OperationResult = NativeSound.release();
                SourceSystem.GetOperationSucceeded(OperationResult, "Release sound");
                Ready = false;
                ActiveChannel.clearHandle();
            }
        }
    }
}
