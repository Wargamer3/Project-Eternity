using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelCardPrizePhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "CardPrizePhase";
        private const int CardsPerRow = 7;
        private const int ShownRowCount = 2;
        private const int CardSpacingX = 156;
        private const int CardSpacingY = 220;
        private const int CardWidth = 140;

        private Player RewardedPlayer;
        private readonly List<CardInfo> ListPrizeCard;
        private readonly List<CardInfo> ListNewPrizeCard;
        private readonly VisibleCardIllustrations CardIllustrations;
        private int CursorIndex;
        private int FirstShownRow;
        private bool ShowCardInfo;

        public ActionPanelCardPrizePhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            ListPrizeCard = new List<CardInfo>();
            ListNewPrizeCard = new List<CardInfo>();
            CardIllustrations = new VisibleCardIllustrations(Map.Content);
        }

        public ActionPanelCardPrizePhase(SorcererStreetMap Map, Player RewardedPlayer, List<Card> ListGivenCard, List<Card> ListNewCard)
            : base(PanelName, Map, false)
        {
            this.RewardedPlayer = RewardedPlayer;
            ListPrizeCard = new List<CardInfo>();
            ListNewPrizeCard = new List<CardInfo>();
            CardIllustrations = new VisibleCardIllustrations(Map.Content);

            foreach (Card GivenCard in ListGivenCard)
            {
                CardInfo OwnedCard = RewardedPlayer.Inventory.GlobalBook.DicCardsByType[GivenCard.CardType][GivenCard.Path];
                ListPrizeCard.Add(OwnedCard);
                if (ListNewCard.Contains(GivenCard))
                {
                    ListNewPrizeCard.Add(OwnedCard);
                }
            }
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (InputHelper.InputLeftPressed())
            {
                MoveCursorInRow(-1);
            }
            else if (InputHelper.InputRightPressed())
            {
                MoveCursorInRow(1);
            }
            else if (InputHelper.InputUpPressed())
            {
                MoveCursorToRow(-1);
            }
            else if (InputHelper.InputDownPressed())
            {
                MoveCursorToRow(1);
            }
            else if (InputHelper.InputCommand1Pressed())
            {
                ShowCardInfo = !ShowCardInfo;
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                RemoveFromPanelList(this);
            }
        }

        private void MoveCursorInRow(int Direction)
        {
            int RowStart = CursorIndex / CardsPerRow * CardsPerRow;
            int RowCardCount = Math.Min(CardsPerRow, ListPrizeCard.Count - RowStart);
            int Column = (CursorIndex - RowStart + Direction + RowCardCount) % RowCardCount;

            CursorIndex = RowStart + Column;
            SorcererStreetAudio.PlayMenuCursor(Map);
        }

        private void MoveCursorToRow(int Direction)
        {
            int RowIndex = CursorIndex / CardsPerRow + Direction;
            int RowCount = (ListPrizeCard.Count + CardsPerRow - 1) / CardsPerRow;
            if (RowIndex < 0 || RowIndex >= RowCount)
            {
                return;
            }

            CursorIndex = Math.Min(RowIndex * CardsPerRow + CursorIndex % CardsPerRow, ListPrizeCard.Count - 1);
            if (RowIndex < FirstShownRow)
            {
                FirstShownRow = RowIndex;
            }
            else if (RowIndex >= FirstShownRow + ShownRowCount)
            {
                FirstShownRow = RowIndex - ShownRowCount + 1;
            }

            SorcererStreetAudio.PlayMenuCursor(Map);
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            RewardedPlayer = Map.ListAllPlayer[BR.ReadInt32()];
            CursorIndex = BR.ReadInt32();
            FirstShownRow = BR.ReadInt32();
            ShowCardInfo = BR.ReadBoolean();

            ListPrizeCard.Clear();
            ListNewPrizeCard.Clear();
            int PrizeCardCount = BR.ReadInt32();
            for (int C = 0; C < PrizeCardCount; ++C)
            {
                string CardType = BR.ReadString();
                string CardPath = BR.ReadString();
                CardInfo OwnedCard = RewardedPlayer.Inventory.GlobalBook.DicCardsByType[CardType][CardPath];
                ListPrizeCard.Add(OwnedCard);
                if (BR.ReadBoolean())
                {
                    ListNewPrizeCard.Add(OwnedCard);
                }
            }
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(Map.ListAllPlayer.IndexOf(RewardedPlayer));
            BW.AppendInt32(CursorIndex);
            BW.AppendInt32(FirstShownRow);
            BW.AppendBoolean(ShowCardInfo);

            BW.AppendInt32(ListPrizeCard.Count);
            foreach (CardInfo PrizeCard in ListPrizeCard)
            {
                BW.AppendString(PrizeCard.Card.CardType);
                BW.AppendString(PrizeCard.Card.Path);
                BW.AppendBoolean(ListNewPrizeCard.Contains(PrizeCard));
            }
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCardPrizePhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;

            MenuHelper.DrawInfoBand(g, (int)(36 * Ratio), (int)(62 * Ratio));
            float TopTextY = 51 * Ratio;
            g.DrawString(Map.fntMenuText, RewardedPlayer.Name, new Vector2(115 * Ratio, TopTextY), Color.White);
            g.DrawString(Map.fntMenuText, "Prize " + ListPrizeCard.Count + " cards", new Vector2(265 * Ratio, TopTextY), Color.White);

            Card SelectedCard = ListPrizeCard[CursorIndex].Card;
            if (ShowCardInfo)
            {
                SelectedCard.DrawCard(g);
                SelectedCard.DrawCardInfo(g, Map.Symbols, Map.fntMenuText, RewardedPlayer, 0, 0, Map);
            }
            else
            {
                DrawPrizeCards(g, Ratio);
            }

            MenuHelper.DrawInfoBand(g, (int)(622 * Ratio), (int)(62 * Ratio));
            float BottomTextY = 637 * Ratio;
            g.DrawString(Map.fntMenuText, SelectedCard.Name, new Vector2(115 * Ratio, BottomTextY), Color.White);
            int IconSize = (int)(32 * Ratio);
            float IconX = 429 * Ratio;
            foreach (Texture2D ActiveIcon in SelectedCard.GetIcons(Map.Symbols))
            {
                g.Draw(ActiveIcon, new Rectangle((int)IconX, (int)BottomTextY, IconSize, IconSize), Color.White);
                IconX += 75 * Ratio;
            }

            float HintX = MenuHelper.DrawButtonHintRightAligned(g, Map.fntMenuText, MenuHelper.ButtonHints.Confirm, "End", 1165 * Ratio, BottomTextY);
            MenuHelper.DrawButtonHintRightAligned(g, Map.fntMenuText, MenuHelper.ButtonHints.Command, "Card Info", HintX - 20 * Ratio, BottomTextY);
        }

        private void DrawPrizeCards(CustomSpriteBatch g, float Ratio)
        {
            int FirstShownCard = FirstShownRow * CardsPerRow;
            int LastShownCard = Math.Min(ListPrizeCard.Count, FirstShownCard + CardsPerRow * ShownRowCount);
            for (int C = FirstShownCard; C < LastShownCard; ++C)
            {
                int SlotIndex = C - FirstShownCard;
                Vector2 CardPosition = new Vector2((96 + CardSpacingX * (SlotIndex % CardsPerRow)) * Ratio, (155 + CardSpacingY * (SlotIndex / CardsPerRow)) * Ratio);
                DrawPrizeCard(g, ListPrizeCard[C], CardPosition, Ratio);
            }

            int CursorSlotIndex = CursorIndex - FirstShownCard;
            Vector2 CursorPosition = new Vector2((92 + CardSpacingX * (CursorSlotIndex % CardsPerRow)) * Ratio, (256 + CardSpacingY * (CursorSlotIndex / CardsPerRow)) * Ratio);
            MenuHelper.DrawFingerIcon(g, new Vector2(CursorPosition.X - 64 * Ratio, CursorPosition.Y - 16 * Ratio), Ratio);
        }

        private void DrawPrizeCard(CustomSpriteBatch g, CardInfo PrizeCard, Vector2 CardPosition, float Ratio)
        {
            Texture2D sprCard = CardIllustrations.LoadIllustration(PrizeCard.Card);
            int DrawnCardWidth = (int)(CardWidth * Ratio);
            int DrawnCardHeight = DrawnCardWidth * sprCard.Height / sprCard.Width;
            g.Draw(sprCard, new Rectangle((int)CardPosition.X, (int)CardPosition.Y, DrawnCardWidth, DrawnCardHeight), Color.White);

            if (ListNewPrizeCard.Contains(PrizeCard))
            {
                MenuHelper.DrawNewCardBadge(g, new Vector2(CardPosition.X - 6 * Ratio, CardPosition.Y - 6 * Ratio), Ratio);
            }

            Vector2 QuantityPosition = new Vector2(CardPosition.X + DrawnCardWidth - 4 * Ratio, CardPosition.Y + DrawnCardHeight - Map.fntMenuText.LineSpacing);
            g.DrawStringRightAlignedBackground(Map.fntMenuText, "x" + PrizeCard.QuantityOwned, QuantityPosition, Color.White, GameScreen.sprPixel, Color.FromNonPremultiplied(0, 0, 0, 160));
        }
    }
}
