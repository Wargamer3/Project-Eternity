using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.LifeSimScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The cards a victory gives a choice of. The sorcerer takes one of them.
    /// </summary>
    public sealed class WonCardScreen : GameScreen
    {
        private static readonly Color BackgroundColor = Color.FromNonPremultiplied(24, 20, 34, 236);
        private static readonly Color CursorColor = new Color(255, 214, 110);
        // The key that closed the match is often pressed once more.
        private const double ReadingSeconds = 0.8d;

        // Measured on a screen 1080 pixels high.
        private const int TitleX = 96;
        private const int TitleY = 90;
        private const int CardX = 96;
        private const int CardY = 280;
        private const int CardWidth = 288;
        private const int CardHeight = 360;
        private const int CardStep = 330;
        private const int CursorBorder = 7;
        private const int InfoX = 1170;
        private const int InfoY = 200;
        private const int CopyY = 660;
        private const int HintY = 960;

        private readonly string Title;
        // Where the cards come from, for the journal.
        private readonly string SourceName;
        private readonly List<Card> ListOfferedCard;
        private readonly Sorcerer Winner;
        private readonly PlayerOverseer Reader;
        private readonly Player InfoReader;
        private readonly ScreenScale Scale;
        private int CursorIndex;
        private double ShownSeconds;
        private bool HasTaken;
        private SpriteFont fntTitle;
        private SpriteFont fntText;
        private FMODSound sndMove;
        private FMODSound sndConfirm;

        public WonCardScreen(string Title, string SourceName, List<Card> ListOfferedCard, Sorcerer Winner, PlayerOverseer Reader)
        {
            this.Title = Title;
            this.SourceName = SourceName;
            this.ListOfferedCard = ListOfferedCard;
            this.Winner = Winner;
            this.Reader = Reader;
            InfoReader = new Player(string.Empty, Winner.Name, false);
            Scale = new ScreenScale();
        }

        public override void Load()
        {
            fntTitle = Content.Load<SpriteFont>("Fonts/Arial30");
            fntText = Content.Load<SpriteFont>("Fonts/Arial18");
            sndMove = new FMODSound(FMODSystem, "Content/SFX/Selection.mp3");
            sndConfirm = new FMODSound(FMODSystem, "Content/SFX/Confirm.mp3");
            foreach (Card OfferedCard in ListOfferedCard)
            {
                OfferedCard.LoadMissingCardAssets(Content);
            }
        }

        public override void Unload()
        {
            SoundSystem.ReleaseSound(sndMove);
            SoundSystem.ReleaseSound(sndConfirm);
        }

        public override void Update(GameTime gameTime)
        {
            if (HasTaken)
            {
                // The world updates in the same frame as the screen that leaves, and the key would mean something else there: the screen stays for one more.
                Reader.EndKeys();
                RemoveScreen(this);
                return;
            }

            ShownSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            int PreviousCursorIndex = CursorIndex;
            if (InputHelper.InputLeftPressed() && CursorIndex > 0)
            {
                CursorIndex--;
            }
            else if (InputHelper.InputRightPressed() && CursorIndex < ListOfferedCard.Count - 1)
            {
                CursorIndex++;
            }

            bool IsPointing = false;
            for (int C = 0; C < ListOfferedCard.Count; C++)
            {
                if (GetCardBounds(C).Contains(MouseHelper.MouseStateCurrent.Position))
                {
                    IsPointing = true;
                    CursorIndex = C;
                }
            }

            if (CursorIndex != PreviousCursorIndex)
            {
                sndMove.Play();
            }

            if (ShownSeconds >= ReadingSeconds && (KeyboardHelper.InputConfirmPressed() || KeyboardHelper.KeyPressed(Keys.Enter) || (IsPointing && MouseHelper.InputLeftButtonPressed())))
            {
                TakeCard(ListOfferedCard[CursorIndex]);
            }
        }

        private void TakeCard(Card TakenCard)
        {
            sndConfirm.Play();
            Winner.ReceiveCard(TakenCard.CardType + "/" + TakenCard.Path, 1);
            Winner.Body.Logs.AddLog("You take " + TakenCard.Name + " from " + SourceName + ".");
            HasTaken = true;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), BackgroundColor);
            g.DrawString(fntTitle, Title, Scale.GetPoint(TitleX, TitleY), CursorColor);
            g.DrawString(fntText, "Take one of these cards.", Scale.GetPoint(TitleX, TitleY + 60), Color.White);
            Rectangle BorderBounds = GetCardBounds(CursorIndex);
            BorderBounds.Inflate(Scale.GetLength(CursorBorder), Scale.GetLength(CursorBorder));
            g.Draw(sprPixel, BorderBounds, CursorColor);
            for (int C = 0; C < ListOfferedCard.Count; C++)
            {
                g.Draw(ListOfferedCard[C].sprCard, GetCardBounds(C), Color.White);
                int OwnedCount = Winner.Collection.GetCopyCount(ListOfferedCard[C].CardType, ListOfferedCard[C].Path);
                g.DrawStringCentered(fntText, "You own " + OwnedCount, new Vector2(GetCardBounds(C).Center.X, Scale.GetLength(CopyY)), Color.LightGray);
            }

            // The window of a card has its own place on the screen.
            float InfoOffsetX = Scale.GetLength(InfoX) - Card.InfoWindowX * Constants.Height / 720f;
            float InfoOffsetY = Scale.GetLength(InfoY) - Card.InfoWindowY * Constants.Height / 720f;
            ListOfferedCard[CursorIndex].DrawCardInfo(g, CardSymbols.Symbols, fntTitle, InfoReader, InfoOffsetX, InfoOffsetY);
            g.DrawString(fntText, "Click or Enter: take the card", Scale.GetPoint(TitleX, HintY), Color.LightGray);
        }

        private Rectangle GetCardBounds(int CardIndex)
        {
            return Scale.GetBounds(CardX + CardIndex * CardStep, CardY, CardWidth, CardHeight);
        }
    }
}
