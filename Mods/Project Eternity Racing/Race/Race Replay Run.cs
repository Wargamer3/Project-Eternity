using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A replay playing: its clock, which runs at the speed the player chose, stops at the replay's end and jumps when the player seeks, and everything
    /// the replay holds at that time: the ships on their recorded poses and states, the mines, the effects the race started, and the standings. The ships
    /// are not simulated: nothing moves them but the replay, and nothing collides with them. The player watches one of them from the camera it chose.
    /// </summary>
    public class RaceReplayRun
    {
        public enum CameraModes { Chase, FarChase, Free, Track }

        public static readonly float[] ArraySpeed = { 0.25f, 0.5f, 1f, 2f, 4f };
        private const int NormalSpeedIndex = 2;
        /// <summary>
        /// Seconds a tap of the seek buttons jumps.
        /// </summary>
        private const float JumpTime = 5f;
        /// <summary>
        /// Seconds a seek button is held before the replay scrubs along, and the seconds of the replay it scrubs by each second.
        /// </summary>
        private const float ScrubDelay = 0.4f;
        private const float ScrubSpeed = 20f;

        public readonly RaceReplayRecording Recording;
        public readonly List<Vehicule> ListShip;
        public readonly List<RaceReplayStanding> ListStanding;
        private readonly List<RaceTrackMine> ListMine;
        private readonly RaceReplayEffectPlayer EffectPlayer;
        private readonly ShipWorld World;
        private readonly float[] ArrayFinishTime;
        public float Time;
        public bool IsPaused;
        public bool IsScrubbing;
        public int SpeedIndex;
        public int WatchedShipIndex;
        public CameraModes CameraMode;
        public bool IsStandingsOpen;
        public int StandingsSelectedIndex;
        private float ScrubHeldTime;

        public RaceReplayRun(RaceReplayRecording Recording, List<Vehicule> ListShip, List<RaceTrackMine> ListMine, RaceReplayEffectPlayer EffectPlayer, ShipWorld World)
        {
            this.Recording = Recording;
            this.ListShip = ListShip;
            this.ListMine = ListMine;
            this.EffectPlayer = EffectPlayer;
            this.World = World;
            ListStanding = new List<RaceReplayStanding>();
            ArrayFinishTime = new float[ListShip.Count];
            Time = 0f;
            IsPaused = false;
            IsScrubbing = false;
            SpeedIndex = NormalSpeedIndex;
            WatchedShipIndex = 0;
            CameraMode = CameraModes.Chase;
            IsStandingsOpen = false;
            StandingsSelectedIndex = 0;
            ScrubHeldTime = 0f;

            for (int S = 0; S < ListShip.Count; ++S)
            {
                ListShip[S].Simulation.IsReplayed = true;
                ArrayFinishTime[S] = GetFinishTime(Recording.ListShipRecording[S]);
            }

            UpdateStandings();
        }

        private static float GetFinishTime(RaceGhostRecording ShipRecording)
        {
            foreach (RaceGhostFrame RecordedFrame in ShipRecording.ListFrame)
            {
                if (RecordedFrame.State.IsFinished)
                {
                    return RecordedFrame.Time;
                }
            }

            return float.MaxValue;
        }

        public bool IsEnded()
        {
            return Time >= Recording.Duration;
        }

        public Vehicule GetWatchedShip()
        {
            return ListShip[WatchedShipIndex];
        }

        public string GetWatchedPilotName()
        {
            return Recording.ListPilotName[WatchedShipIndex];
        }

        public float GetSpeed()
        {
            return ArraySpeed[SpeedIndex];
        }

        public RaceShipState GetShipState(int ShipIndex)
        {
            return Recording.ListShipRecording[ShipIndex].GetStateAt(Time);
        }

        /// <summary>
        /// Where the watched ship was the seconds from now, in world units, for a camera that waits beside the track.
        /// </summary>
        public Vector3 GetWatchedPositionAhead(float AheadTime)
        {
            System.Numerics.Vector3 AheadPosition = Recording.ListShipRecording[WatchedShipIndex].GetPoseAt(Math.Min(Time + AheadTime, Recording.Duration)).Position;

            return new Vector3(AheadPosition.X, AheadPosition.Y, AheadPosition.Z);
        }

        /// <summary>
        /// The seconds the particles of the effects run by in an update: the replay's seconds, none while it is paused, over or scrubbed.
        /// </summary>
        public float GetEffectDeltaTime(float RealDeltaTime)
        {
            if (IsPaused || IsEnded() || IsScrubbing)
            {
                return 0f;
            }

            return RealDeltaTime * GetSpeed();
        }

        public void ChangeWatchedShip(int Direction)
        {
            WatchedShipIndex = (WatchedShipIndex + Direction + ListShip.Count) % ListShip.Count;
        }

        public void ChangeSpeed(int Direction)
        {
            SpeedIndex = Math.Clamp(SpeedIndex + Direction, 0, ArraySpeed.Length - 1);
        }

        public void ChangeCameraMode()
        {
            switch (CameraMode)
            {
                case CameraModes.Chase:
                    CameraMode = CameraModes.FarChase;
                    break;

                case CameraModes.FarChase:
                    CameraMode = CameraModes.Free;
                    break;

                case CameraModes.Free:
                    CameraMode = CameraModes.Track;
                    break;

                case CameraModes.Track:
                    CameraMode = CameraModes.Chase;
                    break;
            }
        }

        /// <summary>
        /// Pauses the replay or plays it on; a replay that ended plays again from its start.
        /// </summary>
        public void TogglePause()
        {
            if (IsEnded())
            {
                SeekTo(0f);
                IsPaused = false;
                return;
            }

            IsPaused = !IsPaused;
        }

        /// <summary>
        /// Jumps to a time of the replay: the effects start again from there.
        /// </summary>
        public void SeekTo(float NewTime)
        {
            Time = Math.Clamp(NewTime, 0f, Recording.Duration);
            EffectPlayer.Clear();
        }

        /// <summary>
        /// A seek button: a tap jumps JumpTime seconds, and held on, the replay scrubs along. Direction is -1 for back, 1 for forward and 0 for none held.
        /// </summary>
        public void UpdateScrub(int Direction, float RealDeltaTime)
        {
            if (Direction == 0)
            {
                ScrubHeldTime = 0f;
                if (IsScrubbing)
                {
                    IsScrubbing = false;
                    EffectPlayer.Clear();
                }

                return;
            }

            if (ScrubHeldTime == 0f)
            {
                SeekTo(Time + Direction * JumpTime);
            }

            ScrubHeldTime += RealDeltaTime;
            if (ScrubHeldTime > ScrubDelay)
            {
                IsScrubbing = true;
                Time = Math.Clamp(Time + Direction * ScrubSpeed * RealDeltaTime, 0f, Recording.Duration);
            }
        }

        public void ToggleStandings()
        {
            IsStandingsOpen = !IsStandingsOpen;
            StandingsSelectedIndex = 0;
            for (int S = 0; S < ListStanding.Count; ++S)
            {
                if (ListStanding[S].ShipIndex == WatchedShipIndex)
                {
                    StandingsSelectedIndex = S;
                }
            }
        }

        public void MoveStandingsSelection(int Direction)
        {
            StandingsSelectedIndex = (StandingsSelectedIndex + Direction + ListStanding.Count) % ListStanding.Count;
        }

        /// <summary>
        /// Follows the pilot the standings point at and closes the standings.
        /// </summary>
        public void ChooseStandingsSelection()
        {
            WatchedShipIndex = ListStanding[StandingsSelectedIndex].ShipIndex;
            IsStandingsOpen = false;
        }

        /// <summary>
        /// Advances the clock by the real seconds of the update at the replay's speed, then holds everything the replay shows at that time.
        /// </summary>
        public void Update(float RealDeltaTime)
        {
            if (!IsPaused && !IsScrubbing)
            {
                Time = Math.Min(Time + RealDeltaTime * GetSpeed(), Recording.Duration);
            }

            for (int S = 0; S < ListShip.Count; ++S)
            {
                RaceGhostRecording ShipRecording = Recording.ListShipRecording[S];
                World.TeleportShip(ListShip[S], ShipRecording.GetPoseAt(Time));
                ListShip[S].IsHidden = ShipRecording.IsHiddenAt(Time);
                ShipRecording.GetStateAt(Time).ApplyState(ListShip[S]);
            }

            for (int M = 0; M < ListMine.Count; ++M)
            {
                ShowMine(ListMine[M], Recording.ListMineTrack[M].GetSampleAt(Time));
            }

            EffectPlayer.Update(Time, GetEffectDeltaTime(RealDeltaTime));
            UpdateStandings();
        }

        /// <summary>
        /// A mine shows the last change recorded, or as it was placed while none has happened yet.
        /// </summary>
        private static void ShowMine(RaceTrackMine ShownMine, RaceReplayMineSample MineSample)
        {
            if (MineSample != null)
            {
                ShownMine.SetReplayed(MineSample.State, MineSample.BlastRadius, MineSample.Opacity);
                return;
            }

            if (ShownMine.Settings.MineType == TrackMine.MineTypes.Proxy)
            {
                ShownMine.SetReplayed(RaceTrackMine.MineStates.Proxy, 0f, 1f);
            }
            else
            {
                ShownMine.SetReplayed(RaceTrackMine.MineStates.Impact, 0f, 1f);
            }
        }

        private void UpdateStandings()
        {
            ListStanding.Clear();
            for (int S = 0; S < ListShip.Count; ++S)
            {
                RaceShipState ShipState = GetShipState(S);
                RaceReplayStanding NewStanding = new RaceReplayStanding(S, Recording.ListPilotName[S], ShipState.IsFinished, ArrayFinishTime[S], ShipState.LapsCompleted,
                    ShipState.RaceDistanceLeft);

                int StandingIndex = ListStanding.Count;
                while (StandingIndex > 0 && NewStanding.IsAheadOf(ListStanding[StandingIndex - 1]))
                {
                    --StandingIndex;
                }

                ListStanding.Insert(StandingIndex, NewStanding);
            }
        }
    }
}
