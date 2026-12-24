using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The game's own pictures of a talk balloon: its paper, its letters and its page arrow. They are loaded once for all the balloons.
    /// </summary>
    public class BalloonPictures
    {
        private static BalloonPictures LoadedPictures;

        public readonly Texture2D PaperSheet;
        public readonly Texture2D LetterSheet;
        public readonly Texture2D PageArrowSheet;
        public readonly GaijiFont Font;
        private readonly GraphicsDevice Device;

        /// <summary>
        /// The game's dark windows, loaded with the first box that has one.
        /// </summary>
        private BrightSkyInterface LoadedInterface;
        private CustomSpriteBatch WindowBatch;

        private BalloonPictures(GraphicsDevice Device)
        {
            this.Device = Device;
            LoadedInterface = null;
            WindowBatch = null;
            List<string> ListLoadError = new List<string>();
            PaperSheet = BrightSkyInterface.LoadSheet(Device, BrightSkyInterface.BalloonPaperName, ListLoadError);
            LetterSheet = BrightSkyInterface.LoadSheet(Device, BrightSkyInterface.LetterName, ListLoadError);
            PageArrowSheet = BrightSkyInterface.LoadSheet(Device, BrightSkyInterface.PageArrowName, ListLoadError);
            if (File.Exists(GaijiFont.FontPath))
            {
                Font = new GaijiFont(GaijiFont.FontPath);
            }
            else
            {
                Font = new GaijiFont();
            }
        }

        /// <summary>
        /// Whether the game's files were imported.
        /// </summary>
        public bool IsLoaded
        {
            get
            {
                return PaperSheet != null && LetterSheet != null && PageArrowSheet != null;
            }
        }

        /// <summary>
        /// A batch to draw a dark window apart, as a scene draws its boxes by their depths.
        /// </summary>
        public CustomSpriteBatch GetWindowBatch()
        {
            if (WindowBatch == null)
            {
                WindowBatch = new CustomSpriteBatch(new SpriteBatch(Device));
            }

            return WindowBatch;
        }

        public BrightSkyInterface GetInterface()
        {
            if (LoadedInterface == null)
            {
                Texture2D PixelTexture = new Texture2D(Device, 1, 1);
                PixelTexture.SetData(new Color[] { Color.White });
                LoadedInterface = new BrightSkyInterface(Device, PixelTexture, new List<string>());
            }

            return LoadedInterface;
        }

        public static BalloonPictures GetPictures(GraphicsDevice Device)
        {
            if (LoadedPictures == null || LoadedPictures.Device != Device)
            {
                LoadedPictures = new BalloonPictures(Device);
            }

            return LoadedPictures;
        }
    }
}
