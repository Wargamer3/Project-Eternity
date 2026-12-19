using System;
using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A ball that flies under gravity and explodes into a blast like the air blast's.
    /// During the owner buffer time it only explodes when it touches the track or another ship. Then a ship close enough sets it off,
    /// its owner included, and it explodes by itself at the end of its flight time.
    /// The blast grows from where the ball exploded and fades out over the blast time. Each ship whose center it reaches is pushed away
    /// from its center on its first two frames inside, as the original game counts a push stage down from five each frame and pushes above three.
    /// The owner is pushed with much less force, and a player other than the owner with an eighth of it. Each push is added at the ship's push point
    /// closest to the blast when it was first pushed, ten times as far from its center, which turns the ship.
    /// While the blast is still strong, a push also knocks off the rockets hooked to the pushed ship.
    /// Each push stage also hits the bot driving a pushed ship, the owner's too, with the stage's full blast force in simulation units.
    /// </summary>
    public class CannonBall
    {
        public enum CannonBallStates { OwnerBuffer, Flying, Blasting, Finished }

        private const int PushStageCount = 5;
        private const int LastPushStage = 4;
        /// <summary>
        /// The original game counts a stage down once per frame. Its tick rate is smoothed between 22 and 62 frames per second; 30 is assumed.
        /// </summary>
        private const float PushStagesPerSecond = 30f;
        private const float PushForceScale = 3f;
        private const float OwnerPushForceScale = 0.2f;
        private const float PlayerPushForceScale = 0.125f;
        private const float PushPointLeverScale = 10f;
        /// <summary>
        /// A ship the blast pushes while its opacity is above this loses every rocket hooked to it.
        /// </summary>
        private const float DetachOpacity = 0.25f;

        private readonly CannonBallSettings Settings;
        public readonly Vehicule CannonBallOwner;
        /// <summary>
        /// In world units.
        /// </summary>
        private readonly Vector3 Gravity;
        /// <summary>
        /// The time each pushed ship has spent inside the blast.
        /// </summary>
        private readonly Dictionary<Vehicule, float> DicPushTimeByShip;
        /// <summary>
        /// The last push stage that hit each pushed ship's bot. The original game hits once per stage; a stage can last several frames here.
        /// </summary>
        private readonly Dictionary<Vehicule, int> DicHitStageByShip;
        /// <summary>
        /// The push point each pushed ship had closest to the blast center on its first push, on the ship's own axes, already moved out by the lever scale.
        /// </summary>
        private readonly Dictionary<Vehicule, Vector3> DicLocalPushPointByShip;
        public CannonBallStates State { get; private set; }
        /// <summary>
        /// In world units.
        /// </summary>
        public Vector3 Position { get; private set; }
        /// <summary>
        /// In world units.
        /// </summary>
        private Vector3 Velocity;
        /// <summary>
        /// Where the ball exploded, in simulation units.
        /// </summary>
        public Vector3 BlastCenter { get; private set; }
        /// <summary>
        /// In simulation units.
        /// </summary>
        public float BlastRadius { get; private set; }
        /// <summary>
        /// 1 when the blast starts, 0 when it ends. It also scales the force.
        /// </summary>
        public float Opacity { get; private set; }
        /// <summary>
        /// The flight time from the launch, then the blast time from the explosion.
        /// </summary>
        private float Timer = 0f;

        public bool IsFinished
        {
            get
            {
                return State == CannonBallStates.Finished;
            }
        }

        public CannonBall(CannonBallSettings Settings, Vehicule CannonBallOwner, Vector3 StartPosition, Vector3 StartVelocity)
        {
            this.Settings = Settings;
            this.CannonBallOwner = CannonBallOwner;

            Gravity = ShipSimulationSpace.ToWorldUnits(new Vector3(0f, 0f, ShipWorld.GravityZ));
            DicPushTimeByShip = new Dictionary<Vehicule, float>();
            DicHitStageByShip = new Dictionary<Vehicule, int>();
            DicLocalPushPointByShip = new Dictionary<Vehicule, Vector3>();
            State = CannonBallStates.OwnerBuffer;
            Position = StartPosition;
            Velocity = StartVelocity;
            Opacity = 1f;
        }

        public void Update(float DeltaTime, RaceStandings Standings, ShipWorld World)
        {
            switch (State)
            {
                case CannonBallStates.OwnerBuffer:
                    if (Fly(DeltaTime, World) || HasTouchedShip(Standings, World))
                    {
                        Explode();
                        return;
                    }

                    Timer += DeltaTime;
                    if (Timer > Settings.OwnerBufferTime)
                    {
                        State = CannonBallStates.Flying;
                    }
                    break;

                case CannonBallStates.Flying:
                    if (Fly(DeltaTime, World) || HasShipInProximity(Standings, World))
                    {
                        Explode();
                        return;
                    }

                    Timer += DeltaTime;
                    if (Timer > Settings.FlightTime)
                    {
                        Explode();
                    }
                    break;

                case CannonBallStates.Blasting:
                    UpdateBlast(DeltaTime, Standings, World);
                    break;
            }
        }

        /// <summary>
        /// Moves the ball along its path. True when the path reached the track, the ball then stops there.
        /// </summary>
        private bool Fly(float DeltaTime, ShipWorld World)
        {
            Vector3 PreviousPosition = Position;
            Velocity += Gravity * DeltaTime;
            Position += Velocity * DeltaTime;

            Vector3 Path = Position - PreviousPosition;
            float PathLength = Path.Length();
            Vector3 GroundPosition;
            if (PathLength > 0f && World.CastGroundRay(PreviousPosition, Path / PathLength, PathLength, out GroundPosition))
            {
                Position = GroundPosition;

                return true;
            }

            return false;
        }

        /// <summary>
        /// The owner cannot be touched during the owner buffer time.
        /// </summary>
        private bool HasTouchedShip(RaceStandings Standings, ShipWorld World)
        {
            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                if (ShipProgress.Ship != CannonBallOwner && GetDistanceToHull(ShipProgress.Ship, World) <= 0f)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasShipInProximity(RaceStandings Standings, ShipWorld World)
        {
            float ProximityTriggerRadius = Settings.ProximityTriggerRadius / ShipSimulationSpace.UnitsPerWorldUnit;
            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                if (GetDistanceToHull(ShipProgress.Ship, World) <= ProximityTriggerRadius)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The distance from the ball to the ship's hull box, in world units. 0 when the ball is inside.
        /// </summary>
        private float GetDistanceToHull(Vehicule TargetShip, ShipWorld World)
        {
            BodyReference TargetBody = World.GetBody(TargetShip.Simulation.Body);
            Vector3 HullOffset = Vector3.Transform(Position - TargetBody.Pose.Position, Quaternion.Conjugate(TargetBody.Pose.Orientation)) - TargetShip.Simulation.WorldHullCenter;
            Vector3 HullHalfSize = TargetShip.Simulation.WorldHullSize * 0.5f;
            Vector3 OutsideOffset = Vector3.Abs(HullOffset) - HullHalfSize;

            return Vector3.Max(OutsideOffset, Vector3.Zero).Length();
        }

        /// <summary>
        /// The ball stops where it is and the blast starts there. Each ship's push stages start over.
        /// </summary>
        private void Explode()
        {
            State = CannonBallStates.Blasting;
            Timer = 0f;
            Velocity = Vector3.Zero;
            BlastCenter = ShipSimulationSpace.ToSimulationUnits(Position);
            DicPushTimeByShip.Clear();
            DicHitStageByShip.Clear();
            DicLocalPushPointByShip.Clear();
        }

        /// <summary>
        /// Grows and fades the blast, then pushes the ships whose center is inside. Kinematic ships, from a reset's teleport to its end, and ships behind an active barrier, its owner too, are left alone.
        /// The owner earns combat points for each other ship on its first push.
        /// </summary>
        private void UpdateBlast(float DeltaTime, RaceStandings Standings, ShipWorld World)
        {
            Timer += DeltaTime;
            if (Timer >= Settings.BlastTime)
            {
                State = CannonBallStates.Finished;
                return;
            }

            float CurveTime = Timer * (1f - Settings.BlastCurveStartOffset) / Settings.BlastTime + Settings.BlastCurveStartOffset;
            BlastRadius = Settings.FinalBlastRadius * (MathF.Pow(CurveTime, Settings.BlastCurvePower) - MathF.Pow(Settings.BlastCurveStartOffset, Settings.BlastCurvePower));
            Opacity = GetOpacity();

            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule ReachedShip = ShipProgress.Ship;
                Vector3 OffsetFromCenter = ReachedShip.Simulation.PhysicsState.Position - BlastCenter;
                if (ReachedShip.Simulation.IsKinematic() || ReachedShip.Simulation.HasActiveBarrier || OffsetFromCenter.LengthSquared() > BlastRadius * BlastRadius)
                {
                    continue;
                }

                if (ReachedShip != CannonBallOwner && !DicPushTimeByShip.ContainsKey(ReachedShip))
                {
                    Standings.AddWeaponHit(CannonBallOwner, ReachedShip, RacingWeapon.WeaponTypes.CannonBall, Settings.CombatPoints);
                }

                PushShip(ShipProgress, OffsetFromCenter, DeltaTime, World);
            }
        }

        /// <summary>
        /// The elapsed fraction of the blast time minus one, raised to the opacity curve power, as the original game multiplies it once per whole power.
        /// </summary>
        private float GetOpacity()
        {
            float FadeBase = Timer / Settings.BlastTime - 1f;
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
        /// The push stage starts at five and drops each frame of the original game the ship spends inside. Only the stages above three push.
        /// The first stage plays the ship's weapon hit, as the original plays it at stage five.
        /// </summary>
        private void PushShip(RaceProgress PushedProgress, Vector3 OffsetFromCenter, float DeltaTime, ShipWorld World)
        {
            Vehicule PushedShip = PushedProgress.Ship;
            float PushTime;
            if (!DicPushTimeByShip.TryGetValue(PushedShip, out PushTime))
            {
                PushTime = 0f;
                DicLocalPushPointByShip[PushedShip] = PushedShip.Simulation.GetLocalPushPoint(BlastCenter) * PushPointLeverScale;
                PushedShip.ShowWeaponHit();
            }

            DicPushTimeByShip[PushedShip] = PushTime + DeltaTime;

            int PushStage = PushStageCount - (int)MathF.Floor(PushTime * PushStagesPerSecond);
            float DistanceFromCenter = OffsetFromCenter.Length();
            if (PushStage < LastPushStage || DistanceFromCenter <= 0f)
            {
                return;
            }

            float ShipPushForceScale = PushForceScale;
            if (PushedShip == CannonBallOwner)
            {
                ShipPushForceScale = OwnerPushForceScale;
            }
            else if (!PushedShip.Simulation.IsBot)
            {
                ShipPushForceScale = PushForceScale * PlayerPushForceScale;
            }

            float PushForce = PushStage * Settings.MaxBlastForce * Opacity * ShipPushForceScale;
            Vector3 PushDirection = ShipSimulationSpace.ToWorldAxes(OffsetFromCenter / DistanceFromCenter);
            Vector3 PushOffset = ShipSimulationSpace.ToWorldUnits(PushedShip.Simulation.GetTurnedOffset(DicLocalPushPointByShip[PushedShip]));

            BodyReference PushedBody = World.GetBody(PushedShip.Simulation.Body);
            PushedBody.ApplyImpulse(PushDirection * (PushForce * DeltaTime), PushOffset);
            PushedBody.Awake = true;
            HitPushedBot(PushedProgress, PushStage);
            if (Opacity > DetachOpacity)
            {
                PushedShip.Simulation.DetachAllProjectiles();
            }
        }

        private void HitPushedBot(RaceProgress PushedProgress, int PushStage)
        {
            int HitStage;
            if (PushedProgress.WeaponHit == null || (DicHitStageByShip.TryGetValue(PushedProgress.Ship, out HitStage) && HitStage == PushStage))
            {
                return;
            }

            DicHitStageByShip[PushedProgress.Ship] = PushStage;
            PushedProgress.WeaponHit.AddHit(PushStage * Settings.MaxBlastForce * Opacity * ShipSimulationSpace.UnitsPerWorldUnit);
        }
    }
}
