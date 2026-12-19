using System;
using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A sphere of air that grows from behind the ship that fired it and fades out over the blast time.
    /// Each other ship whose center it reaches, unless behind an active barrier, is pushed away from its center for five frames of the original game, with less force each frame.
    /// Each push is added twice: once at the ship's push point closest to the blast when it was first pushed, which turns the ship, and once at its center.
    /// The ship that fired it is pushed along its nose while its center is inside, with less force the closer it is to the maximum boost speed.
    /// While the blast is still strong, it knocks off the rockets hooked to the ships it pushes.
    /// </summary>
    public class AirBlast
    {
        /// <summary>
        /// The radius curve starts at this fraction of the blast time, so the blast is already large on its first frame.
        /// </summary>
        private const float RadiusCurveStart = 0.2f;
        private const int PushStageCount = 5;
        private const float PushForceScale = 0.045f;
        /// <summary>
        /// The original game pushes once per frame. Its tick rate is smoothed between 22 and 62 frames per second; 30 is assumed.
        /// </summary>
        private const float PushStagesPerSecond = 30f;
        /// <summary>
        /// A ship inside the blast while its opacity is above this loses every rocket hooked to it, the owner included, as long as the ship is still being pushed.
        /// </summary>
        private const float DetachOpacity = 0.5f;

        private readonly AirBlastSettings Settings;
        public readonly Vehicule BlastOwner;
        /// <summary>
        /// In simulation units.
        /// </summary>
        public readonly Vector3 Center;
        /// <summary>
        /// The time each pushed ship has spent inside the blast.
        /// </summary>
        private readonly Dictionary<Vehicule, float> DicPushTimeByShip;
        /// <summary>
        /// The push point each pushed ship had closest to the blast center on its first push, on the ship's own axes.
        /// </summary>
        private readonly Dictionary<Vehicule, Vector3> DicLocalPushPointByShip;
        private float Timer = 0f;
        /// <summary>
        /// In simulation units.
        /// </summary>
        public float Radius { get; private set; }
        /// <summary>
        /// 1 when the blast starts, 0 when it ends. It also scales the forces.
        /// </summary>
        public float Opacity { get; private set; }

        public bool IsFinished
        {
            get
            {
                return Timer >= Settings.BlastTime;
            }
        }

        public AirBlast(AirBlastSettings Settings, Vehicule BlastOwner, Vector3 Center)
        {
            this.Settings = Settings;
            this.BlastOwner = BlastOwner;
            this.Center = Center;

            DicPushTimeByShip = new Dictionary<Vehicule, float>();
            DicLocalPushPointByShip = new Dictionary<Vehicule, Vector3>();
            Opacity = 1f;
        }

        /// <summary>
        /// Grows and fades the blast, then pushes the ships whose center is inside. Kinematic ships, from a reset's teleport to its end, are left alone.
        /// The owner earns combat points for each other ship on its first push.
        /// </summary>
        public void Update(float DeltaTime, RaceStandings Standings, ShipWorld World)
        {
            Timer += DeltaTime;
            if (IsFinished)
            {
                return;
            }

            float CurveTime = Timer / Settings.BlastTime + RadiusCurveStart;
            Radius = Settings.FinalBlastRadius * (MathF.Pow(CurveTime, Settings.BlastCurvePower) - MathF.Pow(RadiusCurveStart, Settings.BlastCurvePower));
            Opacity = GetOpacity();

            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule ReachedShip = ShipProgress.Ship;
                Vector3 OffsetFromCenter = ReachedShip.Simulation.PhysicsState.Position - Center;
                if (ReachedShip.Simulation.IsKinematic() || OffsetFromCenter.LengthSquared() > Radius * Radius)
                {
                    continue;
                }

                if (ReachedShip == BlastOwner)
                {
                    BoostBlastOwner(DeltaTime, World);
                }
                else if (!ReachedShip.Simulation.HasActiveBarrier)
                {
                    if (!DicPushTimeByShip.ContainsKey(ReachedShip))
                    {
                        Standings.AddWeaponHit(BlastOwner, ReachedShip, RacingWeapon.WeaponTypes.AirBlast, Settings.CombatPoints);
                    }

                    PushShip(ReachedShip, OffsetFromCenter, DeltaTime, World);
                }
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

        private void BoostBlastOwner(float DeltaTime, ShipWorld World)
        {
            if (Opacity > DetachOpacity)
            {
                BlastOwner.Simulation.DetachAllProjectiles();
            }

            ShipPhysicsState OwnerState = BlastOwner.Simulation.PhysicsState;
            float BoostedSpeed = MathF.Min(OwnerState.LinearVelocityMagnitude, Settings.MaxBoostSpeed);
            float BoostForce = (1f - BoostedSpeed / Settings.MaxBoostSpeed) * Opacity * Settings.BoostForce;

            BodyReference OwnerBody = World.GetBody(BlastOwner.Simulation.Body);
            OwnerBody.ApplyLinearImpulse(ShipSimulationSpace.ToWorldAxes(OwnerState.LocalX) * (BoostForce * DeltaTime));
            OwnerBody.Awake = true;
        }

        /// <summary>
        /// The push stage starts at five and drops each frame of the original game the ship spends inside. The push ends at zero.
        /// The first stage plays the ship's weapon hit, as the original plays it at stage five.
        /// </summary>
        private void PushShip(Vehicule PushedShip, Vector3 OffsetFromCenter, float DeltaTime, ShipWorld World)
        {
            float PushTime;
            if (!DicPushTimeByShip.TryGetValue(PushedShip, out PushTime))
            {
                PushTime = 0f;
                DicLocalPushPointByShip[PushedShip] = PushedShip.Simulation.GetLocalPushPoint(Center);
                PushedShip.ShowWeaponHit();
            }

            int PushStage = PushStageCount - (int)MathF.Floor(PushTime * PushStagesPerSecond);
            if (PushStage <= 0)
            {
                return;
            }

            DicPushTimeByShip[PushedShip] = PushTime + DeltaTime;
            if (Opacity > DetachOpacity)
            {
                PushedShip.Simulation.DetachAllProjectiles();
            }

            float DistanceFromCenter = OffsetFromCenter.Length();
            if (DistanceFromCenter <= 0f)
            {
                return;
            }

            float PushForce = PushStage * Opacity * Settings.BlastForce * PushForceScale;
            Vector3 PushDirection = ShipSimulationSpace.ToWorldAxes(OffsetFromCenter / DistanceFromCenter);
            Vector3 PushImpulse = PushDirection * (PushForce * DeltaTime);
            Vector3 PushOffset = ShipSimulationSpace.ToWorldUnits(PushedShip.Simulation.GetTurnedOffset(DicLocalPushPointByShip[PushedShip]));

            BodyReference PushedBody = World.GetBody(PushedShip.Simulation.Body);
            PushedBody.ApplyImpulse(PushImpulse, PushOffset);
            PushedBody.ApplyLinearImpulse(PushImpulse);
            PushedBody.Awake = true;
        }
    }
}
