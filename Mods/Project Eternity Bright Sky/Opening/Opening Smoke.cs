using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The opening's smoke (SmokeProcess with a CEffectGroup of 50): puffs that rise, widen, sway sideways and fade, each taking its colour away
    /// from the picture behind it, or adding it.
    /// </summary>
    public class OpeningSmoke
    {
        private const int PuffCount = 50;
        private const float FullIntensity = 1f;

        /// <summary>
        /// The picture's height is asked for in lines of a field, half the screen's.
        /// </summary>
        private const float LineScale = 2f;

        private readonly List<OpeningPuff> ListPuff;
        private readonly Random Randomizer;
        private readonly Texture2D Sheet;

        /// <summary>
        /// The parts of the picture a puff takes one of.
        /// </summary>
        private readonly Rectangle[] ArraySource;
        private readonly bool IsAdded;
        private readonly float Width;
        private readonly float Height;
        private readonly float StartOpacity;
        private readonly float ScaleStep;
        private readonly int Lifetime;

        public OpeningSmoke(Random Randomizer, Texture2D Sheet, Rectangle[] ArraySource, bool IsAdded, float Width, float Height, float StartOpacity,
            float ScaleStep, int Lifetime)
        {
            this.Randomizer = Randomizer;
            this.Sheet = Sheet;
            this.ArraySource = ArraySource;
            this.IsAdded = IsAdded;
            this.Width = Width;
            this.Height = Height;
            this.StartOpacity = StartOpacity;
            this.ScaleStep = ScaleStep;
            this.Lifetime = Lifetime;
            ListPuff = new List<OpeningPuff>();
        }

        public int Count
        {
            get
            {
                return ListPuff.Count;
            }
        }

        public void Clear()
        {
            ListPuff.Clear();
        }

        /// <summary>
        /// A puff at a place, its speed and its sway drawn at random. Nothing when 50 are in the air.
        /// </summary>
        public void Enter(Vector3 Position, float Rise, float RiseRange, float SwayRange)
        {
            if (ListPuff.Count >= PuffCount)
            {
                return;
            }

            OpeningPuff NewPuff = new OpeningPuff(Position, ArraySource[Randomizer.Next(ArraySource.Length)]);
            NewPuff.Rise = Rise + RiseRange * (float)Randomizer.NextDouble();
            NewPuff.Sway = SwayRange * (float)Randomizer.NextDouble();
            NewPuff.SwayRate = MathHelper.Pi / (20f + 10f * (float)Randomizer.NextDouble());
            NewPuff.Opacity = StartOpacity;
            NewPuff.OpacityStep = -StartOpacity / Lifetime;
            ListPuff.Add(NewPuff);
        }

        public void Step()
        {
            for (int P = ListPuff.Count - 1; P >= 0; --P)
            {
                OpeningPuff ActivePuff = ListPuff[P];
                ++ActivePuff.Age;
                if (ActivePuff.Age > Lifetime)
                {
                    ListPuff.RemoveAt(P);
                    continue;
                }

                ActivePuff.Position.Y += ActivePuff.Rise;
                ActivePuff.Position.X += ActivePuff.Sway * (float)Math.Sin(ActivePuff.Age * ActivePuff.SwayRate);
                ActivePuff.Scale += ScaleStep;
                ActivePuff.Opacity = MathHelper.Clamp(ActivePuff.Opacity + ActivePuff.OpacityStep, 0f, FullIntensity);
            }
        }

        /// <summary>
        /// Times: how often the game draws the group in a tick.
        /// </summary>
        public void Draw(GraphicsDevice g, BillboardSprite Billboard, Matrix View, Matrix Projection, int Times)
        {
            if (Sheet == null)
            {
                return;
            }

            foreach (OpeningPuff ActivePuff in ListPuff)
            {
                float PuffWidth = Width * ActivePuff.Scale;
                float PuffHeight = Height * LineScale * ActivePuff.Scale;
                if (IsAdded)
                {
                    Billboard.Draw(g, View, Projection, ActivePuff.Position, PuffWidth, PuffHeight, Sheet, ActivePuff.Source, true, ActivePuff.Opacity * Times);
                }
                else
                {
                    Billboard.DrawSubtracted(g, View, Projection, ActivePuff.Position, PuffWidth, PuffHeight, Sheet, ActivePuff.Source,
                        ActivePuff.Opacity * Times);
                }
            }
        }
    }
}
