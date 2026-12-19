using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A yes or no pop-up over the menus' scenes, as the garage's 11_ShipSave, 11_ShipDelete, 11_KeepChanges and 11_KeepDecal, which share
    /// the pause menu's RestartRace layout and keys, and the options' ResetProfile, which has a taller band and a warning: the darkened background,
    /// the band, the title at 0.6 of the regular font's cells, the warning at 0.4 wrapped in its box, and Yes and No at 0.5, white, the focused one
    /// glowing purple and blinking. The garage's blurbs have no label in their scenes.
    /// Yes has the focus as it opens; up and down move it. Confirming either answer plays the close interpolation, after which the screen that
    /// shows the pop-up acts on the answer. It plays the menus' sounds.
    /// </summary>
    public class RacingMenuConfirmPopup
    {
        private const float TitleTextScale = 0.6f;
        private const float AnswerTextScale = 0.5f;
        private const float WarningTextScale = 0.4f;
        private const string YesText = "Yes";
        private const string NoText = "No";
        private const float GarageBandCentre = 0.5056f;
        private const float GarageTitleCentre = 0.34015f;
        private const float GarageYesCentre = 0.47007f;
        private const float GarageNoCentre = 0.5317f;

        private readonly RacingMenuArt Art;
        private readonly RacingMenuSounds Sounds;
        private readonly string Title;
        private readonly string Warning;
        /// <summary>
        /// The band's centre and the texts' centres up and down, in shares of the screen's height.
        /// </summary>
        private readonly float BandCentre;
        private readonly float TitleCentre;
        private readonly float YesCentre;
        private readonly float NoCentre;
        /// <summary>
        /// On the 1280 by 720 screen.
        /// </summary>
        private readonly Rectangle WarningBox;
        private readonly Dictionary<string, string> DicButtonNameByCommand;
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
        public RacingMenuConfirmPopup(RacingMenuArt Art, RacingMenuSounds Sounds, string Title, string Warning, float BandCentre, RacingMenuCurve BandHeightCurve,
            float TitleCentre, float YesCentre, float NoCentre, Rectangle WarningBox)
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
            this.WarningBox = WarningBox;

            DicButtonNameByCommand = new Dictionary<string, string>();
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

        /// <summary>
        /// A pop-up with the garage's layout, RestartRace's: the band from 0.38889 to 0.62222 of the screen and no warning.
        /// </summary>
        public static RacingMenuConfirmPopup CreateGaragePopup(RacingMenuArt Art, RacingMenuSounds Sounds, string Title)
        {
            RacingMenuCurve BandHeightCurve = new RacingMenuCurve().AddUserKey(0f, 0f, 1.0111f).AddKey(0.35f, 0.2347f);
            return new RacingMenuConfirmPopup(Art, Sounds, Title, string.Empty, GarageBandCentre, BandHeightCurve, GarageTitleCentre, GarageYesCentre, GarageNoCentre, Rectangle.Empty);
        }

        public void Open()
        {
            Sounds.PlaySceneOpened();
        }

        public void Update(float DeltaTime)
        {
            MaterialTime += DeltaTime;
            InterpTime += DeltaTime;
            Sounds.Update(DeltaTime);
            if (IsClosing)
            {
                return;
            }

            if (InputHelper.InputUpPressed())
            {
                Sounds.PlayListMove(-1);
                IsYesFocused = !IsYesFocused;
            }
            else if (InputHelper.InputDownPressed())
            {
                Sounds.PlayListMove(1);
                IsYesFocused = !IsYesFocused;
            }
            else if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlaySceneClosed();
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
                float WarningHeight = WarningTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
                RacingMenuButtonText.Draw(g, Art, Warning, DicButtonNameByCommand, WarningBox, WarningHeight, RacingMenuTextMaterial.Plain, MathHelper.Clamp(WarningAlpha, 0f, 1f),
                    RacingMenuButtonText.Alignments.Centred);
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
