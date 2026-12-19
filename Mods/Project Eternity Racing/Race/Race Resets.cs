using System;
using System.Collections.Generic;
using System.Numerics;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Puts ships back on the track. For the first half of a reset, the ship stays where it is without its forces.
    /// It then reappears still and kinematic on its reset segment for the second half, and goes back to normal, standing still.
    /// The reset point starts at the reset segment's closest point to the ship, or at its start on a jump, as the native jump's reset location.
    /// As in the original, a point on the segment holding the ship's next checkpoint stays six box lengths before the gate. While a box around the ship there overlaps something,
    /// or another reset point is near, the point is moved up, then to either side, then back along the segment and once along the segment before it.
    /// With no free point left, the ship is reset where it is. The ship's build progress falls from 1 to 0 over the first half and rises back over the second.
    /// A ship that starts exploding leaves its reset, as the original's explosion puts its simulation in FISimMode_Disable in place of the reset's mode,
    /// and a disabled ship is never reset.
    /// </summary>
    public class RaceResets
    {
        public const float ResetDuration = 1f;
        /// <summary>
        /// Clearance added to the hull for the box that must overlap nothing, in simulation units: along the track, across it and up.
        /// The box's length is also the distance kept from other reset points and the step back along the track; its height is the step up.
        /// </summary>
        private const float ResetBufferLength = 500f;
        private const float ResetBufferWidth = 500f;
        private const float ResetBufferHeight = 200f;
        /// <summary>
        /// Distance kept from the track edge when the point moves to a side.
        /// </summary>
        private const float ResetSideMargin = 50f;
        /// <summary>
        /// Box lengths a reset point keeps before the ship's next checkpoint.
        /// </summary>
        private const float CheckpointClearanceBoxLengths = 6f;

        private readonly RaceStandings Standings;
        private readonly ShipWorld World;
        private readonly RaceCables Cables;
        private readonly List<ShipReset> ListShipReset;

        public RaceResets(RaceStandings Standings, ShipWorld World, RaceCables Cables)
        {
            this.Standings = Standings;
            this.World = World;
            this.Cables = Cables;

            ListShipReset = new List<ShipReset>();
        }

        /// <summary>
        /// A ship can be reset once the race has started, unless it is already being reset, it is disabled, it tumbles, a cable spear is hooked into it
        /// or its weapon prevents it.
        /// </summary>
        public bool CanReset(Vehicule Ship)
        {
            ShipSimulation Simulation = Ship.Simulation;
            if (!Simulation.HasRaceStarted || Simulation.IsBeingReset || Simulation.IsDisabled || Simulation.IsTumbling() || IsHookedByCable(Ship))
            {
                return false;
            }

            return Ship.Weapon == null || !Ship.Weapon.PreventsReset();
        }

        /// <summary>
        /// Starts the reset when the ship can be reset. The ship's weapon lets go of what it holds, and the rockets, magnets and cable spears hooked to the ship let go of it.
        /// </summary>
        public void ResetShip(Vehicule Ship)
        {
            if (!CanReset(Ship))
            {
                if (Ship.Simulation.HasRaceStarted && !Ship.Simulation.IsBeingReset && !Ship.Simulation.IsDisabled)
                {
                    ++Standings.GetRaceProgress(Ship).FailedResetCount;
                }

                return;
            }

            StartReset(Ship);
        }

        /// <summary>
        /// Starts the reset once the race has started, unless the ship is already being reset or disabled, even when it tumbles, a cable spear is
        /// hooked into it or its weapon would prevent it, as the native forced reset of the reset volumes.
        /// </summary>
        public void ForceResetShip(Vehicule Ship)
        {
            if (!Ship.Simulation.HasRaceStarted || Ship.Simulation.IsBeingReset || Ship.Simulation.IsDisabled)
            {
                return;
            }

            StartReset(Ship);
        }

        private void StartReset(Vehicule Ship)
        {
            RaceProgress ShipProgress = Standings.GetRaceProgress(Ship);
            TrackSegment ResetSegment = ShipProgress.ResetSegment;
            Quaternion ResetOrientation = GetResetOrientation(ResetSegment.Direction);
            Vector3 ResetLocation = ComputeResetLocation(Ship, ResetSegment, ShipProgress.NextCheckpoint, ResetOrientation);

            Ship.Simulation.IsBeingReset = true;
            ++ShipProgress.ResetStartCount;
            ListShipReset.Add(new ShipReset(Ship, ResetLocation, new RigidPose(ShipSimulationSpace.ToWorldUnits(ResetLocation), ResetOrientation)));
            if (Ship.Weapon != null)
            {
                Ship.Weapon.ReleaseForReset();
            }

            Ship.Simulation.DetachAllProjectiles();
            DetachSpearsHookedInto(Ship);
        }

        public void Update(float DeltaTime)
        {
            for (int R = ListShipReset.Count - 1; R >= 0; --R)
            {
                ShipReset ActiveReset = ListShipReset[R];
                if (ActiveReset.Ship.Simulation.IsDisabled)
                {
                    ActiveReset.Ship.Simulation.IsBeingReset = false;
                    ActiveReset.Ship.BuildProgress = 1f;
                    ListShipReset.RemoveAt(R);
                    continue;
                }

                ActiveReset.ResettingTime += DeltaTime;
                ActiveReset.Ship.BuildProgress = GetBuildProgress(ActiveReset);

                if (!ActiveReset.HasTeleported && ActiveReset.ResettingTime >= ResetDuration * 0.5f)
                {
                    World.TeleportShip(ActiveReset.Ship, ActiveReset.ResetPose);
                    ActiveReset.HasTeleported = true;
                    ++Standings.GetRaceProgress(ActiveReset.Ship).ResetTeleportCount;
                }
                else if (ActiveReset.HasTeleported && ActiveReset.ResettingTime > ResetDuration)
                {
                    World.RestoreShipDynamics(ActiveReset.Ship);
                    ActiveReset.Ship.Simulation.ResetStateToNormal();
                    ActiveReset.Ship.Simulation.IsBeingReset = false;
                    ActiveReset.Ship.BuildProgress = 1f;
                    ListShipReset.RemoveAt(R);
                }
            }
        }

        private static float GetBuildProgress(ShipReset ActiveReset)
        {
            float HalfDuration = ResetDuration * 0.5f;
            float BuildProgress = 1f - ActiveReset.ResettingTime / HalfDuration;
            if (ActiveReset.HasTeleported)
            {
                BuildProgress = (ActiveReset.ResettingTime - HalfDuration) / HalfDuration;
            }

            return Math.Clamp(BuildProgress, 0f, 1f);
        }

        public bool IsHookedByCable(Vehicule Ship)
        {
            foreach (Cable ActiveCable in Cables.ListCable)
            {
                if (IsSpearHookedInto(ActiveCable.FrontSpear, Ship) || IsSpearHookedInto(ActiveCable.BackSpear, Ship))
                {
                    return true;
                }
            }

            return false;
        }

        private void DetachSpearsHookedInto(Vehicule Ship)
        {
            foreach (Cable ActiveCable in Cables.ListCable)
            {
                if (IsSpearHookedInto(ActiveCable.FrontSpear, Ship))
                {
                    ActiveCable.FrontSpear.Detach();
                }

                if (IsSpearHookedInto(ActiveCable.BackSpear, Ship))
                {
                    ActiveCable.BackSpear.Detach();
                }
            }
        }

        private static bool IsSpearHookedInto(CableSpear ActiveSpear, Vehicule Ship)
        {
            return ActiveSpear.AttachedShip == Ship && ActiveSpear.State == CableSpear.SpearStates.ShipAttached;
        }

        /// <summary>
        /// All distances are in simulation units. The box turns with the reset orientation: its length along the segment, its width across and its height up.
        /// </summary>
        private Vector3 ComputeResetLocation(Vehicule Ship, TrackSegment ResetSegment, TrackCheckpoint NextCheckpoint, Quaternion ResetOrientation)
        {
            PhysicsConstants Physics = Ship.Simulation.Physics;
            Vector3 ShipLocation = Ship.Simulation.PhysicsState.Position;
            Vector3 BoxSize = new Vector3(ResetBufferLength + Physics.HullLength, ResetBufferWidth + Physics.HullWidth, ResetBufferHeight + Physics.HullHeight);
            TrackSegment PreviousSegment = GetPreviousSegment(ResetSegment);
            TrackSegment ActiveSegment = ResetSegment;
            Vector3 ResetLocation = ResetSegment.GetLocation(GetResetProgress(ShipLocation, ResetSegment, NextCheckpoint, BoxSize.X));

            while (true)
            {
                if (!IsResetLocationBlocked(Ship, ResetLocation, ResetOrientation, BoxSize))
                {
                    return ResetLocation;
                }

                Vector3 RaisedLocation = ResetLocation + Vector3.UnitZ * BoxSize.Z;
                if (!IsResetLocationBlocked(Ship, RaisedLocation, ResetOrientation, BoxSize))
                {
                    return RaisedLocation;
                }

                float Progress = Math.Clamp(ActiveSegment.GetProgress(ResetLocation), 0f, 1f);
                float LeftRoom = ActiveSegment.GetHalfWidth(Progress, true) - BoxSize.Y * 0.5f - ResetSideMargin;
                Vector3 LeftLocation = ResetLocation + ActiveSegment.Perpendicular * MathF.Min(LeftRoom, BoxSize.Y);
                if (!IsResetLocationBlocked(Ship, LeftLocation, ResetOrientation, BoxSize))
                {
                    return LeftLocation;
                }

                float RightRoom = ActiveSegment.GetHalfWidth(Progress, false) - BoxSize.Y * 0.5f - ResetSideMargin;
                Vector3 RightLocation = ResetLocation - ActiveSegment.Perpendicular * MathF.Min(RightRoom, BoxSize.Y);
                if (!IsResetLocationBlocked(Ship, RightLocation, ResetOrientation, BoxSize))
                {
                    return RightLocation;
                }

                float DistanceAlongSegment = Progress * ActiveSegment.Span.Length();
                if (DistanceAlongSegment < 1f)
                {
                    if (PreviousSegment == null || ActiveSegment == PreviousSegment)
                    {
                        return ShipLocation;
                    }

                    ActiveSegment = PreviousSegment;
                    DistanceAlongSegment = Math.Clamp(ActiveSegment.GetProgress(ResetLocation), 0f, 1f) * ActiveSegment.Span.Length();
                }

                ResetLocation -= ActiveSegment.Direction * MathF.Min(BoxSize.X, DistanceAlongSegment);
            }
        }

        private static float GetResetProgress(Vector3 ShipLocation, TrackSegment ResetSegment, TrackCheckpoint NextCheckpoint, float BoxLength)
        {
            float ResetProgress = Math.Clamp(ResetSegment.GetProgress(ShipLocation), 0f, 1f);
            if (ResetSegment.IsJump)
            {
                ResetProgress = 0f;
            }

            float CheckpointProgress = ResetSegment.GetProgress(NextCheckpoint.Center);
            if (CheckpointProgress >= 0f && CheckpointProgress <= 1f)
            {
                float LastProgressBeforeCheckpoint = CheckpointProgress - CheckpointClearanceBoxLengths * BoxLength / ResetSegment.Span.Length();
                ResetProgress = MathF.Min(ResetProgress, MathF.Max(LastProgressBeforeCheckpoint, 0f));
            }

            return ResetProgress;
        }

        /// <summary>
        /// Blocked when another reset point is within the box's length, or when the box overlaps the track or another ship.
        /// </summary>
        private bool IsResetLocationBlocked(Vehicule Ship, Vector3 ResetLocation, Quaternion ResetOrientation, Vector3 BoxSize)
        {
            foreach (ShipReset ActiveReset in ListShipReset)
            {
                if (Vector3.Distance(ActiveReset.ResetLocation, ResetLocation) < BoxSize.X)
                {
                    return true;
                }
            }

            Vector3 WorldBoxSize = new Vector3(BoxSize.Y, BoxSize.Z, BoxSize.X) / ShipSimulationSpace.UnitsPerWorldUnit;

            return World.IsBoxBlocked(new RigidPose(ShipSimulationSpace.ToWorldUnits(ResetLocation), ResetOrientation), WorldBoxSize, Ship.Simulation.Body);
        }

        /// <summary>
        /// The first segment leading into this one, none at the start of a track that does not loop.
        /// </summary>
        private TrackSegment GetPreviousSegment(TrackSegment NextSegment)
        {
            foreach (TrackSegment LeadingSegment in Standings.Track.ListSegment)
            {
                if (LeadingSegment.ListNextSegment.Contains(NextSegment))
                {
                    return LeadingSegment;
                }
            }

            return null;
        }

        /// <summary>
        /// The body orientation whose nose follows the simulation direction, without roll. A ship with no rotation faces the world's -Z.
        /// </summary>
        private static Quaternion GetResetOrientation(Vector3 SimulationDirection)
        {
            Vector3 WorldForward = ShipSimulationSpace.ToWorldAxes(SimulationDirection);
            float Yaw = MathF.Atan2(-WorldForward.X, -WorldForward.Z);
            float Pitch = MathF.Asin(Math.Clamp(WorldForward.Y, -1f, 1f));

            return Quaternion.CreateFromYawPitchRoll(Yaw, Pitch, 0f);
        }
    }
}
