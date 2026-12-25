using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class ActionPanelSpellCardChoice : ActionPanelSpellChoice
    {
        private const int VisibleCardCount = 7;
        private readonly Player SpellUser;
        private readonly Player HandOwner;
        protected readonly List<Card> ListSynthesisCard;//Cards framed because they trigger a Synthesis
        private float AnimationTimer;

        /// <summary>
        /// The hand owner is null when the cards are not in a hand.
        /// </summary>
        protected ActionPanelSpellCardChoice(SorcererStreetMap Map, Player SpellUser, Player HandOwner, string Prompt, int ChoiceCount)
            : base(Map, SpellUser, Prompt, ChoiceCount)
        {
            this.SpellUser = SpellUser;
            this.HandOwner = HandOwner;
            ListSynthesisCard = new List<Card>();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            ++AnimationTimer;
            if (AnimationTimer > 300)
            {
                AnimationTimer -= 300;
            }

            base.DoUpdate(gameTime);
        }

        protected abstract Card GetChoiceCard(int ChoiceIndex);

        protected sealed override string GetChoiceLabel(int ChoiceIndex)
        {
            Card ChoiceCard = GetChoiceCard(ChoiceIndex);
            if (HandOwner == null)
            {
                return ChoiceCard.Name;
            }

            return HandCardDisplay.GetName(Map, ChoiceCard, HandOwner, SpellUser);
        }

        private Texture2D GetChoiceImage(int ChoiceIndex)
        {
            Card ChoiceCard = GetChoiceCard(ChoiceIndex);
            if (HandOwner == null)
            {
                return ChoiceCard.sprCard;
            }

            return HandCardDisplay.GetImage(Map, ChoiceCard, HandOwner, SpellUser);
        }

        private void DrawChoiceInfo(CustomSpriteBatch g, Card ChoiceCard)
        {
            if (HandOwner == null)
            {
                ChoiceCard.DrawCardInfo(g, Map.Symbols, Map.fntMenuText, SpellUser, 0, 0, Map);
            }
            else
            {
                HandCardDisplay.DrawInfo(g, Map, ChoiceCard, HandOwner, SpellUser);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            float PromptBoxWidth = 430 * Ratio;
            foreach (string PromptLine in ArrayPromptLine)
            {
                PromptBoxWidth = Math.Max(PromptBoxWidth, Map.fntMenuText.MeasureString(PromptLine).X + 64 * Ratio);
            }

            Vector2 PromptBoxPosition = new Vector2(95, 297) * Ratio;
            MenuHelper.DrawBorderlessBox(g, PromptBoxPosition, Convert.ToInt32(PromptBoxWidth), Convert.ToInt32((24 + 36 * ArrayPromptLine.Length) * Ratio));
            for (int L = 0; L < ArrayPromptLine.Length; L++)
            {
                g.DrawStringCentered(Map.fntMenuText, ArrayPromptLine[L], PromptBoxPosition + new Vector2(PromptBoxWidth / 2, (34 + 36 * L) * Ratio), Color.White);
            }

            int FirstVisibleChoice = Math.Max(0, Math.Min(ActionMenuCursor - VisibleCardCount / 2, ChoiceCount - VisibleCardCount));
            int LastVisibleChoice = Math.Min(ChoiceCount, FirstVisibleChoice + VisibleCardCount);
            for (int C = FirstVisibleChoice; C < LastVisibleChoice; C++)
            {
                float CardX = ActionPanelCardSelectionPhase.GetHandCardCenter(C - FirstVisibleChoice).X;
                ActionPanelCardSelectionPhase.DrawCardMiniature(g, GetChoiceImage(C), Color.White, C == ActionMenuCursor, CardX, ActionPanelCardSelectionPhase.HandCardScale, AnimationTimer, 0.02f);
                if (ListSynthesisCard.Contains(GetChoiceCard(C)))
                {
                    DrawSynthesisFrame(g, CardX, Ratio);
                }
            }

            DrawChoiceInfo(g, GetChoiceCard(ActionMenuCursor));

            ActionPanelCardSelectionPhase.DrawHandCardCursor(g, ActionMenuCursor - FirstVisibleChoice);
        }

        private void DrawSynthesisFrame(CustomSpriteBatch g, float CardX, float Ratio)
        {
            Color FrameColor = Color.Gold;
            int Thickness = Convert.ToInt32(4 * Ratio);
            int FrameWidth = Convert.ToInt32(Card.MiniatureWidth * ActionPanelCardSelectionPhase.HandCardScale + 14 * Ratio);
            int FrameHeight = Convert.ToInt32(Card.MiniatureHeight * ActionPanelCardSelectionPhase.HandCardScale + 14 * Ratio);
            int FrameX = Convert.ToInt32(CardX) - FrameWidth / 2;
            int FrameY = Convert.ToInt32(ActionPanelCardSelectionPhase.GetHandCardCenter(0).Y) - FrameHeight / 2;
            g.Draw(GameScreen.sprPixel, new Rectangle(FrameX, FrameY, FrameWidth, Thickness), FrameColor);
            g.Draw(GameScreen.sprPixel, new Rectangle(FrameX, FrameY + FrameHeight - Thickness, FrameWidth, Thickness), FrameColor);
            g.Draw(GameScreen.sprPixel, new Rectangle(FrameX, FrameY, Thickness, FrameHeight), FrameColor);
            g.Draw(GameScreen.sprPixel, new Rectangle(FrameX + FrameWidth - Thickness, FrameY, Thickness, FrameHeight), FrameColor);
            int LabelHeight = Convert.ToInt32(32 * Ratio);
            g.Draw(GameScreen.sprPixel, new Rectangle(FrameX, FrameY - LabelHeight, FrameWidth, LabelHeight), Color.FromNonPremultiplied(0, 0, 0, 170));
            g.DrawStringCentered(Map.fntMenuText, "Synthesis", new Vector2(CardX, FrameY - 14 * Ratio), FrameColor);
        }
    }
}
