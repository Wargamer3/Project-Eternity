using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What is heard of a dungeon while nothing happens: the loop of the room the listener is in, and now and then something far away behind its walls.
    public sealed class DungeonAmbience
    {
        private const float CrossfadeSeconds = 2.5f;
        private const double ShortestSilenceSeconds = 4d;
        private const double SilenceSpanSeconds = 9d;
        private const float NearestMeters = 7f;
        private const float FarthestMeters = 22f;

        // Not the dice of the rules.
        private readonly Random Dice;
        private readonly List<AmbienceLoop> ListLoop;
        private double SilenceRemaining;

        public DungeonAmbience()
        {
            Dice = new Random();
            ListLoop = new List<AmbienceLoop>();
            SilenceRemaining = ShortestSilenceSeconds;
        }

        public void Advance(AmbienceSoundCache SoundCache, SoundSurroundings Around, float Seconds)
        {
            string WantedPath = string.Empty;
            if (Around.Theme != null)
            {
                WantedPath = DungeonSounds.GetLoopPath(Around.Theme.Name);
                SilenceRemaining -= Seconds;
                if (SilenceRemaining <= 0d)
                {
                    SilenceRemaining = ShortestSilenceSeconds + Dice.NextDouble() * SilenceSpanSeconds;
                    StartDistantSound(Around);
                }

                if (!HasLoop(WantedPath) && SoundCache.HasFile(WantedPath))
                {
                    ListLoop.Add(new AmbienceLoop(WantedPath, SoundCache.TakeSound(WantedPath)));
                }
            }

            for (int L = ListLoop.Count - 1; L >= 0; L--)
            {
                AmbienceLoop RoomLoop = ListLoop[L];
                RoomLoop.TargetGain = 0f;
                if (RoomLoop.SoundPath == WantedPath)
                {
                    RoomLoop.TargetGain = 1f;
                }

                RoomLoop.Advance(Seconds, CrossfadeSeconds, SoundOptions.GetVolume(RoomLoop.SoundPath));
                if (RoomLoop.IsSilent())
                {
                    RoomLoop.Stop();
                    SoundCache.GiveBack(RoomLoop.SoundPath, RoomLoop.Sound);
                    ListLoop.RemoveAt(L);
                }
            }
        }

        // Somewhere in the rooms and the halls around: the walls between muffle it.
        private void StartDistantSound(SoundSurroundings Around)
        {
            List<Vector3> ListPoint = Around.GetDungeon().GetPointsAround(Around.GetListenerPoint(), NearestMeters * PracticeMath.UnitsPerMeter, FarthestMeters * PracticeMath.UnitsPerMeter);
            if (ListPoint.Count > 0)
            {
                Vector3 Point = ListPoint[Dice.Next(ListPoint.Count)];
                WorldBursts.Add(DungeonSounds.GetDistantName(Around.Theme), new Vector3(Point.X, Point.Z, Point.Y));
            }
        }

        private bool HasLoop(string SoundPath)
        {
            foreach (AmbienceLoop RoomLoop in ListLoop)
            {
                if (RoomLoop.SoundPath == SoundPath)
                {
                    return true;
                }
            }

            return false;
        }

        public void Stop(AmbienceSoundCache SoundCache)
        {
            foreach (AmbienceLoop RoomLoop in ListLoop)
            {
                RoomLoop.Stop();
                SoundCache.GiveBack(RoomLoop.SoundPath, RoomLoop.Sound);
            }

            ListLoop.Clear();
        }
    }
}
