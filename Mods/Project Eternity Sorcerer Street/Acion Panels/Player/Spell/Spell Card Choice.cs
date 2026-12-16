using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A spell choice among cards, drawn as a row of cards like the hand. The card under the cursor shows its information.</summary>
    public abstract class ActionPanelSpellCardChoice : ActionPanelSpellChoice
    {
        // The hand has room for seven cards. A longer row scrolls with the cursor.
        private const int VisibleCardCount = 7;
        private readonly Player SpellUser;
        private float AnimationTimer;

        protected ActionPanelSpellCardChoice(SorcererStreetMap Map, Player SpellUser, string Prompt, int ChoiceCount)
            : base(Map, SpellUser, Prompt, ChoiceCount)
        {
            this.SpellUser = SpellUser;
        }

        public override void DoUpdate(GameTime GameTime)
        {
            ++AnimationTimer;
            if (AnimationTimer > 300)
            {
                AnimationTimer -= 300;
            }

            base.DoUpdate(GameTime);
        }

        protected abstract Card GetChoiceCard(int ChoiceIndex);

        protected sealed override string GetChoiceLabel(int ChoiceIndex)
        {
            return GetChoiceCard(ChoiceIndex).Name;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float LineHeight = Map.fntMenuText.LineSpacing + 6;
            int PromptBoxWidth = 800;
            int PromptBoxHeight = Convert.ToInt32(LineHeight * (ArrayPromptLine.Length + 1));
            Vector2 PromptBoxPosition = new Vector2(50, 106);
            MenuHelper.DrawBorderlessBox(g, PromptBoxPosition, PromptBoxWidth, PromptBoxHeight);
            for (int L = 0; L < ArrayPromptLine.Length; L++)
            {
                g.DrawStringMiddleAligned(Map.fntMenuText, ArrayPromptLine[L], new Vector2(PromptBoxPosition.X + PromptBoxWidth / 2, PromptBoxPosition.Y + LineHeight * (L + 0.5f)), Color.White);
            }

            int FirstVisibleChoice = Math.Max(0, Math.Min(ActionMenuCursor - VisibleCardCount / 2, ChoiceCount - VisibleCardCount));
            int LastVisibleChoice = Math.Min(ChoiceCount, FirstVisibleChoice + VisibleCardCount);
            for (int C = FirstVisibleChoice; C < LastVisibleChoice; C++)
            {
                float CardX = ActionPanelCardSelectionPhase.GetHandCardCenter(C - FirstVisibleChoice).X;
                ActionPanelCardSelectionPhase.DrawCardMiniature(g, GetChoiceCard(C).sprCard, Color.White, C == ActionMenuCursor, CardX, ActionPanelCardSelectionPhase.HandCardScale, AnimationTimer, 0.02f);
            }

            GetChoiceCard(ActionMenuCursor).DrawCardInfo(g, Map.Symbols, Map.fntMenuText, SpellUser, 0, 0, Map);

            float CursorPositionX = (117f + 234f * (ActionMenuCursor - FirstVisibleChoice)) * Constants.Width / 1920f;
            MenuHelper.DrawFingerIcon(g, new Vector2(CursorPositionX, Constants.Height - Constants.Height / 6));
        }
    }
}
