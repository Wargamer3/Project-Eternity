using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A rectangle the player drags over the Scene view to select the pieces whose centers it encloses.
    internal sealed class SceneBoxSelection
    {
        internal bool Dragging;
        // Shift or multi-select was held when the drag started, so the box adds to the selection.
        internal bool ExtendsSelection;
        Point Start;

        internal void Begin(Point Pointer, bool Extends)
        {
            Start = Pointer;
            ExtendsSelection = Extends;
            Dragging = true;
        }

        // From the start to the pointer, both kept inside the view.
        internal Rectangle GetBounds(Rectangle View, Point Pointer)
        {
            int StartX = Math.Clamp(Start.X, View.Left, View.Right - 1);
            int StartY = Math.Clamp(Start.Y, View.Top, View.Bottom - 1);
            int EndX = Math.Clamp(Pointer.X, View.Left, View.Right - 1);
            int EndY = Math.Clamp(Pointer.Y, View.Top, View.Bottom - 1);
            return new Rectangle(Math.Min(StartX, EndX), Math.Min(StartY, EndY), Math.Abs(EndX - StartX) + 1, Math.Abs(EndY - StartY) + 1);
        }
    }
}
