using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The band of light that spreads behind Max while he thinks (GradationSet, GradationStep) and turns golden or blue with what came of it, and the scribble
    /// in the cloud of a failure.
    /// </summary>
    public class InventionBack
    {
        private const int Middle = 224;
        private const int GrowStep = 4;
        private const int FullHeight = 90;
        private const int StripHeight = 2;
        private const float ColorStep = 2f;
        private const float MiddleOpacity = 0.5f;
        private static readonly Vector3 ThinkMiddle = new Vector3(128f);
        private static readonly Vector3 SuccessEdge = new Vector3(240f, 140f, 80f);
        private static readonly Vector3 SuccessMiddle = new Vector3(255f, 255f, 0f);
        private static readonly Vector3 FailureMiddle = new Vector3(0f, 0f, 255f);
        private static readonly Rectangle ScribblePlace = new Rectangle(96, 52, 106, 80);
        private const int ScribbleLineCount = 24;
        private const float ScribbleWidth = 2f;

        private readonly BrightSky2Interface Interface;
        private bool IsShown;
        private int Height;
        private Vector3 EdgeColor;
        private Vector3 MiddleColor;
        private Vector3 EdgeGoal;
        private Vector3 MiddleGoal;

        public InventionBack(BrightSky2Interface Interface)
        {
            this.Interface = Interface;
            IsShown = false;
            Height = 0;
            EdgeColor = Vector3.Zero;
            MiddleColor = ThinkMiddle;
            EdgeGoal = Vector3.Zero;
            MiddleGoal = ThinkMiddle;
        }

        public void Clear()
        {
            IsShown = false;
        }

        public void Grow()
        {
            IsShown = true;
            Height = 0;
            EdgeColor = Vector3.Zero;
            MiddleColor = ThinkMiddle;
            EdgeGoal = EdgeColor;
            MiddleGoal = MiddleColor;
        }

        public void SetSuccess(bool IsSuccess)
        {
            EdgeGoal = Vector3.Zero;
            MiddleGoal = FailureMiddle;
            if (IsSuccess)
            {
                EdgeGoal = SuccessEdge;
                MiddleGoal = SuccessMiddle;
            }
        }

        public void Step()
        {
            Height = Math.Min(FullHeight, Height + GrowStep);
            EdgeColor = StepColor(EdgeColor, EdgeGoal);
            MiddleColor = StepColor(MiddleColor, MiddleGoal);
        }

        private static Vector3 StepColor(Vector3 ActiveColor, Vector3 GoalColor)
        {
            Vector3 Reach = new Vector3(ColorStep);
            return ActiveColor + Vector3.Clamp(GoalColor - ActiveColor, -Reach, Reach);
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (!IsShown)
            {
                return;
            }

            for (int H = 0; H < Height; H += StripHeight)
            {
                float Ratio = H / (float)Height;
                Color StripColor = new Color(Vector3.Lerp(MiddleColor, EdgeColor, Ratio) / byte.MaxValue) * (MiddleOpacity * (1f - Ratio));
                Interface.FillBox(g, 0, Middle - H - StripHeight, BrightSky2Interface.ScreenWidth, Middle - H, StripColor);
                Interface.FillBox(g, 0, Middle + H, BrightSky2Interface.ScreenWidth, Middle + H + StripHeight, StripColor);
            }
        }

        /// <summary>
        /// Lines without order, other ones each time.
        /// </summary>
        public void DrawScribble(CustomSpriteBatch g, Vector2 CloudPosition, Random Randomizer)
        {
            Vector2 Corner = CloudPosition + new Vector2(ScribblePlace.X, ScribblePlace.Y);
            Vector2 Start = Corner + new Vector2(Randomizer.Next(ScribblePlace.Width), Randomizer.Next(ScribblePlace.Height));
            for (int L = 0; L < ScribbleLineCount; ++L)
            {
                Vector2 End = Corner + new Vector2(Randomizer.Next(ScribblePlace.Width), Randomizer.Next(ScribblePlace.Height));
                Vector2 Way = End - Start;
                g.Draw(Interface.PixelTexture, Start, null, Color.Black, (float)Math.Atan2(Way.Y, Way.X), Vector2.Zero, new Vector2(Way.Length(), ScribbleWidth),
                    SpriteEffects.None, 0f);
                Start = End;
            }
        }
    }
}
