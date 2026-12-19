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
    public sealed class ActionPanelExplorationChoice : ActionPanelLifeSimPlayer
    {
        private readonly string Prompt;
        private readonly List<ActionPanel> ListChoice;

        public ActionPanelExplorationChoice(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, string Prompt, List<ActionPanel> ListChoice)
            : base("ExplorationChoice", Owner, MapManager, Panels, true)
        {
            this.Prompt = Prompt;
            this.ListChoice = ListChoice;
        }

        public override void OnSelect()
        {
            ListNextChoice.Clear();
            ActionMenuCursor = 0;
            foreach (ActionPanel AvailableChoice in ListChoice)
            {
                AddChoiceToCurrentPanel(AvailableChoice);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!NavigateThroughNextChoices(MapManager.sndSelection))
            {
                ConfirmNextChoices(MapManager.sndConfirm);
            }

            Owner.EndKeys();
        }

        protected override void OnCancelPanel()
        {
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
            TextHelper.DrawText(g, Prompt, new Vector2(40, 48), Color.LightGray);
            DrawNextChoice(g);
        }
    }
}
