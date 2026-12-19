using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The native combat points display for the watched player, left aligned as in the race scene: an icon and the total, which counts up to the points earned.
    /// Each gain sends its points rising from above the icon as they fade, pops a copy of the total as it was that grows as it fades, faster for small gains,
    /// and makes the total glow, more for bigger gains. The icon is the combat point button icon; the glow is the total in the title font.
    /// </summary>
    public class CombatPointsHud
    {
        private const int PointsDisplayCount = 10;
        private const float ScrollSpeed = 50f;
        private const float FadeSpeed = 0.6f;
        private const float CountUpSpeed = 40f;
        private const float PulseSpeed = 12f;
        private const float PulseOpacityPerPoint = 0.15f;
        /// <summary>
        /// The glow's target loses PulseSpeed times this each second.
        /// </summary>
        private const float PulseTargetFadeShare = 0.4f;
        /// <summary>
        /// The glow is drawn with its color brightened by this much at full opacity.
        /// </summary>
        private const float PulseColorBrightness = 3f;
        private const float PoppingPointsOpacity = 0.8f;
        /// <summary>
        /// A popping total fades at this divided by the points gained, counting at most MaxPoppingPointsGain points.
        /// </summary>
        private const float PoppingPointsFadeSpeedPerPoint = 6.5f;
        private const int MaxPoppingPointsGain = 25;
        /// <summary>
        /// The scene's text scales, which apply to the font's own size.
        /// </summary>
        private const float TotalPointScale = 0.5f;
        private const float ScrollingPointScale = 0.4f;
        private const float IconSize = 50f;
        private const string ScrollingPointsFormat = "+{0}";

        /// <summary>
        /// The widget's left side and bottom in the race scene, in the original's pixels.
        /// </summary>
        private const float WidgetLeft = 102.4f;
        private const float WidgetBottom = 343.5f;

        private static readonly Color ScrollColor = new Color(0.011f, 0.28f, 0.991f);
        private static readonly Vector3 PulseColor = new Vector3(0.111f, 0.899f, 1f);
        /// <summary>
        /// The Icon_CombatPoint material's part of the button icons picture: its left, top, width and height in shares of the picture.
        /// </summary>
        private static readonly Vector4 IconCoordinates = new Vector4(0.375f, 0.5f, 0.125f, 0.5f);

        /// <summary>
        /// The regular font's cell height, which the scene's text scales multiply.
        /// </summary>
        private readonly float FontCellHeight;
        private readonly List<ScrollingCombatPoints> ListScrollingPoints;
        private readonly List<PoppingCombatPoints> ListPoppingPoints;
        /// <summary>
        /// The progress whose points are counted, so that a change of watched ship does not show its points as a gain.
        /// </summary>
        private RaceProgress CountedProgress;
        private int TotalPoints;
        private float DisplayedPoints;
        private int NextPointsDisplayIndex;
        private float PulseOpacity;
        private float PulseOpacityTarget;

        public CombatPointsHud(RaceHudArt HudArt)
        {
            FontCellHeight = RaceHudLayout.GetCellHeight(HudArt.RegularFont);
            ListScrollingPoints = new List<ScrollingCombatPoints>(PointsDisplayCount);
            ListPoppingPoints = new List<PoppingCombatPoints>(PointsDisplayCount);
            for (int P = 0; P < PointsDisplayCount; ++P)
            {
                ListScrollingPoints.Add(new ScrollingCombatPoints());
                ListPoppingPoints.Add(new PoppingCombatPoints());
            }

            CountedProgress = null;
            TotalPoints = 0;
            DisplayedPoints = 0f;
            NextPointsDisplayIndex = 0;
            PulseOpacity = 0f;
            PulseOpacityTarget = 0f;
        }

        public void Update(float DeltaTime, RaceProgress WatchedProgress)
        {
            if (WatchedProgress != CountedProgress)
            {
                ShowWatchedProgress(WatchedProgress);
            }
            else if (WatchedProgress.CombatPoints > TotalPoints)
            {
                AddPoints(WatchedProgress.CombatPoints - TotalPoints);
            }

            UpdateDisplayedPoints(DeltaTime);

            foreach (ScrollingCombatPoints ActiveScrollingPoints in ListScrollingPoints)
            {
                if (!ActiveScrollingPoints.IsAwake)
                {
                    continue;
                }

                ActiveScrollingPoints.ReferenceTopLeft.Y -= ScrollSpeed * DeltaTime;
                ActiveScrollingPoints.Opacity -= FadeSpeed * DeltaTime;
                if (ActiveScrollingPoints.Opacity <= 0f)
                {
                    ActiveScrollingPoints.IsAwake = false;
                }
            }

            foreach (PoppingCombatPoints ActivePoppingPoints in ListPoppingPoints)
            {
                if (!ActivePoppingPoints.IsAwake)
                {
                    continue;
                }

                ActivePoppingPoints.Scale += FadeSpeed * DeltaTime;
                ActivePoppingPoints.Opacity -= ActivePoppingPoints.FadeSpeed * DeltaTime;
                if (ActivePoppingPoints.Opacity <= 0f)
                {
                    ActivePoppingPoints.IsAwake = false;
                }
            }

            UpdatePulse(DeltaTime);
        }

        private void ShowWatchedProgress(RaceProgress WatchedProgress)
        {
            CountedProgress = WatchedProgress;
            TotalPoints = WatchedProgress.CombatPoints;
            DisplayedPoints = TotalPoints;
            PulseOpacity = 0f;
            PulseOpacityTarget = 0f;

            foreach (ScrollingCombatPoints ActiveScrollingPoints in ListScrollingPoints)
            {
                ActiveScrollingPoints.IsAwake = false;
            }

            foreach (PoppingCombatPoints ActivePoppingPoints in ListPoppingPoints)
            {
                ActivePoppingPoints.IsAwake = false;
            }
        }

        /// <summary>
        /// As the native AddPoints: the gain scrolls up from above the icon, and the total as it was pops at the total's place.
        /// </summary>
        private void AddPoints(int GainedPoints)
        {
            TotalPoints += GainedPoints;

            float TotalTextHeight = TotalPointScale * FontCellHeight;
            float ScrollingTextHeight = ScrollingPointScale * FontCellHeight;

            ScrollingCombatPoints NextScrollingPoints = ListScrollingPoints[NextPointsDisplayIndex];
            NextScrollingPoints.IsAwake = true;
            NextScrollingPoints.Text = string.Format(ScrollingPointsFormat, GainedPoints);
            NextScrollingPoints.Opacity = 1f;
            NextScrollingPoints.ReferenceTopLeft = new Vector2(WidgetLeft, WidgetBottom - TotalTextHeight - ScrollingTextHeight);

            PoppingCombatPoints NextPoppingPoints = ListPoppingPoints[NextPointsDisplayIndex];
            NextPoppingPoints.IsAwake = true;
            NextPoppingPoints.Text = ((int)DisplayedPoints).ToString();
            NextPoppingPoints.Opacity = PoppingPointsOpacity;
            NextPoppingPoints.Scale = TotalPointScale;
            NextPoppingPoints.FadeSpeed = PoppingPointsFadeSpeedPerPoint / Math.Min(GainedPoints, MaxPoppingPointsGain);

            PulseOpacityTarget += GainedPoints * PulseOpacityPerPoint;

            NextPointsDisplayIndex = (NextPointsDisplayIndex + 1) % PointsDisplayCount;
        }

        private void UpdateDisplayedPoints(float DeltaTime)
        {
            if ((int)DisplayedPoints == TotalPoints)
            {
                return;
            }

            DisplayedPoints += CountUpSpeed * DeltaTime;
            if ((int)DisplayedPoints > TotalPoints)
            {
                DisplayedPoints = TotalPoints;
            }
        }

        /// <summary>
        /// The glow eases toward its target, which fades while it is above zero.
        /// </summary>
        private void UpdatePulse(float DeltaTime)
        {
            if (PulseOpacity != PulseOpacityTarget)
            {
                float StartGap = PulseOpacityTarget - PulseOpacity;
                PulseOpacity += PulseSpeed * StartGap * DeltaTime;
                if ((PulseOpacityTarget - PulseOpacity) * StartGap < 0f)
                {
                    PulseOpacity = PulseOpacityTarget;
                }
            }

            if (PulseOpacityTarget > 0f)
            {
                PulseOpacityTarget -= PulseSpeed * DeltaTime * PulseTargetFadeShare;
            }
        }

        public void Draw(CustomSpriteBatch g, RaceHudArt HudArt, RaceProgress WatchedProgress)
        {
            if (WatchedProgress.IsBot)
            {
                return;
            }

            SpriteFont Font = HudArt.RegularFont;
            float TotalTextHeight = TotalPointScale * FontCellHeight;
            float ScrollingTextHeight = ScrollingPointScale * FontCellHeight;
            string TotalText = ((int)DisplayedPoints).ToString();
            Vector2 TotalTopLeft = new Vector2(WidgetLeft + IconSize, WidgetBottom - TotalTextHeight);
            Vector2 TotalCenter = TotalTopLeft + new Vector2(RaceHudLayout.GetReferenceTextWidth(Font, TotalText, TotalTextHeight) / 2f, TotalTextHeight / 2f);
            Vector2 IconCenter = new Vector2(WidgetLeft + IconSize / 2f, WidgetBottom - TotalTextHeight / 2f);

            HudArt.UsePlain();
            RaceHudLayout.DrawTopLeftText(g, Font, TotalText, TotalTopLeft, TotalTextHeight, Color.White);

            int PictureWidth = HudArt.sprButtonIcons.Width;
            int PictureHeight = HudArt.sprButtonIcons.Height;
            Rectangle IconSource = new Rectangle((int)(IconCoordinates.X * PictureWidth), (int)(IconCoordinates.Y * PictureHeight), (int)(IconCoordinates.Z * PictureWidth), (int)(IconCoordinates.W * PictureHeight));
            RaceHudArt.DrawCentered(g, HudArt.sprButtonIcons, IconSource, IconCenter, new Vector2(IconSize, IconSize), 0f, Color.White);

            if (PulseOpacity > 0f)
            {
                HudArt.UsePlain(PulseColor * PulseOpacity * PulseColorBrightness);
                RaceHudLayout.DrawCenteredText(g, HudArt.TitleFont, TotalText, TotalCenter, TotalTextHeight, Color.White * PulseOpacity);
                HudArt.UsePlain();
            }

            foreach (ScrollingCombatPoints ActiveScrollingPoints in ListScrollingPoints)
            {
                if (ActiveScrollingPoints.IsAwake)
                {
                    RaceHudLayout.DrawTopLeftText(g, Font, ActiveScrollingPoints.Text, ActiveScrollingPoints.ReferenceTopLeft, ScrollingTextHeight, ScrollColor * ActiveScrollingPoints.Opacity);
                }
            }

            foreach (PoppingCombatPoints ActivePoppingPoints in ListPoppingPoints)
            {
                if (ActivePoppingPoints.IsAwake)
                {
                    float PoppingTextHeight = ActivePoppingPoints.Scale * FontCellHeight;
                    RaceHudLayout.DrawCenteredText(g, Font, ActivePoppingPoints.Text, TotalCenter, PoppingTextHeight, Color.White * ActivePoppingPoints.Opacity);
                }
            }
        }
    }
}
