using System;
using System.Collections.Generic;
using FMOD;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The rain that is heard over a board, from light to heavy, and the thunder.
    /// </summary>
    public class BoardWeatherSounds
    {
        private const string SoundFolder = "Content/SFX/Weather/Rain/";
        private const float RainVolume = 0.6f;
        private const float ThunderVolume = 0.8f;

        // From the lightest rain to the heaviest.
        private readonly List<FMODSound> ListRainSound;
        private readonly List<FMODSound> ListThunderSound;
        private bool IsRainPlaying;

        public BoardWeatherSounds()
        {
            ListRainSound = new List<FMODSound>();
            ListThunderSound = new List<FMODSound>();
        }

        public void LoadRain()
        {
            if (ListRainSound.Count > 0)
            {
                return;
            }

            foreach (string RainName in new string[] { "Rain Light", "Rain Regular", "Rain Medium Heavy", "Rain Heavy" })
            {
                FMODSound RainSound = new FMODSound(GameScreen.FMODSystem, SoundFolder + RainName + ".wav", FMODSound.LoadingModes.Background);
                RainSound.SetLoop(true);
                ListRainSound.Add(RainSound);
            }
        }

        public void LoadThunder()
        {
            if (ListThunderSound.Count > 0)
            {
                return;
            }

            foreach (string ThunderName in new string[] { "Thunder 1", "Thunder 2", "Thunder 3" })
            {
                ListThunderSound.Add(new FMODSound(GameScreen.FMODSystem, SoundFolder + ThunderName + ".wav", FMODSound.LoadingModes.Background));
            }
        }

        public void UpdateRain(float Rain)
        {
            if (Rain <= 0)
            {
                StopRain();
                return;
            }

            if (!IsRainPlaying)
            {
                foreach (FMODSound RainSound in ListRainSound)
                {
                    if (RainSound.IsLoading())
                    {
                        return;
                    }
                }
                foreach (FMODSound RainSound in ListRainSound)
                {
                    RainSound.Play(0f);
                }
                IsRainPlaying = true;
            }

            for (int S = 0; S < ListRainSound.Count; S++)
            {
                float Loudness = (S + 1f) / ListRainSound.Count;
                float Closeness = Math.Max(0f, 1f - Math.Abs(Rain - Loudness) * ListRainSound.Count);
                ListRainSound[S].SetVolume(Closeness * RainVolume);
            }
        }

        public void StopRain()
        {
            if (!IsRainPlaying)
            {
                return;
            }

            IsRainPlaying = false;
            foreach (FMODSound RainSound in ListRainSound)
            {
                RainSound.Stop();
            }
        }

        public void PlayThunder(Random ThunderRandom)
        {
            // An editor shows the weather without its sounds.
            if (ListThunderSound.Count == 0)
            {
                return;
            }

            FMODSound ThunderSound = ListThunderSound[ThunderRandom.Next(ListThunderSound.Count)];
            ThunderSound.Play(ThunderVolume);
        }

        public void Unload()
        {
            StopRain();
            foreach (FMODSound RainSound in ListRainSound)
            {
                SoundSystem.ReleaseSound(RainSound);
            }
            foreach (FMODSound ThunderSound in ListThunderSound)
            {
                ThunderSound.Stop();
                SoundSystem.ReleaseSound(ThunderSound);
            }
            ListRainSound.Clear();
            ListThunderSound.Clear();
        }
    }
}
