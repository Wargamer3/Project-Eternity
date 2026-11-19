using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelSellTerritory : ActionPanelViewMap
    {
        private const string PanelName = "SellTerritory";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private TerrainSorcererStreet AIPick;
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

        public override void OnSelect()
        {
            base.OnSelect();
            AddToPanelListAndSelect(new ActionPanelBankruptPopup(Map, ActivePlayerIndex));
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!ActivePlayer.IsPlayerControlled && ActivePlayer.Gold < 0 && ActivePlayer.ListSummonedCreature.Count > 0)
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
                    AddToPanelListAndSelect(new ActionPanelSellTerritoryConfirm(Map, ActivePlayerIndex, ActiveTerrain));
                }

                return;
            }

            base.DoUpdate(gameTime);

            if (ActiveInputManager.InputConfirmPressed() && ActiveTerrain != null && ActivePlayer.ListSummonedCreature.Contains(ActiveTerrain))
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                AddToPanelListAndSelect(new ActionPanelSellTerritoryConfirm(Map, ActivePlayerIndex, ActiveTerrain));
            }
            else if (ActivePlayer.Gold >= 0)
            {
                AddToPanelListAndSelect(new ActionPanelPlayerDefault(Map));
                Map.ListHighlightedTerrain.Clear();
            }
            else if (ActivePlayer.ListSummonedCreature.Count <= 0)
            {
                AddToPanelListAndSelect(new ActionPanelBankruptPhase(Map, ActivePlayerIndex));
                Map.ListHighlightedTerrain.Clear();
            }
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
