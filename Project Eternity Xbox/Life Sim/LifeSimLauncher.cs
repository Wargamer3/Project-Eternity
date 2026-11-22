using System;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.GameScreens;
using Windows.ApplicationModel;

namespace ProjectEternity.LifeSim.Xbox
{
    public sealed class LifeSimLauncher : Game
    {
        private readonly GraphicsDeviceManager Graphics;
        private FMOD.SoundSystem Audio;
        public string Status;

        public LifeSimLauncher()
        {
            Graphics = new GraphicsDeviceManager(this);
            Graphics.GraphicsProfile = Microsoft.Xna.Framework.Graphics.GraphicsProfile.HiDef;
            Graphics.PreferredBackBufferWidth = 1920;
            Graphics.PreferredBackBufferHeight = 1080;
            Content.RootDirectory = "Content";
            Status = "Starting the shared UWP engine";
        }

        protected override void Initialize()
        {
            base.Initialize();
            Constants.Width = 1920;
            Constants.Height = 1080;
            Constants.graphics = Graphics;
            GameScreen.GraphicsDevice = GraphicsDevice;
            GameScreen.serviceProvider = Services;
            GameScreen.ContentFallback = Content;
            Audio = new FMOD.SoundSystem(Package.Current.InstalledLocation.Path);
            GameScreen.FMODSystem = Audio;
            string ContentRoot = Path.Combine(Package.Current.InstalledLocation.Path, "Content", "Life Sim");
            int AssetCount = Directory.GetFiles(ContentRoot, "*", SearchOption.AllDirectories).Length;
            Status = "Shared MonoGame UWP engine initialized\nLife Sim assets: " + AssetCount;
            if (FMOD.SoundSystem.AudioFound)
            {
                Status += "\nFMOD 2.03 initialized";
            }
            else
            {
                Status += "\nFMOD initialization failed: " + Audio.LastError;
            }
        }

        protected override void Update(GameTime GameTime)
        {
            if (FMOD.SoundSystem.AudioFound)
            {
                Audio.System.update();
            }
            base.Update(GameTime);
        }

        protected override void Draw(GameTime GameTime)
        {
            GraphicsDevice.Clear(new Color(20, 38, 30));
            base.Draw(GameTime);
        }

        public void SuspendAudio()
        {
            if (FMOD.SoundSystem.AudioFound)
            {
                Audio.System.mixerSuspend();
            }
        }

        public void ResumeAudio()
        {
            if (FMOD.SoundSystem.AudioFound)
            {
                Audio.System.mixerResume();
            }
        }

        protected override void UnloadContent()
        {
            if (Audio != null)
            {
                Audio.Dispose();
            }
            base.UnloadContent();
        }
    }
}
