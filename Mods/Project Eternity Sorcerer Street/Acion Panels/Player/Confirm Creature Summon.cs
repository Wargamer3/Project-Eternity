using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelConfirmCreatureSummon : ActionPanelSorcererStreet
    {
        private const string PanelName = "ConfirmCreatureSummon";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private double AITimer;
        private CreatureCard SelectedCard;
        private TerrainSorcererStreet SummonedTerritory;

        private int CursorIndex;
        private bool WaitingForSacrifices;
        private readonly List<Card> ListSacrifice;

        public ActionPanelConfirmCreatureSummon(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            ListSacrifice = new List<Card>();
        }

        public ActionPanelConfirmCreatureSummon(SorcererStreetMap Map, int ActivePlayerIndex, CreatureCard SelectedCard, TerrainSorcererStreet SummonedTerritory)
            : base(PanelName, Map, false)
        {
            this.SummonedTerritory = SummonedTerritory;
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
                    UseCard();
                }
                return;
            }

            if (ActivePlayer.IsAIControlled())
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;

                if (AITimer >= 1)
                {
                    UseCard();
                }
                return;
            }

            if (ActiveInputManager.InputConfirmPressed())
            {
                if (CursorIndex == 0)
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    UseCard();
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

        private void UseCard()
        {
            int SacrificeCost = ActionPanelCreatureSummon.GetSummonDiscardCount(Map, SelectedCard);
            if (ListSacrifice.Count < SacrificeCost)
            {
                WaitingForSacrifices = true;
                AddToPanelListAndSelect(new ActionPanelSummonSacrifices(Map, ActivePlayer, SelectedCard, SacrificeCost, ListSacrifice));
                return;
            }

            AddToPanelListAndSelect(new ActionPanelCreatureSummon(Map, ActivePlayerIndex, SelectedCard, SummonedTerritory, ListSacrifice));
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            SummonedTerritory = Map.GetTerrain(ActivePlayer.GamePiece.Position);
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
        }

        public override void ExecuteUpdate(byte[] ArrayUpdateData)
        {
            CursorIndex = ArrayUpdateData[0];
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            BW.AppendString(SelectedCard.CardType);
            BW.AppendString(SelectedCard.Path);
        }

        public override byte[] DoWriteUpdate()
        {
            return new byte[] { (byte)CursorIndex };
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelConfirmCreatureSummon(Map);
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
