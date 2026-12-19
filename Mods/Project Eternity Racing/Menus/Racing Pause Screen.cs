using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The pause menu of a race, the original's FIPauseMenu: the race stops updating underneath and its sounds hold, but the interface's.
    /// The screen darkens, a band opens across it with PAUSED glowing blue above the choices, and the race mode's event picture shows at the top.
    /// Return to Race, Forfeit, Restart Race, Quit to Menu and Options, at 0.4 of the regular font's cells, the focused one glowing purple;
    /// Forfeit is faded and skipped unless the player is still racing. Each time the menu becomes the top scene again, it plays its opening again
    /// with the focus on Return to Race. Return, cancel or the pause key play the closing, then resume the race; Options plays the closing,
    /// then opens the pause options. Forfeit, Restart Race and Quit to Menu open their pop-ups over the menu, which stays as it is.
    /// </summary>
    public sealed class RacingPauseScreen : GameScreen
    {
        private enum MenuChoices { Return, Forfeit, Restart, Quit, Options }

        public const Keys PauseKey = Keys.Escape;
        private const string TitleText = "PAUSED";
        private const float TitleTextScale = 0.6f;
        private const float ChoiceTextScale = 0.4f;
        private const float TitleCentre = 0.38611f;
        /// <summary>
        /// The event picture's faces on the 1280 by 720 screen.
        /// </summary>
        private const float PictureLeft = 540f;
        private const float PictureTop = 56f;
        private const float PictureRight = 740f;
        private const float PictureBottom = 256f;

        private readonly RacingMap PausedRace;
        private readonly RaceSounds Sounds;
        private readonly RacingMap.RaceModes RaceMode;
        private readonly RacingOptions Options;
        private readonly List<MenuChoices> ListChoice;
        /// <summary>
        /// Each choice's centre up and down, in shares of the screen's height.
        /// </summary>
        private readonly List<float> ListChoiceCentre;
        private readonly RacingMenuCurve BackgroundAlphaCurve;
        private readonly RacingMenuCurve BandAlphaCurve;
        private readonly RacingMenuCurve BandCentreCurve;
        private readonly RacingMenuCurve BandHeightCurve;
        private readonly RacingMenuCurve BandOpacityCurve;
        private readonly RacingMenuCurve TextOpacityCurve;
        private readonly RacingMenuCurve PictureAlphaCurve;
        private readonly RacingPopupCloseInterp CloseInterp;
        private readonly RacingMenuArt Art;
        private RacingGameType GameType;
        private float MaterialTime;
        private float InterpTime;
        private int FocusedChoiceIndex;
        private bool IsClosing;
        /// <summary>
        /// The choice that closed the menu, which it acts on once the closing has played.
        /// </summary>
        private MenuChoices ClosingChoice;
        private bool IsScreenAbove;

        public RacingPauseScreen(RacingMap PausedRace, RaceSounds Sounds, RacingMap.RaceModes RaceMode, RacingOptions Options)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.PausedRace = PausedRace;
            Art = PausedRace.MenuArt;
            this.Sounds = Sounds;
            this.RaceMode = RaceMode;
            this.Options = Options;

            ListChoice = new List<MenuChoices>();
            ListChoiceCentre = new List<float>();
            AddChoice(MenuChoices.Return, 0.47917f, 0.52083f);
            AddChoice(MenuChoices.Forfeit, 0.53472f, 0.57639f);
            AddChoice(MenuChoices.Restart, 0.59028f, 0.63194f);
            AddChoice(MenuChoices.Quit, 0.64584f, 0.6875f);
            AddChoice(MenuChoices.Options, 0.70139f, 0.74305f);

            BackgroundAlphaCurve = new RacingMenuCurve().AddUserKey(0f, 0f, 12.35888f).AddKey(0.18129f, 1f);
            BandAlphaCurve = new RacingMenuCurve().AddKey(0f, 0f).AddKey(0.19183f, 1f);
            BandCentreCurve = new RacingMenuCurve().AddKey(-0.03806f, 0.6124f).AddKey(0.0096f, 0.6124f).AddKey(0.21548f, 0.6096f);
            BandHeightCurve = new RacingMenuCurve().AddUserKey(-0.03806f, -0.1369f, 0f).AddUserKey(0.0096f, -0.0159f, 3.4945f).AddKey(0.21548f, 0.3336f);
            BandOpacityCurve = new RacingMenuCurve().AddKey(0.12489f, -0.00165f).AddKey(0.31824f, 1f);
            TextOpacityCurve = new RacingMenuCurve().AddKey(0.13642f, -0.00399f).AddKey(0.32997f, 1f);
            PictureAlphaCurve = new RacingMenuCurve().AddKey(0.12679f, 0f).AddKey(0.39497f, 1f);
            CloseInterp = new RacingPopupCloseInterp();
            MaterialTime = 0f;
            IsScreenAbove = false;
        }

        private void AddChoice(MenuChoices Choice, float Top, float Bottom)
        {
            ListChoice.Add(Choice);
            ListChoiceCentre.Add((Top + Bottom) / 2f);
        }

        public override void Load()
        {
            GameType = RacingGameType.Load(Content, RaceMode);
            Sounds.SetPaused(true);
            Sounds.PlayToPlayer(Sounds.Settings.PauseSound);
            Activate();
        }

        /// <summary>
        /// The opening plays again with the focus on Return to Race, as the original's SceneActivated does.
        /// </summary>
        private void Activate()
        {
            InterpTime = 0f;
            FocusedChoiceIndex = 0;
            IsClosing = false;
        }

        /// <summary>
        /// Closes the menu at once and the race goes on, as a forfeit closes the pause scenes.
        /// </summary>
        public void ResumeRace()
        {
            Sounds.SetPaused(false);
            RemoveScreen(this);
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (IsScreenAbove)
            {
                IsScreenAbove = false;
                Activate();
            }

            MaterialTime += DeltaTime;
            InterpTime += DeltaTime;
            Sounds.UpdatePaused(DeltaTime);
            if (IsClosing)
            {
                if (InterpTime >= CloseInterp.GetEndTime())
                {
                    OpenClosingChoice();
                }

                return;
            }

            if (KeyboardHelper.KeyPressed(PauseKey) || InputHelper.InputCancelPressed())
            {
                InputHelper.ResetState();
                Close(MenuChoices.Return);
            }
            else if (InputHelper.InputUpPressed())
            {
                MoveFocus(-1, Sounds.Settings.SelectionUpSound);
            }
            else if (InputHelper.InputDownPressed())
            {
                MoveFocus(1, Sounds.Settings.SelectionDownSound);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlayToPlayer(Sounds.Settings.ConfirmSound);
                OpenChoice(ListChoice[FocusedChoiceIndex]);
            }
        }

        /// <summary>
        /// The focus moves to the next enabled choice in the direction and stops at the ends.
        /// </summary>
        private void MoveFocus(int Direction, string MoveSound)
        {
            for (int C = FocusedChoiceIndex + Direction; C >= 0 && C < ListChoice.Count; C += Direction)
            {
                if (IsChoiceEnabled(ListChoice[C]))
                {
                    FocusedChoiceIndex = C;
                    Sounds.PlayToPlayer(MoveSound);
                    return;
                }
            }
        }

        private bool IsChoiceEnabled(MenuChoices Choice)
        {
            if (Choice == MenuChoices.Forfeit)
            {
                return PausedRace.CanForfeit();
            }

            return true;
        }

        private void OpenChoice(MenuChoices Choice)
        {
            switch (Choice)
            {
                case MenuChoices.Forfeit:
                    IsScreenAbove = true;
                    PushScreen(new RacingForfeitPopupScreen(PausedRace, this, Sounds, Art));
                    break;

                case MenuChoices.Restart:
                    IsScreenAbove = true;
                    PushScreen(new RacingRestartPopupScreen(PausedRace, this, Sounds, Art));
                    break;

                case MenuChoices.Quit:
                    IsScreenAbove = true;
                    PushScreen(new RacingQuitPopupScreen(PausedRace, this, Sounds, Art));
                    break;

                default:
                    Close(Choice);
                    break;
            }
        }

        private void Close(MenuChoices Choice)
        {
            if (Choice == MenuChoices.Return)
            {
                Sounds.PlayToPlayer(Sounds.Settings.UnpauseSound);
            }

            ClosingChoice = Choice;
            IsClosing = true;
            InterpTime = 0f;
        }

        private void OpenClosingChoice()
        {
            if (ClosingChoice == MenuChoices.Options)
            {
                IsScreenAbove = true;
                PushScreen(new RacingPauseOptionsScreen(PausedRace, Sounds, Options, Art));
                return;
            }

            ResumeRace();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();

            float BackgroundAlpha = BackgroundAlphaCurve.GetValue(InterpTime);
            float BandAlpha = BandAlphaCurve.GetValue(InterpTime) * MathHelper.Clamp(BandOpacityCurve.GetValue(InterpTime), 0f, 1f);
            float BandCentre = BandCentreCurve.GetValue(InterpTime);
            float BandHeight = BandHeightCurve.GetValue(InterpTime);
            float TextOpacity = TextOpacityCurve.GetValue(InterpTime);
            float PictureAlpha = PictureAlphaCurve.GetValue(InterpTime);
            if (IsClosing)
            {
                BackgroundAlpha = CloseInterp.GetBackgroundAlpha(InterpTime);
                BandAlpha = CloseInterp.GetBandAlpha(InterpTime);
                BandCentre = BandCentreCurve.GetValue(BandCentreCurve.GetEndTime());
                BandHeight = BandHeightCurve.GetValue(BandHeightCurve.GetEndTime()) + CloseInterp.GetBandHeightOffset(InterpTime);
                TextOpacity = CloseInterp.GetTextOpacity(InterpTime);
                PictureAlpha = BackgroundAlpha;
            }

            TextOpacity = MathHelper.Clamp(TextOpacity, 0f, 1f);

            Art.DrawBackgroundOverlay(g, MaterialTime, BackgroundAlpha);
            Art.Begin(g, MaterialTime);
            RacingPopupBand.Draw(g, Art, BandCentre, BandHeight, BandAlpha);

            Art.UseText(RacingMenuTextMaterial.GlowBlue);
            DrawCenteredText(g, TitleText, TitleCentre, TitleTextScale, TextOpacity);

            for (int C = 0; C < ListChoice.Count; ++C)
            {
                Art.UseText(GetChoiceMaterial(C));
                DrawCenteredText(g, GetChoiceLabel(ListChoice[C]), ListChoiceCentre[C], ChoiceTextScale, TextOpacity);
            }

            if (GameType.sprPicture != null)
            {
                Texture2D sprEventPicture = GameType.sprPicture;
                Art.UsePictureBox();
                RacingMenuArt.DrawFaces(g, sprEventPicture, new Rectangle(0, 0, sprEventPicture.Width, sprEventPicture.Height), PictureLeft, PictureTop, PictureRight, PictureBottom, 0f, PictureAlpha);
            }

            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }

        private RacingMenuTextMaterial GetChoiceMaterial(int ChoiceIndex)
        {
            if (!IsChoiceEnabled(ListChoice[ChoiceIndex]))
            {
                return RacingMenuTextMaterial.Faded;
            }

            if (ChoiceIndex == FocusedChoiceIndex)
            {
                return RacingMenuTextMaterial.GlowPurple;
            }

            return RacingMenuTextMaterial.Plain;
        }

        private void DrawCenteredText(CustomSpriteBatch g, string Text, float CentreShare, float TextScale, float Opacity)
        {
            Vector2 TextCentre = new Vector2(RacingMenuArt.ReferenceWidth / 2f, CentreShare * RacingMenuArt.ReferenceHeight);
            RaceHudLayout.DrawCenteredText(g, Art.RegularFont, Text, TextCentre, TextScale * RaceHudLayout.GetCellHeight(Art.RegularFont), Color.White * Opacity);
        }

        private static string GetChoiceLabel(MenuChoices Choice)
        {
            switch (Choice)
            {
                case MenuChoices.Return:
                    return "Return to Race";

                case MenuChoices.Forfeit:
                    return "Forfeit";

                case MenuChoices.Restart:
                    return "Restart Race";

                case MenuChoices.Quit:
                    return "Quit to Menu";

                default:
                    return "Options";
            }
        }
    }
}
