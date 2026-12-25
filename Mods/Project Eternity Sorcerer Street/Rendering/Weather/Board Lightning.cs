using System;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// When the lightning strikes near a board, how bright it is and when its thunder is heard.
    /// </summary>
    public class BoardLightning
    {
        // A first flash, a short darkness, then a second one that fades.
        private const float FirstFlashEnd = 0.07f;
        private const float SecondFlashStart = 0.13f;
        private const float SecondFlashEnd = 0.45f;
        private const float SecondFlashBrightness = 0.6f;
        private const float ShortestThunderDelay = 0.3f;
        private const float LongestThunderDelay = 1.8f;

        private readonly BoardWeatherSounds Sounds;
        private readonly Random StrikeRandom;
        // How many average waits are left, so the next strike follows a storm that gets stronger or weaker.
        private float RemainingWait;
        private float SecondsSinceStrike;
        private float SecondsBeforeThunder;
        private bool IsThunderWaiting;

        // From 0 to 1.
        public float Brightness;

        public BoardLightning(BoardWeatherSounds Sounds)
        {
            this.Sounds = Sounds;
            StrikeRandom = new Random();
            SecondsSinceStrike = SecondFlashEnd;
            RemainingWait = GetRandomWait();
        }

        public void Update(float ElapsedSeconds, float StrikesPerMinute)
        {
            SecondsSinceStrike += ElapsedSeconds;
            RemainingWait -= ElapsedSeconds * StrikesPerMinute / 60f;
            if (RemainingWait <= 0)
            {
                Strike();
            }

            if (IsThunderWaiting)
            {
                SecondsBeforeThunder -= ElapsedSeconds;
                if (SecondsBeforeThunder <= 0)
                {
                    IsThunderWaiting = false;
                    Sounds.PlayThunder(StrikeRandom);
                }
            }

            Brightness = GetBrightness();
        }

        private void Strike()
        {
            SecondsSinceStrike = 0;
            RemainingWait = GetRandomWait();
            SecondsBeforeThunder = ShortestThunderDelay + (LongestThunderDelay - ShortestThunderDelay) * Convert.ToSingle(StrikeRandom.NextDouble());
            IsThunderWaiting = true;
        }

        private float GetRandomWait()
        {
            return 0.5f + Convert.ToSingle(StrikeRandom.NextDouble());
        }

        private float GetBrightness()
        {
            if (SecondsSinceStrike < FirstFlashEnd)
            {
                return 1f;
            }
            if (SecondsSinceStrike < SecondFlashStart || SecondsSinceStrike > SecondFlashEnd)
            {
                return 0f;
            }

            return SecondFlashBrightness * (SecondFlashEnd - SecondsSinceStrike) / (SecondFlashEnd - SecondFlashStart);
        }
    }
}
