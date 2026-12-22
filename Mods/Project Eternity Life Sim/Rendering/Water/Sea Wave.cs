using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One of the waves that add up to a cascade of the sea.
    public class SeaWave
    {
        // Its cell in the cascade's spectrum, and the cell of the wave that runs the opposite way.
        public readonly int Place;
        public readonly int OppositePlace;
        // Where the inverse transform on the CPU takes it from.
        public readonly int TransformPlace;
        // The way it runs.
        public readonly Vector2 Along;
        // How many radians it turns over a unit of the sea, and in a second.
        public readonly float WaveNumber;
        public readonly float Pace;

        // How it stands at the time it was last moved to.
        public float Real;
        public float Imaginary;

        // How it and its opposite stand at the start, from the wind.
        Vector2 Start;
        Vector2 OppositeStart;

        public SeaWave(int Place, int OppositePlace, int TransformPlace, Vector2 Along, float WaveNumber, float Pace)
        {
            this.Place = Place;
            this.OppositePlace = OppositePlace;
            this.TransformPlace = TransformPlace;
            this.Along = Along;
            this.WaveNumber = WaveNumber;
            this.Pace = Pace;
        }

        public void SetStart(Vector2 Start, Vector2 OppositeStart)
        {
            this.Start = Start;
            this.OppositeStart = OppositeStart;
        }

        public void MoveTo(float Time)
        {
            float Cos = MathF.Cos(Pace * Time);
            float Sin = MathF.Sin(Pace * Time);
            Real = (Start.X + OppositeStart.X) * Cos - (Start.Y + OppositeStart.Y) * Sin;
            Imaginary = (Start.X - OppositeStart.X) * Sin + (Start.Y - OppositeStart.Y) * Cos;
        }
    }
}
