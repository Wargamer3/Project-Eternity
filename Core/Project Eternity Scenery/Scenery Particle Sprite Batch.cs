namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// What one emitter draws: its sprites or its trail's quads with its material, from FirstSprite for SpriteCount sprites, or, for a mesh emitter,
    /// its mesh at each of its particles. ViewDepth is how deep the center of its system's particles lies in the view, which places the system among
    /// the blended primitives of the sorted pass.
    /// </summary>
    public sealed class SceneryParticleSpriteBatch
    {
        public readonly SceneryParticleEmitterInstance EmitterInstance;
        public readonly SceneryParticleEmitterTemplate Emitter;
        public readonly int FirstSprite;
        public readonly int SpriteCount;
        public readonly float ViewDepth;

        public SceneryParticleSpriteBatch(SceneryParticleEmitterInstance EmitterInstance, int FirstSprite, int SpriteCount, float ViewDepth)
        {
            this.EmitterInstance = EmitterInstance;
            Emitter = EmitterInstance.Template;
            this.FirstSprite = FirstSprite;
            this.SpriteCount = SpriteCount;
            this.ViewDepth = ViewDepth;
        }
    }
}
