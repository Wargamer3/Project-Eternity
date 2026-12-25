using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelConfirmCreatureSummonBattle : ActionPanelSorcererStreet
    {
        private const string PanelName = "ConfirmCreatureSummonBattle";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private CreatureCard SelectedCard;
        private TerrainSorcererStreet InvadedTerritory;
        private double AITimer;

        private int CursorIndex;
        private bool WaitingForSacrifices;
        private readonly List<Card> ListSacrifice;

        public ActionPanelConfirmCreatureSummonBattle(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            ListSacrifice = new List<Card>();
        }

        public ActionPanelConfirmCreatureSummonBattle(SorcererStreetMap Map, int ActivePlayerIndex, CreatureCard SelectedCard, TerrainSorcererStreet InvadedTerritory)
            : base(PanelName, Map, false)
        {
            this.InvadedTerritory = InvadedTerritory;
            ListSacrifice = new List<Card>();
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.SelectedCard = SelectedCard;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void OnSelect()
        {
            CursorIndex = 0;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (WaitingForSacrifices)
            {
                WaitingForSacrifices = false;
                AITimer = 0;
                if (ListSacrifice.Count > 0)
                {
                    FinishPhase();
                }
                return;
            }

            if (ActivePlayer.IsAIControlled())
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;

                if (AITimer >= 1)
                {
                    FinishPhase();
                }
                return;
            }

            if (InputHelper.InputConfirmPressed())
            {
                if (CursorIndex == 0)
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    FinishPhase();
                }
                else if (CursorIndex == 1)
                {
                    SorcererStreetAudio.PlayMenuCancel(Map);
                    RemoveFromPanelList(this);
                }
            }
            else if (InputHelper.InputUpPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                ++CursorIndex;
                if (CursorIndex > 1)
                {
                    CursorIndex = 0;
                }
            }
            else if (InputHelper.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                --CursorIndex;
                if (CursorIndex < 0)
                {
                    CursorIndex = 1;
                }
            }
        }

        public void FinishPhase()
        {
            int SacrificeCost = ActionPanelCreatureSummon.GetSummonDiscardCount(Map, SelectedCard);
            if (ListSacrifice.Count < SacrificeCost)
            {
                WaitingForSacrifices = true;
                AddToPanelListAndSelect(new ActionPanelSummonSacrifices(Map, ActivePlayer, SelectedCard, SacrificeCost, ListSacrifice));
                return;
            }

            ActionPanelCreatureSummon.PayCreatureSummon(Map, ActivePlayer, SelectedCard, ListSacrifice, out CreatureCard InvadingCreature);
            Map.ListActionMenuChoice.RemoveAllActionPanels();
            if (InvadedTerritory != Map.GetTerrain(ActivePlayer.GamePiece.Position))
            {
                AddToPanelListAndSelect(new ActionPanelSpellInvasion(Map, new SpellInvasion(ActivePlayer, InvadingCreature, null, InvadedTerritory, true)));
                return;
            }

            AddToPanelListAndSelect(new ActionPanelBattleIntroPhase(Map, ActivePlayerIndex, InvadingCreature));
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            InvadedTerritory = Map.GetTerrain(ActivePlayer.GamePiece.Position);
            string CardType = BR.ReadString();
            string CardPath = BR.ReadString();
            foreach (Card HandCard in ActivePlayer.ListCardInHand)
            {
                if (HandCard.CardType == CardType && HandCard.Path == CardPath)
                {
                    SelectedCard = (CreatureCard)HandCard;
                    break;
                }
            }

            Map.GlobalSorcererStreetBattleContext.SelfCreature.Creature = SelectedCard;
            ActivePlayer.ListCardInHand.Remove(SelectedCard);
            ActivePlayer.Gold -= ActivePlayer.GetFinalCardCost(SelectedCard, Map);
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            BW.AppendString(SelectedCard.CardType);
            BW.AppendString(SelectedCard.Path);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelConfirmCreatureSummonBattle(Map);
        }

        private void DrawIntro(CustomSpriteBatch g)
        {//Spin card from the left
        }

        private void DrawOutro(CustomSpriteBatch g)
        {//Spin card to its place in the hand
        }

        public override void Draw(CustomSpriteBatch g)
        {
            SelectedCard.DrawCard(g);
            SelectedCard.DrawCardInfo(g, Map.Symbols, Map.fntMenuText, ActivePlayer, 0, 0, Map);
            MenuHelper.DrawConfirmationWindow(g, Map.fntMenuText, "Summon this creature?", CursorIndex);
        }
    }
}
