using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.LifeSimScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// What a Cepter offers over the world: a duel, and what each one plays for.
    /// </summary>
    public sealed class DuelOfferScreen : GameScreen
    {
        private static readonly Color PanelColor = Color.FromNonPremultiplied(24, 20, 34, 236);
        private static readonly Color StakeColor = new Color(255, 214, 110);

        // Measured on a screen 1080 pixels high.
        private const int PanelWidth = 1000;
        private const int PanelHeight = 330;
        private const int PanelY = 690;
        private const int Margin = 36;
        private const int LineHeight = 40;
        private const int ButtonWidth = 300;
        private const int ButtonHeight = 54;
        private const int ButtonGap = 24;

        private readonly Duel OfferedDuel;
        private readonly PlayerOverseer Reader;
        private readonly ScreenScale Scale;
        private bool IsRefusing;
        private bool IsAnswered;
        private bool IsAccepted;
        private SpriteFont fntTitle;
        private SpriteFont fntText;
        private FMODSound sndMove;
        private FMODSound sndConfirm;
        private FMODSound sndDeny;

        public DuelOfferScreen(Duel OfferedDuel, PlayerOverseer Reader)
        {
            this.OfferedDuel = OfferedDuel;
            this.Reader = Reader;
            Scale = new ScreenScale();
        }

        public override void Load()
        {
            fntTitle = Content.Load<SpriteFont>("Fonts/Arial30");
            fntText = Content.Load<SpriteFont>("Fonts/Arial18");
            sndMove = new FMODSound(FMODSystem, "Content/SFX/Selection.mp3");
            sndConfirm = new FMODSound(FMODSystem, "Content/SFX/Confirm.mp3");
            sndDeny = new FMODSound(FMODSystem, "Content/SFX/Deny.mp3");
        }

        public override void Unload()
        {
            SoundSystem.ReleaseSound(sndMove);
            SoundSystem.ReleaseSound(sndConfirm);
            SoundSystem.ReleaseSound(sndDeny);
        }

        public override void Update(GameTime gameTime)
        {
            if (IsAnswered)
            {
                Close();
                return;
            }

            bool WasRefusing = IsRefusing;
            if (InputHelper.InputLeftPressed())
            {
                IsRefusing = false;
            }
            else if (InputHelper.InputRightPressed())
            {
                IsRefusing = true;
            }

            bool IsPointing = false;
            if (GetButtonBounds(false).Contains(MouseHelper.MouseStateCurrent.Position))
            {
                IsPointing = true;
                IsRefusing = false;
            }
            else if (GetButtonBounds(true).Contains(MouseHelper.MouseStateCurrent.Position))
            {
                IsPointing = true;
                IsRefusing = true;
            }

            if (IsRefusing != WasRefusing)
            {
                sndMove.Play();
            }

            if (KeyboardHelper.InputCancelPressed() || KeyboardHelper.KeyPressed(Keys.Escape))
            {
                Refuse();
            }
            else if (KeyboardHelper.InputConfirmPressed() || KeyboardHelper.KeyPressed(Keys.Enter) || (IsPointing && MouseHelper.InputLeftButtonPressed()))
            {
                Answer();
            }
        }

        private void Answer()
        {
            if (IsRefusing)
            {
                Refuse();
            }
            else if (OfferedDuel.CanPlay())
            {
                sndConfirm.Play();
                IsAccepted = true;
                IsAnswered = true;
            }
            else
            {
                sndDeny.Play();
            }
        }

        private void Refuse()
        {
            IsAnswered = true;
        }

        // The world updates in the same frame as the screen that leaves, and the key would mean something else there: the screen stays for one more.
        private void Close()
        {
            Reader.EndKeys();
            RemoveScreen(this);
            if (IsAccepted)
            {
                OfferedDuel.Start();
            }
            else
            {
                OfferedDuel.Refuse();
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            Cepter Opponent = OfferedDuel.Opponent.Person;
            int PanelX = Scale.GetCenteredX(PanelWidth);
            g.Draw(sprPixel, new Rectangle(PanelX, Scale.GetLength(PanelY), Scale.GetLength(PanelWidth), Scale.GetLength(PanelHeight)), PanelColor);
            Vector2 LinePosition = new Vector2(PanelX + Scale.GetLength(Margin), Scale.GetLength(PanelY + Margin));
            g.DrawString(fntTitle, Opponent.Name, LinePosition, Color.White);
            LinePosition.Y += Scale.GetLength(LineHeight + 16);
            g.DrawString(fntText, Opponent.Offer, LinePosition, Color.White);
            LinePosition.Y += Scale.GetLength(LineHeight + 4);
            g.DrawString(fntText, "If you win: " + Opponent.Stake + " cr and a card of their book", LinePosition, StakeColor);
            LinePosition.Y += Scale.GetLength(LineHeight);
            string Risk = "If you lose or give up: you pay " + OfferedDuel.GetRisk() + " cr";
            if (OfferedDuel.GetRisk() == 0)
            {
                Risk = "If you lose: you have no money, so you pay nothing";
            }

            if (!OfferedDuel.CanPlay())
            {
                Risk = "Your book needs " + CardBook.PlayableCardCount + " cards first. Press " + SorcererSimWorld.BookKey + " in the world to fill it.";
            }

            g.DrawString(fntText, Risk, LinePosition, Color.LightGray);
            DrawButton(g, false, "Play the duel");
            DrawButton(g, true, "Not now");
        }

        private void DrawButton(CustomSpriteBatch g, bool IsRefusal, string Label)
        {
            Rectangle ButtonBounds = GetButtonBounds(IsRefusal);
            Color ButtonColor = BookScreen.RowColor;
            if (IsRefusal == IsRefusing)
            {
                ButtonColor = BookScreen.SelectionColor;
            }

            Color LabelColor = Color.White;
            if (!IsRefusal && !OfferedDuel.CanPlay())
            {
                LabelColor = Color.Gray;
            }

            g.Draw(sprPixel, ButtonBounds, ButtonColor);
            g.DrawStringCentered(fntText, Label, new Vector2(ButtonBounds.Center.X, ButtonBounds.Center.Y), LabelColor);
        }

        private Rectangle GetButtonBounds(bool IsRefusal)
        {
            int ButtonX = Scale.GetCenteredX(PanelWidth) + Scale.GetLength(Margin);
            if (IsRefusal)
            {
                ButtonX += Scale.GetLength(ButtonWidth + ButtonGap);
            }

            return new Rectangle(ButtonX, Scale.GetLength(PanelY + PanelHeight - ButtonHeight - ButtonGap), Scale.GetLength(ButtonWidth), Scale.GetLength(ButtonHeight));
        }
    }
}
