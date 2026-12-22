using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class ActionPanelPlayerTargetChoice : ActionPanelSpellChoice
    {
        private const int FirstRowY = 60;
        private const int SeparatedRowSpacing = 45;
        private const int RowSpacing = 36;
        private const int WindowBottomMargin = 53;

        private readonly Player SpellUser;
        private readonly List<Player> ListShownPlayer;
        private readonly bool ShowsSpellUserFirst;

        protected ActionPanelPlayerTargetChoice(SorcererStreetMap Map, Player SpellUser, List<Player> ListTargetPlayer)
            : base(Map, SpellUser, "Choose target", ListTargetPlayer.Count + 1)
        {
            this.SpellUser = SpellUser;

            ListShownPlayer = new List<Player>();
            ShowsSpellUserFirst = ListTargetPlayer.Contains(SpellUser);
            if (ShowsSpellUserFirst)
            {
                ListShownPlayer.Add(SpellUser);
            }

            foreach (Player SeatedPlayer in Map.ListPlayer)
            {
                if (SeatedPlayer != SpellUser && ListTargetPlayer.Contains(SeatedPlayer))
                {
                    ListShownPlayer.Add(SeatedPlayer);
                }
            }
        }

        protected abstract void ChoosePlayer(Player TargetPlayer);

        protected sealed override int GetPreferredChoiceIndex()
        {
            SpellActivationContext AISelectedSpellContext = Map.PendingAISpellContext;
            if (AISelectedSpellContext == null)
            {
                return 0;
            }

            return ListShownPlayer.IndexOf(AISelectedSpellContext.Target);
        }

        protected sealed override string GetChoiceLabel(int ChoiceIndex)
        {
            if (ChoiceIndex >= ListShownPlayer.Count)
            {
                return "Return";
            }

            return ListShownPlayer[ChoiceIndex].Name;
        }

        protected sealed override void Choose(int ChoiceIndex)
        {
            if (ChoiceIndex >= ListShownPlayer.Count)
            {
                CancelPanel();
                return;
            }

            ChoosePlayer(ListShownPlayer[ChoiceIndex]);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            int PlayerWindowIndex = 0;
            foreach (Player SeatedPlayer in Map.ListPlayer)
            {
                if (SeatedPlayer.TeamIndex >= 0)
                {
                    ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, SeatedPlayer, 96 * Ratio, (52 + 148 * PlayerWindowIndex) * Ratio);
                    ++PlayerWindowIndex;
                }
            }

            float WindowX = 423 * Ratio;
            int WindowWidth = 433;
            if (ShowsSpellUserFirst)
            {
                WindowX = 450 * Ratio;
                WindowWidth = 380;
            }

            float WindowY = 305 * Ratio;
            int LastRowY = GetRowY(ChoiceCount - 1);
            MenuHelper.DrawNamedBox(g, "Menu", new Vector2(WindowX, WindowY), (int)(WindowWidth * Ratio), (int)((LastRowY + WindowBottomMargin) * Ratio));
            g.DrawString(Map.fntMenuText, ArrayPromptLine[0], new Vector2(WindowX + 40 * Ratio, WindowY + 24 * Ratio), Color.White);
            if (ShowsSpellUserFirst)
            {
                g.Draw(GameScreen.sprPixel, new Rectangle((int)(489 * Ratio), (int)(402 * Ratio), (int)(300 * Ratio), Math.Max(1, (int)(3 * Ratio))), Color.FromNonPremultiplied(170, 170, 170, 255));
            }

            for (int C = 0; C < ChoiceCount; C++)
            {
                float RowY = WindowY + GetRowY(C) * Ratio;
                g.DrawString(Map.fntMenuText, GetChoiceLabel(C), new Vector2(WindowX + 70 * Ratio, RowY), Color.White);
                if (C < ListShownPlayer.Count && ListShownPlayer[C] != SpellUser)
                {
                    g.Draw(GameScreen.sprPixel, new Rectangle((int)(WindowX + 338 * Ratio), (int)(RowY + 4 * Ratio), (int)(20 * Ratio), (int)(20 * Ratio)), ListShownPlayer[C].Color);
                }
            }

            MenuHelper.DrawFingerIcon(g, new Vector2(WindowX - 26 * Ratio, WindowY + GetRowY(ActionMenuCursor) * Ratio), Ratio);
        }

        private int GetRowY(int RowIndex)
        {
            if (ShowsSpellUserFirst && RowIndex > 0)
            {
                return FirstRowY + SeparatedRowSpacing + RowSpacing * (RowIndex - 1);
            }

            return FirstRowY + RowSpacing * RowIndex;
        }
    }
}
