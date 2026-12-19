using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelMatchEndPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "MatchEndPhase";

        private Player Winner;

        public ActionPanelMatchEndPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelMatchEndPhase(SorcererStreetMap Map, Player Winner)
            : base(PanelName, Map, false)
        {
            this.Winner = Winner;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            MatchResults.EndResults(Map, Winner);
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
            return new ActionPanelMatchEndPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
