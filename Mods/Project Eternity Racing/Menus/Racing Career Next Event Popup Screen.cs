using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The pop-up over the series standings before the next event, the original's Fatal_UI_NextEvent: the darkened standings, the band across the
    /// middle and two answers at 0.5 of the regular font's cells, Next Event and Return to Menu, the focused one glowing purple and blinking.
    /// As it opens, the background darkens in 0.18 seconds, the band opens to 0.2139 of the screen's height in 0.2 seconds as its alpha rises, and
    /// the band and the answers fade in. Up and down move the focus. Confirming plays the pause menu's close interpolation, then Next Event starts the
    /// series' next race with the same craft (StartNextCupEvent) and Return to Menu leaves the series for the series menu.
    /// </summary>
    public sealed class RacingCareerNextEventPopupScreen : GameScreen
    {
        private const string NextEventText = "Next Event";
        private const string ReturnText = "Return to Menu";
        private const float AnswerTextScale = 0.5f;
        private const float BandCentre = 0.5f;
        private const float NextEventCentre = (0.43609f + 0.47758f) / 2f;
        private const float ReturnCentre = (0.50109f + 0.53791f) / 2f;

        private readonly RacingMenuSounds Sounds;
        private readonly RacingCareerSeriesRun SeriesRun;
        private readonly RacingCareerStandingsScreen StandingsScreen;
        private readonly RacingMenuCurve BackgroundAlphaCurve;
        private readonly RacingMenuCurve BandAlphaCurve;
        private readonly RacingMenuCurve BandOpacityCurve;
        private readonly RacingMenuCurve BandHeightCurve;
        private readonly RacingMenuCurve TextOpacityCurve;
        private readonly RacingPopupCloseInterp CloseInterp;
        private readonly RacingMenuArt Art;
        private float MaterialTime;
        private float InterpTime;
        private bool IsNextEventFocused;
        private bool IsClosing;

        public RacingCareerNextEventPopupScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingCareerSeriesRun SeriesRun, RacingCareerStandingsScreen StandingsScreen)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.SeriesRun = SeriesRun;
            this.StandingsScreen = StandingsScreen;

            BackgroundAlphaCurve = new RacingMenuCurve().AddUserKey(0f, 0f, 12.35888f).AddKey(0.18129f, 1f);
            BandAlphaCurve = new RacingMenuCurve().AddUserKey(0.00619f, 0f, 7.14709f).AddKey(0.19802f, 1f);
            BandOpacityCurve = new RacingMenuCurve().AddKey(0.12489f, -0.00165f).AddKey(0.31824f, 1f);
            BandHeightCurve = new RacingMenuCurve().AddKey(-0.04885f, -0.1257f).AddUserKey(-0.0012f, -0.0046f, 3.4945f).AddKey(0.20468f, 0.2139f);
            TextOpacityCurve = new RacingMenuCurve().AddKey(0.07962f, -0.00399f).AddKey(0.27318f, 1f);
            CloseInterp = new RacingPopupCloseInterp();
            MaterialTime = 0f;
            InterpTime = 0f;
            IsNextEventFocused = true;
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
            Sounds.Update(DeltaTime);

            if (IsClosing)
            {
                if (InterpTime >= CloseInterp.GetEndTime())
                {
                    Close();
                }

                return;
            }

            if (InputHelper.InputUpPressed())
            {
                Sounds.PlayListMove(-1);
                IsNextEventFocused = !IsNextEventFocused;
            }
            else if (InputHelper.InputDownPressed())
            {
                Sounds.PlayListMove(1);
                IsNextEventFocused = !IsNextEventFocused;
            }
            else if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlaySceneOpened();
                IsClosing = true;
                InterpTime = 0f;
            }
        }

        private void Close()
        {
            RemoveScreen(this);
            RemoveScreen(StandingsScreen);
            if (IsNextEventFocused)
            {
                SeriesRun.StartNextEvent();
                PushScreen(new RacingLoadingScreen(new RacingMap(SeriesRun, Sounds, Art)));
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float BackgroundAlpha = BackgroundAlphaCurve.GetValue(InterpTime);
            float BandAlpha = BandAlphaCurve.GetValue(InterpTime) * BandOpacityCurve.GetValue(InterpTime);
            float BandHeight = BandHeightCurve.GetValue(InterpTime);
            float TextOpacity = TextOpacityCurve.GetValue(InterpTime);
            if (IsClosing)
            {
                BackgroundAlpha = CloseInterp.GetBackgroundAlpha(InterpTime);
                BandAlpha = CloseInterp.GetBandAlpha(InterpTime);
                BandHeight = BandHeightCurve.GetValue(BandHeightCurve.GetEndTime()) + CloseInterp.GetBandHeightOffset(InterpTime);
                TextOpacity = CloseInterp.GetTextOpacity(InterpTime);
            }

            g.End();
            Art.DrawBackgroundOverlay(g, MaterialTime, MathHelper.Clamp(BackgroundAlpha, 0f, 1f));
            Art.Begin(g, MaterialTime);
            RacingPopupBand.Draw(g, Art, BandCentre, BandHeight, MathHelper.Clamp(BandAlpha, 0f, 1f));

            Art.UseText(GetAnswerMaterial(IsNextEventFocused));
            DrawCenteredText(g, NextEventText, NextEventCentre, TextOpacity);
            Art.UseText(GetAnswerMaterial(!IsNextEventFocused));
            DrawCenteredText(g, ReturnText, ReturnCentre, TextOpacity);
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }

        private void DrawCenteredText(CustomSpriteBatch g, string Text, float CentreShare, float Opacity)
        {
            Vector2 TextCentre = new Vector2(RacingMenuArt.ReferenceWidth / 2f, CentreShare * RacingMenuArt.ReferenceHeight);
            float TextHeight = AnswerTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            RaceHudLayout.DrawCenteredText(g, Art.RegularFont, Text, TextCentre, TextHeight, Color.White * MathHelper.Clamp(Opacity, 0f, 1f));
        }

        private static RacingMenuTextMaterial GetAnswerMaterial(bool HasFocus)
        {
            if (HasFocus)
            {
                return RacingMenuTextMaterial.GlowPurpleFlash;
            }

            return RacingMenuTextMaterial.Plain;
        }
    }
}
