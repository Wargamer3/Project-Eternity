using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The waves a story event sends through the picture (CRaster): each line of the screen slides sideways, and what leaves by a side comes back by
    /// the other.
    /// </summary>
    public class StoryEventRaster
    {
        private enum RasterModes { None, Starting, Shown, Stopping }

        /// <summary>
        /// A wanted value that leaves the wave's own as it is.
        /// </summary>
        private const float Unchanged = -1f;

        private RasterModes RasterMode;
        private float Amplitude;
        private float Speed;
        private float Pitch;
        private float AmplitudeGain;
        private float SpeedGain;
        private float PitchGain;
        private float Phase;
        private int TicksLeft;

        public StoryEventRaster()
        {
            Clear();
        }

        public bool IsShown
        {
            get
            {
                return RasterMode != RasterModes.None;
            }
        }

        public void Clear()
        {
            RasterMode = RasterModes.None;
            AmplitudeGain = 0f;
            SpeedGain = 0f;
            PitchGain = 0f;
            Phase = 0f;
            TicksLeft = 0;
            SetWave(0f, 0f, 0f);
        }

        /// <summary>
        /// _SCR_EFF_INIT_RASTER: how far the lines slide, how fast the wave runs and its turn from a line to the next.
        /// </summary>
        public void SetWave(float Amplitude, float Speed, float Pitch)
        {
            this.Amplitude = Amplitude;
            this.Speed = Speed;
            this.Pitch = Pitch;
        }

        /// <summary>
        /// One tick of waves that stay as they are, or none with no amplitude.
        /// </summary>
        public void Show(float Amplitude, float Speed, float Pitch)
        {
            SetWave(Amplitude, Speed, Pitch);
            RasterMode = RasterModes.None;
            if (Amplitude > 0f)
            {
                RasterMode = RasterModes.Shown;
                Step();
            }
        }

        public void Start(float WantedAmplitude, float WantedSpeed, float WantedPitch, int TickCount)
        {
            ChangeWave(WantedAmplitude, WantedSpeed, WantedPitch, TickCount, RasterModes.Starting, RasterModes.Shown);
        }

        public void Stop(float WantedAmplitude, float WantedSpeed, float WantedPitch, int TickCount)
        {
            ChangeWave(WantedAmplitude, WantedSpeed, WantedPitch, TickCount, RasterModes.Stopping, RasterModes.None);
        }

        private void ChangeWave(float WantedAmplitude, float WantedSpeed, float WantedPitch, int TickCount, RasterModes ChangeMode, RasterModes EndMode)
        {
            if (TickCount <= 1)
            {
                Amplitude += GetGain(Amplitude, WantedAmplitude, 1);
                Speed += GetGain(Speed, WantedSpeed, 1);
                Pitch += GetGain(Pitch, WantedPitch, 1);
                RasterMode = EndMode;
                return;
            }

            RasterMode = ChangeMode;
            TicksLeft = TickCount;
            AmplitudeGain = GetGain(Amplitude, WantedAmplitude, TickCount);
            SpeedGain = GetGain(Speed, WantedSpeed, TickCount);
            PitchGain = GetGain(Pitch, WantedPitch, TickCount);
        }

        private static float GetGain(float Value, float WantedValue, int TickCount)
        {
            if (WantedValue == Unchanged)
            {
                return 0f;
            }

            return (WantedValue - Value) / TickCount;
        }

        public void Step()
        {
            if (RasterMode == RasterModes.None)
            {
                return;
            }

            Phase = MathHelper.WrapAngle(Phase + Speed);
            if (RasterMode == RasterModes.Shown)
            {
                return;
            }

            Amplitude = Math.Max(0f, Amplitude + AmplitudeGain);
            Speed = MathHelper.Clamp(Speed + SpeedGain, 0f, MathHelper.Pi);
            Pitch = MathHelper.Clamp(Pitch + PitchGain, 0f, MathHelper.Pi);
            --TicksLeft;
            if (TicksLeft > 0)
            {
                return;
            }

            if (RasterMode == RasterModes.Starting)
            {
                RasterMode = RasterModes.Shown;
            }
            else
            {
                RasterMode = RasterModes.None;
            }
        }

        /// <summary>
        /// The picture of the screen, line by line of the game's own.
        /// </summary>
        public void Draw(CustomSpriteBatch g, Texture2D Picture, int ScreenWidth, int ScreenHeight)
        {
            float LinePhase = Phase;
            for (int L = 0; L < BrightSky2Interface.ScreenHeight; ++L)
            {
                int Top = L * ScreenHeight / BrightSky2Interface.ScreenHeight;
                int LineHeight = (L + 1) * ScreenHeight / BrightSky2Interface.ScreenHeight - Top;
                int Shift = (int)(Amplitude * (float)Math.Sin(LinePhase) * ScreenWidth / BrightSky2Interface.ScreenWidth);
                Rectangle Source = new Rectangle(0, Top, ScreenWidth, LineHeight);
                g.Draw(Picture, new Rectangle(Shift, Top, ScreenWidth, LineHeight), Source, Color.White);
                if (Shift > 0)
                {
                    g.Draw(Picture, new Rectangle(Shift - ScreenWidth, Top, ScreenWidth, LineHeight), Source, Color.White);
                }
                else if (Shift < 0)
                {
                    g.Draw(Picture, new Rectangle(Shift + ScreenWidth, Top, ScreenWidth, LineHeight), Source, Color.White);
                }

                LinePhase = MathHelper.WrapAngle(LinePhase + Pitch);
            }
        }
    }
}
