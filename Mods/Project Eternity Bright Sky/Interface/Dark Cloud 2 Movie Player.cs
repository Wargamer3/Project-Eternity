using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Media;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The game's movies (CMovie), drawn over the whole screen: the pages of the Help, the opening, the ends and those of the story.
    /// </summary>
    public class DarkCloud2MoviePlayer
    {
        public const string MovieFolder = "Bright Sky 2/Movies/";
        public const string OpeningMovie = "OPEN1";
        public const string TitleMovie = "RUSH";
        public const string LogoMovie = "L5LOGO";
        private const string FileExtension = ".xnb";
        private static readonly string[] ArrayStoryMovie = { OpeningMovie, "END1", "END2", "E54001", "E54002", "E54003", "E54004", TitleMovie, LogoMovie };
        private static readonly Rectangle PictureSource = new Rectangle(0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight);

        private readonly GraphicsDevice Device;
        private readonly ContentManager Content;
        private readonly BrightSky2Interface Interface;

        /// <summary>
        /// Made for the first movie: most games of the mod show none.
        /// </summary>
        private VideoPlayer Player;
        private bool HasStarted;

        public DarkCloud2MoviePlayer(GraphicsDevice Device, ContentManager Content, BrightSky2Interface Interface)
        {
            this.Device = Device;
            this.Content = Content;
            this.Interface = Interface;
            Player = null;
            HasStarted = false;
        }

        /// <summary>
        /// How far the movie is, in seconds.
        /// </summary>
        public double Position
        {
            get
            {
                return Player.PlayPosition.TotalSeconds;
            }
        }

        /// <summary>
        /// The movies that are not pages of the Help.
        /// </summary>
        public static string[] GetStoryMovies()
        {
            return ArrayStoryMovie;
        }

        /// <summary>
        /// Whether the movie was imported.
        /// </summary>
        public bool HasMovie(string MovieName)
        {
            return File.Exists(Path.Combine(Content.RootDirectory, MovieFolder + MovieName + FileExtension));
        }

        public void Play(string MovieName)
        {
            if (Player == null)
            {
                Player = new VideoPlayer(Device);
            }

            HasStarted = false;
            Player.Play(Content.Load<Video>(MovieFolder + MovieName));
        }

        /// <summary>
        /// Whether the movie ran to its end; the player needs a moment before it starts.
        /// </summary>
        public bool CheckEnd()
        {
            bool IsPlaying = Player.State != MediaState.Stopped;
            HasStarted |= IsPlaying;
            return HasStarted && !IsPlaying;
        }

        public void Stop()
        {
            if (Player != null && Player.State != MediaState.Stopped)
            {
                Player.Stop();
            }
        }

        /// <summary>
        /// The movie's picture over the whole screen, black until its first one.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black);
            g.End();
            if (Player != null && Player.State != MediaState.Stopped && Player.LatestFramePosition >= TimeSpan.Zero)
            {
                DrawPicture(g, Player.GetTexture());
            }
        }

        public static void DrawPicture(CustomSpriteBatch g, Texture2D Picture)
        {
            g.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp, null, null, null, BrightSky2Interface.GetMenuMatrix(g.GraphicsDevice.Viewport));
            g.Draw(Picture, PictureSource, PictureSource, Color.White);
            g.End();
        }

        public void Dispose()
        {
            Stop();
            if (Player != null)
            {
                Player.Dispose();
            }
        }
    }
}
