using System.Numerics;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Knocks out each ship that has sploded. Its killer earns combat points and a kill when its weapon hit the ship within the credit window,
    /// unless the ship killed itself. The ship lets go of everything hooked to it and of what its weapon holds, the cable spears hooked into it let go,
    /// it leaves its wreck, and it is lifted far above where it exploded, kinematic and still, out of the race for good: it has finished.
    /// </summary>
    public class RaceKnockOuts
    {
        public const int KillCombatPoints = 100;
        /// <summary>
        /// Seconds after the killer's last hit during which the kill is credited.
        /// </summary>
        public const float KillCreditWindow = 3f;
        /// <summary>
        /// Height the knocked out ship is lifted by, in simulation units.
        /// </summary>
        private const float KnockOutLift = 50000f;

        private readonly RaceStandings Standings;
        private readonly ShipWorld World;
        private readonly RaceCables Cables;
        private readonly RaceEnd End;
        private readonly RaceWrecks Wrecks;
        private readonly RaceMiniMapBlasts MiniMapBlasts;

        public RaceKnockOuts(RaceStandings Standings, ShipWorld World, RaceCables Cables, RaceEnd End, RaceWrecks Wrecks, RaceMiniMapBlasts MiniMapBlasts)
        {
            this.Standings = Standings;
            this.World = World;
            this.Cables = Cables;
            this.End = End;
            this.Wrecks = Wrecks;
            this.MiniMapBlasts = MiniMapBlasts;
        }

        public void Update(float DeltaTime)
        {
            foreach (RaceProgress ActiveRaceProgress in Standings.ListRaceProgress)
            {
                if (!ActiveRaceProgress.HasExploded && ActiveRaceProgress.Ship.Simulation.Damage.State == ShipDamage.DamageStates.Sploded)
                {
                    KnockOut(ActiveRaceProgress, DeltaTime);
                }
            }
        }

        private void KnockOut(RaceProgress KnockedOutProgress, float DeltaTime)
        {
            Vehicule KnockedOutShip = KnockedOutProgress.Ship;
            ShipDamage KnockedOutDamage = KnockedOutShip.Simulation.Damage;

            KnockedOutProgress.IsKnockedOut = true;
            KnockedOutProgress.HasExploded = true;
            MiniMapBlasts.AddShipExplosion(KnockedOutShip.Simulation.PhysicsState.Position);
            if (KnockedOutDamage.KillerShip != null && KnockedOutDamage.KillerShip != KnockedOutShip && KnockedOutDamage.TimeSinceKillerHit < KillCreditWindow)
            {
                RaceProgress KillerProgress = Standings.GetRaceProgress(KnockedOutDamage.KillerShip);
                KillerProgress.AddCombatPoints(KillCombatPoints);
                ++KillerProgress.KillCount;
            }

            KnockedOutShip.StopFire();
            if (KnockedOutShip.Weapon != null)
            {
                KnockedOutShip.Weapon.ReleaseForReset();
            }

            KnockedOutShip.Simulation.DetachAllProjectiles();
            DetachSpearsHookedInto(KnockedOutShip);
            End.FinishKnockedOutShip(KnockedOutProgress);
            Wrecks.LeaveWreck(KnockedOutShip, DeltaTime);

            RigidPose ExplosionPose = World.GetBody(KnockedOutShip.Simulation.Body).Pose;
            KnockedOutProgress.KnockOutPosition = ExplosionPose.Position;
            Vector3 LiftedPosition = ExplosionPose.Position + ShipSimulationSpace.ToWorldUnits(new Vector3(0f, 0f, KnockOutLift));
            World.TeleportShip(KnockedOutShip, new RigidPose(LiftedPosition, ExplosionPose.Orientation));
        }

        private void DetachSpearsHookedInto(Vehicule KnockedOutShip)
        {
            foreach (Cable ActiveCable in Cables.ListCable)
            {
                if (ActiveCable.FrontSpear.AttachedShip == KnockedOutShip)
                {
                    ActiveCable.FrontSpear.Detach();
                }

                if (ActiveCable.BackSpear.AttachedShip == KnockedOutShip)
                {
                    ActiveCable.BackSpear.Detach();
                }
            }
        }
    }
}
