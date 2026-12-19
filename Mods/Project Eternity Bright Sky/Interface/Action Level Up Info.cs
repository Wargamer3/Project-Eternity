using System;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CLevelupInfo: the LEVEL UP label (70 by 12 at 0, 0xA2 of the frame sheet) with its weapon mark (16 by 16 at 0x30, 0x40) that shows when
    /// a weapon rises a level. It rises into place while it appears, flashes with four added copies a pixel larger each, holds, then fades,
    /// each phase over ten ticks.
    /// </summary>
    public class ActionLevelUpInfo
    {
        public enum Phases { None, Appear, Flash, Hold, Fade }

        private const int LabelWidth = 70;
        private const int LabelHeight = 12;
        private const int LabelU = 0;
        private const int LabelV = 0xA2;
        private const int MarkSize = 0x10;
        private const int MarkU = 0x30;
        private const int MarkV = 0x40;
        private const int MarkLift = 3;
        private const float RiseHeight = 32f;
        private const float ProgressStep = 0.1f;
        private const float ProgressEnd = 0.9f;
        private const int FlashCopyCount = 4;
        private const float FlashAlpha = 32f;

        public Phases Phase;
        public int WeaponSlot;
        private float Progress;
        private int X;
        private int Y;

        public ActionLevelUpInfo()
        {
            Phase = Phases.None;
            WeaponSlot = 0;
            Progress = 0f;
            X = 0;
            Y = 0;
        }

        /// <summary>
        /// SetLevelUpInfo: the label centred 0x23 left and 6 above the screen point.
        /// </summary>
        public void Set(int ScreenX, int ScreenY, int Slot)
        {
            Progress = 0f;
            Phase = Phases.Appear;
            X = ScreenX - 0x23;
            Y = ScreenY - 6;
            WeaponSlot = Slot;
        }

        public void Clear()
        {
            Phase = Phases.None;
        }

        /// <summary>
        /// CLevelupInfo::Step: each phase ends once its progress passes 0.9.
        /// </summary>
        public void Step()
        {
            if (Phase == Phases.None)
            {
                return;
            }

            if (Progress < ProgressEnd)
            {
                Progress += ProgressStep;
                return;
            }

            Progress = 0f;
            if (Phase == Phases.Fade)
            {
                Phase = Phases.None;
            }
            else
            {
                Phase = Phase + 1;
            }
        }

        /// <summary>
        /// CLevelupInfo::Draw on the game's screen.
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSky2Interface Interface)
        {
            if (Phase == Phases.None || Interface.FrameSheet == null)
            {
                return;
            }

            int Rise = 0;
            int Alpha = 0x80;
            switch (Phase)
            {
                case Phases.Appear:
                    Rise = (int)(RiseHeight * Math.Sin((Math.PI + Math.PI / 2) * Progress - Math.PI / 2));
                    Alpha = (int)(128f * Progress);
                    break;

                case Phases.Fade:
                    Alpha = 0x80 - (int)(128f * Progress);
                    break;
            }

            Interface.Begin(g, false);
            DrawLabel(g, Interface, 0, Y - Rise, Alpha);
            g.End();

            if (Phase == Phases.Flash)
            {
                int PulseAlpha = (int)(FlashAlpha * Math.Sin(Math.PI * Progress));
                Interface.Begin(g, true);
                for (int I = 0; I < FlashCopyCount; ++I)
                {
                    DrawLabel(g, Interface, I, Y, PulseAlpha);
                }

                g.End();
            }
        }

        /// <summary>
        /// The label and its mark, Grow pixels larger on each side.
        /// </summary>
        private void DrawLabel(CustomSpriteBatch g, BrightSky2Interface Interface, int Grow, int LabelY, int Alpha)
        {
            Interface.DrawStretch(g, Interface.FrameSheet, X - Grow, LabelY - Grow, LabelWidth + Grow * 2, LabelHeight + Grow * 2, LabelU, LabelV, LabelWidth,
                LabelHeight, BrightSkyInterface.GetAlpha(Alpha));
            Interface.DrawStretch(g, Interface.FrameSheet, X - Grow - MarkSize, LabelY - Grow - MarkLift, MarkSize + Grow * 2, MarkSize + Grow * 2, MarkU, MarkV,
                MarkSize, MarkSize, BrightSkyInterface.GetAlpha(Alpha));
        }
    }
}
