using System;
using System.Numerics;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// How far one ship is from the end of the race. Its progress segment is, among the segments holding it,
    /// the one nearest the finish; it is kept while the ship is off the track. As in the original, the ship must pass the checkpoints in order,
    /// starting with the first one ahead of it, and a lap is completed each time it passes the first checkpoint after passing another.
    /// Its race distance runs along the track to its next checkpoint, then from that checkpoint to the end of the lap,
    /// so a ship that flies past a checkpoint without passing it gets a lap further from the end.
    /// Near its next checkpoint or off the track, a ship flying away past the checkpoint's gate without having passed it is missing it.
    /// A player's reset segment follows the progress segment, only toward the end of the race and only while the ship faces along it. A bot's follows its path.
    /// Either only moves to segments leading to the next checkpoint, so a reset puts a ship that missed it back before it.
    /// </summary>
    public class RaceProgress
    {
        /// <summary>
        /// Cosine of the widest angle between the nose and a segment for the segment to become the reset segment.
        /// </summary>
        private const float ResetSegmentFacingCosine = 0.342f;
        /// <summary>
        /// A ship further than this outside its progress segment, along it or across, in simulation units, is off the track for the missed checkpoint check.
        /// </summary>
        private const float MissedCheckpointTrackMargin = 15000f;

        public readonly Vehicule Ship;
        public readonly bool IsBot;
        /// <summary>
        /// Name shown in the results.
        /// </summary>
        public readonly string PilotName;
        /// <summary>
        /// The craft the pilot races, kept for the series' podium.
        /// </summary>
        public readonly RacingCraft PilotCraft;
        public TrackSegment ProgressSegment;
        public int LapsCompleted;
        /// <summary>
        /// Distance left to the finish line along the track.
        /// </summary>
        public float LapDistanceLeft;
        /// <summary>
        /// Distance left to the end of the race through the next checkpoint: the rest of the lap, then the laps after it.
        /// It goes below 0 once the ship has finished and keeps flying.
        /// </summary>
        public float RaceDistanceLeft;
        /// <summary>
        /// Index in the track's checkpoints of the one the ship must pass next.
        /// </summary>
        public int NextCheckpointIndex;
        /// <summary>
        /// Set once the ship has passed a checkpoint. Passing the first checkpoint only completes a lap after that.
        /// </summary>
        public bool HasPassedCheckpoint;
        public bool IsMissingCheckpoint;
        /// <summary>
        /// Share of the frame spent before the gate the last time the ship passed a checkpoint, above 1 when it passed the gate one frame early.
        /// </summary>
        public float CheckpointCrossingShare;
        /// <summary>
        /// Checkpoints passed since the start, the first one ahead of the start included.
        /// </summary>
        public int CheckpointCrossingCount;
        /// <summary>
        /// Race time at each checkpoint passed, first one first, as the native split times.
        /// </summary>
        public readonly List<float> ListCheckpointCrossingTime;
        /// <summary>
        /// The checkpoint the ship passed last, null before its first.
        /// </summary>
        public TrackCheckpoint LastPassedCheckpoint;
        /// <summary>
        /// How many weapons the ship took at weapon depots, how many single awards gave it exactly 100 combat points, how many resets it started,
        /// how many put it back on the track and how many it asked for and could not take, which the race's sounds follow.
        /// </summary>
        public int WeaponPickupCount = 0;
        public int HundredPointAwardCount = 0;
        public int ResetStartCount = 0;
        public int ResetTeleportCount = 0;
        public int FailedResetCount = 0;
        /// <summary>
        /// For a player, this crossing time minus the time compared with at the last split, and the seconds the split is still shown.
        /// </summary>
        public float SplitTimeGap;
        public float SplitTimeShowTimeLeft;
        /// <summary>
        /// 1 for the leader.
        /// </summary>
        public int Rank;
        /// <summary>
        /// Ships this vampire converted.
        /// </summary>
        public int ConversionCount;
        public int CombatPoints;
        public int KillCount;
        /// <summary>
        /// A ship knocked out by its explosion is out of the race for good and ranks behind every ship still racing.
        /// </summary>
        public bool IsKnockedOut;
        /// <summary>
        /// Set when the player gave up the race from the pause menu, which knocks the ship out.
        /// </summary>
        public bool HasForfeited;
        /// <summary>
        /// Set once the ship's explosion took it out of the race. The knockout race knocks a ship out before it explodes.
        /// </summary>
        public bool HasExploded;
        /// <summary>
        /// Where the ship exploded, in world units. Set with HasExploded.
        /// </summary>
        public Vector3 KnockOutPosition;
        /// <summary>
        /// The place the bot's rubber banding steers it toward, from 1. Players have none and keep 0.
        /// </summary>
        public int DesiredRank;
        /// <summary>
        /// The bot's driver skill, from 0 to 1, from which its race time is predicted when the race ends before it finishes. Players keep 0.
        /// </summary>
        public float DriverSkill;
        /// <summary>
        /// The weapon hit delay of the bot driving the ship, set by the bot. Null while a player drives it.
        /// </summary>
        public BotWeaponHit WeaponHit;
        /// <summary>
        /// How the bot driving the ship fights, set by the bot. Null while a player drives it.
        /// </summary>
        public BotPersonality Personality;
        /// <summary>
        /// How many times faster the magnets stuck on the ship wear out, set each frame by the bot driving it. 1 while a player drives it.
        /// </summary>
        public float MagnetWearMultiplier = 1f;
        /// <summary>
        /// The speed the bot driving the ship aims for, set each frame by the bot. 0 while a player drives it.
        /// </summary>
        public float DesiredSpeed;
        /// <summary>
        /// The segment a reset puts the ship back on.
        /// </summary>
        public TrackSegment ResetSegment;
        /// <summary>
        /// A finished ship is out of the race: its laps and time no longer count and its rank only depends on its race time.
        /// Its distances still follow it, for the bot driving it.
        /// </summary>
        public bool IsFinished;
        /// <summary>
        /// Seconds since the ship crossed the finish line for the last time, or since the start. Negative right after a crossing,
        /// by the part of the frame spent before the line.
        /// </summary>
        public float CurrentLapTime;
        /// <summary>
        /// Seconds of race, up to the moment the ship crossed the line on its final lap.
        /// </summary>
        public float TotalRaceTime;
        /// <summary>
        /// Seconds each completed lap took, first lap first.
        /// </summary>
        public readonly List<float> ListLapTime;
        private readonly RacingTrack Track;
        private readonly int NumberOfLaps;
        /// <summary>
        /// Race distance left at the end of the reset segment when it was chosen.
        /// </summary>
        private float ResetSegmentRaceDistanceLeft;
        /// <summary>
        /// Where the ship was on the frame before, from which the checkpoint passes are found.
        /// </summary>
        private Vector3 PreviousLocation;

        public TrackCheckpoint NextCheckpoint
        {
            get
            {
                return Track.ListCheckpoint[NextCheckpointIndex];
            }
        }

        public RaceProgress(Vehicule Ship, bool IsBot, string PilotName, RacingCraft PilotCraft, RacingTrack Track, int NumberOfLaps)
        {
            this.Ship = Ship;
            this.IsBot = IsBot;
            this.PilotName = PilotName;
            this.PilotCraft = PilotCraft;
            this.Track = Track;
            this.NumberOfLaps = NumberOfLaps;

            ListLapTime = new List<float>();
            ListCheckpointCrossingTime = new List<float>();

            PreviousLocation = Ship.Simulation.PhysicsState.Position;
            ProgressSegment = Track.GetClosestSegment(PreviousLocation);
            LapsCompleted = 0;
            LapDistanceLeft = Track.GetDistanceToFinish(ProgressSegment, PreviousLocation);
            NextCheckpointIndex = GetFirstCheckpointAheadIndex();
            HasPassedCheckpoint = false;
            IsMissingCheckpoint = false;
            CheckpointCrossingShare = 0f;
            CheckpointCrossingCount = 0;
            SplitTimeGap = 0f;
            SplitTimeShowTimeLeft = 0f;
            RaceDistanceLeft = GetRaceDistanceLeft(LapDistanceLeft);
            Rank = 1;
            ResetSegment = ProgressSegment;
            ResetSegmentRaceDistanceLeft = GetRaceDistanceLeft(Track.DicDistanceToFinishBySegment[ProgressSegment]);
            IsFinished = false;
            HasForfeited = false;
            CurrentLapTime = 0f;
            TotalRaceTime = 0f;
        }

        public void Update()
        {
            Vector3 Location = Ship.Simulation.PhysicsState.Position;
            TrackSegment NewProgressSegment = ProgressSegment;
            float ShortestDistanceToFinish = float.MaxValue;

            foreach (TrackSegment ActiveSegment in Track.ListSegment)
            {
                if (ActiveSegment.IsInside(Location, 0f))
                {
                    float DistanceToFinish = Track.GetDistanceToFinish(ActiveSegment, Location);
                    if (DistanceToFinish < ShortestDistanceToFinish)
                    {
                        ShortestDistanceToFinish = DistanceToFinish;
                        NewProgressSegment = ActiveSegment;
                    }
                }
            }

            ProgressSegment = NewProgressSegment;
            LapDistanceLeft = Track.GetDistanceToFinish(ProgressSegment, Location);

            UpdateCheckpoint(Location);
            RaceDistanceLeft = GetRaceDistanceLeft(LapDistanceLeft);

            if (!IsBot)
            {
                UpdateResetSegment();
            }
        }

        /// <summary>
        /// Distance along the track to the next checkpoint from a place with that distance to the finish line,
        /// nearly a lap once the place is past the checkpoint.
        /// </summary>
        public float GetDistanceToNextCheckpoint(float DistanceToFinish)
        {
            return Track.WrapToLap(DistanceToFinish - NextCheckpoint.DistanceToFinish);
        }

        /// <summary>
        /// Race distance left from a place with that distance to the finish line. A ship starting behind the finish line, as on the native grids,
        /// still has its whole first lap after crossing it, so the distance goes on without a jump.
        /// </summary>
        public float GetRaceDistanceLeft(float DistanceToFinish)
        {
            float RaceDistanceLeft = GetDistanceToNextCheckpoint(DistanceToFinish) + NextCheckpoint.DistanceToLapEnd + (NumberOfLaps - 1 - LapsCompleted) * Track.LapDistance;
            if (NextCheckpoint.IsLapCompletion && !HasPassedCheckpoint)
            {
                RaceDistanceLeft += Track.LapDistance;
            }

            return RaceDistanceLeft;
        }

        /// <summary>
        /// Whether some of the segment lies between the checkpoint before the next one and the next one, as the native reach specs
        /// on the track to the next checkpoint. With a single checkpoint, every segment leads to it.
        /// </summary>
        public bool IsLeadingToNextCheckpoint(TrackSegment ActiveSegment)
        {
            int CheckpointCount = Track.ListCheckpoint.Count;
            TrackCheckpoint PreviousCheckpoint = Track.ListCheckpoint[(NextCheckpointIndex + CheckpointCount - 1) % CheckpointCount];
            float CheckpointGap = Track.WrapToLap(PreviousCheckpoint.DistanceToFinish - NextCheckpoint.DistanceToFinish);
            if (CheckpointGap == 0f)
            {
                CheckpointGap = Track.LapDistance;
            }

            float EndDistanceToFinish = Track.DicDistanceToFinishBySegment[ActiveSegment];
            float StartDistanceToFinish = EndDistanceToFinish + ActiveSegment.Span.Length();

            return GetDistanceToNextCheckpoint(StartDistanceToFinish) < CheckpointGap || GetDistanceToNextCheckpoint(EndDistanceToFinish) < CheckpointGap;
        }

        /// <summary>
        /// The checkpoint nearest ahead along the track, where the ship starts the race.
        /// </summary>
        private int GetFirstCheckpointAheadIndex()
        {
            int FirstCheckpointAheadIndex = 0;
            float ShortestDistance = float.MaxValue;

            for (int C = 0; C < Track.ListCheckpoint.Count; ++C)
            {
                float DistanceToCheckpoint = Track.WrapToLap(LapDistanceLeft - Track.ListCheckpoint[C].DistanceToFinish);
                if (DistanceToCheckpoint < ShortestDistance)
                {
                    ShortestDistance = DistanceToCheckpoint;
                    FirstCheckpointAheadIndex = C;
                }
            }

            return FirstCheckpointAheadIndex;
        }

        /// <summary>
        /// A ship being reset or knocked out passes no checkpoint, as its move then is a teleport.
        /// </summary>
        private void UpdateCheckpoint(Vector3 Location)
        {
            float ShareBeforeGate;
            if (!Ship.Simulation.IsBeingReset && !IsKnockedOut && NextCheckpoint.IsCrossedBy(PreviousLocation, Location, out ShareBeforeGate))
            {
                PassCheckpoint(ShareBeforeGate);
            }

            PreviousLocation = Location;
            IsMissingCheckpoint = IsMissingNextCheckpoint(Location);
        }

        private void PassCheckpoint(float ShareBeforeGate)
        {
            LastPassedCheckpoint = NextCheckpoint;
            if (NextCheckpoint.IsLapCompletion && HasPassedCheckpoint)
            {
                ++LapsCompleted;
            }

            CheckpointCrossingShare = ShareBeforeGate;
            ++CheckpointCrossingCount;
            HasPassedCheckpoint = true;
            NextCheckpointIndex = (NextCheckpointIndex + 1) % Track.ListCheckpoint.Count;
        }

        public void AddCombatPoints(int Points)
        {
            CombatPoints += Points;
            if (Points == 100)
            {
                ++HundredPointAwardCount;
            }
        }

        /// <summary>
        /// Every lap but the last is completed.
        /// </summary>
        public bool IsOnLastLap()
        {
            return LapsCompleted == NumberOfLaps - 1;
        }

        private bool IsMissingNextCheckpoint(Vector3 Location)
        {
            if (ProgressSegment.IsInside(Location, MissedCheckpointTrackMargin) && !NextCheckpoint.IsNear(Location))
            {
                return false;
            }

            return NextCheckpoint.IsMissedBy(Location, Ship.Simulation.PhysicsState.LinearVelocity);
        }

        private void UpdateResetSegment()
        {
            float ProgressSegmentRaceDistanceLeft = GetRaceDistanceLeft(Track.DicDistanceToFinishBySegment[ProgressSegment]);
            bool IsFacingAlongSegment = Vector3.Dot(Ship.Simulation.PhysicsState.LocalX, ProgressSegment.Direction) > ResetSegmentFacingCosine;

            if (ProgressSegmentRaceDistanceLeft < ResetSegmentRaceDistanceLeft && IsFacingAlongSegment && IsLeadingToNextCheckpoint(ProgressSegment))
            {
                ResetSegment = ProgressSegment;
                ResetSegmentRaceDistanceLeft = ProgressSegmentRaceDistanceLeft;
            }
        }
    }
}
