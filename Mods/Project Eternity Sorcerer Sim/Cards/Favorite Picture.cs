using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The pictures of the favorite creatures: the one of their common card in a frame that shines. A match shows the picture everywhere it shows the card.
    /// </summary>
    public static class FavoritePicture
    {
        // How much of the width of a card its frame takes on each side.
        private const float FrameShare = 0.056f;
        private static readonly Color FrameLightColor = new Color(255, 200, 70);
        // Drawn once for all the favorites of the same creature.
        private static readonly Dictionary<string, Texture2D> DicPictureByCardPath = new Dictionary<string, Texture2D>();

        public static Texture2D GetPicture(string CardPath, Texture2D sprCommonCard)
        {
            if (!DicPictureByCardPath.ContainsKey(CardPath))
            {
                DicPictureByCardPath.Add(CardPath, DrawPicture(sprCommonCard));
            }

            return DicPictureByCardPath[CardPath];
        }

        private static Texture2D DrawPicture(Texture2D sprCommonCard)
        {
            GraphicsDevice Device = GameScreen.GraphicsDevice;
            int Width = sprCommonCard.Width;
            int Height = sprCommonCard.Height;
            int FrameWidth = Convert.ToInt32(Width * FrameShare);
            RenderTarget2D sprPicture = new RenderTarget2D(Device, Width, Height, sprCommonCard.LevelCount > 1, SurfaceFormat.Color, DepthFormat.None);
            Device.SetRenderTarget(sprPicture);
            Device.Clear(Color.Transparent);

            using SpriteBatch PictureBatch = new SpriteBatch(Device);
            CustomSpriteBatch g = new CustomSpriteBatch(PictureBatch);
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.Draw(sprCommonCard, Vector2.Zero, Color.White);
            g.End();

            // The frame of the card lights itself, so its shapes stay.
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.Additive);
            LightFrame(g, sprCommonCard, new Rectangle(0, 0, Width, FrameWidth));
            LightFrame(g, sprCommonCard, new Rectangle(0, Height - FrameWidth, Width, FrameWidth));
            LightFrame(g, sprCommonCard, new Rectangle(0, FrameWidth, FrameWidth, Height - FrameWidth * 2));
            LightFrame(g, sprCommonCard, new Rectangle(Width - FrameWidth, FrameWidth, FrameWidth, Height - FrameWidth * 2));
            g.End();

            Device.SetRenderTarget(null);
            return sprPicture;
        }

        private static void LightFrame(CustomSpriteBatch g, Texture2D sprCommonCard, Rectangle FramePart)
        {
            g.Draw(sprCommonCard, FramePart, FramePart, FrameLightColor);
        }
    }
}
