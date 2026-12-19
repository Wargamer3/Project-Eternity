using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Multiplies the colour and alpha the modules before it gave by a scale over the particle's life, or over the emitter's time.
    /// </summary>
    public sealed class SceneryParticleColorScaleOverLifeModule : SceneryParticleModule
    {
        private readonly SceneryParticleDistribution ColorScaleOverLife;
        private readonly SceneryParticleDistribution AlphaScaleOverLife;
        private readonly bool UseEmitterTime;

        public SceneryParticleColorScaleOverLifeModule(SceneryParticleDistribution ColorScaleOverLife, SceneryParticleDistribution AlphaScaleOverLife, bool UseEmitterTime)
        {
            this.ColorScaleOverLife = ColorScaleOverLife;
            this.AlphaScaleOverLife = AlphaScaleOverLife;
            this.UseEmitterTime = UseEmitterTime;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            ScaleColor(Owner, SpawnedParticle);
        }

        public override void Update(SceneryParticleEmitterInstance Owner, SceneryParticle ActiveParticle, float DeltaTime)
        {
            ScaleColor(Owner, ActiveParticle);
        }

        private void ScaleColor(SceneryParticleEmitterInstance Owner, SceneryParticle ActiveParticle)
        {
            float Time = ActiveParticle.RelativeTime;
            if (UseEmitterTime)
            {
                Time = Owner.EmitterTime;
            }

            Vector3 ColorScale = ColorScaleOverLife.GetVector(Time, Owner);
            float AlphaScale = AlphaScaleOverLife.GetFloat(Time, Owner);
            ActiveParticle.Color *= new Vector4(ColorScale, AlphaScale);
        }
    }
}
