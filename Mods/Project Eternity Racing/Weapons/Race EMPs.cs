using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The EMP blasts set off during a race. Each frame of its growth, a blast shuts down every ship other than its owner inside it,
    /// and strips every ship inside it, its owner too, of the rockets, magnets, boost rockets and spears attached to it.
    /// Rockets, magnets and spears inside it fall dead. A spear held by its owner takes the owner's cable away from its weapon,
    /// which also loses an ammo unless the cable is fully retracting.
    /// A ship other than the owner behind an active barrier or kinematic, from a reset's teleport to its end, is neither shut down nor stripped as a ship,
    /// but the rockets, magnets and spears on it inside the blast still fall dead as projectiles, as the original hits every projectile in the blast (0x82C3A898).
    /// The owner earns combat points for each ship the blast shuts down, once per blast.
    /// </summary>
    public class RaceEMPs
    {
        private readonly EMPSettings Settings;
        private readonly RaceStandings Standings;
        private readonly RaceCables Cables;
        private readonly RaceRockets Rockets;
        private readonly RaceMagnets Magnets;
        private readonly RaceMiniMapBlasts MiniMapBlasts;
        public readonly List<EMPBlast> ListEMPBlast;

        public RaceEMPs(EMPSettings Settings, RaceStandings Standings, RaceCables Cables, RaceRockets Rockets, RaceMagnets Magnets, RaceMiniMapBlasts MiniMapBlasts)
        {
            this.Settings = Settings;
            this.Standings = Standings;
            this.Cables = Cables;
            this.Rockets = Rockets;
            this.Magnets = Magnets;
            this.MiniMapBlasts = MiniMapBlasts;

            ListEMPBlast = new List<EMPBlast>();
        }

        public void FireEMP(Vehicule EMPOwner)
        {
            EMPBlast NewEMPBlast = new EMPBlast(Settings, EMPOwner);
            ListEMPBlast.Add(NewEMPBlast);
            MiniMapBlasts.AddEMP(NewEMPBlast.Location);
        }

        public void Update(float DeltaTime)
        {
            for (int E = ListEMPBlast.Count - 1; E >= 0; --E)
            {
                EMPBlast ActiveEMPBlast = ListEMPBlast[E];
                ActiveEMPBlast.Update(DeltaTime);
                if (ActiveEMPBlast.IsFinished)
                {
                    ListEMPBlast.RemoveAt(E);
                    continue;
                }

                HitShips(ActiveEMPBlast);
                HitProjectiles(ActiveEMPBlast);
            }
        }

        private void HitShips(EMPBlast ActiveEMPBlast)
        {
            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule HitShip = ShipProgress.Ship;
                if (!ActiveEMPBlast.IsInBlast(HitShip.Simulation.PhysicsState.Position))
                {
                    continue;
                }

                if (HitShip != ActiveEMPBlast.EMPOwner)
                {
                    if (HitShip.Simulation.HasActiveBarrier || HitShip.Simulation.IsKinematic())
                    {
                        continue;
                    }

                    HitShip.Simulation.ApplyEMP(ActiveEMPBlast.VehicleDisableTime);
                    if (!ActiveEMPBlast.ListHitShip.Contains(HitShip))
                    {
                        ActiveEMPBlast.ListHitShip.Add(HitShip);
                        HitShip.ShowEMPHit();
                        Standings.AddWeaponHit(ActiveEMPBlast.EMPOwner, HitShip, RacingWeapon.WeaponTypes.EMP, Settings.CombatPoints);
                    }
                }

                StripAttachedProjectiles(HitShip);
            }
        }

        private void StripAttachedProjectiles(Vehicule HitShip)
        {
            List<Rocket> ListAttachedRocket = HitShip.Simulation.ListAttachedRocket;
            while (ListAttachedRocket.Count > 0)
            {
                ListAttachedRocket[0].Detach();
            }

            List<Magnet> ListAttachedMagnet = HitShip.Simulation.ListAttachedMagnet;
            while (ListAttachedMagnet.Count > 0)
            {
                ListAttachedMagnet[0].KillByEMP();
            }

            foreach (BoostRocket ActiveBoostRocket in Rockets.ListBoostRocket)
            {
                if (ActiveBoostRocket.RocketOwner == HitShip)
                {
                    ActiveBoostRocket.KillByEMP();
                }
            }

            foreach (Cable ActiveCable in Cables.ListCable)
            {
                if (ActiveCable.FrontSpear.State == CableSpear.SpearStates.ShipAttached && ActiveCable.FrontSpear.AttachedShip == HitShip)
                {
                    KillSpear(ActiveCable.FrontSpear, ActiveCable);
                }

                if (ActiveCable.BackSpear.State == CableSpear.SpearStates.ShipAttached && ActiveCable.BackSpear.AttachedShip == HitShip)
                {
                    KillSpear(ActiveCable.BackSpear, ActiveCable);
                }
            }
        }

        /// <summary>
        /// Positions of the projectiles are in world units.
        /// </summary>
        private void HitProjectiles(EMPBlast ActiveEMPBlast)
        {
            foreach (Rocket ActiveRocket in Rockets.ListRocket)
            {
                if (ActiveEMPBlast.IsInBlast(ShipSimulationSpace.ToSimulationUnits(ActiveRocket.Position)))
                {
                    ActiveRocket.Detach();
                }
            }

            foreach (Magnet ActiveMagnet in Magnets.ListMagnet)
            {
                if (ActiveEMPBlast.IsInBlast(ShipSimulationSpace.ToSimulationUnits(ActiveMagnet.Position)))
                {
                    ActiveMagnet.KillByEMP();
                }
            }

            foreach (Cable ActiveCable in Cables.ListCable)
            {
                if (ActiveEMPBlast.IsInBlast(ShipSimulationSpace.ToSimulationUnits(ActiveCable.FrontSpear.Position)))
                {
                    KillSpear(ActiveCable.FrontSpear, ActiveCable);
                }

                if (ActiveEMPBlast.IsInBlast(ShipSimulationSpace.ToSimulationUnits(ActiveCable.BackSpear.Position)))
                {
                    KillSpear(ActiveCable.BackSpear, ActiveCable);
                }
            }
        }

        /// <summary>
        /// A spear still in its owner's grip takes the cable away from the owner's weapon first.
        /// </summary>
        private static void KillSpear(CableSpear HitSpear, Cable SpearCable)
        {
            if (HitSpear.State == CableSpear.SpearStates.Dead)
            {
                return;
            }

            if (HitSpear.State == CableSpear.SpearStates.OwnerAttached && HitSpear.CableOwner.Weapon != null)
            {
                HitSpear.CableOwner.Weapon.LoseCableToEMP(SpearCable);
            }

            HitSpear.Detach();
        }
    }
}
