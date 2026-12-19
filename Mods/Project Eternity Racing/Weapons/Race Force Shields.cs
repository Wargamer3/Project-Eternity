using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The barriers' force shields up during a race. Each frame a built shield holds, every other ship whose hull overlaps it and closes in on its owner
    /// loses the speed it closes in with, and is pushed out faster the more it lies ahead of the owner's motion.
    /// A ship touching a shield earns its owner combat points, at most once per hit credit interval.
    /// Each ship keeps one shield for the whole race, which every barrier it picks up fires, as the original keeps one barrier weapon per ship in its weapon pool
    /// (FIVehicle.SpawnWeapon) and its projectile is made once by the weapon (0x82C475E0).
    /// </summary>
    public class RaceForceShields
    {
        public readonly BarrierSettings Settings;
        private readonly ShipWorld World;
        private readonly RaceStandings Standings;
        public readonly List<ForceShield> ListForceShield;
        private readonly Dictionary<Vehicule, ForceShield> DicForceShieldByShip;
        /// <summary>
        /// Time since the race was loaded, which the hit credit times are read against.
        /// </summary>
        private float ShieldTime;

        public RaceForceShields(BarrierSettings Settings, ShipWorld World, RaceStandings Standings)
        {
            this.Settings = Settings;
            this.World = World;
            this.Standings = Standings;

            ListForceShield = new List<ForceShield>();
            DicForceShieldByShip = new Dictionary<Vehicule, ForceShield>();
        }

        /// <summary>
        /// The ship's shield, made the first time the ship picks up a barrier.
        /// </summary>
        public ForceShield GetShipForceShield(Vehicule ShieldOwner)
        {
            ForceShield ShipForceShield;
            if (!DicForceShieldByShip.TryGetValue(ShieldOwner, out ShipForceShield))
            {
                ShipForceShield = new ForceShield(Settings, ShieldOwner);
                DicForceShieldByShip.Add(ShieldOwner, ShipForceShield);
            }

            return ShipForceShield;
        }

        public void FireForceShield(ForceShield FiredForceShield)
        {
            if (FiredForceShield.State == ForceShield.ForceShieldStates.Sleeping)
            {
                ListForceShield.Add(FiredForceShield);
            }

            FiredForceShield.Fire();
        }

        public void Update(float DeltaTime)
        {
            ShieldTime += DeltaTime;

            for (int F = ListForceShield.Count - 1; F >= 0; --F)
            {
                ForceShield ActiveForceShield = ListForceShield[F];
                ActiveForceShield.Update(DeltaTime);
                if (ActiveForceShield.State == ForceShield.ForceShieldStates.Sleeping)
                {
                    ListForceShield.RemoveAt(F);
                    continue;
                }

                if (ActiveForceShield.State == ForceShield.ForceShieldStates.On)
                {
                    PushShipsOut(ActiveForceShield);
                }
            }
        }

        /// <summary>
        /// The shield is a box on the owner body's pose. Kinematic ships, from a reset's teleport to its end, are not pushed.
        /// </summary>
        private void PushShipsOut(ForceShield ActiveForceShield)
        {
            Vehicule ShieldOwner = ActiveForceShield.ShieldOwner;
            BodyReference OwnerBody = World.GetBody(ShieldOwner.Simulation.Body);
            RigidPose ShieldPose = OwnerBody.Pose;
            Vector3 WorldShieldSize = ActiveForceShield.WorldShieldSize;

            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule PushedShip = ShipProgress.Ship;
                if (PushedShip == ShieldOwner || PushedShip.Simulation.IsKinematic())
                {
                    continue;
                }

                if (World.IsBoxOverlappingBody(ShieldPose, WorldShieldSize, PushedShip.Simulation.Body))
                {
                    CreditShieldHit(ActiveForceShield, PushedShip);
                    PushShipOut(OwnerBody, World.GetBody(PushedShip.Simulation.Body));
                }
            }
        }

        private void CreditShieldHit(ForceShield ActiveForceShield, Vehicule PushedShip)
        {
            float LastHitCreditTime;
            if (ActiveForceShield.DicLastHitCreditTimeByShip.TryGetValue(PushedShip, out LastHitCreditTime) && ShieldTime - LastHitCreditTime <= Settings.HitCreditInterval)
            {
                return;
            }

            ActiveForceShield.DicLastHitCreditTimeByShip[PushedShip] = ShieldTime;
            Standings.AddWeaponHit(ActiveForceShield.ShieldOwner, PushedShip, RacingWeapon.WeaponTypes.Barrier, Settings.CombatPoints);
        }

        /// <summary>
        /// Takes away the speed the ship closes in on the owner with, then adds the max push out speed times how much the ship lies ahead of the owner's motion.
        /// A ship moving away from the owner is left alone.
        /// </summary>
        private void PushShipOut(BodyReference OwnerBody, BodyReference PushedBody)
        {
            Vector3 OwnerVelocity = OwnerBody.Velocity.Linear;
            Vector3 PushedVelocity = PushedBody.Velocity.Linear;
            Vector3 TowardOwner = GetSafeNormal(OwnerBody.Pose.Position - PushedBody.Pose.Position);
            float ClosingSpeed = Vector3.Dot(TowardOwner, PushedVelocity - OwnerVelocity);
            if (ClosingSpeed <= 0f)
            {
                return;
            }

            Vector3 AwayFromOwner = -TowardOwner;
            float AheadFactor = Vector3.Dot(AwayFromOwner, GetSafeNormal(OwnerVelocity));
            float PushOutSpeed = ClosingSpeed;
            if (AheadFactor > 0f)
            {
                PushOutSpeed += Settings.MaxPushOutSpeed / ShipSimulationSpace.UnitsPerWorldUnit * AheadFactor;
            }

            PushedBody.Velocity.Linear = PushedVelocity + AwayFromOwner * PushOutSpeed;
            PushedBody.Awake = true;
        }

        private static Vector3 GetSafeNormal(Vector3 Value)
        {
            float Length = Value.Length();
            if (Length == 0f)
            {
                return Vector3.Zero;
            }

            return Value / Length;
        }
    }
}
