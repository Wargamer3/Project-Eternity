using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A particle system component: one instance of each of its system's emitters, ticked in order, so that an emitter can spawn at another's particles.
    /// ComponentToWorld places the component in Unreal's Z-up space and units; a game moves a system it spawns with MoveTo, which also gives the
    /// component's velocity that VelocityInheritParent hands to new particles. The system runs its preroll, or its warm-up when longer, before it is
    /// first drawn: a system the scenery places runs PlacedPrerollTime, as it would through a race's start. It draws its random numbers from its own
    /// sequence, seeded by where it starts, so that it runs the same whatever else is placed.
    /// As Unreal's ParticleSystemComponent, it holds the particle parameters its distributions read, and an inactive system spawns nothing
    /// while its particles live out their lives; Activate starts its emitters again from the beginning. Its material parameters replace those of
    /// its emitters' materials, as a material instance a game gives the component's emitters.
    /// </summary>
    public sealed class SceneryParticleSystem
    {
        /// <summary>
        /// The longest step a tick takes; a longer frame runs slower.
        /// </summary>
        public const float MaxDeltaTime = 0.1f;
        public const float PlacedPrerollTime = 5f;
        private const float PrerollStep = 1f / 30f;

        public readonly SceneryParticleSystemTemplate Template;
        public readonly List<SceneryParticleEmitterInstance> ListEmitterInstance;
        private readonly Dictionary<string, Vector3> DicParameterByName;
        public readonly Dictionary<string, Vector4> DicMaterialParameterByName;
        public Matrix ComponentToWorld;
        public Matrix WorldToComponent;

        /// <summary>
        /// How fast the component moved over its last move, in Unreal's units a second.
        /// </summary>
        public Vector3 ComponentVelocity;
        public bool IsActive;

        public SceneryParticleSystem(SceneryParticleSystemTemplate Template, Matrix ComponentToWorld, float PrerollTime)
        {
            this.Template = Template;
            this.ComponentToWorld = ComponentToWorld;
            WorldToComponent = Matrix.Invert(ComponentToWorld);
            IsActive = true;
            DicParameterByName = new Dictionary<string, Vector3>();
            DicMaterialParameterByName = new Dictionary<string, Vector4>();
            Random RandomSource = new Random(GetPlacementSeed(ComponentToWorld.Translation));
            ListEmitterInstance = new List<SceneryParticleEmitterInstance>();
            foreach (SceneryParticleEmitterTemplate ActiveEmitter in Template.ListEmitter)
            {
                ListEmitterInstance.Add(new SceneryParticleEmitterInstance(ActiveEmitter, this, RandomSource));
            }

            float Preroll = Math.Max(Template.WarmupTime, PrerollTime);
            for (float T = 0f; T < Preroll; T += PrerollStep)
            {
                Tick(PrerollStep);
            }
        }

        private static int GetPlacementSeed(Vector3 Location)
        {
            int SeedX = Convert.ToInt32(MathF.Truncate(Location.X));
            int SeedY = Convert.ToInt32(MathF.Truncate(Location.Y));
            int SeedZ = Convert.ToInt32(MathF.Truncate(Location.Z));
            return unchecked(SeedX * 73856093 ^ SeedY * 19349663 ^ SeedZ * 83492791);
        }

        public void Tick(float DeltaTime)
        {
            foreach (SceneryParticleEmitterInstance ActiveEmitter in ListEmitterInstance)
            {
                ActiveEmitter.Tick(DeltaTime);
            }
        }

        /// <summary>
        /// Places the component, its velocity taken from how far it moved in the seconds since its last move.
        /// </summary>
        public void MoveTo(Matrix NewComponentToWorld, float DeltaTime)
        {
            ComponentVelocity = Vector3.Zero;
            if (DeltaTime > 0f)
            {
                ComponentVelocity = (NewComponentToWorld.Translation - ComponentToWorld.Translation) / DeltaTime;
            }

            ComponentToWorld = NewComponentToWorld;
            WorldToComponent = Matrix.Invert(NewComponentToWorld);
        }

        /// <summary>
        /// Starts every emitter again from the beginning of its first loop, its bursts and loops counted anew; the living particles stay.
        /// </summary>
        public void Activate()
        {
            IsActive = true;
            foreach (SceneryParticleEmitterInstance ActiveEmitter in ListEmitterInstance)
            {
                ActiveEmitter.Restart();
            }
        }

        public void Deactivate()
        {
            IsActive = false;
        }

        /// <summary>
        /// Removes every living particle at once, as KillParticlesForced does.
        /// </summary>
        public void KillParticles()
        {
            foreach (SceneryParticleEmitterInstance ActiveEmitter in ListEmitterInstance)
            {
                ActiveEmitter.ListParticle.Clear();
            }
        }

        public void SetMaterialParameter(string ParameterName, Vector4 Value)
        {
            DicMaterialParameterByName[ParameterName] = Value;
        }

        /// <summary>
        /// Sets a float parameter, which a float distribution reads as is and a vector distribution on each axis.
        /// </summary>
        public void SetParameter(string ParameterName, float Value)
        {
            DicParameterByName[ParameterName] = new Vector3(Value);
        }

        public void SetParameter(string ParameterName, Vector3 Value)
        {
            DicParameterByName[ParameterName] = Value;
        }

        public bool HasParameter(string ParameterName)
        {
            return DicParameterByName.ContainsKey(ParameterName);
        }

        public Vector3 GetParameter(string ParameterName)
        {
            return DicParameterByName[ParameterName];
        }

        /// <summary>
        /// Whether no emitter will spawn again and no particle lives: a system played once that a game can drop.
        /// </summary>
        public bool IsFinished()
        {
            foreach (SceneryParticleEmitterInstance ActiveEmitter in ListEmitterInstance)
            {
                if (ActiveEmitter.ListParticle.Count > 0 || (IsActive && !ActiveEmitter.HasFinishedSpawning()))
                {
                    return false;
                }
            }

            return true;
        }

        public SceneryParticleEmitterInstance FindEmitter(string EmitterName)
        {
            foreach (SceneryParticleEmitterInstance ActiveEmitter in ListEmitterInstance)
            {
                if (ActiveEmitter.Template.Name == EmitterName)
                {
                    return ActiveEmitter;
                }
            }

            return null;
        }
    }
}
