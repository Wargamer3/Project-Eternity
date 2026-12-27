using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The pictures of the favorite creatures: the one of their common card with a star in its corner. A match shows the picture everywhere it shows the card.
    /// </summary>
    public static class FavoritePicture
    {
        private const string StarPath = "Sorcerer Sim/Cards/Favorite Star";
        // Shares of the width of a card.
        private const float StarShare = 0.265f;
        private const float MarginShare = 0.01f;
        // Drawn once for all the favorites of the same creature.
        private static readonly Dictionary<string, Texture2D> DicPictureByCardPath = new Dictionary<string, Texture2D>();

        public static Texture2D GetPicture(string CardPath, Texture2D sprCommonCard, ContentManager Content)
        {
            if (!DicPictureByCardPath.ContainsKey(CardPath))
            {
                DicPictureByCardPath.Add(CardPath, DrawPicture(sprCommonCard, Content.Load<Texture2D>(StarPath)));
            }

            return DicPictureByCardPath[CardPath];
        }

        private static Texture2D DrawPicture(Texture2D sprCommonCard, Texture2D sprStar)
        {
            GraphicsDevice Device = GameScreen.GraphicsDevice;
            int Width = sprCommonCard.Width;
            int Height = sprCommonCard.Height;
            int StarSize = Convert.ToInt32(Width * StarShare);
            int StarMargin = Convert.ToInt32(Width * MarginShare);
            RenderTarget2D sprPicture = new RenderTarget2D(Device, Width, Height, sprCommonCard.LevelCount > 1, SurfaceFormat.Color, DepthFormat.None);
            Device.SetRenderTarget(sprPicture);
            Device.Clear(Color.Transparent);

            using SpriteBatch PictureBatch = new SpriteBatch(Device);
            CustomSpriteBatch g = new CustomSpriteBatch(PictureBatch);
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.Draw(sprCommonCard, Vector2.Zero, Color.White);
            g.Draw(sprStar, new Rectangle(Width - StarSize - StarMargin, StarMargin, StarSize, StarSize), Color.White);
            g.End();

            Device.SetRenderTarget(null);
            return sprPicture;
        }
    }
}
