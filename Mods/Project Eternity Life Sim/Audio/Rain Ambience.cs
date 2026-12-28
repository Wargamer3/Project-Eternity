using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The rain heard at the listener: the loop whose band holds the rain strength there, crossfading when the strength moves
    // into another band, and as quiet as the listener's shelter keeps it.
    public class RainAmbience
    {
        const float RainVolume = 0.7f;
        const float CrossfadeSeconds = 2.5f;
        // Below this strength the rain loop fades with the rain instead of stopping at once.
        const float FadeInStrength = 0.3f;
        // How far past its band the strength must go before the loop changes, so a strength resting on an edge keeps one loop.
        const float BandMargin = 0.04f;

        readonly List<string> ListRainSoundPath;
        // The strength each loop of ListRainSoundPath plays up to. Climate.RainOf gives 0.45 for small rain, 0.8 for heavy rain
        // and 1 for a thunderstorm, and the strengths between while one weather gives way to the next.
        readonly List<float> ListBandTop;
        readonly List<AmbienceLoop> ListRainLoop;
        int ActiveBandIndex = -1;

        public RainAmbience()
        {
            ListRainSoundPath = new List<string>();
            ListRainSoundPath.Add("Content/SFX/Weather/Rain/Rain Light.wav");
            ListRainSoundPath.Add("Content/SFX/Weather/Rain/Rain Regular.wav");
            ListRainSoundPath.Add("Content/SFX/Weather/Rain/Rain Medium Heavy.wav");
            ListRainSoundPath.Add("Content/SFX/Weather/Rain/Rain Heavy.wav");
            ListBandTop = new List<float>();
            ListBandTop.Add(0.3f);
            ListBandTop.Add(0.6f);
            ListBandTop.Add(0.9f);
            ListBandTop.Add(float.MaxValue);
            ListRainLoop = new List<AmbienceLoop>();
        }

        public void Advance(AmbienceSoundCache SoundCache, float Strength, float Openness, float Seconds)
        {
            string WantedPath = string.Empty;
            if (Strength > 0f)
            {
                ActiveBandIndex = GetBandIndex(Strength);
                WantedPath = ListRainSoundPath[ActiveBandIndex];
            }
            else
            {
                ActiveBandIndex = -1;
            }

            if (WantedPath.Length > 0 && !HasLoop(WantedPath) && SoundCache.HasFile(WantedPath))
            {
                ListRainLoop.Add(new AmbienceLoop(WantedPath, SoundCache.TakeSound(WantedPath)));
            }

            float Level = RainVolume * Math.Min(1f, Strength / FadeInStrength) * Openness * SoundOptions.AmbiencePercent / 100f;
            for (int R = ListRainLoop.Count - 1; R >= 0; R--)
            {
                AmbienceLoop RainLoop = ListRainLoop[R];
                if (RainLoop.SoundPath == WantedPath)
                {
                    RainLoop.TargetGain = 1f;
                }
                else
                {
                    RainLoop.TargetGain = 0f;
                }

                RainLoop.Advance(Seconds, CrossfadeSeconds, Level);
                if (RainLoop.IsSilent())
                {
                    RainLoop.Stop();
                    SoundCache.GiveBack(RainLoop.SoundPath, RainLoop.Sound);
                    ListRainLoop.RemoveAt(R);
                }
            }
        }

        int GetBandIndex(float Strength)
        {
            if (ActiveBandIndex >= 0)
            {
                float BandBottom = 0f;
                if (ActiveBandIndex > 0)
                {
                    BandBottom = ListBandTop[ActiveBandIndex - 1];
                }

                if (Strength >= BandBottom - BandMargin && Strength < ListBandTop[ActiveBandIndex] + BandMargin)
                {
                    return ActiveBandIndex;
                }
            }

            for (int B = 0; B < ListBandTop.Count; B++)
            {
                if (Strength < ListBandTop[B])
                {
                    return B;
                }
            }

            return ListBandTop.Count - 1;
        }

        bool HasLoop(string SoundPath)
        {
            foreach (AmbienceLoop RainLoop in ListRainLoop)
            {
                if (RainLoop.SoundPath == SoundPath)
                {
                    return true;
                }
            }

            return false;
        }

        public void Stop(AmbienceSoundCache SoundCache)
        {
            foreach (AmbienceLoop RainLoop in ListRainLoop)
            {
                RainLoop.Stop();
                SoundCache.GiveBack(RainLoop.SoundPath, RainLoop.Sound);
            }

            ListRainLoop.Clear();
            ActiveBandIndex = -1;
        }
    }
}
