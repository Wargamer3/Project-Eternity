using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the distant towns drew in the latest frame, for the timing overlay.
    public sealed class TownDrawCounts
    {
        public const int BoxWidth = 260;
        const int LineHeight = 16;
        // The buildings in view, and the draw calls and triangles they took.
        public int Buildings;
        public int Draws;
        public int Triangles;
        // The draws and triangles of surfaces without authored detail levels, which keep their full detail at any distance.
        public int FullDetailDraws;
        public int FullDetailTriangles;
        // The surfaces their detail levels left out, being too small on screen.
        public int HiddenSurfaces;
        // The road pieces placed on the ground again for the frame.
        public int Roads;

        public void Clear()
        {
            Buildings = 0;
            Draws = 0;
            Triangles = 0;
            FullDetailDraws = 0;
            FullDetailTriangles = 0;
            HiddenSurfaces = 0;
            Roads = 0;
        }

        // Lists the counts from X and Y down, and returns the height it took.
        public int Draw(CustomSpriteBatch g, int X, int Y)
        {
            int Lines = 5;
            if (GameScreen.sprPixel != null)
            {
                g.Draw(GameScreen.sprPixel, new Rectangle(X - 6, Y - 4, BoxWidth, Lines * LineHeight + 8), new Color(0, 0, 0, 170));
            }

            TextHelper.DrawText(g, "Towns  " + Buildings + " buildings  " + Roads + " roads", new Vector2(X, Y), Color.White);
            TextHelper.DrawText(g, "Draws  " + Draws + "   Triangles  " + Triangles, new Vector2(X + 10, Y + LineHeight), Color.White);
            TextHelper.DrawText(g, "Full detail draws  " + FullDetailDraws, new Vector2(X + 10, Y + LineHeight * 2), Color.White);
            TextHelper.DrawText(g, "Full detail triangles  " + FullDetailTriangles, new Vector2(X + 10, Y + LineHeight * 3), Color.White);
            TextHelper.DrawText(g, "Hidden by detail level  " + HiddenSurfaces, new Vector2(X + 10, Y + LineHeight * 4), Color.White);
            return Lines * LineHeight + 8;
        }
    }
}
