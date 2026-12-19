using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Media;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The original's FIAttractScene, which the title screen opens when it is left alone: the intro movie over black, kept to its shape.
    /// It closes when the movie ends or when a button is pressed, back to the title screen.
    /// </summary>
    public sealed class RacingAttractScreen : GameScreen
    {
        private const string MoviePath = "Racing/Movies/Intro";

        private VideoPlayer MoviePlayer;
        private Video IntroMovie;
        private bool HasMovieStarted;

        public RacingAttractScreen()
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            HasMovieStarted = false;
        }

        public override void Load()
        {
            IntroMovie = Content.Load<Video>(MoviePath);
            MoviePlayer = new VideoPlayer();
        }

        public override void Unload()
        {
            MoviePlayer.Stop();
            MoviePlayer.Dispose();
            base.Unload();
        }

        public override void Update(GameTime gameTime)
        {
            if (!HasMovieStarted)
            {
                MoviePlayer.Play(IntroMovie);
                HasMovieStarted = true;
                return;
            }

            if (InputHelper.InputConfirmPressed() || InputHelper.InputCancelPressed() || InputHelper.InputSkipPressed())
            {
                InputHelper.ResetState();
                RemoveScreen(this);
            }
            else if (MoviePlayer.State == MediaState.Stopped)
            {
                RemoveScreen(this);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.GraphicsDevice.Clear(Color.Black);
            if (!HasMovieStarted || MoviePlayer.State == MediaState.Stopped)
            {
                return;
            }

            Texture2D sprMovieFrame = MoviePlayer.GetTexture();
            float FrameScale = Math.Min(GraphicsDevice.Viewport.Width / (float)sprMovieFrame.Width, GraphicsDevice.Viewport.Height / (float)sprMovieFrame.Height);
            Vector2 FrameSize = new Vector2(sprMovieFrame.Width, sprMovieFrame.Height) * FrameScale;
            Vector2 FrameTopLeft = (new Vector2(GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height) - FrameSize) / 2f;
            g.Draw(sprMovieFrame, new Rectangle((int)FrameTopLeft.X, (int)FrameTopLeft.Y, (int)FrameSize.X, (int)FrameSize.Y), Color.White);
        }
    }
}
