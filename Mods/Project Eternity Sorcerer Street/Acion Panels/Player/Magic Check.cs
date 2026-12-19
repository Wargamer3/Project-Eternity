using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelMagicCheck : ActionPanelSorcererStreet
    {
        private const string PanelName = "MagicCheck";

        public ActionPanelMagicCheck(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            this.Map = Map;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            RemoveFromPanelList(this);
            if (Map.ListPlayer[Map.ActivePlayerIndex].Gold < 0)
            {
                SorcererStreetAudio.PlayInsufficientMagic(Map);
                AddToPanelListAndSelect(new ActionPanelMagicDeficiencyPhase(Map, Map.ActivePlayerIndex));
                AddToPanelListAndSelect(new ActionPanelBankruptPopup(Map, Map.ActivePlayerIndex));
                return;
            }

            AddToPanelListAndSelect(new ActionPanelPlayerDefault(Map));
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
            return new ActionPanelMagicCheck(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
