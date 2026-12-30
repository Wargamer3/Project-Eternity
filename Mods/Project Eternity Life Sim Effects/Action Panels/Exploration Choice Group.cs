using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The first of two choices, as the trigger of a spell, outside a fight: selecting the line opens the second ones.
    public sealed class ActionPanelExplorationChoiceGroup : ActionPanelLifeSimPlayer
    {
        private readonly string GroupName;
        private readonly List<ActionPanel> ListLine;

        public ActionPanelExplorationChoiceGroup(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, string GroupName, List<ActionPanel> ListLine)
            : base("ExplorationChoiceGroup", Owner, MapManager, Panels, true)
        {
            this.GroupName = GroupName;
            this.ListLine = ListLine;
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelExplorationChoice(Owner, MapManager, ListActionMenuChoice, GroupName, ListLine));
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoUpdate(GameTime gameTime)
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
            return new ActionPanelExplorationChoiceGroup(Owner, MapManager, ListActionMenuChoice, GroupName, ListLine);
        }

        public override string ToString()
        {
            return GroupName;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
