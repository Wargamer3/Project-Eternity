using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A flat circle around a point of the world, drawn as screen lines in the editor's view, for brush sizes and marked spots.
    public sealed class EditorRing
    {
        public readonly Viewport Pane;
        public readonly Matrix View;
        public readonly Matrix Projection;
        // The part of the pane the world shows through, outside the editor's panels.
        public readonly Rectangle Clip;

        public EditorRing(Viewport Pane, Matrix View, Matrix Projection, Rectangle Clip)
        {
            this.Pane = Pane;
            this.View = View;
            this.Projection = Projection;
            this.Clip = Clip;
        }

        // In pixels of the pane, with the depth in Z: between 0 and 1 when the point is in front of the camera.
        public Vector3 ToScreen(Vector3 World)
        {
            return Pane.Project(WorldAnchor.Render(World), Projection, View, Matrix.Identity);
        }

        public void Draw(CustomSpriteBatch Batch, Vector3 World, float Radius, Color Tint)
        {
            Vector2 Last = Vector2.Zero;
            bool Visible = false;
            for (int P = 0; P <= 48; P++)
            {
                float Heading = MathHelper.TwoPi * P / 48f;
                Vector3 At = World + new Vector3(MathF.Cos(Heading) * Radius, .5f, MathF.Sin(Heading) * Radius);
                Vector3 Pixel = Pane.Project(WorldAnchor.Render(At), Projection, View, Matrix.Identity);
                Vector2 Next = new Vector2(Pixel.X, Pixel.Y);
                bool OnScreen = Pixel.Z > 0f && Pixel.Z < 1f && Clip.Contains(Next);
                if (Visible && OnScreen)
                {
                    Vector2 Delta = Next - Last;
                    Batch.Draw(GameScreen.sprPixel, Last, null, Tint, MathF.Atan2(Delta.Y, Delta.X), Vector2.Zero, new Vector2(Delta.Length() + 1f, 2f), SpriteEffects.None, 0f);
                }
                Last = Next;
                Visible = OnScreen;
            }
        }

        // A straight line between two points of the world, left out when either end is off screen.
        public void DrawSegment(CustomSpriteBatch Batch, Vector3 From, Vector3 To, Color Tint)
        {
            Vector3 Start = ToScreen(From);
            Vector3 End = ToScreen(To);
            Vector2 StartPixel = new Vector2(Start.X, Start.Y);
            Vector2 EndPixel = new Vector2(End.X, End.Y);
            if (Start.Z <= 0f || Start.Z >= 1f || End.Z <= 0f || End.Z >= 1f || !Clip.Contains(StartPixel) || !Clip.Contains(EndPixel))
            {
                return;
            }
            Vector2 Delta = EndPixel - StartPixel;
            Batch.Draw(GameScreen.sprPixel, StartPixel, null, Tint, MathF.Atan2(Delta.Y, Delta.X), Vector2.Zero, new Vector2(Delta.Length() + 1f, 2f), SpriteEffects.None, 0f);
        }

        // A small filled square on a point of the world, left out when the point is off screen.
        public void DrawDot(CustomSpriteBatch Batch, Vector3 World, int Size, Color Tint)
        {
            Vector3 Pixel = ToScreen(World);
            Vector2 Center = new Vector2(Pixel.X, Pixel.Y);
            if (Pixel.Z <= 0f || Pixel.Z >= 1f || !Clip.Contains(Center))
            {
                return;
            }
            Batch.Draw(GameScreen.sprPixel, new Rectangle(Convert.ToInt32(Pixel.X) - Size / 2, Convert.ToInt32(Pixel.Y) - Size / 2, Size, Size), Tint);
        }

        // A short name in a dark box beside a marked point, so markers are told apart by text and not only by their color.
        public void DrawLabel(CustomSpriteBatch Batch, Vector3 World, string Text, Color Tint)
        {
            Vector3 Pixel = ToScreen(World);
            Point Corner = new Point(Convert.ToInt32(Pixel.X) + 8, Convert.ToInt32(Pixel.Y) - 22);
            if (Pixel.Z <= 0f || Pixel.Z >= 1f || !Clip.Contains(Corner))
            {
                return;
            }

            int Width = Convert.ToInt32(TextHelper.fntShadowFont.MeasureString(Text).X * .92f) + 8;
            WorldEditorUI.Fill(Batch, new Rectangle(Corner.X, Corner.Y, Width, 20), new Color(12, 16, 20, 220));
            WorldEditorUI.Label(Batch, Text, Corner.X + 4, Corner.Y + 1, Width - 4, Tint);
        }
    }
}
