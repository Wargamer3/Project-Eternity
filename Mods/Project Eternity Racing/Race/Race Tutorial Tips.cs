using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The tips of a training race's tutorial, the original's FISeqAct_TutorialTipsAnim, each waiting for the trigger events of its group, as the
    /// game sends them with TriggerEvent (0x82cf9690 in default.xex):
    /// the map's start (MapStarted, the first frame of the race's scene), the race's start (RaceStarted, from FIGameInfo), the player crossing a checkpoint (CheckVehicleCross for a local player), the player
    /// completing a lap, the player picking up a weapon, any ship firing its weapon (FIVehicle.StartFire, which checks no driver), the same shot when it comes from the back (FiredBackward), a weapon of
    /// another ship hitting the player, and an opponent's ship destroyed.
    /// Once the occurrence a tip waits for comes and its delay has passed, the tip shows, replacing the tip shown before it. A tip shows for
    /// FIAnim_TutorialTipsAnim's seven seconds of real time, its opacity rising over the first second and falling over the last, while the
    /// world's time dilation falls to 0.03 over the first second and rises back to 1 over the last, as the tip's Activate sets it, and the
    /// time dilator's screen material shows one less the dilation.
    /// </summary>
    public class RaceTutorialTips
    {
        private const float TipLength = 7f;
        private const float RampLength = 1f;
        private const float DilatedTimeDilation = 0.03f;

        private readonly RaceStandings Standings;
        private readonly RaceProgress PlayerProgress;
        private readonly List<RaceTutorialTip> ListTip;
        private readonly RacingMenuCurve OpacityCurve;
        private readonly RacingMenuCurve TimeDilationCurve;
        /// <summary>
        /// Each ship's weapon and its shots at the last update, in the order of the standings' ships.
        /// </summary>
        private readonly List<RacingWeapon> ListLastWeapon;
        private readonly List<int> ListLastShotCount;
        private readonly List<bool> ListHadExploded;
        private bool HasStartedMap;
        private bool WasRacing;
        private int LastCheckpointCrossingCount;
        private int LastLapsCompleted;
        private bool IsShowingTip;
        private float TipTime;
        public string TipText { get; private set; }

        public RaceTutorialTips(RacingTutorial Tutorial, RaceStandings Standings, RaceProgress PlayerProgress)
        {
            this.Standings = Standings;
            this.PlayerProgress = PlayerProgress;
            ListTip = new List<RaceTutorialTip>();
            foreach (RacingTutorialAction TutorialAction in Tutorial.ListAction)
            {
                ListTip.Add(new RaceTutorialTip(TutorialAction));
            }

            OpacityCurve = new RacingMenuCurve().AddLinearKey(0f, 0f).AddLinearKey(RampLength, 1f).AddLinearKey(TipLength - RampLength, 1f).AddLinearKey(TipLength, 0f);
            TimeDilationCurve = new RacingMenuCurve().AddLinearKey(0f, 1f).AddLinearKey(RampLength, DilatedTimeDilation).AddLinearKey(TipLength - RampLength, DilatedTimeDilation)
                .AddLinearKey(TipLength, 1f);
            ListLastWeapon = new List<RacingWeapon>();
            ListLastShotCount = new List<int>();
            ListHadExploded = new List<bool>();
            HasStartedMap = false;
            WasRacing = false;
            LastCheckpointCrossingCount = PlayerProgress.CheckpointCrossingCount;
            LastLapsCompleted = PlayerProgress.LapsCompleted;
            IsShowingTip = false;
            TipTime = 0f;
            TipText = string.Empty;
        }

        /// <summary>
        /// Reads the race's events of the frame, after its weapons have updated, then counts down the tips' delays in the race's time and the
        /// shown tip in real time.
        /// </summary>
        public void Update(float RealDeltaTime, float DeltaTime)
        {
            AddNewShips();
            SendRaceEvents();
            SendPlayerEvents();
            SendShipEvents();

            foreach (RaceTutorialTip ActiveTip in ListTip)
            {
                if (ActiveTip.IsWaitingForDelay)
                {
                    ActiveTip.DelayLeft -= DeltaTime;
                    if (ActiveTip.DelayLeft <= 0f)
                    {
                        ActiveTip.IsWaitingForDelay = false;
                        ActiveTip.HasShown = true;
                        TipText = ActiveTip.Action.Text;
                        IsShowingTip = true;
                        TipTime = 0f;
                    }
                }
            }

            if (IsShowingTip)
            {
                TipTime += RealDeltaTime;
                IsShowingTip = TipTime < TipLength;
            }
        }

        public float GetOpacity()
        {
            if (!IsShowingTip)
            {
                return 0f;
            }

            return OpacityCurve.GetValue(TipTime);
        }

        public float GetWorldTimeDilation()
        {
            if (!IsShowingTip)
            {
                return 1f;
            }

            return TimeDilationCurve.GetValue(TipTime);
        }

        private void AddNewShips()
        {
            for (int S = ListLastWeapon.Count; S < Standings.ListRaceProgress.Count; ++S)
            {
                ListLastWeapon.Add(Standings.ListRaceProgress[S].Ship.Weapon);
                ListLastShotCount.Add(0);
                ListHadExploded.Add(false);
            }
        }

        private void SendRaceEvents()
        {
            if (!HasStartedMap)
            {
                HasStartedMap = true;
                SendEvent(RacingTutorialAction.TriggerGroups.MapStarted);
            }

            bool IsRacing = Standings.Countdown.IsRacing();
            if (IsRacing && !WasRacing)
            {
                SendEvent(RacingTutorialAction.TriggerGroups.RaceStarted);
            }

            WasRacing = IsRacing;
        }

        /// <summary>
        /// A checkpoint crossed sends its number, a lap completed the laps completed, a weapon picked up its type, and a weapon that hit the
        /// player its family.
        /// </summary>
        private void SendPlayerEvents()
        {
            if (PlayerProgress.CheckpointCrossingCount != LastCheckpointCrossingCount)
            {
                LastCheckpointCrossingCount = PlayerProgress.CheckpointCrossingCount;
                SendValueEvent(RacingTutorialAction.TriggerGroups.Checkpoint, PlayerProgress.LastPassedCheckpoint.CheckpointNumber);
            }

            if (PlayerProgress.LapsCompleted != LastLapsCompleted)
            {
                LastLapsCompleted = PlayerProgress.LapsCompleted;
                SendValueEvent(RacingTutorialAction.TriggerGroups.Lap, LastLapsCompleted);
            }

            foreach (ShipHit ActiveHit in Standings.ListShipHit)
            {
                if (ActiveHit.HitProgress == PlayerProgress)
                {
                    SendWeaponEvent(RacingTutorialAction.TriggerGroups.ImpactOnPlayer, ActiveHit.WeaponType);
                }
            }
        }

        /// <summary>
        /// A new weapon of the player's is a pickup. A weapon whose shots went up fired, whichever ship holds it. An opponent's ship that
        /// exploded was destroyed.
        /// </summary>
        private void SendShipEvents()
        {
            for (int S = 0; S < Standings.ListRaceProgress.Count; ++S)
            {
                RaceProgress ShipProgress = Standings.ListRaceProgress[S];
                RacingWeapon ShipWeapon = ShipProgress.Ship.Weapon;
                if (ShipWeapon != ListLastWeapon[S])
                {
                    ListLastWeapon[S] = ShipWeapon;
                    ListLastShotCount[S] = 0;
                    if (ShipWeapon != null && ShipProgress == PlayerProgress)
                    {
                        SendWeaponEvent(RacingTutorialAction.TriggerGroups.Pickup, ShipWeapon.WeaponType);
                    }
                }

                if (ShipWeapon != null && ShipWeapon.ShotCount > ListLastShotCount[S])
                {
                    ListLastShotCount[S] = ShipWeapon.ShotCount;
                    SendWeaponEvent(RacingTutorialAction.TriggerGroups.Fired, ShipWeapon.WeaponType);
                    if (ShipWeapon.IsAltFire)
                    {
                        SendWeaponEvent(RacingTutorialAction.TriggerGroups.FiredBackward, ShipWeapon.WeaponType);
                    }
                }

                if (ShipProgress.HasExploded && !ListHadExploded[S])
                {
                    ListHadExploded[S] = true;
                    if (ShipProgress != PlayerProgress)
                    {
                        SendEvent(RacingTutorialAction.TriggerGroups.OpponentDestroyed);
                    }
                }
            }
        }

        private void SendEvent(RacingTutorialAction.TriggerGroups TriggerGroup)
        {
            foreach (RaceTutorialTip ActiveTip in ListTip)
            {
                if (ActiveTip.Action.TriggerGroup == TriggerGroup)
                {
                    CountTrigger(ActiveTip);
                }
            }
        }

        private void SendValueEvent(RacingTutorialAction.TriggerGroups TriggerGroup, int EventValue)
        {
            foreach (RaceTutorialTip ActiveTip in ListTip)
            {
                if (ActiveTip.Action.TriggerGroup == TriggerGroup && ActiveTip.Action.IsTriggeredByValue(EventValue))
                {
                    CountTrigger(ActiveTip);
                }
            }
        }

        private void SendWeaponEvent(RacingTutorialAction.TriggerGroups TriggerGroup, RacingWeapon.WeaponTypes EventWeaponType)
        {
            foreach (RaceTutorialTip ActiveTip in ListTip)
            {
                if (ActiveTip.Action.TriggerGroup == TriggerGroup && ActiveTip.Action.IsTriggeredByWeapon(EventWeaponType))
                {
                    CountTrigger(ActiveTip);
                }
            }
        }

        private static void CountTrigger(RaceTutorialTip ActiveTip)
        {
            if (ActiveTip.HasShown || ActiveTip.IsWaitingForDelay)
            {
                return;
            }

            ++ActiveTip.TriggerCount;
            if (ActiveTip.TriggerCount == ActiveTip.Action.Occurrence)
            {
                ActiveTip.IsWaitingForDelay = true;
                ActiveTip.DelayLeft = ActiveTip.Action.Delay;
            }
        }
    }
}
