using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CStartupEpisodeTitle: the floor's title at the bottom left as it starts. A line draws itself, the title rises from behind it and the words
    /// "Floor title" uncover from the right under it; two seconds later all goes back.
    /// </summary>
    public class ActionFloorTitle
    {
        private enum Phases { Off, FadeIn, Hold, FadeOut }

        private const int HoldTicks = 60;
        private const float FadeInStep = 1f / 30f;
        private const float SlideStartAlpha = 0.2f;
        private const float SlideInStep = 0.025f;
        private const float FadeOutStep = 0.05f;
        private const float HideStartReveal = 0.5f;
        private const float HideStep = 0.04f;

        private const int LineX = 0x16;
        private const int LineRise = 0x38;
        private const int LineU = 0x62;
        private const int LineV = 0x38;
        private const int LineCapWidth = 10;
        private const int LineHeight = 8;
        private const int LineMinimumWidth = 0x9A;
        private const int LabelRise = 0x34;
        private const int LabelHalf = 0x31;
        private const int LabelWidth = 154;
        private const int LabelHeight = 0xE;
        private const int LabelFirstWidth = 0x48;
        private const int LabelSecondWidth = 0x52;
        private const int LabelFirstV = 0x24;
        private const int LabelSecondV = 0x32;
        private const int TextLeft = 0x24;
        private const int TextRise = 0x4C;
        private const int TextHiddenDrop = 0x15;
        private const float TextSlide = 22f;
        private const int TextClipWidth = 0x1A0;
        private const int TextRed = 0x6B;
        private const int TextGreen = 0x6A;
        private const int TextBlue = 0x68;

        private readonly BrightSky2Interface Interface;
        private readonly Microsoft.Xna.Framework.Graphics.Texture2D FrameSheet;
        private string Title;
        private int TitleWidth;
        private int LineWidth;
        private Phases Phase;
        private float Alpha;
        private float Reveal;
        private float Slide;
        private int Wait;

        public bool IsShown
        {
            get
            {
                return Phase != Phases.Off;
            }
        }

        public ActionFloorTitle(BrightSky2Interface Interface, Microsoft.Xna.Framework.Graphics.Texture2D FrameSheet)
        {
            this.Interface = Interface;
            this.FrameSheet = FrameSheet;
            Title = string.Empty;
            TitleWidth = 0;
            LineWidth = LineMinimumWidth;
            Phase = Phases.Off;
        }

        /// <summary>
        /// _SET_FLOOR_EPISODE.
        /// </summary>
        public void Start(string NewTitle)
        {
            Title = NewTitle;
            TitleWidth = Interface.Font.GetTextWidth(NewTitle);
            LineWidth = Math.Max(LineMinimumWidth, TitleWidth - 2);
            Alpha = 0f;
            Reveal = 0f;
            Slide = 0f;
            Wait = HoldTicks;
            Phase = Phases.FadeIn;
        }

        public void Stop()
        {
            Phase = Phases.Off;
        }

        public void Step()
        {
            switch (Phase)
            {
                case Phases.FadeIn:
                    Alpha = Math.Min(1f, Alpha + FadeInStep);
                    Reveal = Math.Min(1f, Reveal + FadeInStep);
                    if (Alpha >= SlideStartAlpha)
                    {
                        Slide = Math.Min(1f, Slide + SlideInStep);
                        if (Slide >= 1f)
                        {
                            Phase = Phases.Hold;
                        }
                    }

                    break;

                case Phases.Hold:
                    --Wait;
                    if (Wait < 0)
                    {
                        Phase = Phases.FadeOut;
                    }

                    break;

                case Phases.FadeOut:
                    Reveal = Math.Max(0f, Reveal - FadeOutStep);
                    Slide = Math.Max(0f, Slide - FadeOutStep);
                    if (Reveal < HideStartReveal)
                    {
                        Alpha -= HideStep;
                        if (Alpha <= 0f)
                        {
                            Phase = Phases.Off;
                        }
                    }

                    break;
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (Phase == Phases.Off)
            {
                return;
            }

            int TextTop = BrightSky2Interface.ScreenHeight - TextRise;
            Interface.BeginClipped(g, new Rectangle(1, TextTop - 2, TextClipWidth, TextHiddenDrop));
            Interface.Font.DrawText(g, Title, LineWidth / 2 + TextLeft - TitleWidth / 2, TextTop + TextHiddenDrop - (int)(TextSlide * Slide), TextRed, TextGreen,
                TextBlue, 0x80);
            g.End();

            int LineY = BrightSky2Interface.ScreenHeight - LineRise;
            int DrawnWidth = (int)(LineWidth * Alpha);
            Color LineColor = BrightSkyInterface.GetAlpha((int)(128f * Alpha));
            Interface.Begin(g, false);
            Interface.DrawRect(g, FrameSheet, LineX, LineY, LineCapWidth, LineHeight, LineU, LineV, LineColor);
            Interface.DrawStretch(g, FrameSheet, LineX + LineCapWidth, LineY, DrawnWidth, LineHeight, LineU + LineCapWidth, LineV, LineCapWidth, LineHeight, LineColor);
            Interface.DrawRect(g, FrameSheet, LineX + LineCapWidth + DrawnWidth, LineY, LineCapWidth, LineHeight, LineU + LineCapWidth * 2, LineV, LineColor);
            g.End();

            int LabelX = LineWidth / 2 - LabelHalf;
            int LabelY = BrightSky2Interface.ScreenHeight - LabelRise;
            int RevealedWidth = (int)(LabelWidth * Reveal);
            if (RevealedWidth > 0)
            {
                Interface.BeginClipped(g, new Rectangle(LabelX + LabelWidth - RevealedWidth, LabelY, RevealedWidth, LabelHeight));
                Interface.DrawRect(g, FrameSheet, LabelX, LabelY, LabelFirstWidth, LabelHeight, 0, LabelFirstV, LineColor);
                Interface.DrawRect(g, FrameSheet, LabelX + LabelFirstWidth, LabelY, LabelSecondWidth, LabelHeight, 0, LabelSecondV, LineColor);
                g.End();
            }
        }
    }
}
