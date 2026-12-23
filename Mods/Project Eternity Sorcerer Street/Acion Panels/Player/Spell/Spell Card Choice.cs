using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class ActionPanelSpellCardChoice : ActionPanelSpellChoice
    {
        private const int VisibleCardCount = 7;
        private readonly Player SpellUser;
        private float AnimationTimer;

        protected ActionPanelSpellCardChoice(SorcererStreetMap Map, Player SpellUser, string Prompt, int ChoiceCount)
            : base(Map, SpellUser, Prompt, ChoiceCount)
        {
            this.SpellUser = SpellUser;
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
            return GetChoiceCard(ChoiceIndex).Name;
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
                ActionPanelCardSelectionPhase.DrawCardMiniature(g, GetChoiceCard(C).sprCard, Color.White, C == ActionMenuCursor, CardX, ActionPanelCardSelectionPhase.HandCardScale, AnimationTimer, 0.02f);
            }

            GetChoiceCard(ActionMenuCursor).DrawCardInfo(g, Map.Symbols, Map.fntMenuText, SpellUser, 0, 0, Map);

            ActionPanelCardSelectionPhase.DrawHandCardCursor(g, ActionMenuCursor - FirstVisibleChoice);
        }
    }
}
