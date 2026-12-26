using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.Core.Item
{
    public class Scrollbar : IUIElement
    {
        public delegate void OnScrollbarChangeDelegate(float ScrollbarValue);

        private const float WheelValuePerNotch = 120f;

        private Texture2D sprScrollbarBackground;
        private Texture2D sprScrollbar;

        private OnScrollbarChangeDelegate OnScrollbarChange;

        private Vector2 Position;
        private int Height;
        private int Width;
        private int SectionSize;
        private int ScrollbarBarHeight;
        private int ScrollbarBarUsableHeight;
        private bool HasArrows;

        private float ScrollbarBarPositionY;
        private float ScrollbarValue;
        private float ScrollbarValueMax;
        private int MouseClickOffsetY;

        public Scrollbar(Texture2D sprScrollbar, Vector2 Position, int Height, float ScrollbarValueMax, OnScrollbarChangeDelegate OnScrollbarChange)
        {
            this.sprScrollbar = sprScrollbar;
            this.Position = Position;
            this.Height = Height;
            this.ScrollbarValueMax = Math.Max(0, ScrollbarValueMax);
            this.OnScrollbarChange = OnScrollbarChange;

            HasArrows = true;

            MouseClickOffsetY = -1;

            Width = sprScrollbar.Width / 4;
            SectionSize = sprScrollbar.Height / 4;
            ScrollbarBarHeight = SectionSize;
            ScrollbarBarPositionY = Position.Y + SectionSize;

            ScrollbarBarUsableHeight = Height - ScrollbarBarHeight - SectionSize - SectionSize;
        }

        public Scrollbar(Texture2D sprScrollbarBackground, Texture2D sprScrollbar, Vector2 Position, float Ratio, int Height, float ScrollbarValueMax, OnScrollbarChangeDelegate OnScrollbarChange)
        {
            this.sprScrollbarBackground = sprScrollbarBackground;
            this.sprScrollbar = sprScrollbar;
            this.Position = Position;
            this.Height = Height;
            this.ScrollbarValueMax = Math.Max(0, ScrollbarValueMax);
            this.OnScrollbarChange = OnScrollbarChange;
            this.HasArrows = false;

            MouseClickOffsetY = -1;

            Width = (int)(sprScrollbar.Width * Ratio);
            SectionSize = 0;
            ScrollbarBarHeight = Math.Min((int)(sprScrollbar.Height * Ratio), Height / 2);
            ScrollbarBarPositionY = Position.Y;

            ScrollbarBarUsableHeight = Height - ScrollbarBarHeight - SectionSize - SectionSize;
        }

        public void Update(GameTime gameTime)
        {
            if (MouseClickOffsetY >= 0)
            {
                if (!MouseHelper.InputLeftButtonHold())
                {
                    MouseClickOffsetY = -1;
                }
                else if (MouseHelper.MouseMoved())
                {
                    DragBar();
                }
            }
            else if (ScrollbarValueMax > 0 && MouseHelper.InputLeftButtonPressed() && IsInsideTrack(MouseHelper.MouseStateCurrent.X, MouseHelper.MouseStateCurrent.Y))
            {
                if (MouseHelper.MouseStateCurrent.Y >= ScrollbarBarPositionY && MouseHelper.MouseStateCurrent.Y < ScrollbarBarPositionY + ScrollbarBarHeight)
                {
                    MouseClickOffsetY = MouseHelper.MouseStateCurrent.Y - (int)ScrollbarBarPositionY;
                }
                else
                {
                    MouseClickOffsetY = ScrollbarBarHeight / 2;
                    DragBar();
                }

                //The press belongs to the scrollbar, the list behind it does not receive it.
                InputHelper.ResetState();
            }
        }

        /// <summary>
        /// Scroll with the mouse wheel when the mouse is over the list that this scrollbar moves, for a screen with several lists.
        /// </summary>
        /// <param name="ListArea">Where the list is drawn.</param>
        /// <param name="WheelNotchValue">How far one notch of the wheel scrolls.</param>
        public void UpdateMouseWheel(Rectangle ListArea, float WheelNotchValue)
        {
            int MouseX = MouseHelper.MouseStateCurrent.X;
            int MouseY = MouseHelper.MouseStateCurrent.Y;
            if (ListArea.Contains(MouseX, MouseY) || IsInsideTrack(MouseX, MouseY))
            {
                UpdateMouseWheel(WheelNotchValue);
            }
        }

        /// <summary>
        /// Scroll with the mouse wheel wherever the mouse is, for a screen with a single list.
        /// </summary>
        /// <param name="WheelNotchValue">How far one notch of the wheel scrolls.</param>
        public void UpdateMouseWheel(float WheelNotchValue)
        {
            int WheelValue = MouseHelper.InputMouseWheelValue();
            if (WheelValue != 0)
            {
                ScrollTo(ScrollbarValue - WheelValue / WheelValuePerNotch * WheelNotchValue);
            }
        }

        public void ChangeMaxValue(float NewMaxValue)
        {
            ScrollbarValueMax = Math.Max(0, NewMaxValue);

            if (ScrollbarValue > ScrollbarValueMax)
            {
                ScrollTo(ScrollbarValueMax);
            }
            else
            {
                SetValue(ScrollbarValue);
            }
        }

        /// <summary>
        /// Move the bar to a value that the owner already uses, without calling the change delegate.
        /// </summary>
        public void SetValue(float NewValue)
        {
            ScrollbarValue = MathHelper.Clamp(NewValue, 0, ScrollbarValueMax);
            ScrollbarBarPositionY = Position.Y + SectionSize;

            if (ScrollbarValueMax > 0)
            {
                ScrollbarBarPositionY += ScrollbarValue / ScrollbarValueMax * ScrollbarBarUsableHeight;
            }
        }

        private void ScrollTo(float NewValue)
        {
            SetValue(NewValue);
            OnScrollbarChange(ScrollbarValue);
        }

        private void DragBar()
        {
            float NewBarPositionY = MouseHelper.MouseStateCurrent.Y - MouseClickOffsetY;
            ScrollTo((NewBarPositionY - Position.Y - SectionSize) / ScrollbarBarUsableHeight * ScrollbarValueMax);
        }

        private bool IsInsideTrack(int X, int Y)
        {
            return X >= Position.X && X <= Position.X + Width && Y >= Position.Y + SectionSize && Y <= Position.Y + Height - SectionSize;
        }

        public void Select()
        {
        }

        public void Unselect()
        {
        }

        public void Enable()
        {
        }

        public void Disable()
        {
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (HasArrows)
            {
                DrawTopArrow(g);
                DrawBottomArrow(g);
                DrawScrollbarBackground(g);
                DrawScrollbarBar(g);
            }
            else if (ScrollbarValueMax > 0)
            {
                g.Draw(sprScrollbarBackground, new Rectangle((int)Position.X, (int)Position.Y, Width, Height), null, Color.White);
                g.Draw(sprScrollbar, new Rectangle((int)Position.X, (int)ScrollbarBarPositionY, Width, ScrollbarBarHeight), null, Color.White);
            }
        }

        private void DrawTopArrow(CustomSpriteBatch g)
        {
            g.Draw(sprScrollbar, new Rectangle((int)Position.X, (int)Position.Y, Width, SectionSize), new Rectangle(0, 0, Width, SectionSize), Color.White);
        }

        private void DrawBottomArrow(CustomSpriteBatch g)
        {
            g.Draw(sprScrollbar, new Rectangle((int)Position.X, (int)Position.Y + Height - SectionSize, Width, SectionSize), new Rectangle(0, sprScrollbar.Height - SectionSize, Width, SectionSize), Color.White);
        }

        private void DrawScrollbarBar(CustomSpriteBatch g)
        {
            g.Draw(sprScrollbar, new Rectangle((int)Position.X, (int)ScrollbarBarPositionY, Width, SectionSize), new Rectangle(0, SectionSize * 2, Width, ScrollbarBarHeight), Color.White);
        }

        private void DrawScrollbarBackground(CustomSpriteBatch g)
        {
            g.Draw(sprScrollbar, new Rectangle((int)Position.X, (int)Position.Y + SectionSize, Width, Height - SectionSize - SectionSize), new Rectangle(0, SectionSize, Width, SectionSize), Color.White);
        }
    }
}
