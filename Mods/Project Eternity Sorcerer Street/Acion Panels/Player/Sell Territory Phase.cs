using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Picks a territory to give up during a magic deficiency, then goes back to the deficiency menu once one is given up.</summary>
    public class ActionPanelSellTerritory : ActionPanelViewMap
    {
        private const string PanelName = "SellTerritory";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private TerrainSorcererStreet AIPick;
        private TerrainSorcererStreet TerritoryToGiveUp;//Territory shown in the confirmation, null while none is.
        private double AITimer;

        public ActionPanelSellTerritory(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelSellTerritory(SorcererStreetMap Map, int ActivePlayerIndex)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            Map.ListHighlightedTerrain.AddRange(ActivePlayer.ListSummonedCreature);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (TerritoryToGiveUp != null)
            {
                if (!ActivePlayer.ListSummonedCreature.Contains(TerritoryToGiveUp))
                {
                    CancelPanel();
                    return;
                }

                TerritoryToGiveUp = null;
            }

            if (!ActivePlayer.IsPlayerControlled)
            {
                if (AIPick == null)
                {
                    AIPick = ActivePlayer.ListSummonedCreature[RandomHelper.Next(ActivePlayer.ListSummonedCreature.Count)];
                }

                if (Camera == null)
                {
                    ActiveTerrain = AIPick;
                }
                else
                {
                    UpdateCamera();
                    SetTarget();
                    if (!MoveCursorToTerrain(gameTime, AIPick))
                    {
                        return;
                    }
                }

                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer >= 0.5)
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    OpenConfirmation();
                }

                return;
            }

            base.DoUpdate(gameTime);

            if (ActiveInputManager.InputConfirmPressed() && ActiveTerrain != null && ActivePlayer.ListSummonedCreature.Contains(ActiveTerrain))
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                OpenConfirmation();
            }
            else if (ActiveInputManager.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                CancelPanel();
            }
        }

        private void OpenConfirmation()
        {
            TerritoryToGiveUp = ActiveTerrain;
            AddToPanelListAndSelect(new ActionPanelSellTerritoryConfirm(Map, ActivePlayerIndex, ActiveTerrain));
        }

        protected override void OnCancelPanel()
        {
            base.OnCancelPanel();
            Map.ListHighlightedTerrain.Clear();
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSellTerritory(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            base.Draw(g);
        }

        public override string ToString()
        {
            return "Sell terrains you own.";
        }
    }
}
