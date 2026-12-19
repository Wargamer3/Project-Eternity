using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A yes or no pop-up over the pause menu, as the original's RestartRace, Forfeit and QuitMenu scenes: the darkened background, the band,
    /// the title at 0.6 of the regular font's cells, an optional warning at 0.4, and Yes and No at 0.5, white, the focused one glowing purple and blinking.
    /// Yes has the focus as it opens; up and down move it. Confirming either answer plays the close interpolation, after which the screen
    /// that shows the pop-up acts on the answer. The opening keys are the scenes': the band and its height, then the texts and the warning.
    /// </summary>
    public class RacingConfirmPopup
    {
        private const float TitleTextScale = 0.6f;
        private const float AnswerTextScale = 0.5f;
        private const float WarningTextScale = 0.4f;
        private const string YesText = "Yes";
        private const string NoText = "No";

        private readonly RacingMenuArt Art;
        private readonly RaceSounds Sounds;
        private readonly string Title;
        private readonly string Warning;
        /// <summary>
        /// The band's centre and the texts' centres up and down, in shares of the screen's height.
        /// </summary>
        private readonly float BandCentre;
        private readonly float TitleCentre;
        private readonly float YesCentre;
        private readonly float NoCentre;
        private readonly float WarningCentre;
        private readonly RacingMenuCurve BandHeightCurve;
        private readonly RacingMenuCurve BackgroundAlphaCurve;
        private readonly RacingMenuCurve BandAlphaCurve;
        private readonly RacingMenuCurve TextOpacityCurve;
        private readonly RacingMenuCurve WarningAlphaCurve;
        private readonly RacingPopupCloseInterp CloseInterp;
        private float MaterialTime;
        private float InterpTime;
        private bool IsYesFocused;
        private bool IsClosing;
        public bool IsYesChosen { get; private set; }

        /// <summary>
        /// Without a warning, give an empty one.
        /// </summary>
        public RacingConfirmPopup(RacingMenuArt Art, RaceSounds Sounds, string Title, string Warning, float BandCentre, RacingMenuCurve BandHeightCurve, float TitleCentre, float YesCentre, float NoCentre, float WarningCentre)
        {
            this.Art = Art;
            this.Sounds = Sounds;
            this.Title = Title;
            this.Warning = Warning;
            this.BandCentre = BandCentre;
            this.BandHeightCurve = BandHeightCurve;
            this.TitleCentre = TitleCentre;
            this.YesCentre = YesCentre;
            this.NoCentre = NoCentre;
            this.WarningCentre = WarningCentre;

            BackgroundAlphaCurve = new RacingMenuCurve().AddUserKey(0f, 0f, 9.03932f).AddKey(0.24753f, 1f);
            BandAlphaCurve = new RacingMenuCurve().AddUserKey(0f, 0f, 5.02082f).AddKey(0.23527f, 0.6f);
            TextOpacityCurve = new RacingMenuCurve().AddUserKey(0.30334f, 0f, 5.19135f).AddKey(0.67462f, 1f);
            WarningAlphaCurve = new RacingMenuCurve().AddUserKey(0.30322f, 0f, 6.91328f).AddKey(0.68069f, 1f);
            CloseInterp = new RacingPopupCloseInterp();
            MaterialTime = 0f;
            InterpTime = 0f;
            IsYesFocused = true;
            IsClosing = false;
            IsYesChosen = false;
        }

        public void Open()
        {
            Sounds.PlayToPlayer(Sounds.Settings.PauseSound);
        }

        public void Update(float DeltaTime)
        {
            MaterialTime += DeltaTime;
            InterpTime += DeltaTime;
            Sounds.UpdatePaused(DeltaTime);
            if (IsClosing)
            {
                return;
            }

            if (InputHelper.InputUpPressed() || InputHelper.InputDownPressed())
            {
                if (IsYesFocused)
                {
                    Sounds.PlayToPlayer(Sounds.Settings.SelectionDownSound);
                }
                else
                {
                    Sounds.PlayToPlayer(Sounds.Settings.SelectionUpSound);
                }

                IsYesFocused = !IsYesFocused;
            }
            else if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlayToPlayer(Sounds.Settings.ConfirmSound);
                IsYesChosen = IsYesFocused;
                IsClosing = true;
                InterpTime = 0f;
            }
        }

        /// <summary>
        /// Once an answer is confirmed and the close interpolation has played.
        /// </summary>
        public bool IsClosed()
        {
            return IsClosing && InterpTime >= CloseInterp.GetEndTime();
        }

        public void Draw(CustomSpriteBatch g)
        {
            float BackgroundAlpha = BackgroundAlphaCurve.GetValue(InterpTime);
            float BandAlpha = BandAlphaCurve.GetValue(InterpTime);
            float BandHeight = BandHeightCurve.GetValue(InterpTime);
            float TextOpacity = TextOpacityCurve.GetValue(InterpTime);
            float WarningAlpha = WarningAlphaCurve.GetValue(InterpTime);
            if (IsClosing)
            {
                BackgroundAlpha = CloseInterp.GetBackgroundAlpha(InterpTime);
                BandAlpha = CloseInterp.GetBandAlpha(InterpTime);
                BandHeight = BandHeightCurve.GetValue(BandHeightCurve.GetEndTime()) + CloseInterp.GetBandHeightOffset(InterpTime);
                TextOpacity = CloseInterp.GetTextOpacity(InterpTime);
                WarningAlpha = TextOpacity;
            }

            Art.DrawBackgroundOverlay(g, MaterialTime, BackgroundAlpha);
            Art.Begin(g, MaterialTime);
            RacingPopupBand.Draw(g, Art, BandCentre, BandHeight, BandAlpha);

            Art.UseText(RacingMenuTextMaterial.Plain);
            DrawCenteredText(g, Title, TitleCentre, TitleTextScale, TextOpacity);
            if (Warning.Length > 0)
            {
                DrawCenteredText(g, Warning, WarningCentre, WarningTextScale, WarningAlpha);
            }

            Art.UseText(GetAnswerMaterial(IsYesFocused));
            DrawCenteredText(g, YesText, YesCentre, AnswerTextScale, TextOpacity);
            Art.UseText(GetAnswerMaterial(!IsYesFocused));
            DrawCenteredText(g, NoText, NoCentre, AnswerTextScale, TextOpacity);
            g.End();
        }

        private void DrawCenteredText(CustomSpriteBatch g, string Text, float CentreShare, float TextScale, float Opacity)
        {
            Vector2 TextCentre = new Vector2(RacingMenuArt.ReferenceWidth / 2f, CentreShare * RacingMenuArt.ReferenceHeight);
            RaceHudLayout.DrawCenteredText(g, Art.RegularFont, Text, TextCentre, TextScale * RaceHudLayout.GetCellHeight(Art.RegularFont), Color.White * MathHelper.Clamp(Opacity, 0f, 1f));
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
