using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelSellTerritoryConfirm: ActionPanelSorcererStreet
    {
        private const string PanelName = "SellTerritoryConfirm";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private double AITimer;
        private TerrainSorcererStreet ActiveTerrain;

        private int CursorIndex;

        public ActionPanelSellTerritoryConfirm(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelSellTerritoryConfirm(SorcererStreetMap Map, int ActivePlayerIndex, TerrainSorcererStreet ActiveTerrain)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.ActiveTerrain = ActiveTerrain;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void OnSelect()
        {
            CursorIndex = 0;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!ActivePlayer.IsPlayerControlled)
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer >= 1)
                {
                    SellTerritory();
                    RemoveFromPanelList(this);
                    AddToPanelListAndSelect(new ActionPanelLandChainUpdate(Map));
                }

                return;
            }

            if (ActiveInputManager.InputConfirmPressed())
            {
                if (CursorIndex == 0)
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    SellTerritory();
                    RemoveFromPanelList(this);
                    AddToPanelListAndSelect(new ActionPanelLandChainUpdate(Map));
                }
                else if (CursorIndex == 1)
                {
                    SorcererStreetAudio.PlayMenuCancel(Map);
                    RemoveFromPanelList(this);
                }
            }
            else if (ActiveInputManager.InputUpPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                ++CursorIndex;
                if (CursorIndex > 1)
                {
                    CursorIndex = 0;
                }

                if (Map.OnlineClient != null)
                {
                    Map.OnlineClient.Host.Send(new UpdateMenuScriptClient(this));
                }
            }
            else if (ActiveInputManager.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                --CursorIndex;
                if (CursorIndex < 0)
                {
                    CursorIndex = 1;
                }

                if (Map.OnlineClient != null)
                {
                    Map.OnlineClient.Host.Send(new UpdateMenuScriptClient(this));
                }
            }
        }

        private void SellTerritory()
        {
            ActivePlayer.Gold += ActiveTerrain.CurrentValue;
            Map.RemoveSummonedCreature(ActiveTerrain);
            ActiveTerrain.LandLevel = 1;
            Map.RefreshLandBorders();
            Map.UpdateTotalMagic();
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void ExecuteUpdate(byte[] ArrayUpdateData)
        {
            CursorIndex = ArrayUpdateData[0];
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
        }

        public override byte[] DoWriteUpdate()
        {
            return new byte[] { (byte)CursorIndex };
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSellTerritoryConfirm(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            float WindowX = 360 * Ratio;
            float WindowY = 305 * Ratio;
            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
            MenuHelper.DrawBox(g, new Vector2(WindowX, WindowY), (int)(560 * Ratio), (int)(221 * Ratio));

            g.DrawString(Map.fntMenuText, "Give up this land for " + ActiveTerrain.CurrentValue + "G?", new Vector2(WindowX + 40 * Ratio, WindowY + 24 * Ratio), Color.White);
            g.DrawString(Map.fntMenuText, "Yes", new Vector2(WindowX + 70 * Ratio, WindowY + 60 * Ratio), Color.White);
            g.DrawString(Map.fntMenuText, "No", new Vector2(WindowX + 70 * Ratio, WindowY + 96 * Ratio), Color.White);
            g.DrawString(Map.fntMenuText, "If you give up this land, your magic", new Vector2(WindowX + 40 * Ratio, WindowY + 132 * Ratio), Color.White);
            g.DrawString(Map.fntMenuText, "will become " + (ActivePlayer.Gold + ActiveTerrain.CurrentValue) + "G.", new Vector2(WindowX + 40 * Ratio, WindowY + 168 * Ratio), Color.White);
            MenuHelper.DrawFingerIcon(g, new Vector2(WindowX - 26 * Ratio, WindowY + (60 + 36 * CursorIndex) * Ratio), Ratio);
        }
    }
}
