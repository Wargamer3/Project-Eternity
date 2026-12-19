using System.Numerics;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A barrier's force shield around its owner. Firing builds it, it holds for the barrier life, then it fades out and sleeps until the next shot.
    /// Firing again while it is up builds it again from where it is. While it is up, its owner has an active barrier.
    /// Until it sleeps, it pans its owner's paint glow by the time since it was fired from sleep, as the original's m_fPan (0x82C54730).
    /// </summary>
    public class ForceShield
    {
        public enum ForceShieldStates { Building, Debuilding, On, Sleeping }

        public readonly Vehicule ShieldOwner;
        private readonly BarrierSettings Settings;
        public ForceShieldStates State { get; private set; }
        private float StateTimer = 0f;
        /// <summary>
        /// Seconds since the shield was fired from sleep, the original's m_fPan.
        /// </summary>
        private float PanTime = 0f;
        /// <summary>
        /// The race shield time at which each ship last earned the owner combat points by touching the shield.
        /// </summary>
        public readonly Dictionary<Vehicule, float> DicLastHitCreditTimeByShip;

        /// <summary>
        /// How built the shield is, from 0 to 1.
        /// </summary>
        public float BuildProgress
        {
            get
            {
                switch (State)
                {
                    case ForceShieldStates.Building:
                        return StateTimer / Settings.BuildTime;

                    case ForceShieldStates.On:
                        return 1f;

                    case ForceShieldStates.Debuilding:
                        return StateTimer / Settings.DebuildTime;

                    default:
                        return 0f;
                }
            }
        }

        /// <summary>
        /// Full size of the shield box on the owner body's world axes, in world units.
        /// The original game takes the half size as twice the owner's collision cylinder bounds times the shield scales, so the full size is four times.
        /// </summary>
        public Vector3 WorldShieldSize
        {
            get
            {
                PhysicsConstants OwnerPhysics = ShieldOwner.Simulation.Physics;
                ForceShieldConstants OwnerShield = ShieldOwner.Simulation.ForceShield;
                Vector3 CollisionBoundsHalfSize = new Vector3(OwnerPhysics.CollisionRadius, OwnerPhysics.CollisionRadius, OwnerPhysics.CollisionHalfHeight);
                Vector3 ShieldSize = CollisionBoundsHalfSize * new Vector3(OwnerShield.ForwardScale, OwnerShield.RightScale, OwnerShield.UpScale) * 4f;

                return Vector3.Abs(ShipSimulationSpace.ToWorldUnits(ShieldSize));
            }
        }

        public ForceShield(BarrierSettings Settings, Vehicule ShieldOwner)
        {
            this.Settings = Settings;
            this.ShieldOwner = ShieldOwner;

            State = ForceShieldStates.Sleeping;
            DicLastHitCreditTimeByShip = new Dictionary<Vehicule, float>();
        }

        /// <summary>
        /// Each shot also shows the owner's barrier glow again, from the start, from a whole build time for a shield that is up,
        /// or from the rebuild time for a fading one (0x82C54900).
        /// </summary>
        public void Fire()
        {
            ShipEffectLayer OwnerEffectLayer = ShieldOwner.Simulation.EffectLayer;
            switch (State)
            {
                case ForceShieldStates.Sleeping:
                    ShieldOwner.Simulation.HasActiveBarrier = true;
                    SetState(ForceShieldStates.Building);
                    PanTime = 0f;
                    OwnerEffectLayer.Show(ShipEffectLayer.Layers.Barrier, 0f);
                    break;

                case ForceShieldStates.Building:
                    StateTimer = 0f;
                    OwnerEffectLayer.Show(ShipEffectLayer.Layers.Barrier, 0f);
                    break;

                case ForceShieldStates.On:
                    StateTimer = 0f;
                    OwnerEffectLayer.Show(ShipEffectLayer.Layers.Barrier, Settings.BuildTime);
                    break;

                case ForceShieldStates.Debuilding:
                    float RebuildTimer = StateTimer / Settings.DebuildTime * Settings.BuildTime;
                    SetState(ForceShieldStates.Building);
                    StateTimer = RebuildTimer;
                    OwnerEffectLayer.Show(ShipEffectLayer.Layers.Barrier, RebuildTimer);
                    break;
            }
        }

        public void Update(float DeltaTime)
        {
            ShieldOwner.Simulation.HasActiveBarrier = true;
            PanTime += DeltaTime;
            ShieldOwner.Simulation.EffectLayer.Pan(PanTime);

            switch (State)
            {
                case ForceShieldStates.Building:
                    StateTimer += DeltaTime;
                    if (StateTimer / Settings.BuildTime >= 1f)
                    {
                        SetState(ForceShieldStates.On);
                    }
                    break;

                case ForceShieldStates.On:
                    StateTimer += DeltaTime;
                    if (StateTimer >= Settings.BarrierLife)
                    {
                        SetState(ForceShieldStates.Debuilding);
                        StateTimer = Settings.DebuildTime;
                    }
                    break;

                case ForceShieldStates.Debuilding:
                    StateTimer -= DeltaTime;
                    if (StateTimer / Settings.DebuildTime <= 0f)
                    {
                        SetState(ForceShieldStates.Sleeping);
                        ShieldOwner.Simulation.HasActiveBarrier = false;
                    }
                    break;
            }
        }

        private void SetState(ForceShieldStates NewState)
        {
            State = NewState;
            StateTimer = 0f;
        }
    }
}
