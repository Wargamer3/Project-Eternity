using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The sub image of a linear SubUV emitter over life; a Linear one shows whole images, a blended one is shown at the image it is in.
    /// </summary>
    public sealed class SceneryParticleSubImageModule : SceneryParticleModule
    {
        private readonly SceneryParticleDistribution SubImageIndex;

        public SceneryParticleSubImageModule(SceneryParticleDistribution SubImageIndex)
        {
            this.SubImageIndex = SubImageIndex;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            SetImage(Owner, SpawnedParticle);
        }

        public override void Update(SceneryParticleEmitterInstance Owner, SceneryParticle ActiveParticle, float DeltaTime)
        {
            SetImage(Owner, ActiveParticle);
        }

        private void SetImage(SceneryParticleEmitterInstance Owner, SceneryParticle ActiveParticle)
        {
            SceneryParticleEmitterTemplate.SubImageMethods SubImageMethod = Owner.Template.SubImageMethod;
            if (SubImageMethod == SceneryParticleEmitterTemplate.SubImageMethods.Linear || SubImageMethod == SceneryParticleEmitterTemplate.SubImageMethods.LinearBlend)
            {
                ActiveParticle.SubImageIndex = MathF.Floor(SubImageIndex.GetFloat(ActiveParticle.RelativeTime, Owner));
            }
        }
    }
}
