using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.LifeSimScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Tells what the favorite creatures of a sorcerer got from the match that just ended, before the world shows again.
    /// </summary>
    public sealed class FavoriteGainScreen : GameScreen
    {
        private static readonly Color BackgroundColor = new Color(24, 20, 34);
        private static readonly Color PointColor = new Color(255, 196, 60);
        // The key that closed the results of the match is often pressed once more.
        private const double ReadingSeconds = 1d;

        // Measured on a screen 1080 pixels high.
        private const int PanelWidth = 820;
        private const int PanelHeight = 380;
        private const int PanelStep = 410;
        private const int PictureWidth = 256;
        private const int PictureHeight = 320;
        private const int PictureMargin = 30;
        private const int TextX = 326;
        private const int LineHeight = 44;

        private readonly List<FavoriteGain> ListGain;
        private readonly List<FavoriteCreatureCard> ListGainCard;
        private readonly PlayerOverseer Reader;
        private readonly float Ratio;
        private double ShownSeconds;
        private SpriteFont fntTitle;
        private SpriteFont fntText;

        // The gains were already given.
        public FavoriteGainScreen(List<FavoriteGain> ListGain, PlayerOverseer Reader)
        {
            RequireDrawFocus = true;
            this.ListGain = ListGain;
            this.Reader = Reader;
            ListGainCard = new List<FavoriteCreatureCard>(ListGain.Count);
            Ratio = Constants.Height / 1080f;
        }

        public override void Load()
        {
            fntTitle = Content.Load<SpriteFont>("Fonts/Arial30");
            fntText = Content.Load<SpriteFont>("Fonts/Arial18");
            CardResources.Prepare();
            foreach (FavoriteGain GivenGain in ListGain)
            {
                ListGainCard.Add(new FavoriteCreatureCard(GivenGain.PlayedFavorite, Content, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget));
            }
        }

        public override void Update(GameTime gameTime)
        {
            ShownSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (ShownSeconds < ReadingSeconds)
            {
                return;
            }

            if (KeyboardHelper.InputConfirmPressed() || KeyboardHelper.InputCancelPressed() || KeyboardHelper.KeyPressed(Keys.Enter) || KeyboardHelper.KeyPressed(Keys.Escape)
                || MouseHelper.InputLeftButtonPressed())
            {
                // The key is still down when the world updates again, and it means something else there.
                Reader.EndKeys();
                RemoveScreen(this);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), BackgroundColor);
            int FirstPanelY = Constants.Height / 2 - GetLength(PanelStep * ListGain.Count) / 2;
            for (int G = 0; G < ListGain.Count; G++)
            {
                DrawGain(g, ListGain[G], ListGainCard[G].sprCard, FirstPanelY + GetLength(PanelStep * G));
            }

            if (ShownSeconds >= ReadingSeconds)
            {
                g.DrawStringMiddleAligned(fntText, "Click or Enter: continue", new Vector2(Constants.Width / 2, FirstPanelY + GetLength(PanelStep * ListGain.Count)), Color.LightGray);
            }
        }

        private void DrawGain(CustomSpriteBatch g, FavoriteGain GivenGain, Texture2D sprCard, int PanelY)
        {
            int PanelX = (Constants.Width - GetLength(PanelWidth)) / 2;
            g.Draw(sprPixel, new Rectangle(PanelX, PanelY, GetLength(PanelWidth), GetLength(PanelHeight)), BookScreen.RowColor);
            g.Draw(sprCard, new Rectangle(PanelX + GetLength(PictureMargin), PanelY + GetLength(PictureMargin), GetLength(PictureWidth), GetLength(PictureHeight)), Color.White);

            Vector2 LinePosition = new Vector2(PanelX + GetLength(TextX), PanelY + GetLength(PictureMargin));
            g.DrawString(fntTitle, GivenGain.PlayedFavorite.Name + "   Age " + GivenGain.PlayedFavorite.Age, LinePosition, Color.White);
            LinePosition.Y += GetLength(LineHeight + 20);
            DrawGainLine(g, "It was played", FavoriteGain.PlayedPoints, ref LinePosition);
            if (GivenGain.IsStanding)
            {
                DrawGainLine(g, "It holds a land at the end", FavoriteGain.StandingPoints, ref LinePosition);
            }

            if (GivenGain.IsVictory)
            {
                DrawGainLine(g, "The match is won", FavoriteGain.VictoryPoints, ref LinePosition);
            }

            LinePosition.Y = PanelY + GetLength(PictureMargin + PictureHeight - LineHeight * 2);
            g.DrawString(fntTitle, "Points to spend: " + GivenGain.PlayedFavorite.GetFreePoints(), LinePosition, PointColor);
            LinePosition.Y += GetLength(LineHeight + 8);
            g.DrawString(fntText, "Press " + SorcererSimWorld.BookKey + ", then " + FavoriteScreen.OpenKey + " to spend them", LinePosition, Color.LightGray);
        }

        private void DrawGainLine(CustomSpriteBatch g, string Reason, int Points, ref Vector2 LinePosition)
        {
            g.DrawString(fntText, "+" + Points, LinePosition, PointColor);
            g.DrawString(fntText, Reason, new Vector2(LinePosition.X + GetLength(50), LinePosition.Y), Color.White);
            LinePosition.Y += GetLength(LineHeight);
        }

        private int GetLength(int Length)
        {
            return Convert.ToInt32(Length * Ratio);
        }
    }
}
