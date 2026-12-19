using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A smoke bomb's trail in the race effects while it flies, at the trail scale; the original's bomb shows no mesh.
    /// </summary>
    public class SmokeBombEffect
    {
        private readonly SmokeScreenSettings Settings;
        private SceneryParticleSystem TrailSystem;

        public SmokeBombEffect(SmokeScreenSettings Settings, SmokeBomb EffectBomb, RaceEffects Effects)
        {
            this.Settings = Settings;

            TrailSystem = Effects.StartSystem(Settings.TrailEffect, GetTrailToSimulation(EffectBomb));
        }

        public void Update(SmokeBomb EffectBomb, RaceEffects Effects, float DeltaTime)
        {
            if (TrailSystem == null)
            {
                return;
            }

            if (EffectBomb.State != SmokeBomb.SmokeBombStates.Flying)
            {
                Remove(Effects);
                return;
            }

            TrailSystem.MoveTo(GetTrailToSimulation(EffectBomb), DeltaTime);
        }

        public void Remove(RaceEffects Effects)
        {
            if (TrailSystem != null)
            {
                Effects.ReleaseSystem(TrailSystem);
                TrailSystem = null;
            }
        }

        private Matrix GetTrailToSimulation(SmokeBomb EffectBomb)
        {
            return RaceEffects.GetActorToSimulation(EffectBomb.Position, System.Numerics.Vector3.Zero, new Vector3(Settings.TrailEffectScale));
        }
    }
}
