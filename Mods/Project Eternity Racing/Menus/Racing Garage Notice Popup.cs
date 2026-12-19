using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A pop-up over the garage that only tells, as the original's Popup_MaxShips: the darkened background, the band from 0.38889 to 0.67778 of
    /// the screen, the title between 0.28889 and 0.34697 at 0.6 of the regular font's cells, the blurb wrapped and centred in its box from 0.27773,
    /// 0.39778 to 0.73477, 0.6 at 0.4, and Continue between 0.57695 and 0.62151 at 0.5, glowing purple and blinking. Confirm plays the close
    /// interpolation, after which the pop-up's screen closes it. It plays the menus' sounds.
    /// </summary>
    public class RacingGarageNoticePopup
    {
        private const float TitleTextScale = 0.6f;
        private const float BlurbTextScale = 0.4f;
        private const float ContinueTextScale = 0.5f;
        private const string ContinueText = "Continue";
        private const float BandCentre = (0.38889f + 0.67778f) / 2f;
        private const float TitleCentre = (0.28889f + 0.34697f) / 2f;
        private const float BlurbLeft = 0.27773f;
        private const float BlurbTop = 0.39778f;
        private const float BlurbRight = 0.73477f;
        private const float BlurbBottom = 0.6f;
        private const float ContinueCentre = (0.57695f + 0.62151f) / 2f;

        private readonly RacingMenuArt Art;
        private readonly RacingMenuSounds Sounds;
        private readonly string Title;
        private readonly List<string> ListBlurbLine;
        private readonly RacingMenuCurve BandHeightCurve;
        private readonly RacingMenuCurve BackgroundAlphaCurve;
        private readonly RacingMenuCurve BandAlphaCurve;
        private readonly RacingMenuCurve TextOpacityCurve;
        private readonly RacingPopupCloseInterp CloseInterp;
        private float MaterialTime;
        private float InterpTime;
        private bool IsClosing;

        public RacingGarageNoticePopup(RacingMenuArt Art, RacingMenuSounds Sounds, string Title, string Blurb)
        {
            this.Art = Art;
            this.Sounds = Sounds;
            this.Title = Title;

            ListBlurbLine = GetListBlurbLine(Art, Blurb);
            BandHeightCurve = new RacingMenuCurve().AddUserKey(0f, 0f, 1.0111f).AddKey(0.35f, 0.67778f - 0.38889f);
            BackgroundAlphaCurve = new RacingMenuCurve().AddUserKey(0f, 0f, 9.03932f).AddKey(0.24753f, 1f);
            BandAlphaCurve = new RacingMenuCurve().AddUserKey(0f, 0f, 5.02082f).AddKey(0.23527f, 0.6f);
            TextOpacityCurve = new RacingMenuCurve().AddUserKey(0.30334f, 0f, 5.19135f).AddKey(0.67462f, 1f);
            CloseInterp = new RacingPopupCloseInterp();
            MaterialTime = 0f;
            InterpTime = 0f;
            IsClosing = false;
        }

        /// <summary>
        /// The blurb's words in lines as wide as its box.
        /// </summary>
        private static List<string> GetListBlurbLine(RacingMenuArt Art, string Blurb)
        {
            float TextHeight = BlurbTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            float BoxWidth = (BlurbRight - BlurbLeft) * RacingMenuArt.ReferenceWidth;
            List<string> ListLine = new List<string>();
            string Line = "";
            foreach (string Word in Blurb.Split(' '))
            {
                string LongerLine = Word;
                if (Line.Length > 0)
                {
                    LongerLine = Line + " " + Word;
                }

                if (Line.Length > 0 && RaceHudLayout.GetReferenceTextWidth(Art.RegularFont, LongerLine, TextHeight) > BoxWidth)
                {
                    ListLine.Add(Line);
                    Line = Word;
                }
                else
                {
                    Line = LongerLine;
                }
            }

            ListLine.Add(Line);
            return ListLine;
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
            if (!IsClosing && InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlaySceneClosed();
                IsClosing = true;
                InterpTime = 0f;
            }
        }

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
            if (IsClosing)
            {
                BackgroundAlpha = CloseInterp.GetBackgroundAlpha(InterpTime);
                BandAlpha = CloseInterp.GetBandAlpha(InterpTime);
                BandHeight = BandHeightCurve.GetValue(BandHeightCurve.GetEndTime()) + CloseInterp.GetBandHeightOffset(InterpTime);
                TextOpacity = CloseInterp.GetTextOpacity(InterpTime);
            }

            Art.DrawBackgroundOverlay(g, MaterialTime, BackgroundAlpha);
            Art.Begin(g, MaterialTime);
            RacingPopupBand.Draw(g, Art, BandCentre, BandHeight, BandAlpha);

            Art.UseText(RacingMenuTextMaterial.Plain);
            DrawCenteredText(g, Title, TitleCentre * RacingMenuArt.ReferenceHeight, TitleTextScale, TextOpacity);
            float BlurbHeight = BlurbTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            float BlurbCentre = (BlurbTop + BlurbBottom) / 2f * RacingMenuArt.ReferenceHeight;
            float LineCentre = BlurbCentre - (ListBlurbLine.Count - 1) * BlurbHeight / 2f;
            foreach (string BlurbLine in ListBlurbLine)
            {
                DrawCenteredText(g, BlurbLine, LineCentre, BlurbTextScale, TextOpacity);
                LineCentre += BlurbHeight;
            }

            Art.UseText(RacingMenuTextMaterial.GlowPurpleFlash);
            DrawCenteredText(g, ContinueText, ContinueCentre * RacingMenuArt.ReferenceHeight, ContinueTextScale, TextOpacity);
            g.End();
        }

        private void DrawCenteredText(CustomSpriteBatch g, string Text, float ReferenceCentreY, float TextScale, float Opacity)
        {
            Vector2 TextCentre = new Vector2(RacingMenuArt.ReferenceWidth / 2f, ReferenceCentreY);
            RaceHudLayout.DrawCenteredText(g, Art.RegularFont, Text, TextCentre, TextScale * RaceHudLayout.GetCellHeight(Art.RegularFont), Color.White * MathHelper.Clamp(Opacity, 0f, 1f));
        }
    }
}
