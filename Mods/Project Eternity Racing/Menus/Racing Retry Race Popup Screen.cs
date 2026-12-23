using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The pop-up after a race's standings outside a series, the original's Fatal_UI_RestartRace: the race darkened by Background_Overlay_MAT, the band,
    /// fade_Mat, opening from the middle of the screen, and its two buttons in FIMenuButtonStyle at 0.5 of the regular font's cells, centred, white,
    /// the focused one in Text_Glow_Purple_Flash: Return to Menu, focused as it opens, and Retry under it. Up and down move the focus between them.
    /// Confirming either plays the pause menu's close interpolation, then Retry leaves the race for a new race of the same map, ships and settings,
    /// and Return to Menu leaves it for the menu under it, the quick race menu as the original loads it.
    /// A race that was recorded adds Save Replay between them, which keeps the race as a replay to watch from the single player menu and stays open.
    /// </summary>
    public sealed class RacingRetryRacePopupScreen : GameScreen
    {
        private const string ReturnToMenuText = "Return to Menu";
        private const string RetryText = "Retry";
        private const string SaveReplayText = "Save Replay";
        private const string ReplaySavedText = "Replay Saved";
        private const float ButtonTextScale = 0.5f;
        private const float BandCentre = 0.5f;
        private const float ReturnToMenuCentre = (0.43946f + 0.48401f) / 2f;
        private const float RetryCentre = (0.50401f + 0.54272f) / 2f;

        private enum ButtonChoices { ReturnToMenu, SaveReplay, Retry }

        private readonly RacingRaceResults Results;
        private readonly List<ButtonChoices> ListChoice;
        /// <summary>
        /// The race's recording, null when the race records none.
        /// </summary>
        private readonly RaceReplayRecording Replay;
        private readonly RacingMenuCurve BackgroundAlphaCurve;
        private readonly RacingMenuCurve BandHeightCurve;
        private readonly RacingMenuCurve BandOpacityCurve;
        private readonly RacingMenuCurve BandAlphaCurve;
        private readonly RacingMenuCurve ButtonOpacityCurve;
        private readonly RacingPopupCloseInterp CloseInterp;
        private readonly RacingMenuArt Art;
        private float MaterialTime;
        private float InterpTime;
        private int FocusedIndex;
        private bool IsClosing;

        public RacingRetryRacePopupScreen(RacingRaceResults Results)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Results = Results;
            Art = Results.Race.MenuArt;
            Replay = Results.Race.GetRecordedReplay();
            ListChoice = new List<ButtonChoices>();
            ListChoice.Add(ButtonChoices.ReturnToMenu);
            if (Replay != null)
            {
                ListChoice.Add(ButtonChoices.SaveReplay);
            }

            ListChoice.Add(ButtonChoices.Retry);

            BackgroundAlphaCurve = new RacingMenuCurve().AddUserKey(0f, 0f, 12.35888f).AddKey(0.18129f, 1f);
            BandHeightCurve = new RacingMenuCurve().AddKey(-0.04885f, -0.1257f).AddUserKey(-0.0012f, -0.0046f, 3.4945f).AddKey(0.20468f, 0.2139f);
            BandOpacityCurve = new RacingMenuCurve().AddKey(0.12489f, -0.00165f).AddKey(0.31824f, 1f);
            BandAlphaCurve = new RacingMenuCurve().AddUserKey(0f, 0f, 8.77202f).AddKey(0.19273f, 1f);
            ButtonOpacityCurve = new RacingMenuCurve().AddKey(0.07962f, -0.00399f).AddKey(0.27318f, 1f);
            CloseInterp = new RacingPopupCloseInterp();
            MaterialTime = 0f;
            InterpTime = 0f;
            FocusedIndex = 0;
            IsClosing = false;
        }

        public override void Load()
        {
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            MaterialTime += DeltaTime;
            InterpTime += DeltaTime;
            Results.Sounds.Update(DeltaTime);
            if (IsClosing)
            {
                if (InterpTime >= CloseInterp.GetEndTime())
                {
                    LeaveRace();
                }

                return;
            }

            if (InputHelper.InputUpPressed())
            {
                Results.Sounds.PlayListMove(-1);
                FocusedIndex = (FocusedIndex + ListChoice.Count - 1) % ListChoice.Count;
            }
            else if (InputHelper.InputDownPressed())
            {
                Results.Sounds.PlayListMove(1);
                FocusedIndex = (FocusedIndex + 1) % ListChoice.Count;
            }
            else if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                ConfirmFocusedChoice();
            }
        }

        private void ConfirmFocusedChoice()
        {
            if (ListChoice[FocusedIndex] == ButtonChoices.SaveReplay)
            {
                if (!Replay.IsSaved())
                {
                    Replay.SaveNewFile();
                    Results.Sounds.PlaySceneOpened();
                }

                return;
            }

            Results.Sounds.PlaySceneOpened();
            IsClosing = true;
            InterpTime = 0f;
        }

        private void LeaveRace()
        {
            RemoveScreen(this);
            RemoveScreen(Results.Race);
            if (ListChoice[FocusedIndex] == ButtonChoices.Retry)
            {
                PushScreen(Results.Race.CreateRestartedRaceLoadingScreen());
            }
            else
            {
                Results.Sounds.StartMenuMusic();
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float BackgroundAlpha = BackgroundAlphaCurve.GetValue(InterpTime);
            float BandAlpha = BandOpacityCurve.GetValue(InterpTime) * BandAlphaCurve.GetValue(InterpTime);
            float BandHeight = BandHeightCurve.GetValue(InterpTime);
            float ButtonOpacity = ButtonOpacityCurve.GetValue(InterpTime);
            if (IsClosing)
            {
                BackgroundAlpha = CloseInterp.GetBackgroundAlpha(InterpTime);
                BandAlpha = CloseInterp.GetBandAlpha(InterpTime);
                BandHeight = BandHeightCurve.GetValue(BandHeightCurve.GetEndTime()) + CloseInterp.GetBandHeightOffset(InterpTime);
                ButtonOpacity = CloseInterp.GetTextOpacity(InterpTime);
            }

            g.End();
            Art.DrawBackgroundOverlay(g, MaterialTime, MathHelper.Clamp(BackgroundAlpha, 0f, 1f));
            Art.Begin(g, MaterialTime);
            RacingPopupBand.Draw(g, Art, BandCentre, BandHeight, MathHelper.Clamp(BandAlpha, 0f, 1f));

            float FirstCentre = (ReturnToMenuCentre + RetryCentre) / 2f - (ListChoice.Count - 1) * (RetryCentre - ReturnToMenuCentre) / 2f;
            for (int C = 0; C < ListChoice.Count; ++C)
            {
                float ButtonCentre = FirstCentre + C * (RetryCentre - ReturnToMenuCentre);
                DrawButton(g, GetButtonText(ListChoice[C]), ButtonCentre, C == FocusedIndex, ButtonOpacity);
            }

            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }

        private string GetButtonText(ButtonChoices Choice)
        {
            switch (Choice)
            {
                case ButtonChoices.ReturnToMenu:
                    return ReturnToMenuText;

                case ButtonChoices.SaveReplay:
                    if (Replay.IsSaved())
                    {
                        return ReplaySavedText;
                    }

                    return SaveReplayText;

                default:
                    return RetryText;
            }
        }

        private void DrawButton(CustomSpriteBatch g, string ButtonText, float CentreShare, bool HasFocus, float Opacity)
        {
            if (HasFocus)
            {
                Art.UseText(RacingMenuTextMaterial.GlowPurpleFlash);
            }
            else
            {
                Art.UseText(RacingMenuTextMaterial.Plain);
            }

            Vector2 TextCentre = new Vector2(RacingMenuArt.ReferenceWidth / 2f, CentreShare * RacingMenuArt.ReferenceHeight);
            float TextHeight = ButtonTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            RaceHudLayout.DrawCenteredText(g, Art.RegularFont, ButtonText, TextCentre, TextHeight, Color.White * MathHelper.Clamp(Opacity, 0f, 1f));
        }
    }
}
