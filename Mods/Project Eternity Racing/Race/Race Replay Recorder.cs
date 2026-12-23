using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Records a race for its replay: from the first update of the race, in the time the player sees pass, a frame of every ship's pose and state each
    /// FrameInterval seconds, the effects the race starts and what happens to its mines, until the race is over or a ship's buffer is full.
    /// The recording is kept by the player once the race ends.
    /// </summary>
    public class RaceReplayRecorder
    {
        /// <summary>
        /// Seconds between two frames: the replay moves the ships between them.
        /// </summary>
        public const float FrameInterval = 1f / 30f;
        /// <summary>
        /// Seconds between two samples of the effects: the replay moves them between the samples.
        /// </summary>
        public const float EffectInterval = 1f / 15f;
        /// <summary>
        /// Seconds the replay shows the ships fly on after the race is over.
        /// </summary>
        private const float TrailingTime = 3f;

        private readonly RaceStandings Standings;
        private readonly RaceEffects Effects;
        private readonly RaceReplayEffectRecorder EffectRecorder;
        private readonly List<RaceTrackMine> ListRecordedMine;
        public readonly RaceReplayRecording Recording;
        private float RecordedTime;
        private float NextFrameTime;
        private float NextEffectTime;
        private float OverTime;
        private bool IsRecording;

        public RaceReplayRecorder(RaceStandings Standings, RaceEffects Effects, RaceTrackMines TrackMines, string MapPath, RacingMap.RaceModes RaceMode)
        {
            this.Standings = Standings;
            this.Effects = Effects;
            ListRecordedMine = TrackMines.ListMine;
            EffectRecorder = new RaceReplayEffectRecorder();
            List<RaceReplayMineTrack> ListMineTrack = new List<RaceReplayMineTrack>();
            foreach (RaceTrackMine RecordedMine in ListRecordedMine)
            {
                ListMineTrack.Add(new RaceReplayMineTrack());
            }

            Recording = new RaceReplayRecording(MapPath, RaceMode, Standings.NumberOfLaps, EffectRecorder.ListTrack, ListMineTrack);
            if (Effects != null)
            {
                Effects.EffectRecorder = EffectRecorder;
            }
            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                RaceGhostRecording ShipRecording = new RaceGhostRecording();
                ShipRecording.HasShipState = true;
                ShipRecording.ArrayCraftByte = ShipProgress.PilotCraft.GetBytes();
                Recording.ListPilotName.Add(ShipProgress.PilotName);
                Recording.ListShipRecording.Add(ShipRecording);
            }

            RecordedTime = 0f;
            NextFrameTime = 0f;
            NextEffectTime = 0f;
            OverTime = 0f;
            IsRecording = true;
        }

        /// <summary>
        /// Adds a frame when the next one is due, with the seconds of the update as the player sees them pass, before the race's time dilation.
        /// The recording goes on TrailingTime seconds after the race is over, then ends.
        /// </summary>
        public void Update(float RealDeltaTime, bool IsRaceOver)
        {
            if (!IsRecording)
            {
                return;
            }

            if (IsRaceOver)
            {
                OverTime += RealDeltaTime;
                if (OverTime >= TrailingTime)
                {
                    Stop();
                    return;
                }
            }

            RecordedTime += RealDeltaTime;
            EffectRecorder.CurrentTime = RecordedTime;
            if (RecordedTime < NextFrameTime)
            {
                return;
            }

            AddFrame();
            NextFrameTime = RecordedTime + FrameInterval;
            if (Recording.ListShipRecording[0].ListFrame.Count >= RaceGhostRecording.MaxFrameCount)
            {
                Stop();
            }
        }

        /// <summary>
        /// Ends the recording on a last frame, which the replay holds its ships on.
        /// </summary>
        public void Stop()
        {
            if (!IsRecording)
            {
                return;
            }

            AddFrame();
            IsRecording = false;
            if (Effects != null)
            {
                Effects.EffectRecorder = null;
            }

            Recording.Duration = RecordedTime;
            foreach (RaceGhostRecording ShipRecording in Recording.ListShipRecording)
            {
                ShipRecording.FinishTime = RecordedTime;
            }
        }

        private void AddFrame()
        {
            for (int S = 0; S < Standings.ListRaceProgress.Count; ++S)
            {
                RaceProgress ShipProgress = Standings.ListRaceProgress[S];
                Vehicule RecordedShip = ShipProgress.Ship;
                bool IsShipHidden = RecordedShip.Simulation.Damage.State == ShipDamage.DamageStates.Sploded;
                Recording.ListShipRecording[S].AddFrame(RecordedTime, RecordedShip.Simulation.GetBodyPose(), IsShipHidden, new RaceShipState(ShipProgress));
            }

            for (int M = 0; M < ListRecordedMine.Count; ++M)
            {
                Recording.ListMineTrack[M].Record(RecordedTime, ListRecordedMine[M]);
            }

            if (RecordedTime >= NextEffectTime)
            {
                EffectRecorder.Sample(RecordedTime);
                NextEffectTime = RecordedTime + EffectInterval;
            }
        }
    }
}
