using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelEndPlayerPhase : ActionPanelSorcererStreet
    {
        private Player ActivePlayer;
        private TerrainSorcererStreet ActiveTerrain;
        private int PendingToll;
        private bool WaitingForTollQuotes;

        public ActionPanelEndPlayerPhase(SorcererStreetMap Map)
            : base("End", Map, false)
        {
        }

        public override void OnSelect()
        {
            if (WaitingForTollQuotes)
            {
                return;
            }

            ActivePlayer = Map.ListPlayer[Map.ActivePlayerIndex];
            ActiveTerrain = Map.GetTerrain(ActivePlayer.GamePiece.Position);
            if (!OwesToll(ActivePlayer, ActiveTerrain))
            {
                Map.EndPlayerPhase();
                return;
            }

            PendingToll = ActionPanelPayTollPhase.GetToll(ActivePlayer, ActiveTerrain);
            WaitingForTollQuotes = ActionPanelPayTollPhase.ShowTollQuotes(Map, ActivePlayer, ActiveTerrain.PlayerOwner, PendingToll);
            if (!WaitingForTollQuotes)
            {
                PayTollAndEndPlayerPhase();
            }
        }

        public static bool OwesToll(Player ActivePlayer, TerrainSorcererStreet ActiveTerrain)
        {
            return ActiveTerrain.DefendingCreature != null && ActiveTerrain.PlayerOwner != null && ActiveTerrain.PlayerOwner.TeamIndex != ActivePlayer.TeamIndex;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (WaitingForTollQuotes)
            {
                PayTollAndEndPlayerPhase();
            }
        }

        private void PayTollAndEndPlayerPhase()
        {
            WaitingForTollQuotes = false;
            ActionPanelPayTollPhase.PayToll(Map, ActivePlayer, ActiveTerrain, PendingToll);
            Map.EndPlayerPhase();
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
            return new ActionPanelEndPlayerPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override string ToString()
        {
            return "Ends your turn.";
        }
    }
}
