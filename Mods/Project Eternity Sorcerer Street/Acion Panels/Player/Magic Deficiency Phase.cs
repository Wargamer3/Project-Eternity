using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelMagicDeficiencyPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "MagicDeficiencyPhase";
        private const int SellSymbolsChoice = 0;
        private const int GiveUpTerritoryChoice = 1;

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private double AITimer;

        public ActionPanelMagicDeficiencyPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelMagicDeficiencyPhase(SorcererStreetMap Map, int ActivePlayerIndex)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void OnSelect()
        {
            AITimer = 0;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ActivePlayer.Gold >= 0)
            {
                Map.EndPlayerPhase();
                return;
            }

            bool HasTerritory = ActivePlayer.ListSummonedCreature.Count > 0;
            bool HasSymbols = Map.SymbolEconomy.GetHoldingCount(ActivePlayer) > 0;
            if (!HasTerritory && !HasSymbols)
            {
                RemoveAllActionPanels();
                AddToPanelListAndSelect(new ActionPanelBankruptPhase(Map, ActivePlayerIndex));
                return;
            }

            if (!ActivePlayer.IsPlayerControlled)
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer >= 0.5)
                {
                    AITimer = 0;
                    SorcererStreetAudio.PlayMenuConfirm(Map);

                    if (HasSymbols)
                    {
                        AddToPanelListAndSelect(new ActionPanelSymbolShop(Map, ActivePlayerIndex));
                    }
                    else
                    {
                        AddToPanelListAndSelect(new ActionPanelSellTerritory(Map, ActivePlayerIndex));
                    }
                }

                return;
            }

            if (ActiveInputManager.InputConfirmPressed())
            {
                if (ActionMenuCursor == GiveUpTerritoryChoice && HasTerritory)
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    AddToPanelListAndSelect(new ActionPanelSellTerritory(Map, ActivePlayerIndex));
                }
                else if (ActionMenuCursor == SellSymbolsChoice && HasSymbols)
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    AddToPanelListAndSelect(new ActionPanelSymbolShop(Map, ActivePlayerIndex));
                }
                else
                {
                    SorcererStreetAudio.PlayMenuCancel(Map);
                }
            }
            else if (ActiveInputManager.InputUpPressed() || ActiveInputManager.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                if (ActionMenuCursor == GiveUpTerritoryChoice)
                {
                    ActionMenuCursor = SellSymbolsChoice;
                }
                else
                {
                    ActionMenuCursor = GiveUpTerritoryChoice;
                }

                if (Map.OnlineClient != null)
                {
                    Map.OnlineClient.Host.Send(new UpdateMenuScriptClient(this));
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

        public override void ExecuteUpdate(byte[] ArrayUpdateData)
        {
            ActionMenuCursor = ArrayUpdateData[0];
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
        }

        public override byte[] DoWriteUpdate()
        {
            return new byte[] { (byte)ActionMenuCursor };
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelMagicDeficiencyPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            float WindowX = 465 * Ratio;
            float WindowY = 426 * Ratio;
            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
            MenuHelper.DrawBox(g, new Vector2(WindowX, WindowY), (int)(350 * Ratio), (int)(149 * Ratio));

            Color TerritoryColor = Color.White;
            if (ActivePlayer.ListSummonedCreature.Count == 0)
            {
                TerritoryColor = Color.Gray;
            }

            Color SymbolsColor = Color.White;
            if (Map.SymbolEconomy.GetHoldingCount(ActivePlayer) == 0)
            {
                SymbolsColor = Color.Gray;
            }

            g.DrawString(Map.fntMenuText, "Insufficient magic", new Vector2(WindowX + 40 * Ratio, WindowY + 24 * Ratio), Color.White);
            g.DrawString(Map.fntMenuText, "Give up symbols", new Vector2(WindowX + 70 * Ratio, WindowY + 60 * Ratio), SymbolsColor);
            g.DrawString(Map.fntMenuText, "Give up territory", new Vector2(WindowX + 70 * Ratio, WindowY + 96 * Ratio), TerritoryColor);
            MenuHelper.DrawFingerIcon(g, new Vector2(WindowX - 26 * Ratio, WindowY + (60 + 36 * ActionMenuCursor) * Ratio), Ratio);
        }
    }
}
