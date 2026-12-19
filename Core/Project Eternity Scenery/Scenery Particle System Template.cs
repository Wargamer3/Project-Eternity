using System.Collections.Generic;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A particle system as Unreal Engine 3's ParticleSystem keeps it: its emitters in their order and the seconds it runs before it is first seen.
    /// </summary>
    public sealed class SceneryParticleSystemTemplate
    {
        public readonly string Name;
        public readonly float WarmupTime;
        public readonly List<SceneryParticleEmitterTemplate> ListEmitter;

        public SceneryParticleSystemTemplate(string Name, float WarmupTime, List<SceneryParticleEmitterTemplate> ListEmitter)
        {
            this.Name = Name;
            this.WarmupTime = WarmupTime;
            this.ListEmitter = ListEmitter;
        }
    }
}
