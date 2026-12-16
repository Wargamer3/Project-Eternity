using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelBattleDefenderWinPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "BattleDefenderWin";
        public const string RequirementName = "Sorcerer Street Battle Defender Win";
        private Player ActivePlayer;
        private double AITimer;
        private int TollPaid;
        private bool WaitingForBattleQuote;
        private bool WaitingForTollQuotes;

        public ActionPanelBattleDefenderWinPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            this.Map = Map;
        }

        public override void OnSelect()
        {
            ActivePlayer = Map.ListPlayer[Map.GlobalSorcererStreetBattleContext.InvaderCreature.PlayerIndex];
            if (Map.ActiveSpellInvasion != null)
            {
                Map.ActiveSpellInvasion.ApplyOutcome(Map);
            }
            else
            {
                BattleCreatureRelocation.RelocateDisplacedCreatures(Map);
                WaitingForBattleQuote = ActionPanelBattleResultPhase.ShowBoardResultQuote(Map);
                if (!WaitingForBattleQuote)
                {
                    ShowTollQuotesOrPay();
                }
            }
        }

        private void ShowTollQuotesOrPay()
        {
            TerrainSorcererStreet ActiveTerrain = Map.GlobalSorcererStreetBattleContext.BattleTerritory;
            TollPaid = ActionPanelPayTollPhase.GetToll(ActivePlayer, ActiveTerrain);
            WaitingForTollQuotes = ActionPanelPayTollPhase.ShowTollQuotes(Map, ActivePlayer, ActiveTerrain.PlayerOwner, TollPaid);
            if (!WaitingForTollQuotes)
            {
                ActionPanelPayTollPhase.PayToll(Map, ActivePlayer, ActiveTerrain, TollPaid);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (WaitingForBattleQuote)
            {
                WaitingForBattleQuote = false;
                ShowTollQuotesOrPay();
                return;
            }

            if (WaitingForTollQuotes)
            {
                WaitingForTollQuotes = false;
                ActionPanelPayTollPhase.PayToll(Map, ActivePlayer, Map.GlobalSorcererStreetBattleContext.BattleTerritory, TollPaid);
                return;
            }

            if (!ActivePlayer.IsPlayerControlled)
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer >= 1)
                {
                    RemoveFromPanelList(this);
                    Map.FinishBattleTurn();
                }

                return;
            }

            if (InputHelper.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                RemoveFromPanelList(this);
                Map.FinishBattleTurn();
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActionPanelBattle.ReadPlayerInfo(BR, Map);
            OnSelect();
        }

        public override void DoWrite(ByteWriter BW)
        {
            ActionPanelBattle.WritePlayerInfo(BW, Map);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBattleDefenderWinPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            int Y = Constants.Height - Constants.Height / 4;
            MenuHelper.DrawBorderlessBox(g, new Vector2(Constants.Width / 4, Y), Constants.Width / 2, 170);
            Y += 10;
            bool IsSpellInvasion = Map.ActiveSpellInvasion != null;
            string ResultTitle = "Toll";
            if (IsSpellInvasion)
            {
                ResultTitle = "Invasion ended";
            }

            g.DrawStringMiddleAligned(Map.fntMenuText, ResultTitle, new Vector2(Constants.Width / 2, Y), Color.White);
            Y = Constants.Height - Constants.Height / 5;
            Y += 20;
            g.DrawStringMiddleAligned(Map.fntMenuText, Map.GlobalSorcererStreetBattleContext.InvaderCreature.Owner.Name, new Vector2(Constants.Width / 2 - 120, Y), Color.White);
            g.DrawStringMiddleAligned(Map.fntMenuText, Map.GlobalSorcererStreetBattleContext.DefenderCreature.Owner.Name, new Vector2(Constants.Width / 2 + 120, Y), Color.White);
            Y += 40;
            if (!IsSpellInvasion)
            {
                g.DrawStringMiddleAligned(Map.fntMenuText, "-" + TollPaid, new Vector2(Constants.Width / 2 - 120, Y), Color.White);
                g.DrawStringMiddleAligned(Map.fntMenuText, "+" + TollPaid, new Vector2(Constants.Width / 2 + 120, Y), Color.White);
                MenuHelper.DrawRightArrow(g);
            }

            Y += 10;
            MenuHelper.DrawConfirmIcon(g, new Vector2(Constants.Width / 4 + Constants.Width / 2 - 90, Y - 40));
        }
    }
}
