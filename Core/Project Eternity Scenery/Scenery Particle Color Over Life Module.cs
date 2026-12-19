using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    public sealed class SceneryParticleColorOverLifeModule : SceneryParticleModule
    {
        private readonly SceneryParticleDistribution ColorOverLife;
        private readonly SceneryParticleDistribution AlphaOverLife;
        private readonly bool ClampAlpha;

        public SceneryParticleColorOverLifeModule(SceneryParticleDistribution ColorOverLife, SceneryParticleDistribution AlphaOverLife, bool ClampAlpha)
        {
            this.ColorOverLife = ColorOverLife;
            this.AlphaOverLife = AlphaOverLife;
            this.ClampAlpha = ClampAlpha;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            SetColor(Owner, SpawnedParticle);
        }

        public override void Update(SceneryParticleEmitterInstance Owner, SceneryParticle ActiveParticle, float DeltaTime)
        {
            SetColor(Owner, ActiveParticle);
        }

        private void SetColor(SceneryParticleEmitterInstance Owner, SceneryParticle ActiveParticle)
        {
            Vector3 Color = ColorOverLife.GetVector(ActiveParticle.RelativeTime, Owner);
            float Alpha = AlphaOverLife.GetFloat(ActiveParticle.RelativeTime, Owner);
            if (ClampAlpha)
            {
                Alpha = Math.Clamp(Alpha, 0f, 1f);
            }

            ActiveParticle.Color = new Vector4(Color, Alpha);
        }
    }
}
