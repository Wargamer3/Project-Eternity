using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The bar at the bottom of the turn menu: whose turn it is, the combatant's hit points, the actions and reaction it has left, its Speed and its Focus.
    public static class EncounterResourceBar
    {
        public const int BarHeight = 30;
        const int PipSize = 12;
        const int PipSpacing = 4;
        const int LabelGap = 8;
        const int GroupSpacing = 28;
        const int SideMargin = 14;
        // The space between the hit point bar of the controlled character and this one, in a pane too narrow to center it.
        const int BarGap = 10;

        // Lays the bar out once to measure it, then again to draw it centered. In a pane too narrow for all of it, the name and the hit points are left out:
        // the bar of the controlled character says them just beside.
        public static void Draw(CustomSpriteBatch g, PlayerCharacter Character)
        {
            Viewport Pane = g.GraphicsDevice.Viewport;
            int FreeLeft = HealthBars.ControlledBarRight + BarGap;
            bool ShowsHitPoints = true;
            int Width = Lay(g, Character, 0, 0, ShowsHitPoints, false) + SideMargin * 2;
            if (FreeLeft + Width > Pane.Width)
            {
                ShowsHitPoints = false;
                Width = Lay(g, Character, 0, 0, ShowsHitPoints, false) + SideMargin * 2;
            }

            int Left = System.Math.Max(FreeLeft, (Pane.Width - Width) / 2);
            int Top = Pane.Height - BarHeight - 10;
            g.Draw(GameScreen.sprPixel, new Rectangle(Left, Top, Width, BarHeight), new Color(18, 16, 14, 225));
            g.Draw(GameScreen.sprPixel, new Rectangle(Left, Top, Width, 2), new Color(200, 160, 90, 255));
            Lay(g, Character, Left + SideMargin, Top, ShowsHitPoints, true);
        }

        // Each group in turn from Left; returns the width they take. Draws them only when Drawing.
        static int Lay(CustomSpriteBatch g, PlayerCharacter Character, int Left, int Top, bool ShowsHitPoints, bool Drawing)
        {
            SpriteFont Font = TextHelper.fntShadowFont;
            int TextY = Top + (BarHeight - Font.LineSpacing) / 2;
            int PipY = Top + (BarHeight - PipSize) / 2;
            int X = Left;

            if (ShowsHitPoints)
            {
                X = LayLabel(g, Font, Character.Name, X, TextY, new Color(230, 200, 140), Drawing) + GroupSpacing;
                X = LayLabel(g, Font, "HP " + Character.CurrentHP + "/" + Character.MaxHP, X, TextY, Color.White, Drawing) + GroupSpacing;
            }

            X = LayLabel(g, Font, "Actions", X, TextY, Color.LightGray, Drawing) + LabelGap;
            int ActionPips = System.Math.Max(3, Character.Combat.ActionsLeft);
            for (int A = 0; A < ActionPips; A++)
            {
                X = LayPip(g, X, PipY, A < Character.Combat.ActionsLeft, new Color(90, 200, 90), Drawing);
            }
            if (Character.Combat.QuickenedActionLeft)
            {
                X = LayPip(g, X, PipY, true, new Color(230, 200, 70), Drawing);
            }
            X += GroupSpacing;

            X = LayLabel(g, Font, "Reaction", X, TextY, Color.LightGray, Drawing) + LabelGap;
            X = LayPip(g, X, PipY, Character.Combat.ReactionLeft > 0 && !Character.Combat.LosesReaction(), new Color(230, 130, 50), Drawing) + GroupSpacing;

            X = LayLabel(g, Font, "Speed " + PracticeMath.LandSpeedFeet(Character) + " ft", X, TextY, Color.LightGray, Drawing);
            if (Character.Combat.Focus.Capacity > 0)
            {
                X = LayLabel(g, Font, "Focus " + Character.Combat.Focus.Points + "/" + Character.Combat.Focus.Capacity, X + GroupSpacing, TextY, new Color(140, 170, 255), Drawing);
            }

            return X - Left;
        }

        // Returns where the text ends.
        static int LayLabel(CustomSpriteBatch g, SpriteFont Font, string Text, int X, int Y, Color TextColor, bool Drawing)
        {
            if (Drawing)
            {
                TextHelper.DrawText(g, Text, new Vector2(X, Y), TextColor);
            }

            return X + System.Convert.ToInt32(Font.MeasureString(Text).X);
        }

        // A filled square for what is left, an outline for what is spent. Returns where the next pip starts.
        static int LayPip(CustomSpriteBatch g, int X, int Y, bool Remains, Color PipColor, bool Drawing)
        {
            if (Drawing && Remains)
            {
                g.Draw(GameScreen.sprPixel, new Rectangle(X, Y, PipSize, PipSize), PipColor);
            }
            else if (Drawing)
            {
                Color Spent = new Color(90, 90, 90);
                g.Draw(GameScreen.sprPixel, new Rectangle(X, Y, PipSize, 1), Spent);
                g.Draw(GameScreen.sprPixel, new Rectangle(X, Y + PipSize - 1, PipSize, 1), Spent);
                g.Draw(GameScreen.sprPixel, new Rectangle(X, Y, 1, PipSize), Spent);
                g.Draw(GameScreen.sprPixel, new Rectangle(X + PipSize - 1, Y, 1, PipSize), Spent);
            }

            return X + PipSize + PipSpacing;
        }
    }
}
