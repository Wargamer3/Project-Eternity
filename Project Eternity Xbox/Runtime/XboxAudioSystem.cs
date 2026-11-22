using System;
using Windows.ApplicationModel;

namespace ProjectEternity.Xbox
{
    public sealed class XboxAudioSystem : IDisposable
    {
        public FMOD.SoundSystem SharedSystem;
        public string Status;
        private bool Ready;
        private bool MixerSuspended;

        public XboxAudioSystem()
        {
            Status = "Starting FMOD";
        }

        public void Initialize()
        {
            try
            {
                SharedSystem = new FMOD.SoundSystem(Package.Current.InstalledLocation.Path);
                Ready = FMOD.SoundSystem.AudioFound;
                if (Ready)
                {
                    Status = "FMOD 2.03.15 ready";
                }
                else
                {
                    Status = SharedSystem.LastError;
                }
            }
            catch (Exception AudioError)
            {
                Status = AudioError.Message;
                System.Diagnostics.Debug.WriteLine(AudioError.ToString());
            }
        }

        private bool GetOperationSucceeded(FMOD.RESULT Result, string Operation)
        {
            if (Result == FMOD.RESULT.OK)
            {
                return true;
            }
            Status = Operation + ": " + FMOD.Error.String(Result);
            return false;
        }

        public void Update()
        {
            if (Ready && !MixerSuspended)
            {
                GetOperationSucceeded(SharedSystem.System.update(), "Update audio");
            }
        }

        public void Suspend()
        {
            if (Ready && !MixerSuspended)
            {
                MixerSuspended = GetOperationSucceeded(SharedSystem.System.mixerSuspend(), "Suspend audio");
            }
        }

        public void Resume()
        {
            if (Ready && MixerSuspended && GetOperationSucceeded(SharedSystem.System.mixerResume(), "Resume audio"))
            {
                MixerSuspended = false;
            }
        }

        public void Dispose()
        {
            if (SharedSystem != null)
            {
                Resume();
                SharedSystem.Dispose();
                SharedSystem = null;
            }
            Ready = false;
        }
    }
}
