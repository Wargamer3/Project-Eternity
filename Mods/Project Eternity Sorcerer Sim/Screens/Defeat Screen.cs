using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The world goes dark over a sorcerer who fell, and they wake up elsewhere under it.
    /// </summary>
    public sealed class DefeatScreen : GameScreen
    {
        private const double FadeSeconds = 1.2d;
        // The dark stays at least this long, so the text can be read.
        private const double DarkSeconds = 1.5d;

        // Measured on a screen 1080 pixels high.
        private const int TitleY = 430;
        private const int LineStep = 46;

        private readonly Defeat SufferedDefeat;
        private readonly PlayerOverseer FallenPlayer;
        private readonly ScreenScale Scale;
        private double ShownSeconds;
        private bool HasWokenUp;
        private bool IsRead;
        private double LightSeconds;
        private SpriteFont fntTitle;
        private SpriteFont fntText;

        public DefeatScreen(Defeat SufferedDefeat, PlayerOverseer FallenPlayer)
        {
            this.SufferedDefeat = SufferedDefeat;
            this.FallenPlayer = FallenPlayer;
            Scale = new ScreenScale();
        }

        public override void Load()
        {
            fntTitle = Content.Load<SpriteFont>("Fonts/Arial30");
            fntText = Content.Load<SpriteFont>("Fonts/Arial18");
        }

        public override void Update(GameTime gameTime)
        {
            ShownSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (IsRead)
            {
                LightSeconds += gameTime.ElapsedGameTime.TotalSeconds;
                if (LightSeconds >= FadeSeconds)
                {
                    FallenPlayer.EndKeys();
                    RemoveScreen(this);
                }

                return;
            }

            if (ShownSeconds >= FadeSeconds && !HasWokenUp)
            {
                HasWokenUp = true;
                SufferedDefeat.WakeUp();
            }

            if (ShownSeconds >= FadeSeconds + DarkSeconds
                && (KeyboardHelper.InputConfirmPressed() || KeyboardHelper.KeyPressed(Keys.Enter) || KeyboardHelper.KeyPressed(Keys.Escape) || MouseHelper.InputLeftButtonPressed()))
            {
                IsRead = true;
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            float Darkness = MathHelper.Clamp(Convert.ToSingle((ShownSeconds - 0.4d) / (FadeSeconds - 0.4d)), 0f, 1f);
            if (IsRead)
            {
                Darkness = MathHelper.Clamp(1f - Convert.ToSingle(LightSeconds / FadeSeconds), 0f, 1f);
            }

            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), Color.Black * Darkness);
            if (!HasWokenUp || IsRead)
            {
                return;
            }

            Vector2 LinePosition = new Vector2(Constants.Width / 2, Scale.GetLength(TitleY));
            g.DrawStringMiddleAligned(fntTitle, "You fell.", LinePosition, Color.White);
            LinePosition.Y += Scale.GetLength(LineStep + 24);
            string MoneyText = "Someone carried you back to your bed.";
            if (SufferedDefeat.LostMoney > 0)
            {
                MoneyText = "Someone carried you back to your bed. You lost " + SufferedDefeat.LostMoney + " cr on the way.";
            }

            g.DrawStringMiddleAligned(fntText, MoneyText, LinePosition, Color.LightGray);
            if (SufferedDefeat.TiresCompanion)
            {
                LinePosition.Y += Scale.GetLength(LineStep);
                g.DrawStringMiddleAligned(fntText, "Your companion rests in its card. Sleep in a bed or play a match to have it back.", LinePosition, Color.LightGray);
            }

            if (ShownSeconds >= FadeSeconds + DarkSeconds)
            {
                LinePosition.Y += Scale.GetLength(LineStep * 2);
                g.DrawStringMiddleAligned(fntText, "Click or Enter: get up", LinePosition, Color.Gray);
            }
        }
    }
}
