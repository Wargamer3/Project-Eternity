using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CGamePad::SetVibration: the pad's two motors, the small one only on or off, each for a number of the screen's refreshes. The Options turn it off.
    /// </summary>
    public class PadVibration
    {
        public enum Motors { Small, Large }

        private const int MotorCount = 2;
        private const float FullStrength = 255f;
        private const int RefreshesPerSecond = 60;

        private readonly float[] ArrayStrength;
        private readonly double[] ArraySecondsLeft;
        private bool HasChanged;
        private PlayerIndex PadIndex;
        private bool _IsEnabled;

        public bool IsEnabled
        {
            get
            {
                return _IsEnabled;
            }
            set
            {
                _IsEnabled = value;
                if (!_IsEnabled)
                {
                    Stop();
                }
            }
        }

        public PadVibration()
        {
            ArrayStrength = new float[MotorCount];
            ArraySecondsLeft = new double[MotorCount];
            HasChanged = false;
            PadIndex = PlayerIndex.One;
            _IsEnabled = true;
        }

        /// <summary>
        /// The pad that shakes from now on; the old one is left still.
        /// </summary>
        public void SetPad(PlayerIndex NewPadIndex)
        {
            if (NewPadIndex != PadIndex)
            {
                Stop();
                PadIndex = NewPadIndex;
            }
        }

        public void Set(Motors Motor, int Strength, int Refreshes)
        {
            if (!IsEnabled)
            {
                return;
            }

            float NewStrength = MathHelper.Clamp(Strength / FullStrength, 0f, 1f);
            if (Motor == Motors.Small && Strength != 0)
            {
                NewStrength = 1f;
            }

            HasChanged |= NewStrength != ArrayStrength[(int)Motor];
            ArrayStrength[(int)Motor] = NewStrength;
            ArraySecondsLeft[(int)Motor] = (double)Refreshes / RefreshesPerSecond;
        }

        /// <summary>
        /// The time goes on whatever the game shows.
        /// </summary>
        public void Update(double ElapsedSeconds)
        {
            for (int M = 0; M < MotorCount; ++M)
            {
                ArraySecondsLeft[M] -= ElapsedSeconds;
                if (ArraySecondsLeft[M] <= 0d && ArrayStrength[M] > 0f)
                {
                    ArrayStrength[M] = 0f;
                    HasChanged = true;
                }
            }

            if (HasChanged)
            {
                GamePad.SetVibration(PadIndex, ArrayStrength[(int)Motors.Large], ArrayStrength[(int)Motors.Small]);
                HasChanged = false;
            }
        }

        public void Stop()
        {
            for (int M = 0; M < MotorCount; ++M)
            {
                ArrayStrength[M] = 0f;
                ArraySecondsLeft[M] = 0d;
            }

            GamePad.SetVibration(PadIndex, 0f, 0f);
            HasChanged = false;
        }
    }
}
