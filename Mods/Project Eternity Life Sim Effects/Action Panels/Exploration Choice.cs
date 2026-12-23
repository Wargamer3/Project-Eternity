using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Lists the ways to use a capability outside an encounter, such as the spells Learn a Spell offers or the towns a teleportation reaches. The effect that opens it supplies the panel behind each line.
    /// </summary>
    public sealed class ActionPanelExplorationChoice : ActionPanelScrollingMenu
    {
        private const int TitleHeight = 32;
        private const int TitleMargin = 10;

        private readonly string Prompt;
        private readonly List<ActionPanel> ListChoice;

        public ActionPanelExplorationChoice(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, string Prompt, List<ActionPanel> ListChoice)
            : base("ExplorationChoice", Owner, MapManager, Panels)
        {
            this.Prompt = Prompt;
            this.ListChoice = ListChoice;
            // The title is right above the list: the hints of the cursor fill the corner of the pane.
            BaseMenuY += TitleHeight;
        }

        public override void OnSelect()
        {
            ClearChoices();
            foreach (ActionPanel AvailableChoice in ListChoice)
            {
                AddChoiceToCurrentPanel(AvailableChoice);
            }

            ActionMenuWidth = Math.Max(ActionMenuWidth, (int)TextHelper.fntShadowFont.MeasureString(Prompt).X + TitleMargin * 2);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelExplorationChoice(Owner, MapManager, ListActionMenuChoice, Prompt, ListChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            int TitleY = BaseMenuY - TitleHeight;
            GameScreen.DrawBox(g, new Vector2(BaseMenuX, TitleY), ActionMenuWidth, TitleHeight, Color.White);
            TextHelper.DrawText(g, Prompt, new Vector2(BaseMenuX + TitleMargin, TitleY + (TitleHeight - TextHelper.fntShadowFont.LineSpacing) / 2), Color.White);
            base.Draw(g);
        }
    }
}
