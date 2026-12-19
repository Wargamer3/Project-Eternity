using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Every ship's race progress, ranked by the distance it has left. Finished ships have none left and rank first, by race time, a player before a bot on equal times.
    /// Vampires rank after the ships they hunt, and knocked out ships after everyone: by combat points, or in a knockout race in the order they went out.
    /// The countdown holds every ship until the race starts.
    /// </summary>
    public class RaceStandings
    {
        public readonly RacingTrack Track;
        public readonly RaceTrackLayout Layout;
        public readonly RacingTrackInfo TrackInfo;
        public readonly RacingMap.RaceModes RaceMode;
        /// <summary>
        /// The track's, but a knockout race always lasts its own number of laps.
        /// </summary>
        public readonly int NumberOfLaps;
        public readonly List<RaceProgress> ListRaceProgress;
        /// <summary>
        /// Leader first.
        /// </summary>
        public readonly List<RaceProgress> ListRankedProgress;
        public readonly List<RaceProgress> ListPlayerProgress;
        public readonly RaceCountdown Countdown;
        /// <summary>
        /// The weapon hits since the standings were last updated, at the start of the frame.
        /// </summary>
        public readonly List<ShipHit> ListShipHit;
        public int BotCount;

        /// <summary>
        /// A knockout race has its own laps instead of NumberOfLaps.
        /// </summary>
        public RaceStandings(RacingTrack Track, RaceTrackLayout Layout, RacingTrackInfo TrackInfo, RacingMap.RaceModes RaceMode, int NumberOfLaps)
        {
            this.Track = Track;
            this.Layout = Layout;
            this.TrackInfo = TrackInfo;
            this.RaceMode = RaceMode;

            this.NumberOfLaps = NumberOfLaps;
            if (RaceMode == RacingMap.RaceModes.Knockout)
            {
                NumberOfLaps = KnockoutRace.NumberOfLaps;
            }

            ListRaceProgress = new List<RaceProgress>();
            ListRankedProgress = new List<RaceProgress>();
            ListPlayerProgress = new List<RaceProgress>();
            ListShipHit = new List<ShipHit>();
            Countdown = new RaceCountdown(this);
        }

        public RaceProgress AddShip(Vehicule Ship, bool IsBot, string PilotName, RacingCraft PilotCraft)
        {
            RaceProgress NewRaceProgress = new RaceProgress(Ship, IsBot, PilotName, PilotCraft, Track, NumberOfLaps);

            ListRaceProgress.Add(NewRaceProgress);
            ListRankedProgress.Add(NewRaceProgress);

            if (IsBot)
            {
                ++BotCount;
            }
            else
            {
                ListPlayerProgress.Add(NewRaceProgress);
            }

            return NewRaceProgress;
        }

        public RaceProgress GetRaceProgress(Vehicule Ship)
        {
            foreach (RaceProgress ActiveRaceProgress in ListRaceProgress)
            {
                if (ActiveRaceProgress.Ship == Ship)
                {
                    return ActiveRaceProgress;
                }
            }

            return null;
        }

        /// <summary>
        /// Records the weapon hit for the frame. It earns the weapon's owner combat points, unless the ship hit has already finished.
        /// </summary>
        public void AddWeaponHit(Vehicule AttackerShip, Vehicule HitShip, RacingWeapon.WeaponTypes WeaponType, int CombatPoints)
        {
            RaceProgress AttackerProgress = GetRaceProgress(AttackerShip);
            RaceProgress HitProgress = GetRaceProgress(HitShip);
            ListShipHit.Add(new ShipHit(AttackerProgress, HitProgress, WeaponType));

            if (HitProgress.IsFinished)
            {
                return;
            }

            AttackerProgress.AddCombatPoints(CombatPoints);
        }

        public void Update()
        {
            ListShipHit.Clear();

            foreach (RaceProgress ActiveRaceProgress in ListRaceProgress)
            {
                ActiveRaceProgress.Update();
            }

            SortByRank();

            for (int R = 0; R < ListRankedProgress.Count; ++R)
            {
                ListRankedProgress[R].Rank = R + 1;
            }
        }

        /// <summary>
        /// Insertion sort: the order barely changes from one frame to the next.
        /// </summary>
        private void SortByRank()
        {
            for (int R = 1; R < ListRankedProgress.Count; ++R)
            {
                RaceProgress MovedRaceProgress = ListRankedProgress[R];
                int P = R - 1;

                while (P >= 0 && IsRankedBehind(ListRankedProgress[P], MovedRaceProgress, RaceMode))
                {
                    ListRankedProgress[P + 1] = ListRankedProgress[P];
                    --P;
                }

                ListRankedProgress[P + 1] = MovedRaceProgress;
            }
        }

        /// <summary>
        /// Knocked out ships rank behind the others, the one with more combat points first. In a knockout race they keep the order they went out in,
        /// since the sort never moves a ship past one it does not rank behind.
        /// </summary>
        private static bool IsRankedBehind(RaceProgress RankedProgress, RaceProgress OtherProgress, RacingMap.RaceModes RaceMode)
        {
            if (RankedProgress.IsKnockedOut != OtherProgress.IsKnockedOut)
            {
                return RankedProgress.IsKnockedOut;
            }

            if (RankedProgress.IsKnockedOut)
            {
                return RaceMode != RacingMap.RaceModes.Knockout && RankedProgress.CombatPoints < OtherProgress.CombatPoints;
            }

            if (RankedProgress.Ship.IsVampire != OtherProgress.Ship.IsVampire)
            {
                return RankedProgress.Ship.IsVampire;
            }

            if (RankedProgress.IsFinished != OtherProgress.IsFinished)
            {
                return OtherProgress.IsFinished;
            }

            if (RankedProgress.IsFinished)
            {
                if (RankedProgress.TotalRaceTime != OtherProgress.TotalRaceTime)
                {
                    return RankedProgress.TotalRaceTime > OtherProgress.TotalRaceTime;
                }

                return RankedProgress.IsBot && !OtherProgress.IsBot;
            }

            return RankedProgress.RaceDistanceLeft > OtherProgress.RaceDistanceLeft;
        }
    }
}
