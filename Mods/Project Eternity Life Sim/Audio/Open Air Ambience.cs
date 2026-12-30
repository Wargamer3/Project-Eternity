using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What is heard on a dungeon floor under the open sky while nothing happens: the wind in the grass, the crickets of the night and the sea, and now and then something a little further
    // away.
    public sealed class OpenAirAmbience
    {
        private const string Wind = "Meadow";
        private const string Night = "Night";
        private const string Sea = "Shore";
        private const float CrossfadeSeconds = 3f;
        private const double ShortestSilenceSeconds = 9d;
        private const double SilenceSpanSeconds = 16d;
        private const float NearestMeters = 9f;
        private const float FarthestMeters = 28f;
        // The wind of a calm day is heard this much, and the one this strong as much as it can be.
        private const float CalmWindGain = 0.45f;
        private const float StrongWind = 6f;
        // Sand has no grass to blow through.
        private const float BeachWindGain = 0.6f;
        // How low the sun is when the crickets start, and when all of them sing.
        private const float DuskSunHeight = 0.02f;
        private const float NightSunHeight = -0.14f;
        // From the edge of the water, the sea is heard half as much this far, in meters.
        private const float HalfSeaMeters = 24f;
        // Closer to the water, the waves cover the crickets.
        private const float CricketMeters = 30f;

        // Not the dice of the rules.
        private readonly Random Dice;
        private readonly List<AmbienceLoop> ListLoop;
        private double SilenceRemaining;

        public OpenAirAmbience()
        {
            Dice = new Random();
            ListLoop = new List<AmbienceLoop>();
            SilenceRemaining = ShortestSilenceSeconds;
        }

        // RainStrength is from 0 to 1: in the rain, the crickets keep still.
        public void Advance(AmbienceSoundCache SoundCache, SoundSurroundings Around, double Hour, float RainStrength, float Seconds)
        {
            DungeonPlace Place = Around.OpenPlace;
            if (Place == null)
            {
                Play(SoundCache, Wind, 0f, Seconds);
                Play(SoundCache, Night, 0f, Seconds);
                Play(SoundCache, Sea, 0f, Seconds);
                return;
            }

            float WindGain = MathHelper.Lerp(CalmWindGain, 1f, MathHelper.Clamp(Climate.Now.Strength / StrongWind, 0f, 1f));
            float NightGain = MathHelper.Clamp((DuskSunHeight - CelestialBodies.GetSunDirection(Hour).Y) / (DuskSunHeight - NightSunHeight), 0f, 1f) * (1f - MathHelper.Clamp(RainStrength, 0f, 1f));
            float SeaGain = 0f;
            if (Place.Floor.GetLand().HasCoast)
            {
                float WaterMeters = Math.Max(0f, Place.GetInland(Around.GetListenerPoint()));
                WindGain *= BeachWindGain;
                NightGain *= MathHelper.Clamp(WaterMeters / CricketMeters, 0f, 1f);
                SeaGain = HalfSeaMeters / (HalfSeaMeters + WaterMeters);
            }

            Play(SoundCache, Wind, WindGain, Seconds);
            Play(SoundCache, Night, NightGain, Seconds);
            Play(SoundCache, Sea, SeaGain, Seconds);
            SilenceRemaining -= Seconds;
            if (SilenceRemaining <= 0d)
            {
                SilenceRemaining = ShortestSilenceSeconds + Dice.NextDouble() * SilenceSpanSeconds;
                StartDistantSound(Place, Around.GetListenerPoint());
            }
        }

        // The loop starts when it is first heard and goes back to the cache once it is silent.
        private void Play(AmbienceSoundCache SoundCache, string LoopName, float Gain, float Seconds)
        {
            string SoundPath = DungeonSounds.GetLoopPath(LoopName);
            AmbienceLoop PlayedLoop = GetLoop(SoundPath);
            if (PlayedLoop == null)
            {
                if (Gain <= 0f || !SoundCache.HasFile(SoundPath))
                {
                    return;
                }

                PlayedLoop = new AmbienceLoop(SoundPath, SoundCache.TakeSound(SoundPath));
                ListLoop.Add(PlayedLoop);
            }

            PlayedLoop.TargetGain = Gain;
            PlayedLoop.Advance(Seconds, CrossfadeSeconds, SoundOptions.GetVolume(SoundPath));
            if (PlayedLoop.IsSilent())
            {
                PlayedLoop.Stop();
                SoundCache.GiveBack(SoundPath, PlayedLoop.Sound);
                ListLoop.Remove(PlayedLoop);
            }
        }

        private AmbienceLoop GetLoop(string SoundPath)
        {
            foreach (AmbienceLoop PlayedLoop in ListLoop)
            {
                if (PlayedLoop.SoundPath == SoundPath)
                {
                    return PlayedLoop;
                }
            }

            return null;
        }

        private void StartDistantSound(DungeonPlace Place, Vector3 ListenerPoint)
        {
            List<Vector3> ListPoint = Place.GetPointsAround(ListenerPoint, NearestMeters * PracticeMath.UnitsPerMeter, FarthestMeters * PracticeMath.UnitsPerMeter);
            DungeonTheme Theme = Place.GetThemeAt(ListenerPoint);
            if (ListPoint.Count > 0 && Theme != null)
            {
                Vector3 Point = ListPoint[Dice.Next(ListPoint.Count)];
                WorldBursts.Add(DungeonSounds.GetDistantName(Theme), new Vector3(Point.X, Point.Z, Point.Y));
            }
        }

        public void Stop(AmbienceSoundCache SoundCache)
        {
            foreach (AmbienceLoop PlayedLoop in ListLoop)
            {
                PlayedLoop.Stop();
                SoundCache.GiveBack(PlayedLoop.SoundPath, PlayedLoop.Sound);
            }

            ListLoop.Clear();
        }
    }
}
