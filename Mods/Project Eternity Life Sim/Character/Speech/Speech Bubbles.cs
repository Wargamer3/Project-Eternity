using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Speech bubbles of the people in loaded chunks: a new line replaces the last one, time counts down with the simulation and
    // each player's view draws the bubbles near its camera focus over the speakers' heads.
    public static class SpeechBubbles
    {
        public const int MaximumWidth = 260;
        public const int Padding = 6;
        public const float DrawReach = 40f * PracticeMath.UnitsPerMeter;
        public const float HeadClearance = PhysicsManager.CharacterLength * 1.15f;

        public static void Say(PlayerCharacter Speaker, string Text, double Seconds)
        {
            Speaker.Speech = new SpeechBubble(Text, Seconds);
        }

        public static void Advance(double Seconds)
        {
            foreach (MapInfo LoadedChunk in WorldStream.ByCoord.Values)
            {
                if (LoadedChunk.People == null)
                {
                    continue;
                }
                foreach (PlayerCharacter LoadedPerson in LoadedChunk.People)
                {
                    if (LoadedPerson.Speech == null)
                    {
                        continue;
                    }
                    LoadedPerson.Speech.Remaining -= Seconds;
                    if (LoadedPerson.Speech.Remaining <= 0d)
                    {
                        LoadedPerson.Speech = null;
                    }
                }
            }
        }

        // Pane starts at 0, 0: the pixels are relative to the viewport the batch draws in. Focus is the camera's look-at point.
        public static void Draw(CustomSpriteBatch g, SpriteFont Font, Viewport Pane, Matrix View, Matrix Projection, Vector3 Focus)
        {
            foreach (MapInfo LoadedChunk in WorldStream.ByCoord.Values)
            {
                if (LoadedChunk.People == null)
                {
                    continue;
                }
                Vector3 Shift = ChunkOrigin.Shift(LoadedChunk);
                foreach (PlayerCharacter LoadedPerson in LoadedChunk.People)
                {
                    if (LoadedPerson.Speech == null)
                    {
                        continue;
                    }
                    Vector3 LocalHead = new Vector3(LoadedPerson.Position.X, LoadedPerson.Position.Y, LoadedPerson.Position.Z + HeadClearance);
                    Vector3 Head = ChunkOrigin.ModelWorld(LocalHead, Shift);
                    if (Vector3.Distance(Head, Focus) > DrawReach)
                    {
                        continue;
                    }
                    Vector3 Pixel = Pane.Project(WorldAnchor.Render(Head), Projection, View, Matrix.Identity);
                    if (Pixel.Z <= 0f || Pixel.Z >= 1f)
                    {
                        continue;
                    }
                    DrawBubble(g, Font, LoadedPerson.Speech, new Vector2(Pixel.X, Pixel.Y));
                }
            }
        }

        // The bubble sits above the point with a small tail pointing down to it.
        static void DrawBubble(CustomSpriteBatch g, SpriteFont Font, SpeechBubble Bubble, Vector2 Point)
        {
            List<string> ListLine = TextHelper.FitToWidth(Font, Bubble.Text, MaximumWidth);
            float Width = 0f;
            foreach (string ActiveLine in ListLine)
            {
                Width = Math.Max(Width, Font.MeasureString(ActiveLine).X);
            }
            int LineHeight = Font.LineSpacing;
            int BoxWidth = Convert.ToInt32(Width) + Padding * 2;
            int BoxHeight = LineHeight * ListLine.Count + Padding * 2;
            const int TailHeight = 8;
            float Opacity = Bubble.GetOpacity();
            int Left = Convert.ToInt32(Point.X) - BoxWidth / 2;
            int Top = Convert.ToInt32(Point.Y) - TailHeight - BoxHeight;
            Color Edge = new Color(40, 40, 48) * Opacity;
            Color Fill = new Color(250, 248, 240) * (.94f * Opacity);
            g.Draw(GameScreen.sprPixel, new Rectangle(Left - 1, Top - 1, BoxWidth + 2, BoxHeight + 2), Edge);
            g.Draw(GameScreen.sprPixel, new Rectangle(Left, Top, BoxWidth, BoxHeight), Fill);
            for (int T = 0; T < TailHeight; T++)
            {
                int TailWidth = (TailHeight - T) * 2;
                g.Draw(GameScreen.sprPixel, new Rectangle(Convert.ToInt32(Point.X) - TailWidth / 2, Top + BoxHeight + T, TailWidth, 1), Fill);
            }
            for (int L = 0; L < ListLine.Count; L++)
            {
                g.DrawString(Font, ListLine[L], new Vector2(Left + Padding, Top + Padding + L * LineHeight), new Color(20, 20, 24) * Opacity);
            }
        }
    }
}
