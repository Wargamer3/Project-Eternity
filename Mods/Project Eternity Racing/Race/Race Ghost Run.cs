using System.Numerics;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The ghost of a time attack, the original's FIGhostBot and FIVehicleGhost: the player's ship is recorded from the race's start to its finish, and
    /// the map's best race so far flies again beside it, its ship held on the recorded poses with the race's time and vanishing when it comes
    /// near the player's ship, as the original's ghost does before it reaches the player. A race that beats the best one becomes the map's ghost.
    /// </summary>
    public class RaceGhostRun
    {
        /// <summary>
        /// The ghost vanishes when it is closer than this to the player's ship, in simulation units.
        /// </summary>
        private const float DematDistance = 2500f;

        private readonly string MapPath;
        private readonly RaceStandings Standings;
        private readonly RaceProgress PlayerProgress;
        private readonly ShipWorld World;
        private readonly RaceGhostRecording NewRecording;
        private readonly RaceGhostRecording BestRecording;
        private readonly Vehicule GhostShip;
        private readonly bool HasGhost;
        private bool HasRecordedFinish;

        /// <summary>
        /// A race with no ghost to fly only records the player's.
        /// </summary>
        public RaceGhostRun(string MapPath, RaceStandings Standings, RaceProgress PlayerProgress, ShipWorld World)
        {
            this.MapPath = MapPath;
            this.Standings = Standings;
            this.PlayerProgress = PlayerProgress;
            this.World = World;
            NewRecording = new RaceGhostRecording();
            BestRecording = null;
            GhostShip = null;
            HasGhost = false;
            HasRecordedFinish = false;
        }

        public RaceGhostRun(string MapPath, RaceStandings Standings, RaceProgress PlayerProgress, ShipWorld World, RaceGhostRecording BestRecording, Vehicule GhostShip)
            : this(MapPath, Standings, PlayerProgress, World)
        {
            this.BestRecording = BestRecording;
            this.GhostShip = GhostShip;
            HasGhost = true;

            GhostShip.Simulation.IsDisabled = true;
            World.IgnoredBody.SetIgnoredBody(GhostShip.Simulation.Body);
        }

        /// <summary>
        /// Records the player's ship once the race has started and until it finishes, then places the ghost on the best race's pose at the race's time.
        /// </summary>
        public void Update()
        {
            RigidPose PlayerPose = PlayerProgress.Ship.Simulation.GetBodyPose();
            if (Standings.Countdown.IsRacing() && !HasRecordedFinish)
            {
                NewRecording.AddFrame(PlayerProgress.TotalRaceTime, PlayerPose, PlayerProgress.Ship.Simulation.Damage.State == ShipDamage.DamageStates.Sploded, null);
                HasRecordedFinish = PlayerProgress.IsFinished;
            }

            if (!HasGhost)
            {
                return;
            }

            RigidPose GhostPose = BestRecording.GetPoseAt(PlayerProgress.TotalRaceTime);
            World.TeleportShip(GhostShip, GhostPose);

            Vector3 SimulationDistance = ShipSimulationSpace.ToSimulationUnits(GhostPose.Position - PlayerPose.Position);
            GhostShip.IsHidden = PlayerProgress.TotalRaceTime > BestRecording.FinishTime || SimulationDistance.Length() < DematDistance || BestRecording.IsHiddenAt(PlayerProgress.TotalRaceTime);
        }

        /// <summary>
        /// Keeps the race just flown as the map's ghost, with the craft that flew it.
        /// </summary>
        public void SaveNewRecording(RacingCraft PlayerCraft)
        {
            NewRecording.FinishTime = PlayerProgress.TotalRaceTime;
            NewRecording.ArrayCraftByte = PlayerCraft.GetBytes();
            NewRecording.SaveFile(MapPath);
        }
    }
}
