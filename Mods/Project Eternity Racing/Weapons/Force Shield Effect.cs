using Microsoft.Xna.Framework;
using BepuPhysics;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A force shield's system in the race effects, attached to its owner's body while the shield is built or up, as the original's barrier projectile
    /// attaches its particle component (0x82C54CA0). The component's scale is the shield's box, twice the owner's collision cylinder bounds times
    /// the shield scales on the owner's axes, divided by ParticleScaleDivisor. A shield that fades lets its particles live out their lives.
    /// The barrier's mesh component draws nothing: the original never gives it a mesh.
    /// </summary>
    public class ForceShieldEffect
    {
        private const float ParticleScaleDivisor = 26f;

        private readonly BarrierSettings Settings;
        private SceneryParticleSystem ShieldSystem;

        public ForceShieldEffect(BarrierSettings Settings)
        {
            this.Settings = Settings;
        }

        public void Update(ForceShield EffectShield, RaceEffects Effects, float DeltaTime)
        {
            bool IsShown = EffectShield.State == ForceShield.ForceShieldStates.Building || EffectShield.State == ForceShield.ForceShieldStates.On;
            if (!IsShown)
            {
                Remove(Effects);
                return;
            }

            ShipSimulation OwnerSimulation = EffectShield.ShieldOwner.Simulation;
            RigidPose OwnerPose = OwnerSimulation.GetBodyPose();
            Matrix ShieldToSimulation = RaceEffects.GetActorToSimulation(OwnerPose.Position, OwnerPose.Orientation, GetShieldScale(OwnerSimulation));
            if (ShieldSystem == null)
            {
                ShieldSystem = Effects.StartSystem(Settings.ShieldEffect, ShieldToSimulation);
            }
            else
            {
                ShieldSystem.MoveTo(ShieldToSimulation, DeltaTime);
            }
        }

        private static Vector3 GetShieldScale(ShipSimulation OwnerSimulation)
        {
            PhysicsConstants OwnerPhysics = OwnerSimulation.Physics;
            ForceShieldConstants OwnerShield = OwnerSimulation.ForceShield;
            Vector3 CollisionBoundsHalfSize = new Vector3(OwnerPhysics.CollisionRadius, OwnerPhysics.CollisionRadius, OwnerPhysics.CollisionHalfHeight);
            Vector3 ShieldHalfSize = CollisionBoundsHalfSize * new Vector3(OwnerShield.ForwardScale, OwnerShield.RightScale, OwnerShield.UpScale) * 2f;

            return ShieldHalfSize / ParticleScaleDivisor;
        }

        public void Remove(RaceEffects Effects)
        {
            if (ShieldSystem != null)
            {
                Effects.ReleaseSystem(ShieldSystem);
                ShieldSystem = null;
            }
        }
    }
}
