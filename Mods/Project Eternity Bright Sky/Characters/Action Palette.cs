using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A colour flash of a character (CPalletAnime): the ambient light goes toward a colour and back a number of times over a duration, then
    /// starts again while it has repeats left (-1 forever). Hits, guards and a monster's rage set one.
    /// </summary>
    public class ActionPalette
    {
        public const int RepeatForever = -1;

        private int Red;
        private int Green;
        private int Blue;
        private int Pulses;
        private int Duration;
        private int Elapsed;
        private int Repeats;

        public bool IsActive
        {
            get
            {
                return Duration > 0;
            }
        }

        public ActionPalette()
        {
            Red = 0;
            Green = 0;
            Blue = 0;
            Pulses = 0;
            Duration = 0;
            Elapsed = 0;
            Repeats = 0;
        }

        /// <summary>
        /// CPalletAnime::SetAnim.
        /// </summary>
        public void Set(int Red, int Green, int Blue, int Pulses, int Duration, int Repeats)
        {
            this.Red = Red;
            this.Green = Green;
            this.Blue = Blue;
            this.Pulses = Pulses;
            this.Duration = Duration;
            this.Repeats = Repeats;
            Elapsed = 0;
        }

        public void Stop()
        {
            Duration = 0;
        }

        /// <summary>
        /// CPalletAnime::Step: the flash runs its duration, then starts again while it has repeats left.
        /// </summary>
        public void Step()
        {
            if (Duration <= 0)
            {
                return;
            }

            ++Elapsed;
            if (Elapsed < Duration)
            {
                return;
            }

            if (Repeats == RepeatForever)
            {
                Elapsed = 0;
                return;
            }

            if (Repeats > 0)
            {
                --Repeats;
                Elapsed = 0;
                return;
            }

            Duration = 0;
        }

        /// <summary>
        /// CPalletAnime::CreatPallet: during a flash the ambient goes toward its colour and back, sin(pi x t) of the way, once a pulse.
        /// Ambient is on the PS2's scale (128 = 1).
        /// </summary>
        public Vector3 GetAmbient(Vector3 Ambient)
        {
            if (Duration <= 0 || Pulses <= 0)
            {
                return Ambient;
            }

            int Period = Duration / Pulses;
            if (Period <= 0)
            {
                return Ambient;
            }

            float Ratio = (float)(Elapsed % Period) / Period;
            float Weight = (float)Math.Sin(MathHelper.Pi * Ratio);
            return Ambient + Weight * (new Vector3(Red, Green, Blue) - Ambient);
        }
    }
}
