using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using FMOD;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// How long the sounds of a scene last. Their files are opened in the background once the scene is shown, without the sound device.
    /// </summary>
    public sealed class SceneSoundLengths : IDisposable
    {
        private const int ReadingDelay = 30;
        private const double MillisecondsPerSecond = 1000;
        private readonly Dictionary<string, int> DicLengthByPath;
        // The files asked for since the last ones were opened.
        private readonly List<string> ListNextPath;
        private readonly Dictionary<string, Sound> DicOpenSoundByPath;
        private readonly System.Windows.Forms.Timer ReadingTimer;
        private FMOD.System ReadingSystem;

        public event EventHandler LengthsRead;

        public SceneSoundLengths()
        {
            DicLengthByPath = new Dictionary<string, int>();
            ListNextPath = new List<string>();
            DicOpenSoundByPath = new Dictionary<string, Sound>();
            ReadingTimer = new System.Windows.Forms.Timer();
            ReadingTimer.Interval = ReadingDelay;
            ReadingTimer.Tick += ReadFiles;
        }

        /// <summary>
        /// The frames a sound file lasts; 0 until it is read, and for a missing one.
        /// </summary>
        public int GetLength(string SoundPath)
        {
            int Length;
            if (!DicLengthByPath.TryGetValue(SoundPath, out Length))
            {
                DicLengthByPath.Add(SoundPath, 0);
                ListNextPath.Add(SoundPath);
                ReadingTimer.Start();
            }

            return Length;
        }

        private void ReadFiles(object sender, EventArgs e)
        {
            if (DicOpenSoundByPath.Count == 0)
            {
                OpenFiles();
                return;
            }

            foreach (Sound OpenSound in DicOpenSoundByPath.Values)
            {
                OPENSTATE OpenState;
                uint PercentBuffered;
                bool IsStarving;
                bool IsDiskBusy;
                OpenSound.getOpenState(out OpenState, out PercentBuffered, out IsStarving, out IsDiskBusy);
                if (OpenState == OPENSTATE.LOADING)
                {
                    return;
                }
            }

            KeepLengths();
        }

        private void OpenFiles()
        {
            Factory.System_Create(out ReadingSystem);
            ReadingSystem.setOutput(OUTPUTTYPE.NOSOUND);
            ReadingSystem.init(1, INITFLAGS.NORMAL, IntPtr.Zero);
            foreach (string SoundPath in ListNextPath)
            {
                Sound OpenSound;
                string SoundFile = Path.GetFullPath(ContentPaths.GetReadPath(Path.Combine("Content", SoundPath)));
                ReadingSystem.createSound(SoundFile, MODE.OPENONLY | MODE.NONBLOCKING, out OpenSound);
                DicOpenSoundByPath.Add(SoundPath, OpenSound);
            }

            ListNextPath.Clear();
        }

        private void KeepLengths()
        {
            foreach (KeyValuePair<string, Sound> OpenSound in DicOpenSoundByPath)
            {
                uint Milliseconds;
                OpenSound.Value.getLength(out Milliseconds, TIMEUNIT.MS);
                DicLengthByPath[OpenSound.Key] = Convert.ToInt32(Math.Ceiling(Milliseconds * Timeline.FramesPerSeconds / MillisecondsPerSecond));
                OpenSound.Value.release();
            }

            DicOpenSoundByPath.Clear();
            ReadingSystem.release();
            if (ListNextPath.Count == 0)
            {
                ReadingTimer.Stop();
            }

            LengthsRead(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            ReadingTimer.Dispose();
            if (DicOpenSoundByPath.Count > 0)
            {
                ReadingSystem.release();
            }
        }
    }
}
