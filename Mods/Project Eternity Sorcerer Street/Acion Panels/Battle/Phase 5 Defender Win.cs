using System;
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
        private bool WaitingForBattleMessages;
        private bool WaitingForTollQuotes;

        public ActionPanelBattleDefenderWinPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            this.Map = Map;
        }

        public override void OnSelect()
        {
            BattleCreatureInfo Invader = Map.GlobalSorcererStreetBattleContext.InvaderCreature;
            ActivePlayer = Map.ListPlayer[Invader.PlayerIndex];
            bool InvaderSurvived = Invader.Creature.CurrentHP > 0;
            if (Map.ActiveSpellInvasion != null)
            {
                Map.ActiveSpellInvasion.ApplyOutcome(Map);
                ShowInvaderLostMessage(Invader, InvaderSurvived, out _);
            }
            else
            {
                BattleCreatureRelocation.SendSurvivingInvaderToHand(Invader);
                BattleCreatureRelocation.RelocateDisplacedCreatures(Map);
                bool BattleQuoteShown = ActionPanelBattleResultPhase.ShowBoardResultQuote(Map);
                ShowInvaderLostMessage(Invader, InvaderSurvived, out bool InvaderLostMessageShown);
                WaitingForBattleMessages = BattleQuoteShown || InvaderLostMessageShown;
                if (!WaitingForBattleMessages)
                {
                    ShowTollQuotesOrPay();
                }
            }
        }

        private void ShowInvaderLostMessage(BattleCreatureInfo Invader, bool InvaderSurvived, out bool MessageShown)
        {
            MessageShown = InvaderSurvived && Invader.Creature.CurrentHP <= 0 && Invader.ExitDestination == SorcererStreetBattleContext.BattleExitDestinations.Hand;
            if (MessageShown)
            {
                string LostMessage = Invader.Owner.Name + "'s\n" + Invader.Creature.Name + "\ncould not return to the hand\nand was destroyed.";
                AddToPanelListAndSelect(new ActionPanelSystemMessage(Map, Invader.PlayerIndex, LostMessage, null));
            }
        }

        private void ShowTollQuotesOrPay()
        {
            if (Map.GlobalSorcererStreetBattleContext.AttackerActsAgain)
            {
                return;
            }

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
            if (WaitingForBattleMessages)
            {
                WaitingForBattleMessages = false;
                ShowTollQuotesOrPay();
                return;
            }

            if (WaitingForTollQuotes)
            {
                WaitingForTollQuotes = false;
                ActionPanelPayTollPhase.PayToll(Map, ActivePlayer, Map.GlobalSorcererStreetBattleContext.BattleTerritory, TollPaid);
                return;
            }

            if (ActivePlayer.IsAIControlled())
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
            float Ratio = Constants.Height / 720f;
            MenuHelper.DrawBorderlessBox(g, new Vector2(305, 463) * Ratio, Convert.ToInt32(670 * Ratio), Convert.ToInt32(132 * Ratio));

            bool IsSpellInvasion = Map.ActiveSpellInvasion != null;
            bool PaysToll = !IsSpellInvasion && !Map.GlobalSorcererStreetBattleContext.AttackerActsAgain;
            string ResultTitle = "Toll";
            if (IsSpellInvasion)
            {
                ResultTitle = "Invasion ended";
            }
            else if (!PaysToll)
            {
                ResultTitle = "The attacker may act again";
            }

            g.DrawStringCentered(Map.fntMenuText, ResultTitle, new Vector2(640, 497) * Ratio, Color.White);
            g.DrawStringCentered(Map.fntMenuText, Map.GlobalSorcererStreetBattleContext.InvaderCreature.Owner.Name, new Vector2(474, 532) * Ratio, Color.White);
            g.DrawStringCentered(Map.fntMenuText, Map.GlobalSorcererStreetBattleContext.DefenderCreature.Owner.Name, new Vector2(806, 532) * Ratio, Color.White);
            if (PaysToll)
            {
                g.DrawStringCentered(Map.fntMenuText, "-" + TollPaid, new Vector2(466, 568) * Ratio, Color.White);
                g.DrawStringCentered(Map.fntMenuText, "+" + TollPaid, new Vector2(814, 568) * Ratio, Color.White);
                MenuHelper.DrawRightArrow(g, new Vector2(640, 532) * Ratio);
            }

            MenuHelper.DrawConfirmIcon(g, new Vector2(625, 550) * Ratio);
        }
    }
}
