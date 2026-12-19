using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelMatchOverPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "MatchOverPhase";

        private Player Winner;

        public ActionPanelMatchOverPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelMatchOverPhase(SorcererStreetMap Map, Player Winner)
            : base(PanelName, Map, false)
        {
            this.Winner = Winner;
        }

        public override void OnSelect()
        {
            Map.UpdateMapEvent(SorcererStreetMap.EventTypeMatchOver, Winner.TeamIndex);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            RemoveFromPanelList(this);
            CampaignGameRule.ShowMatchOutcome(Map, Winner);
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            Winner = Map.ListPlayer[BR.ReadInt32()];
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(Map.ListPlayer.IndexOf(Winner));
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelMatchOverPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
