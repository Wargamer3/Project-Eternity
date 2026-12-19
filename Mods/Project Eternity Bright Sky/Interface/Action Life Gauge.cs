using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CEnemyLifeGage: a monster's life gauge over its head, which grows in while Max is locked on it and shrinks away otherwise, with a row of
    /// gekirin marks above it, one to each hit left before the monster rages, each jumping and flashing away as it breaks. The bosses' gauge
    /// (Screen) sits at the bottom of the screen instead, at its full size, with the bosses' life added together.
    /// </summary>
    public class ActionLifeGauge
    {
        public const int RageMarkCount = 16;

        private const int RageStateNone = 0;
        private const int RageStateShown = 1;
        private const int RageStateBreaking = 2;

        private static readonly int[] ArrayRageJump = { 0, 3, 6, 5, 4, 3, 2, 1, 3, 4, 3, 2, 1, 2, 1, 0 };

        private readonly int[] ArrayRageState;
        private readonly int[] ArrayRageFrame;
        private Vector3 Position;
        private int MaximumLife;
        private int Life;
        private bool IsScreen;
        private bool IsShown;
        private float Scale;

        public ActionLifeGauge(int RageCount)
        {
            ArrayRageState = new int[RageMarkCount];
            ArrayRageFrame = new int[RageMarkCount];
            ResetRage(RageCount);
            Position = Vector3.Zero;
            MaximumLife = 0;
            Life = 0;
            IsScreen = false;
            IsShown = false;
            Scale = 0f;
        }

        /// <summary>
        /// ResetGekirin: RageCount marks shown, the rest gone.
        /// </summary>
        public void ResetRage(int RageCount)
        {
            for (int R = 0; R < RageMarkCount; ++R)
            {
                ArrayRageFrame[R] = 0;
                if (R < RageCount)
                {
                    ArrayRageState[R] = RageStateShown;
                }
                else
                {
                    ArrayRageState[R] = RageStateNone;
                }
            }
        }

        /// <summary>
        /// SetView: a gauge Max locks on starts from half its size, one he leaves from its full size.
        /// </summary>
        public void SetView(bool IsVisible)
        {
            if (IsVisible)
            {
                if (!IsShown)
                {
                    Scale = 0.5f;
                }
            }
            else if (IsShown)
            {
                Scale = 1f;
            }

            IsShown = IsVisible;
        }

        /// <summary>
        /// Set: where the gauge stands (the monster's target point raised by its body height), its life and the marks left; a mark beyond
        /// RageCount that still shows starts breaking.
        /// </summary>
        public void Set(Vector3 Position, int MaximumLife, int Life, int RageCount, bool IsScreen)
        {
            this.Position = Position;
            this.MaximumLife = MaximumLife;
            this.Life = Life;
            this.IsScreen = IsScreen;
            for (int R = 0; R < RageMarkCount; ++R)
            {
                if (R > RageCount - 1 && ArrayRageState[R] == RageStateShown)
                {
                    ArrayRageFrame[R] = 0;
                    ArrayRageState[R] = RageStateBreaking;
                }
            }
        }

        public void Step()
        {
            if (IsScreen)
            {
                Scale = 1f;
                return;
            }

            if (IsShown)
            {
                if (Scale < 1f)
                {
                    Scale += 0.005f + Scale / 3f;
                }

                if (!(Scale < 1f))
                {
                    Scale = 1f;
                }
            }
            else
            {
                if (Scale > 0f)
                {
                    Scale -= 0.01f + Scale / 2f;
                }

                if (Scale <= 0.1f)
                {
                    Scale = 0f;
                }
            }

            for (int R = 0; R < RageMarkCount; ++R)
            {
                if (ArrayRageState[R] == RageStateBreaking)
                {
                    ++ArrayRageFrame[R];
                    if (ArrayRageFrame[R] >= ArrayRageJump.Length || ArrayRageJump[ArrayRageFrame[R]] == 0)
                    {
                        ArrayRageFrame[R] = 0;
                        ArrayRageState[R] = RageStateNone;
                    }
                }
            }
        }

        /// <summary>
        /// The gauge on the game's screen; the marks are left out when IsRageHidden (the anger counter option).
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSky2Interface Interface, Matrix View, Matrix Projection, bool IsRageHidden)
        {
            if (Scale <= 0f || (MaximumLife == 0 && Life == 0))
            {
                return;
            }

            float LifeRate = 0f;
            if (MaximumLife != 0)
            {
                LifeRate = Life / (float)MaximumLife;
            }

            // Untextured primitives take their colours as they are, without the texture's 0x80 scale.
            Color Orange = new Color(255, 96, 0);
            Color Yellow = new Color(255, 255, 0);
            if (IsScreen)
            {
                Interface.Begin(g, false);
                int FrameY = BrightSky2Interface.ScreenHeight - 44;
                Color White = BrightSkyInterface.GetAlpha(0x80);
                Interface.DrawRect(g, Interface.FrameSheet, 16, FrameY, 34, 34, 210, 146, White);
                for (int P = 0; P < 15; ++P)
                {
                    Interface.DrawRect(g, Interface.FrameSheet, 50 + P * 10, FrameY, 10, 34, 244, 146, White);
                }

                Interface.DrawRect(g, Interface.FrameSheet, 200, FrameY, 34, 34, 254, 146, White);
                int Width = (int)(170f * LifeRate * Scale);
                int BarTop = BrightSky2Interface.ScreenHeight - 39 + 12;
                Interface.DrawGradient(g, 48, BarTop, 48 + Width, BarTop + 4, Orange, Yellow);
                g.End();
                return;
            }

            Vector3 Screen = BrightSky2Interface.ProjectToScreen(Position, View, Projection);
            if (Screen.Z < 0f || Screen.Z > 1f)
            {
                return;
            }

            int X = (int)Screen.X;
            int Y = (int)Screen.Y - 24;
            if (Y < 89)
            {
                Y = 88;
            }

            int HalfWidth = (int)(34f * Scale);
            Interface.Begin(g, false);
            Interface.FillBox(g, X - HalfWidth + 2, Y, X + HalfWidth + 2, Y + 4, new Color(30, 20, 30));
            int Left = X - HalfWidth;
            int Right = (int)(2f * HalfWidth * LifeRate) + Left;
            Interface.DrawGradient(g, Left, Y - 2, Right, Y + 2, Orange, Yellow);

            if (!IsRageHidden)
            {
                int MarkX = Left;
                int MarkY = Y - 12;
                for (int R = 0; R < RageMarkCount; ++R)
                {
                    if (ArrayRageState[R] != RageStateNone)
                    {
                        int Jump = ArrayRageJump[ArrayRageFrame[R]] * 4;
                        Interface.DrawRect(g, Interface.FrameSheet, MarkX, MarkY - Jump, 8, 8, 0x78, 0xCA, BrightSkyInterface.GetAlpha(0x80));
                    }

                    MarkX += 8;
                }

                g.End();
                Interface.Begin(g, true);
                MarkX = Left;
                for (int R = 0; R < RageMarkCount; ++R)
                {
                    if (ArrayRageState[R] == RageStateBreaking)
                    {
                        int Jump = ArrayRageJump[ArrayRageFrame[R]] * 4;
                        Interface.DrawStretch(g, Interface.FrameSheet, MarkX - 4, MarkY - Jump - 4, 16, 16, 0x78, 0xCA, 8, 8, BrightSkyInterface.GetAlpha(0x40));
                    }

                    MarkX += 8;
                }
            }

            g.End();
        }
    }
}
