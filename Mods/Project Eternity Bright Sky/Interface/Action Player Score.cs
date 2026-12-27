using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// DamageScore2: the damage of a player's character, jumping up from above its head in red and falling away.
    /// </summary>
    public class ActionPlayerScore
    {
        private enum ScorePhases { None, Appear, Hold, Fade }

        private const int DigitU = 78;
        private const int DigitV = 162;
        private const int DigitWidth = 14;
        private const int DigitHeight = 19;
        private const int DigitSourceWidth = 12;
        private const int DigitSourceHeight = 17;

        private string Text;
        private ScorePhases Phase;
        private float Progress;
        private float Alpha;
        private float Height;
        private int Offset;

        public ActionPlayerScore()
        {
            Clear();
        }

        public void Clear()
        {
            Text = string.Empty;
            Phase = ScorePhases.None;
            Progress = 0f;
            Alpha = 0f;
            Height = 0f;
            Offset = 0;
        }

        public void Set(int Damage, float NewHeight)
        {
            Alpha = 0f;
            Text = Damage.ToString(CultureInfo.InvariantCulture);
            Phase = ScorePhases.Appear;
            Offset = 0;
            Height = 2f * NewHeight;
            Progress = 0f;
        }

        /// <summary>
        /// CDamageScore2::Step: a jump over 10 ticks, a hold of 20 and a fall of 8.
        /// </summary>
        public void Step()
        {
            if (Phase == ScorePhases.Appear)
            {
                Progress += 0.1f;
                Alpha += 0.1f;
                Offset = (int)(64f * Math.Sin(-(MathHelper.Pi - MathHelper.PiOver4) * Progress));
                if (Progress > 1f)
                {
                    Phase = ScorePhases.Hold;
                    Progress = 0f;
                    Alpha = 1f;
                }
            }

            if (Phase == ScorePhases.Hold)
            {
                Progress += 0.05f;
                if (Progress > 1f)
                {
                    Phase = ScorePhases.Fade;
                    Progress = 0f;
                }
            }

            if (Phase == ScorePhases.Fade)
            {
                Progress += 0.125f;
                Alpha -= 0.125f;
                Offset += (int)(8f * Progress);
                if (Progress > 1f)
                {
                    Phase = ScorePhases.None;
                    Alpha = 0f;
                }
            }
        }

        /// <summary>
        /// Over the character's place, in a batch already begun on the game's screen.
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSky2Interface Interface, Matrix View, Matrix Projection, Vector3 PlayerPosition)
        {
            if (Phase == ScorePhases.None || Text.Length == 0)
            {
                return;
            }

            Vector3 Screen = BrightSky2Interface.ProjectToScreen(PlayerPosition + new Vector3(0f, Height, 0f), View, Projection);
            if (Screen.Z < 0f || Screen.Z > 1f)
            {
                return;
            }

            Color DigitColor = BrightSkyInterface.GetColor(220, 96, 96, (int)(128f * Alpha));
            for (int D = 0; D < Text.Length; ++D)
            {
                int Digit = Text[D] - '0';
                int X = (int)Screen.X - Text.Length * DigitWidth / 2 + D * DigitWidth;
                int Y = (int)Screen.Y + Offset;
                Interface.DrawStretch(g, Interface.FrameSheet, X, Y, DigitWidth, DigitHeight, DigitU + Digit * DigitSourceWidth, DigitV, DigitSourceWidth,
                    DigitSourceHeight, DigitColor);
            }
        }
    }
}
