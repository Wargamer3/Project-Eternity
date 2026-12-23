using System;
using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;
using XnaVector3 = Microsoft.Xna.Framework.Vector3;
using XnaMatrix = Microsoft.Xna.Framework.Matrix;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A track mine during a race. A proxy mine explodes as soon as a ship's hull, a live projectile or, unless it ignores them, another unexploded mine's box
    /// comes within its proxy radius. Either type explodes once the ships touching its box, unless behind an active barrier, have done more damage than its limit,
    /// each frame of the original game in contact adding the ship's speed in world units times its mass.
    /// The blast grows from the mine's center and fades out over the blast time. Each ship whose center it reaches, unless kinematic or behind an active barrier,
    /// is pushed away from its center for five frames of the original game, with less force each frame. Each push is added twice: once at the ship's push point
    /// closest to the mine when it was first pushed, ten times as far from its center, which turns the ship, and once at its center.
    /// Each push also knocks off the rockets hooked to the ship and hits its bot with the push force in simulation units.
    /// On its first push, a ship takes the mine's damage, less the larger the blast has grown. The mine has no owner, so no ship is credited.
    /// </summary>
    public class RaceTrackMine
    {
        public enum MineStates { Impact, Proxy, Exploding, Finished }

        /// <summary>
        /// The radius curve starts this far in, so the blast is already large on its first frame.
        /// </summary>
        private const float BlastCurveStartOffset = 0.2f;
        private const int PushStageCount = 5;
        /// <summary>
        /// The original game counts a stage down once per frame. Its tick rate is smoothed between 22 and 62 frames per second; 30 is assumed.
        /// </summary>
        private const float PushStagesPerSecond = 30f;
        /// <summary>
        /// PhysX reports a contact once per step of the original game (0x82CE3658), at the same assumed rate.
        /// </summary>
        private const float ContactReportsPerSecond = 30f;
        private const float PushForceScale = 0.08f;
        private const float PushPointLeverScale = 10f;

        public readonly TrackMine Settings;
        /// <summary>
        /// In simulation units.
        /// </summary>
        public readonly Vector3 BlastCenter;
        /// <summary>
        /// In world units.
        /// </summary>
        private readonly Vector3 WorldCenter;
        /// <summary>
        /// The time each pushed ship has spent inside the blast.
        /// </summary>
        private readonly Dictionary<Vehicule, float> DicPushTimeByShip;
        /// <summary>
        /// The last push stage that hit each pushed ship. The original game hits once per stage; a stage can last several frames here.
        /// </summary>
        private readonly Dictionary<Vehicule, int> DicHitStageByShip;
        /// <summary>
        /// The push point each pushed ship had closest to the mine on its first push, on the ship's own axes, already moved out by the lever scale.
        /// </summary>
        private readonly Dictionary<Vehicule, Vector3> DicLocalPushPointByShip;
        public MineStates State { get; private set; }
        /// <summary>
        /// Damage done by the ships touching the mine.
        /// </summary>
        private float ContactDamage;
        /// <summary>
        /// In simulation units.
        /// </summary>
        public float BlastRadius { get; private set; }
        /// <summary>
        /// 1 when the blast starts, 0 when it ends. It also scales the force.
        /// </summary>
        public float Opacity { get; private set; }
        private float BlastTimer;

        public bool IsExploded
        {
            get
            {
                return State == MineStates.Exploding || State == MineStates.Finished;
            }
        }

        public RaceTrackMine(TrackMine Settings)
        {
            this.Settings = Settings;

            WorldCenter = new Vector3(Settings.Position.X, Settings.Position.Y, Settings.Position.Z);
            BlastCenter = ShipSimulationSpace.ToSimulationUnits(WorldCenter);
            DicPushTimeByShip = new Dictionary<Vehicule, float>();
            DicHitStageByShip = new Dictionary<Vehicule, int>();
            DicLocalPushPointByShip = new Dictionary<Vehicule, Vector3>();
            State = MineStates.Impact;
            if (Settings.MineType == TrackMine.MineTypes.Proxy)
            {
                State = MineStates.Proxy;
            }

            ContactDamage = 0f;
            Opacity = 1f;
            BlastTimer = 0f;
        }

        /// <summary>
        /// A replay shows the mine as it was recorded: its state and, once it explodes, the size and opacity of its blast.
        /// </summary>
        public void SetReplayed(MineStates ReplayedState, float ReplayedBlastRadius, float ReplayedOpacity)
        {
            State = ReplayedState;
            BlastRadius = ReplayedBlastRadius;
            Opacity = ReplayedOpacity;
        }

        public void Update(float DeltaTime, RaceStandings Standings, RaceWeapons Weapons, List<RaceTrackMine> ListMine, ShipWorld World)
        {
            switch (State)
            {
                case MineStates.Impact:
                    AddContactDamage(DeltaTime, Standings, World);
                    if (ContactDamage > Settings.DamageLimit)
                    {
                        Explode();
                    }

                    break;

                case MineStates.Proxy:
                    AddContactDamage(DeltaTime, Standings, World);
                    if (ContactDamage > Settings.DamageLimit || HasObjectInProximity(Standings, Weapons, ListMine, World))
                    {
                        Explode();
                    }

                    break;

                case MineStates.Exploding:
                    UpdateBlast(DeltaTime, Standings, World);
                    break;
            }
        }

        /// <summary>
        /// Adds the damage of every ship touching the box over the frames of the original game the update covers.
        /// A ship whose hull's bounding sphere is too far from the box's is not tested.
        /// </summary>
        private void AddContactDamage(float DeltaTime, RaceStandings Standings, ShipWorld World)
        {
            float MineBoundingRadius = Settings.Size.Length();
            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule TouchingShip = ShipProgress.Ship;
                if (TouchingShip.Simulation.IsKinematic() || TouchingShip.Simulation.HasActiveBarrier)
                {
                    continue;
                }

                BodyReference TouchingBody = World.GetBody(TouchingShip.Simulation.Body);
                float ShipBoundingRadius = TouchingShip.Simulation.WorldHullCenter.Length() + TouchingShip.Simulation.WorldHullSize.Length() * 0.5f;
                float ReachDistance = MineBoundingRadius + ShipBoundingRadius;
                if (Vector3.DistanceSquared(TouchingBody.Pose.Position, WorldCenter) > ReachDistance * ReachDistance || !World.IsObjectBoxOverlappingBody(Settings, TouchingShip.Simulation.Body))
                {
                    continue;
                }

                ContactDamage += TouchingBody.Velocity.Linear.Length() * TouchingShip.Simulation.Physics.Mass * DeltaTime * ContactReportsPerSecond;
            }
        }

        /// <summary>
        /// The original game queries every shape within the radius. It leaves out the smoke clouds, barriers, air blasts and gates, and the mines when told to.
        /// </summary>
        private bool HasObjectInProximity(RaceStandings Standings, RaceWeapons Weapons, List<RaceTrackMine> ListMine, ShipWorld World)
        {
            float ProxyRadius = Settings.ProxyRadius / ShipSimulationSpace.UnitsPerWorldUnit;
            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                if (GetDistanceToHull(ShipProgress.Ship, World) <= ProxyRadius)
                {
                    return true;
                }
            }

            return HasProjectileInProximity(Weapons, ProxyRadius) || HasMineInProximity(ListMine, ProxyRadius);
        }

        private bool HasProjectileInProximity(RaceWeapons Weapons, float ProxyRadius)
        {
            foreach (Rocket NearbyRocket in Weapons.Rockets.ListRocket)
            {
                if ((NearbyRocket.State == Rocket.RocketStates.Flying || NearbyRocket.State == Rocket.RocketStates.Attached) && IsWithin(NearbyRocket.Position, ProxyRadius))
                {
                    return true;
                }
            }

            foreach (Magnet NearbyMagnet in Weapons.Magnets.ListMagnet)
            {
                if ((NearbyMagnet.State == Magnet.MagnetStates.Flying || NearbyMagnet.State == Magnet.MagnetStates.Attached) && IsWithin(NearbyMagnet.Position, ProxyRadius))
                {
                    return true;
                }
            }

            foreach (CannonBall NearbyCannonBall in Weapons.CannonBalls.ListCannonBall)
            {
                bool IsCannonBallFlying = NearbyCannonBall.State == CannonBall.CannonBallStates.OwnerBuffer || NearbyCannonBall.State == CannonBall.CannonBallStates.Flying;
                if (IsCannonBallFlying && IsWithin(NearbyCannonBall.Position, ProxyRadius))
                {
                    return true;
                }
            }

            foreach (ClusterBomb NearbyClusterBomb in Weapons.ClusterBombs.ListClusterBomb)
            {
                if (NearbyClusterBomb.State != ClusterBomb.ClusterBombStates.Exploded && IsWithin(NearbyClusterBomb.Position, ProxyRadius))
                {
                    return true;
                }
            }

            foreach (SmokeBomb NearbySmokeBomb in Weapons.SmokeScreens.ListSmokeBomb)
            {
                if (NearbySmokeBomb.State == SmokeBomb.SmokeBombStates.Flying && IsWithin(NearbySmokeBomb.Position, ProxyRadius))
                {
                    return true;
                }
            }

            foreach (Cable NearbyCable in Weapons.Cables.ListCable)
            {
                if (IsSpearWithin(NearbyCable.FrontSpear, ProxyRadius) || IsSpearWithin(NearbyCable.BackSpear, ProxyRadius))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsSpearWithin(CableSpear NearbySpear, float ProxyRadius)
        {
            return NearbySpear.State != CableSpear.SpearStates.Dead && IsWithin(NearbySpear.Position, ProxyRadius);
        }

        private bool HasMineInProximity(List<RaceTrackMine> ListMine, float ProxyRadius)
        {
            if (Settings.IgnoreOtherMines)
            {
                return false;
            }

            foreach (RaceTrackMine NearbyMine in ListMine)
            {
                if (NearbyMine != this && !NearbyMine.IsExploded && NearbyMine.GetDistanceToBox(WorldCenter) <= ProxyRadius)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Distances are in world units.
        /// </summary>
        private bool IsWithin(Vector3 WorldPosition, float WorldRadius)
        {
            return Vector3.DistanceSquared(WorldPosition, WorldCenter) <= WorldRadius * WorldRadius;
        }

        /// <summary>
        /// The distance from a point to this mine's box, in world units. 0 when the point is inside.
        /// </summary>
        public float GetDistanceToBox(Vector3 WorldPosition)
        {
            XnaVector3 Offset = new XnaVector3(WorldPosition.X, WorldPosition.Y, WorldPosition.Z) - Settings.Position;
            XnaVector3 LocalOffset = XnaVector3.Transform(Offset, XnaMatrix.Transpose(Settings.RotationMatrix));
            XnaVector3 OutsideOffset = XnaVector3.Max(new XnaVector3(Math.Abs(LocalOffset.X), Math.Abs(LocalOffset.Y), Math.Abs(LocalOffset.Z)) - Settings.Size, XnaVector3.Zero);

            return OutsideOffset.Length();
        }

        /// <summary>
        /// The distance from the mine's center to the ship's hull box, in world units. 0 when the center is inside.
        /// </summary>
        private float GetDistanceToHull(Vehicule TargetShip, ShipWorld World)
        {
            BodyReference TargetBody = World.GetBody(TargetShip.Simulation.Body);
            Vector3 HullOffset = Vector3.Transform(WorldCenter - TargetBody.Pose.Position, Quaternion.Conjugate(TargetBody.Pose.Orientation)) - TargetShip.Simulation.WorldHullCenter;
            Vector3 OutsideOffset = Vector3.Abs(HullOffset) - TargetShip.Simulation.WorldHullSize * 0.5f;

            return Vector3.Max(OutsideOffset, Vector3.Zero).Length();
        }

        /// <summary>
        /// The mine disappears and the blast starts at its center. Each ship's push stages start over.
        /// </summary>
        private void Explode()
        {
            State = MineStates.Exploding;
            BlastTimer = 0f;
            DicPushTimeByShip.Clear();
            DicHitStageByShip.Clear();
            DicLocalPushPointByShip.Clear();
        }

        private void UpdateBlast(float DeltaTime, RaceStandings Standings, ShipWorld World)
        {
            BlastTimer += DeltaTime;
            if (BlastTimer >= Settings.BlastTime)
            {
                State = MineStates.Finished;
                return;
            }

            float CurveTime = BlastTimer / Settings.BlastTime + BlastCurveStartOffset;
            BlastRadius = Settings.FinalBlastRadius * (MathF.Pow(CurveTime, Settings.BlastCurvePower) - MathF.Pow(BlastCurveStartOffset, Settings.BlastCurvePower));
            Opacity = GetOpacity();

            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule ReachedShip = ShipProgress.Ship;
                Vector3 OffsetFromCenter = ReachedShip.Simulation.PhysicsState.Position - BlastCenter;
                if (ReachedShip.Simulation.IsKinematic() || ReachedShip.Simulation.HasActiveBarrier || OffsetFromCenter.LengthSquared() > BlastRadius * BlastRadius)
                {
                    continue;
                }

                PushShip(ShipProgress, OffsetFromCenter, DeltaTime, World);
            }
        }

        /// <summary>
        /// The elapsed fraction of the blast time minus one, raised to the opacity curve power, as the original game multiplies it once per whole power.
        /// </summary>
        private float GetOpacity()
        {
            float FadeBase = BlastTimer / Settings.BlastTime - 1f;
            float FadedOpacity = FadeBase;
            int Power = 1;
            while (Power < Settings.OpacityCurvePower)
            {
                FadedOpacity *= FadeBase;
                ++Power;
            }

            return FadedOpacity;
        }

        /// <summary>
        /// The push stage starts at five and drops each frame of the original game the ship spends inside. Every stage above zero pushes.
        /// </summary>
        private void PushShip(RaceProgress PushedProgress, Vector3 OffsetFromCenter, float DeltaTime, ShipWorld World)
        {
            Vehicule PushedShip = PushedProgress.Ship;
            float PushTime;
            if (!DicPushTimeByShip.TryGetValue(PushedShip, out PushTime))
            {
                PushTime = 0f;
                DicLocalPushPointByShip[PushedShip] = PushedShip.Simulation.GetLocalPushPoint(BlastCenter) * PushPointLeverScale;
            }

            DicPushTimeByShip[PushedShip] = PushTime + DeltaTime;

            int PushStage = PushStageCount - (int)MathF.Floor(PushTime * PushStagesPerSecond);
            if (PushStage <= 0)
            {
                return;
            }

            float PushForce = PushStage * Settings.MaxBlastForce * Opacity * PushForceScale;
            HitPushedShip(PushedProgress, PushStage, PushForce);

            float DistanceFromCenter = OffsetFromCenter.Length();
            if (DistanceFromCenter > 0f)
            {
                Vector3 PushImpulse = ShipSimulationSpace.ToWorldAxes(OffsetFromCenter / DistanceFromCenter) * (PushForce * DeltaTime);
                Vector3 PushOffset = ShipSimulationSpace.ToWorldUnits(PushedShip.Simulation.GetTurnedOffset(DicLocalPushPointByShip[PushedShip]));

                BodyReference PushedBody = World.GetBody(PushedShip.Simulation.Body);
                PushedBody.ApplyImpulse(PushImpulse, PushOffset);
                PushedBody.ApplyLinearImpulse(PushImpulse);
                PushedBody.Awake = true;
            }

            PushedShip.Simulation.DetachAllProjectiles();
        }

        /// <summary>
        /// Once per stage: the first stage damages the ship and plays its weapon hit, and each stage hits its bot.
        /// </summary>
        private void HitPushedShip(RaceProgress PushedProgress, int PushStage, float PushForce)
        {
            int HitStage;
            if (DicHitStageByShip.TryGetValue(PushedProgress.Ship, out HitStage) && HitStage == PushStage)
            {
                return;
            }

            DicHitStageByShip[PushedProgress.Ship] = PushStage;
            if (PushStage == PushStageCount)
            {
                PushedProgress.Ship.TakeWeaponDamage((1f - BlastRadius / Settings.FinalBlastRadius) * Settings.MaxDamageToVehicles, null);
                PushedProgress.Ship.ShowWeaponHit();
            }

            if (PushedProgress.WeaponHit != null)
            {
                PushedProgress.WeaponHit.AddHit(PushForce * ShipSimulationSpace.UnitsPerWorldUnit);
            }
        }
    }
}
