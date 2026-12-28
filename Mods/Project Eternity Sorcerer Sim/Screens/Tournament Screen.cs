using System;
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
    /// The opponents of a tournament in the order they are met, what it costs and what it gives.
    /// </summary>
    public sealed class TournamentScreen : GameScreen
    {
        private static readonly Color BackgroundColor = Color.FromNonPremultiplied(24, 20, 34, 244);
        private static readonly Color BandColor = new Color(96, 26, 30);
        private static readonly Color PrizeColor = new Color(255, 214, 110);
        private static readonly Color BeatenColor = new Color(110, 110, 120);
        private const string PicturesPath = "Sorcerer Street/Shop Sprites/Characters/";
        // The key that closed the last match is often pressed once more.
        private const double ReadingSeconds = 0.8d;

        // Measured on a screen 1080 pixels high.
        private const int TitleY = 40;
        private const int BandHeight = 170;
        private const int PrizeY = 110;
        private const int CardY = 220;
        private const int CardWidth = 440;
        private const int CardHeight = 560;
        private const int CardGap = 60;
        private const int CardBorder = 6;
        private const int PictureHeight = 420;
        private const int StateY = 820;
        private const int ButtonY = 920;
        private const int ButtonWidth = 420;
        private const int ButtonHeight = 64;
        private const int ButtonGap = 30;

        private readonly TournamentRun Run;
        private readonly PlayerOverseer Reader;
        private readonly ScreenScale Scale;
        private readonly Texture2D[] ArrayPicture;
        private double ShownSeconds;
        private bool IsRefusing;
        private bool IsAnswered;
        private bool IsAccepted;
        private SpriteFont fntTitle;
        private SpriteFont fntText;
        private FMODSound sndMove;
        private FMODSound sndConfirm;
        private FMODSound sndDeny;

        public TournamentScreen(TournamentRun Run, PlayerOverseer Reader)
        {
            this.Run = Run;
            this.Reader = Reader;
            Scale = new ScreenScale();
            ArrayPicture = new Texture2D[Run.PlayedTournament.ListRound.Count];
        }

        public override void Load()
        {
            fntTitle = Content.Load<SpriteFont>("Fonts/Arial30");
            fntText = Content.Load<SpriteFont>("Fonts/Arial18");
            sndMove = new FMODSound(FMODSystem, "Content/SFX/Selection.mp3");
            sndConfirm = new FMODSound(FMODSystem, "Content/SFX/Confirm.mp3");
            sndDeny = new FMODSound(FMODSystem, "Content/SFX/Deny.mp3");
            for (int R = 0; R < ArrayPicture.Length; R++)
            {
                ArrayPicture[R] = Content.Load<Texture2D>(PicturesPath + Run.PlayedTournament.ListRound[R].PicturePath);
            }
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

            ShownSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (ShownSeconds < ReadingSeconds)
            {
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
                IsAnswered = true;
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
                IsAnswered = true;
            }
            else if (Run.GetObstacle() == TournamentRun.Obstacles.None)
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

        // The world updates in the same frame as the screen that leaves, and the key would mean something else there: the screen stays for one more.
        private void Close()
        {
            Reader.EndKeys();
            RemoveScreen(this);
            if (IsAccepted)
            {
                Run.StartNextRound();
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), BackgroundColor);
            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Scale.GetLength(BandHeight)), BandColor);
            Tournament ShownTournament = Run.PlayedTournament;
            string Title = ShownTournament.Name;
            if (Run.Record.TitleCount > 0)
            {
                Title += "      Titles: " + Run.Record.TitleCount;
            }

            float MiddleX = Constants.Width / 2f;
            g.DrawStringMiddleAligned(fntTitle, Title, new Vector2(MiddleX, Scale.GetLength(TitleY)), Color.White);
            string PrizeText = "The winner takes " + ShownTournament.PrizeMoney + " cr and one of " + ShownTournament.ListPrizeCardPath.Count + " cards that no merchant sells";
            g.DrawStringMiddleAligned(fntText, PrizeText, new Vector2(MiddleX, Scale.GetLength(PrizeY)), PrizeColor);
            for (int R = 0; R < ArrayPicture.Length; R++)
            {
                DrawRound(g, R);
            }

            g.DrawStringMiddleAligned(fntText, GetStateText(), new Vector2(MiddleX, Scale.GetLength(StateY)), Color.White);
            DrawButton(g, false, GetPlayLabel());
            DrawButton(g, true, "Not now");
        }

        private void DrawRound(CustomSpriteBatch g, int RoundIndex)
        {
            TournamentRound DrawnRound = Run.PlayedTournament.ListRound[RoundIndex];
            Rectangle CardBounds = GetCardBounds(RoundIndex);
            bool IsNext = RoundIndex == Run.Record.WonRoundCount;
            bool IsBeaten = RoundIndex < Run.Record.WonRoundCount;
            if (IsNext)
            {
                Rectangle BorderBounds = CardBounds;
                BorderBounds.Inflate(Scale.GetLength(CardBorder), Scale.GetLength(CardBorder));
                g.Draw(sprPixel, BorderBounds, PrizeColor);
            }

            g.Draw(sprPixel, CardBounds, BookScreen.RowColor);
            Color PictureColor = Color.White;
            string RoundText = "Round " + (RoundIndex + 1);
            if (RoundIndex == ArrayPicture.Length - 1)
            {
                RoundText = "Final";
            }

            if (IsBeaten)
            {
                PictureColor = BeatenColor;
                RoundText = "Beaten";
            }

            g.Draw(ArrayPicture[RoundIndex], GetPictureBounds(ArrayPicture[RoundIndex], CardBounds), PictureColor);
            g.DrawStringMiddleAligned(fntTitle, DrawnRound.OpponentName, new Vector2(CardBounds.Center.X, CardBounds.Y + Scale.GetLength(PictureHeight + 30)), Color.White);
            g.DrawStringMiddleAligned(fntText, RoundText, new Vector2(CardBounds.Center.X, CardBounds.Y + Scale.GetLength(PictureHeight + 90)), Color.LightGray);
        }

        // As large as fits in the card without a change of shape.
        private Rectangle GetPictureBounds(Texture2D Picture, Rectangle CardBounds)
        {
            float PictureScale = Math.Min(Scale.GetLength(PictureHeight) / Convert.ToSingle(Picture.Height), CardBounds.Width / Convert.ToSingle(Picture.Width));
            int DrawnWidth = Convert.ToInt32(Picture.Width * PictureScale);
            int DrawnHeight = Convert.ToInt32(Picture.Height * PictureScale);
            return new Rectangle(CardBounds.Center.X - DrawnWidth / 2, CardBounds.Y + Scale.GetLength(PictureHeight + 10) - DrawnHeight, DrawnWidth, DrawnHeight);
        }

        private Rectangle GetCardBounds(int RoundIndex)
        {
            int RowWidth = ArrayPicture.Length * CardWidth + (ArrayPicture.Length - 1) * CardGap;
            int CardX = Scale.GetCenteredX(RowWidth) + Scale.GetLength(RoundIndex * (CardWidth + CardGap));
            return new Rectangle(CardX, Scale.GetLength(CardY), Scale.GetLength(CardWidth), Scale.GetLength(CardHeight));
        }

        private string GetStateText()
        {
            switch (Run.GetObstacle())
            {
                case TournamentRun.Obstacles.Rank:
                    return "Only Cepters of rank " + Run.PlayedTournament.NeededRank + " can sign up. You are " + Run.FightingSorcerer.GetRank() + ".";

                case TournamentRun.Obstacles.Hours:
                    return "The next tournament starts in " + Run.GetWaitingHours() + " hours.";

                case TournamentRun.Obstacles.Book:
                    return "Your book needs " + CardBook.PlayableCardCount + " cards first. Press " + SorcererSimWorld.BookKey + " in the world to fill it.";

                case TournamentRun.Obstacles.Money:
                    return "You need " + Run.PlayedTournament.Fee + " cr to sign up. You have " + Run.FightingSorcerer.Money + " cr.";

                default:
                    TournamentRound NextRound = Run.GetNextRound();
                    return NextRound.OpponentName + ": " + NextRound.Words;
            }
        }

        private string GetPlayLabel()
        {
            if (Run.Record.IsEntered)
            {
                return "Enter the arena";
            }

            return "Sign up (" + Run.PlayedTournament.Fee + " cr)";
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
            if (!IsRefusal && Run.GetObstacle() != TournamentRun.Obstacles.None)
            {
                LabelColor = Color.Gray;
            }

            g.Draw(sprPixel, ButtonBounds, ButtonColor);
            g.DrawStringCentered(fntText, Label, new Vector2(ButtonBounds.Center.X, ButtonBounds.Center.Y), LabelColor);
        }

        private Rectangle GetButtonBounds(bool IsRefusal)
        {
            int ButtonX = Scale.GetCenteredX(ButtonWidth * 2 + ButtonGap);
            if (IsRefusal)
            {
                ButtonX += Scale.GetLength(ButtonWidth + ButtonGap);
            }

            return new Rectangle(ButtonX, Scale.GetLength(ButtonY), Scale.GetLength(ButtonWidth), Scale.GetLength(ButtonHeight));
        }
    }
}
