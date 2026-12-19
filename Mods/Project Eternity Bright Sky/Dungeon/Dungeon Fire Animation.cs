using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The one CFireOmni every fire of the floor shares. Once a tick (FireStep) the flame cell counts down 0.4 from 14.8, the colours scroll
    /// one row over 128, and a new flicker seed is drawn. Each glow drawn counts towards the flicker: every fifth one gives the glow a new size,
    /// 1 to 1.1, from the tick's seed, so every glow resized in a tick gets the same size. The count starts somewhere from 0 to 3 and the size
    /// at 0, so the first glows of a floor are not seen. The heat shimmer's wave moves on by 0 to 2 a tick (RasterStep) and starts over from 8.
    /// </summary>
    public class DungeonFireAnimation
    {
        public const float FirstCell = 15f;
        public const float RestartCell = 14.8f;
        public const float CellStep = 0.4f;
        public const float ColorRows = 128f;
        public const int CellsPerRow = 4;
        public const int CellSize = 64;
        public const int ColorWindowHeight = 64;
        public const int FlickerCount = 5;
        public const float FlickerRange = 0.1f;
        public const float RasterSteps = 8f;
        public const float RasterStepRange = 2f;
        public const float MaximumRasterAmplitude = 1.3f;

        private const int FirstFlickerCountRange = 4;
        private const int FlickerSeedRange = 60000;

        public float CellPhase;
        public float ColorPhase;
        public int FlickerCounter;
        public int FlickerSeed;
        public float FlickerSize;
        public float RasterPhase;

        private readonly Random FireRandom;

        public DungeonFireAnimation(Random FireRandom)
        {
            this.FireRandom = FireRandom;
            CellPhase = FirstCell;
            ColorPhase = 0f;
            FlickerCounter = FireRandom.Next(FirstFlickerCountRange);
            FlickerSeed = 0;
            FlickerSize = 0f;
            RasterPhase = 0f;
        }

        /// <summary>
        /// FireStep, once a tick.
        /// </summary>
        public void Step()
        {
            CellPhase -= CellStep;
            if (CellPhase <= 0f)
            {
                CellPhase = RestartCell;
            }

            ColorPhase += 1f;
            if (ColorPhase >= ColorRows)
            {
                ColorPhase = 0f;
            }

            FlickerSeed = FireRandom.Next(FlickerSeedRange);
        }

        /// <summary>
        /// RasterStep, once a tick after FireStep.
        /// </summary>
        public void StepRaster()
        {
            RasterPhase += RasterStepRange * (float)FireRandom.NextDouble();
            if (RasterPhase >= RasterSteps)
            {
                RasterPhase = 0f;
            }
        }

        /// <summary>
        /// How far a group of eight strips of the shimmer sways: 0 to 1.3.
        /// </summary>
        public float GetRasterAmplitude()
        {
            return MaximumRasterAmplitude * (float)FireRandom.NextDouble();
        }

        /// <summary>
        /// The flame shape of this tick: a 64 by 64 cell of d01e02, four to a row.
        /// </summary>
        public Rectangle GetFlameCell()
        {
            int Cell = (int)CellPhase;
            return new Rectangle((Cell % CellsPerRow) * CellSize, (Cell / CellsPerRow) * CellSize, CellSize, CellSize);
        }

        /// <summary>
        /// The window of d01e03 the flame takes its colours from: 64 rows from the scroll's row, stretched over the whole flame.
        /// </summary>
        public Rectangle GetColorWindow(int ColorTextureWidth)
        {
            return new Rectangle(0, (int)ColorPhase, ColorTextureWidth, ColorWindowHeight);
        }

        /// <summary>
        /// Counts a glow drawn and gives the glow's size.
        /// </summary>
        public float CountGlow()
        {
            ++FlickerCounter;
            if (FlickerCounter >= FlickerCount)
            {
                Random SeededRandom = new Random(FlickerSeed);
                FlickerSize = 1f + FlickerRange * (float)SeededRandom.NextDouble();
                FlickerCounter = 0;
            }

            return FlickerSize;
        }
    }
}
