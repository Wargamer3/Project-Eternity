using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One of the things the character can take from someone.
    public sealed class ActionPanelStealChoice : ActionPanelLifeSimPlayer
    {
        private readonly StealStep Theft;
        private readonly string Label;

        public ActionPanelStealChoice(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, StealStep Theft, string Label)
            : base("StealChoice", Owner, MapManager, Panels, true)
        {
            this.Theft = Theft;
            this.Label = Label;
        }

        public override void OnSelect()
        {
            Theft.Order();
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
            return new ActionPanelStealChoice(Owner, MapManager, ListActionMenuChoice, Theft, Label);
        }

        public override string ToString()
        {
            return Label;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
