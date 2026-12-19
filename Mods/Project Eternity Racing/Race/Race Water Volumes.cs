using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Puts the ships in the map's water volumes, in every race mode, as the original's FIWaterBodyVolume does (its Touch 82C58468, UnTouch 82C58FB8
    /// and EnteredEffect 82C58810, and the vehicle's splash 82C58D80, in the Xbox 360 executable). A ship whose hull starts touching a volume is in the water,
    /// and starts flying through it when the vertical line through its center finds the surface while it moves, which also splashes the volume there.
    /// A ship whose hull stops touching the volume leaves the water and hovers again, and splashes the volume ahead of its center while it moves.
    /// A splash flies along the ship's velocity turned upward, at a share of its speed, and grows with the ship's mass.
    /// A ship's center that enters a volume ripples the water around it, sized by the ship's collision box, at most once every RippleInterval in each volume.
    /// Each update, the water lifts and slows every ship whose center is inside the volume, and marks the ships whose whole box is inside it.
    /// The splashes and ripples far from the view start nothing.
    /// </summary>
    public class RaceWaterVolumes
    {
        /// <summary>
        /// The original asks for 40000 units, which its relevance check clamps as it does for the collision effects.
        /// </summary>
        private const float SplashRelevanceDistance = ShipCollisionEffects.EffectRelevanceDistance;
        private const float RippleRelevanceDistance = 20000f;
        private const float RippleInterval = 0.4f;
        private const float MinimumRippleBuoyancy = 1f;
        private const float RippleSizeShare = 0.0008f;
        /// <summary>
        /// A ship moves when its velocity reaches a unit a second on one of its axes.
        /// </summary>
        private const float MinimumMovingSpeed = 1f;
        /// <summary>
        /// A splash's velocity is the ship's speed times this share against FIVehicleBase's fSpawnEffectMaxSpeed, between the minimum and its full velocity.
        /// </summary>
        private const float SplashSpeedShare = 1.25f;
        private const float MinimumSplashVelocityScale = 0.5f;
        private const float SplashMassShare = 0.02f;
        private const float MinimumSplashScale = 0.6f;
        private const float MaximumSplashScale = 1.5f;

        private readonly RaceStandings Standings;
        private readonly ShipWorld World;
        private readonly List<WaterVolume> ListWaterVolume;

        public RaceWaterVolumes(List<WaterVolume> ListWaterVolume, RaceStandings Standings, ShipWorld World)
        {
            this.ListWaterVolume = ListWaterVolume;
            this.Standings = Standings;
            this.World = World;
        }

        public void Update(float DeltaTime)
        {
            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                ShipProgress.Ship.Simulation.IsAllInWater = false;
            }

            foreach (WaterVolume ActiveWaterVolume in ListWaterVolume)
            {
                ActiveWaterVolume.TimeSinceEntryEffect += DeltaTime;
                UpdateShipsTouchingVolume(ActiveWaterVolume);

                foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
                {
                    UpdateShipInsideVolume(ActiveWaterVolume, ShipProgress.Ship, DeltaTime);
                }
            }
        }

        private void UpdateShipsTouchingVolume(WaterVolume ActiveWaterVolume)
        {
            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule Ship = ShipProgress.Ship;
                bool IsTouching = IsTouchingVolume(ActiveWaterVolume, Ship);
                bool WasTouching = ActiveWaterVolume.ListShipTouching.Contains(Ship);

                if (IsTouching && !WasTouching)
                {
                    ActiveWaterVolume.ListShipTouching.Add(Ship);
                    EnterWater(ActiveWaterVolume, Ship);
                }
                else if (!IsTouching && WasTouching)
                {
                    ActiveWaterVolume.ListShipTouching.Remove(Ship);
                    LeaveWater(ActiveWaterVolume, Ship);
                }
            }
        }

        private void UpdateShipInsideVolume(WaterVolume ActiveWaterVolume, Vehicule Ship, float DeltaTime)
        {
            bool IsInside = ActiveWaterVolume.IsInside(Ship.Position);
            bool WasInside = ActiveWaterVolume.ListShipInside.Contains(Ship);

            if (IsInside && !WasInside)
            {
                ActiveWaterVolume.ListShipInside.Add(Ship);
                ShowRipple(ActiveWaterVolume, Ship);
            }
            else if (!IsInside && WasInside)
            {
                ActiveWaterVolume.ListShipInside.Remove(Ship);
            }

            if (IsInside)
            {
                Ship.Simulation.ApplyWaterForce(ActiveWaterVolume, DeltaTime);
            }

            if (IsBoxInsideVolume(ActiveWaterVolume, Ship))
            {
                Ship.Simulation.IsAllInWater = true;
            }
        }

        private bool IsTouchingVolume(WaterVolume ActiveWaterVolume, Vehicule Ship)
        {
            foreach (TriggerHull ActiveHull in ActiveWaterVolume.ListHull)
            {
                if (World.IsTriggerHullOverlappingBody(ActiveHull, Ship.Simulation.Body))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether both far corners of the ship's collision box are inside the volume, as the original's controller checks the pawn's bounding box.
        /// </summary>
        private static bool IsBoxInsideVolume(WaterVolume ActiveWaterVolume, Vehicule Ship)
        {
            System.Numerics.Vector3 Center = Ship.Simulation.PhysicsState.Position;
            System.Numerics.Vector3 Extent = GetCollisionExtent(Ship.Simulation);
            return ActiveWaterVolume.IsInside(GetWorldPosition(Center - Extent)) && ActiveWaterVolume.IsInside(GetWorldPosition(Center + Extent));
        }

        private void EnterWater(WaterVolume ActiveWaterVolume, Vehicule Ship)
        {
            Ship.Simulation.IsInWater = true;

            Vector3 SurfacePoint;
            if (ActiveWaterVolume.GetSurfacePoint(Ship.Position, out SurfacePoint) && IsMoving(Ship.Simulation.PhysicsState.LinearVelocity))
            {
                System.Numerics.Vector3 SimulationSurfacePoint = ShipSimulationSpace.ToSimulationUnits(new System.Numerics.Vector3(SurfacePoint.X, SurfacePoint.Y, SurfacePoint.Z));
                Ship.Simulation.EnterWater(SimulationSurfacePoint.Z);
                ShowSplash(ActiveWaterVolume.SplashEffect, SimulationSurfacePoint, Ship);
            }
        }

        /// <summary>
        /// The ship leaves the water, splashing the surface where it last entered it, ahead of its center by its collision radius along its X axis.
        /// </summary>
        private void LeaveWater(WaterVolume ActiveWaterVolume, Vehicule Ship)
        {
            ShipSimulation Simulation = Ship.Simulation;
            if (IsMoving(Simulation.PhysicsState.LinearVelocity))
            {
                System.Numerics.Vector3 Center = Simulation.PhysicsState.Position;
                System.Numerics.Vector3 Ahead = Simulation.PhysicsState.LocalX * Simulation.Physics.CollisionRadius;
                ShowSplash(ActiveWaterVolume.OutSplashEffect, new System.Numerics.Vector3(Center.X + Ahead.X, Center.Y + Ahead.Y, Simulation.WaterSurfaceZ), Ship);
            }

            Simulation.LeaveWater();
        }

        private void ShowSplash(string SystemName, System.Numerics.Vector3 Location, Vehicule Ship)
        {
            if (World.GetDistanceToNearestView(Location) >= SplashRelevanceDistance)
            {
                return;
            }

            ShipSimulation Simulation = Ship.Simulation;
            System.Numerics.Vector3 Velocity = Simulation.PhysicsState.LinearVelocity;
            float Speed = Velocity.Length();
            System.Numerics.Vector3 SplashDirection = new System.Numerics.Vector3(Velocity.X, Velocity.Y, Math.Abs(Velocity.Z)) / Speed;
            float SplashVelocityScale = Math.Clamp(Speed * SplashSpeedShare / ShipCollisionEffects.SpawnEffectMaxMomentum, MinimumSplashVelocityScale, 1f);
            float SplashScale = Math.Clamp(Simulation.Physics.Mass * SplashMassShare, MinimumSplashScale, MaximumSplashScale);
            Ship.ShowWaterSplash(new ShipWaterSplash(ShipWaterSplash.WaterSplashTypes.Splash, SystemName, Location, System.Numerics.Vector3.Zero, SplashScale, SplashDirection * SplashVelocityScale));
        }

        /// <summary>
        /// The ship's center enters the volume: the water ripples around it along its heading, unless the volume rippled lately.
        /// </summary>
        private void ShowRipple(WaterVolume ActiveWaterVolume, Vehicule Ship)
        {
            ShipSimulation Simulation = Ship.Simulation;
            System.Numerics.Vector3 Center = Simulation.PhysicsState.Position;
            if (Simulation.Water.Buoyancy < MinimumRippleBuoyancy || World.GetDistanceToNearestView(Center) >= RippleRelevanceDistance)
            {
                return;
            }

            if (ActiveWaterVolume.TimeSinceEntryEffect <= RippleInterval)
            {
                return;
            }

            System.Numerics.Vector3 Heading = new System.Numerics.Vector3(Simulation.PhysicsState.LocalX.X, Simulation.PhysicsState.LocalX.Y, 0f);
            System.Numerics.Vector3 RippleSize = GetCollisionExtent(Simulation) * RippleSizeShare;
            Ship.ShowWaterSplash(new ShipWaterSplash(ShipWaterSplash.WaterSplashTypes.Ripple, ActiveWaterVolume.EntryEffect, Center, Heading, 1f, RippleSize));
            ActiveWaterVolume.TimeSinceEntryEffect = 0f;
        }

        private static bool IsMoving(System.Numerics.Vector3 Velocity)
        {
            return Math.Abs(Velocity.X) >= MinimumMovingSpeed || Math.Abs(Velocity.Y) >= MinimumMovingSpeed || Math.Abs(Velocity.Z) >= MinimumMovingSpeed;
        }

        /// <summary>
        /// Half the size of the ship's collision box on each axis, in simulation units.
        /// </summary>
        private static System.Numerics.Vector3 GetCollisionExtent(ShipSimulation Simulation)
        {
            return new System.Numerics.Vector3(Simulation.Physics.CollisionRadius, Simulation.Physics.CollisionRadius, Simulation.Physics.CollisionHalfHeight);
        }

        private static Vector3 GetWorldPosition(System.Numerics.Vector3 SimulationPosition)
        {
            System.Numerics.Vector3 WorldPosition = ShipSimulationSpace.ToWorldUnits(SimulationPosition);
            return new Vector3(WorldPosition.X, WorldPosition.Y, WorldPosition.Z);
        }
    }
}
