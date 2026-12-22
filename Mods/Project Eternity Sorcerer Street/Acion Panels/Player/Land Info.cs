using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelLandInfoPhase : ActionPanelSorcererStreet
    {
        private enum Commands { Territory, Map, Info, Options, Help, End }

        private const string PanelName = "LandInfo";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private TerrainSorcererStreet ActiveTerrain;
        private readonly bool AllTerritory;
        private double AITimer;

        public ActionPanelLandInfoPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelLandInfoPhase(SorcererStreetMap Map, int ActivePlayerIndex, bool AllTerritory)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.AllTerritory = AllTerritory;

            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            ActiveTerrain = Map.GetTerrain(ActivePlayer.GamePiece.Position);
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!ActivePlayer.IsPlayerControlled)
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
            }

            if (InputHelper.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
            }

            if (InputHelper.InputDownPressed() || AITimer >= 1)
            {
                RemoveFromPanelList(this);
                if (ActionPanelEndPlayerPhase.OwesToll(ActivePlayer, ActiveTerrain))
                {
                    AddToPanelListAndSelect(new ActionPanelPayTollPhase(Map, ActivePlayerIndex, ActiveTerrain));
                }
                else if (ActionPanelCreatureCardSelectionPhase.AllowsSummoning(Map, ActiveTerrain))
                {
                    AddToPanelListAndSelect(new ActionPanelCreatureCardSelectionPhase(Map, ActivePlayerIndex));
                }
                else
                {
                    AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, AllTerritory));
                }
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelLandInfoPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);

            ActionPanelPlayerDefault.DrawPhase(g, Map, "Land Info");

            ActionPanelPlayerDefault.DrawLandInformationBottom(g, Map, ActiveTerrain);

            MenuHelper.DrawDownArrow(g);
        }
    }
}
