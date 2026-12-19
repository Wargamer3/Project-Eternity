using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The rules of a vampire race. The vampire bots are vampires from the start, so they rank last, but they wait on the grid
    /// while the other ships race. Once the start time is over they take their vampire cables and hunt.
    /// The vampire whose spear converts a ship counts the conversion and gains its points. Every lap a survivor completes earns it points.
    /// A converted player's race is over: it finishes, as the original counts only its human players' finishes to end the race, and a vampire
    /// never crosses the line again.
    /// When the race ends, the vampires finish where they are. The race time each ship still racing is given then says how its race would have gone:
    /// more than SimulatedConversionDelay seconds more and a vampire would have caught it, so it is converted and a vampire picked at random gains the conversion;
    /// less, and it would have finished first, so it earns the survival points.
    /// </summary>
    public class VampireRace
    {
        /// <summary>
        /// Seconds the vampire bots wait before they start.
        /// </summary>
        public const float VampireStartTime = 5f;
        public const int ConversionPoints = 100;
        public const int LapPoints = 100;
        public const int SimulatedSurvivalPoints = 100;
        /// <summary>
        /// Seconds of race added by the race end past which a ship counts as caught by a vampire.
        /// </summary>
        public const float SimulatedConversionDelay = 20f;

        private readonly RaceStandings Standings;
        private readonly RaceWeapons Weapons;
        private readonly RaceEnd End;
        private readonly List<Vehicule> ListVampireBotShip;
        private readonly Dictionary<RaceProgress, float> DicRaceTimeByProgress;
        private readonly List<RaceProgress> ListVampireProgress;
        private readonly Random ConversionRandom;
        public float VampireStartTimeLeft = VampireStartTime;
        public bool HasVampireStarted = false;

        public VampireRace(RaceStandings Standings, RaceWeapons Weapons, RaceEnd End)
        {
            this.Standings = Standings;
            this.Weapons = Weapons;
            this.End = End;

            ListVampireBotShip = new List<Vehicule>();
            DicRaceTimeByProgress = new Dictionary<RaceProgress, float>();
            ListVampireProgress = new List<RaceProgress>();
            ConversionRandom = new Random();
        }

        public void AddVampireBot(Vehicule VampireShip)
        {
            VampireShip.IsVampire = true;
            VampireShip.IsVampireBot = true;
            ListVampireBotShip.Add(VampireShip);
        }

        /// <summary>
        /// Call after the weapons' update, which lists the ships converted this frame.
        /// </summary>
        public void Update(float DeltaTime)
        {
            if (!HasVampireStarted)
            {
                VampireStartTimeLeft -= DeltaTime;
                if (VampireStartTimeLeft <= 0f)
                {
                    StartVampireBots();
                }
            }

            foreach (Vehicule ConvertedShip in Weapons.ListConvertedShip)
            {
                CreditConversion(ConvertedShip.Drain.DrainingVampire);
                RaceProgress ConvertedProgress = Standings.GetRaceProgress(ConvertedShip);
                if (!ConvertedProgress.IsBot)
                {
                    End.FinishShip(ConvertedProgress);
                }
            }
        }

        private void StartVampireBots()
        {
            foreach (Vehicule VampireShip in ListVampireBotShip)
            {
                Weapons.MakeVampire(VampireShip);
            }

            HasVampireStarted = true;
        }

        private void CreditConversion(Vehicule CreditedVampire)
        {
            CreditConversion(Standings.GetRaceProgress(CreditedVampire));
        }

        private static void CreditConversion(RaceProgress VampireProgress)
        {
            ++VampireProgress.ConversionCount;
            VampireProgress.AddCombatPoints(ConversionPoints);
        }

        /// <summary>
        /// Call once every player has finished, instead of the race end's own.
        /// </summary>
        public void EndRace()
        {
            ListVampireProgress.Clear();
            DicRaceTimeByProgress.Clear();
            foreach (RaceProgress ActiveRaceProgress in Standings.ListRaceProgress)
            {
                if (ActiveRaceProgress.Ship.IsVampire)
                {
                    ListVampireProgress.Add(ActiveRaceProgress);
                    End.FinishShip(ActiveRaceProgress);
                }

                DicRaceTimeByProgress.Add(ActiveRaceProgress, ActiveRaceProgress.TotalRaceTime);
            }

            End.EndRace();

            for (int R = Standings.ListRaceProgress.Count - 1; R >= 0; --R)
            {
                RaceProgress SimulatedProgress = Standings.ListRaceProgress[R];
                float SimulatedRaceTime = SimulatedProgress.TotalRaceTime - DicRaceTimeByProgress[SimulatedProgress];

                if (SimulatedRaceTime > SimulatedConversionDelay && !SimulatedProgress.Ship.IsVampire && !SimulatedProgress.IsKnockedOut)
                {
                    ConvertAtRaceEnd(SimulatedProgress);
                }
                else if (SimulatedRaceTime > 0f && SimulatedRaceTime <= SimulatedConversionDelay)
                {
                    SimulatedProgress.AddCombatPoints(SimulatedSurvivalPoints);
                }
            }
        }

        /// <summary>
        /// The converted ship becomes one of the vampires a later conversion may be credited to.
        /// </summary>
        private void ConvertAtRaceEnd(RaceProgress ConvertedProgress)
        {
            ConvertedProgress.Ship.IsVampire = true;
            CreditConversion(ListVampireProgress[ConversionRandom.Next(ListVampireProgress.Count)]);
            ListVampireProgress.Add(ConvertedProgress);
        }

        /// <summary>
        /// Ships not yet converted.
        /// </summary>
        public int GetSurvivorCount()
        {
            int SurvivorCount = 0;
            foreach (RaceProgress ActiveRaceProgress in Standings.ListRaceProgress)
            {
                if (!ActiveRaceProgress.Ship.IsVampire)
                {
                    ++SurvivorCount;
                }
            }

            return SurvivorCount;
        }
    }
}
