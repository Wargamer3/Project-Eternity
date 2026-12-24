using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The black screen the player sees while a scene is loaded.
    /// </summary>
    public sealed class LoadingNotice
    {
        private const string NoticeText = "Loading";
        private const int NoticeMargin = 40;

        private readonly SpriteFont NoticeFont;

        public LoadingNotice(ContentManager Content)
        {
            NoticeFont = Content.Load<SpriteFont>("Initial Reality XIII/Fonts/Subtitle");
        }

        public void Draw(CustomSpriteBatch g)
        {
            g.GraphicsDevice.Clear(Color.Black);
            Vector2 TextSize = NoticeFont.MeasureString(NoticeText);
            g.DrawString(NoticeFont, NoticeText, new Vector2(Constants.Width - TextSize.X - NoticeMargin, Constants.Height - TextSize.Y - NoticeMargin), Color.White);
        }
    }
}
