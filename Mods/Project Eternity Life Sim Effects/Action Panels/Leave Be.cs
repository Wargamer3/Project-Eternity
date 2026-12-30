using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The way out of a question about something that can't be undone.
    public sealed class ActionPanelLeaveBe : ActionPanelLifeSimPlayer
    {
        public ActionPanelLeaveBe(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels)
            : base("LeaveBe", Owner, MapManager, Panels, true)
        {
        }

        public override void OnSelect()
        {
            CloseMenus();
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
            return new ActionPanelLeaveBe(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            return "No, leave them be";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
