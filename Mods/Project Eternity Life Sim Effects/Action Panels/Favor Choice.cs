using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One of the things the player can get from the person they talk to.
    public sealed class ActionPanelFavorChoice : ActionPanelLifeSimPlayer
    {
        private readonly string OrderName;
        private readonly CharacterCapability Favor;
        private readonly PersuasionStep Words;

        public ActionPanelFavorChoice(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, string OrderName, CharacterCapability Favor, PersuasionStep Words)
            : base("FavorChoice", Owner, MapManager, Panels, true)
        {
            this.OrderName = OrderName;
            this.Favor = Favor;
            this.Words = Words;
        }

        public override void OnSelect()
        {
            Words.Order(OrderName);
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
            return new ActionPanelFavorChoice(Owner, MapManager, ListActionMenuChoice, OrderName, Favor, Words);
        }

        public override string ToString()
        {
            return Favor.Name;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
