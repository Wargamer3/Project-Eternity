using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelOptions : ActionPanelSorcererStreet
    {
        public ActionPanelOptions(SorcererStreetMap Map)
            : base("Options", Map, true)
        {
        }

        public override void OnSelect()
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
            return new ActionPanelOptions(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawUnavailableMenu(g, Map.fntMenuText, "Options");
        }

        public override string ToString()
        {
            return "Change game settings.";
        }
    }
}
