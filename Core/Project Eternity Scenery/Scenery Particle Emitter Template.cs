using System.Collections.Generic;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// An emitter of a particle system as Unreal Engine 3's ParticleSpriteEmitter keeps it. Its kind is its TypeDataModule's: a sprite emitter draws
    /// a sprite for each particle, a mesh emitter draws Mesh for each particle, scaled by its size and turned by its mesh rotation, with the mesh's
    /// materials or, when OverrideMeshMaterial, with Material; a trail joins its particles, from the newest to the oldest, into a ribbon that faces
    /// the camera, TrailTessellationFactor points between two particles on a curve bent toward their motion by TrailTessellationStrength, its texture
    /// repeating TrailTextureTile times along the trail, whatever its RenderGeometry, which the original's renderer never reads. It keeps: the material its sprites draw with, or null,
    /// how they face the camera, whether its particles stay in its component's space, its loop (Duration, or a duration picked from DurationLow
    /// to Duration, after Delay, Loops times or forever at 0), its spawn rate and bursts, its SubUV images, the most particles it draws, at -1 all,
    /// and its modules in their order, which keep ModuleVectorCount vectors on each particle. HasMeshRotation tells whether a module gives
    /// a mesh particle its mesh rotation, which turns its mesh in place of its sprite rotation. SoundFilePath is the file of the sound cue it plays
    /// as it starts and each time it completes a loop, as Fatal Inertia's RequiredModule keeps it, empty without one.
    /// </summary>
    public sealed class SceneryParticleEmitterTemplate
    {
        public enum EmitterKinds { Sprite, Mesh, Trail }

        public enum ScreenAlignments { Square, Rectangle, Velocity, TypeSpecific }

        public enum SubImageMethods { None, Linear, LinearBlend, Random, RandomBlend }

        public enum LockAxes { None, X, Y, Z, NegativeX, NegativeY, NegativeZ, RotateX, RotateY, RotateZ }

        public readonly string Name;
        public readonly EmitterKinds Kind;
        public readonly SceneryMaterial Material;
        public readonly SceneryMesh Mesh;
        public readonly bool OverrideMeshMaterial;
        public readonly int TrailTessellationFactor;
        public readonly float TrailTessellationStrength;
        public readonly float TrailTextureTile;
        public readonly int TrailMaxParticleCount;
        public readonly ScreenAlignments ScreenAlignment;
        public readonly LockAxes LockAxis;
        public readonly bool UseLocalSpace;
        public readonly string SoundFilePath;
        public readonly float Duration;
        public readonly float DurationLow;
        public readonly bool UseDurationRange;
        public readonly float Delay;
        public readonly int Loops;
        public readonly SceneryParticleDistribution SpawnRate;
        public readonly List<SceneryParticleBurst> ListBurst;
        public readonly int SubImagesHorizontal;
        public readonly int SubImagesVertical;
        public readonly SubImageMethods SubImageMethod;
        public readonly float RandomImageTime;
        public readonly int MaxDrawCount;
        public readonly int ModuleVectorCount;
        public readonly List<SceneryParticleModule> ListModule;
        public readonly bool HasMeshRotation;

        public SceneryParticleEmitterTemplate(string Name, EmitterKinds Kind, SceneryMaterial Material, SceneryMesh Mesh, bool OverrideMeshMaterial, int TrailTessellationFactor,
            float TrailTessellationStrength, float TrailTextureTile, int TrailMaxParticleCount, ScreenAlignments ScreenAlignment, LockAxes LockAxis, bool UseLocalSpace,
            string SoundFilePath, float Duration, float DurationLow, bool UseDurationRange, float Delay, int Loops, SceneryParticleDistribution SpawnRate, List<SceneryParticleBurst> ListBurst,
            int SubImagesHorizontal, int SubImagesVertical, SubImageMethods SubImageMethod, float RandomImageTime, int MaxDrawCount, int ModuleVectorCount,
            List<SceneryParticleModule> ListModule, bool HasMeshRotation)
        {
            this.Name = Name;
            this.Kind = Kind;
            this.Material = Material;
            this.Mesh = Mesh;
            this.OverrideMeshMaterial = OverrideMeshMaterial;
            this.TrailTessellationFactor = TrailTessellationFactor;
            this.TrailTessellationStrength = TrailTessellationStrength;
            this.TrailTextureTile = TrailTextureTile;
            this.TrailMaxParticleCount = TrailMaxParticleCount;
            this.ScreenAlignment = ScreenAlignment;
            this.LockAxis = LockAxis;
            this.UseLocalSpace = UseLocalSpace;
            this.SoundFilePath = SoundFilePath;
            this.Duration = Duration;
            this.DurationLow = DurationLow;
            this.UseDurationRange = UseDurationRange;
            this.Delay = Delay;
            this.Loops = Loops;
            this.SpawnRate = SpawnRate;
            this.ListBurst = ListBurst;
            this.SubImagesHorizontal = SubImagesHorizontal;
            this.SubImagesVertical = SubImagesVertical;
            this.SubImageMethod = SubImageMethod;
            this.RandomImageTime = RandomImageTime;
            this.MaxDrawCount = MaxDrawCount;
            this.ModuleVectorCount = ModuleVectorCount;
            this.ListModule = ListModule;
            this.HasMeshRotation = HasMeshRotation;
        }
    }
}
