using System.IO;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Editor;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scene;
using ProjectEternity.GameScreens;

namespace ProjectEternity.Editors.SceneEditor
{
    public sealed class CinematicPreview : GraphicsDeviceControl
    {
        private ContentManager PreviewContent;
        private SpriteBatch PreviewBatch;
        private CustomSpriteBatch g;
        private CinematicPlayback Playback;

        public int Frame
        {
            get
            {
                return Playback.Frame;
            }
        }

        public string PlayingScenePath
        {
            get
            {
                return Playback.PlayingScenePath;
            }
        }

        public CinematicScene PlayingScene
        {
            get
            {
                return Playback.PlayingScene;
            }
        }

        public bool WaitingForConfirm
        {
            get
            {
                return Playback.WaitingForConfirm;
            }
        }

        public bool Finished
        {
            get
            {
                return Playback.Finished;
            }
        }

        public string PendingSignal
        {
            get
            {
                return Playback.PendingSignal;
            }
        }

        public bool WaitingForVideoFrame
        {
            get
            {
                return Playback.WaitingForVideoFrame;
            }
        }

        public void Preload()
        {
            OnCreateControl();
        }

        protected override void Initialize()
        {
            PreviewContent = new ContentManager(Services, Path.GetFullPath("Content"));
            PreviewBatch = new SpriteBatch(GraphicsDevice);
            g = new CustomSpriteBatch(PreviewBatch);
        }

        public void LoadScene(CinematicScene Scene, int Frame, string StoryPlayerName, string StoryPlayerModelPath, string StoryPlayerPortraitPath)
        {
            if (Playback != null)
            {
                Playback.Dispose();
            }

            string StoryPlayerModelFilePath = string.Empty;
            if (StoryPlayerModelPath.Length > 0)
            {
                StoryPlayerModelFilePath = Path.Combine(PreviewContent.RootDirectory, StoryPlayerModelPath);
            }

            Playback = new CinematicPlayback(Scene, GraphicsDevice, PreviewContent, StoryPlayerName, StoryPlayerModelFilePath, StoryPlayerPortraitPath);
            ScrubTo(Frame);
        }

        public void ScrubTo(int Frame)
        {
            Playback.ScrubTo(Frame);
            Invalidate();
        }

        public void PlayFrom(int Frame)
        {
            if (GameScreen.FMODSystem == null)
            {
                GameScreen.FMODSystem = new SoundSystem();
            }

            Playback.PlayFrom(Frame);
            Invalidate();
        }

        public void CompleteSignal()
        {
            Playback.CompleteSignal(Playback.PendingSignal);
        }

        public void Advance(double ElapsedSeconds, bool ConfirmPressed)
        {
            if (GameScreen.FMODSystem != null && SoundSystem.AudioFound)
            {
                GameScreen.FMODSystem.System.update();
            }

            Playback.Update(ElapsedSeconds, ConfirmPressed, false);
            Invalidate();
        }

        protected override void Draw()
        {
            GraphicsDevice.Clear(Color.Black);
            Viewport WindowViewport = GraphicsDevice.Viewport;
            int Width = System.Math.Max(1, System.Math.Min(WindowViewport.Width, WindowViewport.Height * 16 / 9));
            int Height = System.Math.Max(1, System.Math.Min(WindowViewport.Height, WindowViewport.Width * 9 / 16));
            GraphicsDevice.Viewport = new Viewport((WindowViewport.Width - Width) / 2, (WindowViewport.Height - Height) / 2, Width, Height);
            g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
            Playback.Draw(g, new Rectangle(0, 0, Width, Height));
            g.End();
            GraphicsDevice.Viewport = WindowViewport;
        }

        protected override void Dispose(bool Disposing)
        {
            if (Disposing && PreviewBatch != null)
            {
                Playback.Dispose();
                PreviewBatch.Dispose();
                PreviewContent.Dispose();
            }

            base.Dispose(Disposing);
        }
    }
}
