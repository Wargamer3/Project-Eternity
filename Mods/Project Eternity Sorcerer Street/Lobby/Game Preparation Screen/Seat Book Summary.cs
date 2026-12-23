using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Shows the book of every seat of the waiting room: its name, its number of creatures, items and spells, and if it can be played.
    /// </summary>
    public class SeatBookSummary
    {
        private const int TypeCountY = 32;
        private const int TypeIconHeight = 24;
        private const int TypeCountSpacing = 30;
        private const int CardCountY = 64;

        private static readonly Color ProblemColor = Color.FromNonPremultiplied(255, 170, 150, 255);

        private readonly SorcererStreetRoomInformations Room;
        private readonly SpriteFont fntText;
        private readonly Rectangle FirstSeatArea;

        public SeatBookSummary(SorcererStreetRoomInformations Room, SpriteFont fntText, Rectangle FirstSeatArea)
        {
            this.Room = Room;
            this.fntText = fntText;
            this.FirstSeatArea = FirstSeatArea;
        }

        public void Draw(CustomSpriteBatch g)
        {
            g.End();
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise);

            for (int P = 0; P < Room.ListRoomPlayer.Count; ++P)
            {
                OnlinePlayerBase SeatPlayer = Room.ListRoomPlayer[P];
                if (SeatPlayer != null && SeatPlayer.OnlinePlayerType != OnlinePlayerBase.PlayerTypeNA)
                {
                    Rectangle SeatArea = new Rectangle(FirstSeatArea.X + P * FirstSeatArea.Width, FirstSeatArea.Y, FirstSeatArea.Width, FirstSeatArea.Height);
                    DrawBook(g, ((Player)SeatPlayer).Inventory.ActiveBook, SeatArea);
                }
            }

            g.End();
            g.Begin();
        }

        private void DrawBook(CustomSpriteBatch g, CardBook SeatBook, Rectangle SeatArea)
        {
            DrawFittedText(g, SeatBook.BookName, SeatArea.Y, SeatArea, Color.White);
            DrawTypeCounts(g, SeatBook, SeatArea);
            DrawCardCount(g, SeatBook, SeatArea);
        }

        private void DrawTypeCounts(CustomSpriteBatch g, CardBook SeatBook, Rectangle SeatArea)
        {
            Texture2D[] ArrayIcon = new Texture2D[] { CardSymbols.Symbols.sprCreature, CardSymbols.Symbols.sprItemsWeapon, CardSymbols.Symbols.sprSpellsSingle };
            string[] ArrayCount = new string[] { SeatBook.GetCreatureCardCount().ToString(), SeatBook.GetItemCardCount().ToString(), SeatBook.GetSpellCardCount().ToString() };

            float TotalWidth = TypeCountSpacing * (ArrayIcon.Length - 1);
            for (int I = 0; I < ArrayIcon.Length; ++I)
            {
                TotalWidth += GetIconWidth(ArrayIcon[I]) + fntText.MeasureString(ArrayCount[I]).X;
            }

            float DrawX = MathF.Truncate(SeatArea.Center.X - TotalWidth / 2);
            float DrawY = SeatArea.Y + TypeCountY;
            for (int I = 0; I < ArrayIcon.Length; ++I)
            {
                float IconScale = TypeIconHeight / Convert.ToSingle(ArrayIcon[I].Height);
                g.Draw(ArrayIcon[I], new Vector2(DrawX, DrawY), null, Color.White, 0f, Vector2.Zero, IconScale, SpriteEffects.None, 0f);
                DrawX += GetIconWidth(ArrayIcon[I]);

                g.DrawString(fntText, ArrayCount[I], new Vector2(DrawX, DrawY), Color.White);
                DrawX += fntText.MeasureString(ArrayCount[I]).X + TypeCountSpacing;
            }
        }

        private static float GetIconWidth(Texture2D sprIcon)
        {
            return MathF.Truncate(sprIcon.Width * TypeIconHeight / Convert.ToSingle(sprIcon.Height)) + 6;
        }

        private void DrawCardCount(CustomSpriteBatch g, CardBook SeatBook, Rectangle SeatArea)
        {
            string CardCountText = SeatBook.TotalCards + "/" + CardBook.PlayableCardCount + " cards";
            Color CardCountColor = Color.White;
            int RefusedCardCount = GetRefusedCardCount(SeatBook);
            if (RefusedCardCount > 0)
            {
                CardCountText += ", " + RefusedCardCount + " not allowed";
                CardCountColor = ProblemColor;
            }
            else if (SeatBook.TotalCards != CardBook.PlayableCardCount)
            {
                CardCountColor = ProblemColor;
            }

            DrawFittedText(g, CardCountText, SeatArea.Y + CardCountY, SeatArea, CardCountColor);
        }

        private int GetRefusedCardCount(CardBook SeatBook)
        {
            int RefusedCardCount = 0;
            foreach (CardInfo BookCard in SeatBook.ListCard)
            {
                if (!Room.IsCardAllowed(BookCard.Card))
                {
                    RefusedCardCount += BookCard.QuantityOwned;
                }
            }

            return RefusedCardCount;
        }

        private void DrawFittedText(CustomSpriteBatch g, string Text, float TextY, Rectangle SeatArea, Color TextColor)
        {
            Vector2 TextSize = fntText.MeasureString(Text);
            float TextScale = Math.Min(1f, (SeatArea.Width - TypeCountSpacing) / TextSize.X);
            Vector2 Position = new Vector2(MathF.Truncate(SeatArea.Center.X - TextSize.X * TextScale / 2), TextY);
            g.DrawString(fntText, Text, Position, TextColor, 0f, Vector2.Zero, TextScale, SpriteEffects.None, 0f);
        }
    }
}
