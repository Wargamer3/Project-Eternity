using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ShopMoney
    {
        private const int FrameMarginRight = 170;
        private const int FrameY = 90;

        private readonly Player ActivePlayer;
        private readonly Texture2D sprMoney;
        private readonly SpriteFont fntOxanimumBold;

        public ShopMoney(ContentManager Content, Player ActivePlayer)
        {
            this.ActivePlayer = ActivePlayer;
            sprMoney = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Shop/Frame Money");
            fntOxanimumBold = Content.Load<SpriteFont>("Fonts/Oxanium Bold");
        }

        public bool CanPay(uint Price)
        {
            return ActivePlayer.Records.CurrentMoney >= Price;
        }

        public void Pay(uint Price)
        {
            ActivePlayer.Records.CurrentMoney -= Price;
            ActivePlayer.SaveLocally();
        }

        public void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            int FrameX = (int)(Constants.Width - (sprMoney.Width + FrameMarginRight) * Ratio);

            g.Draw(sprMoney, new Vector2(FrameX, (int)(FrameY * Ratio)), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0f);
            g.DrawString(fntOxanimumBold, "Money:", new Vector2(FrameX + 24 * Ratio, (FrameY + 34) * Ratio), ColorText);
            g.DrawStringRightAligned(fntOxanimumBold, ActivePlayer.Records.CurrentMoney + " cr", new Vector2(FrameX + (sprMoney.Width - 30) * Ratio, (FrameY + 35) * Ratio), Color.White);
        }
    }
}
