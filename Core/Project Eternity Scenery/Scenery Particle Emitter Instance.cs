using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Runs one emitter as Unreal Engine 3's FParticleEmitterInstance ticks it: its loop time, less its delay, chooses the spawn rate and the bursts;
    /// each tick kills the particles past their life, ages the rest, runs the modules' updates, spawns the new particles spread over the tick,
    /// then moves every particle by its velocity and turns it by its rotation rates. An emitter spawns only while its system is active.
    /// A trail keeps its newest TrailMaxParticleCount particles, when it has a limit.
    /// An emitter with a sound counts its starts as Fatal Inertia's emitter plays its sound (82579470): at its first tick while its system is active,
    /// and each time it completes a loop.
    /// </summary>
    public sealed class SceneryParticleEmitterInstance
    {
        /// <summary>
        /// The particles one emitter keeps at most, in place of Unreal's growing arrays.
        /// </summary>
        public const int MaxParticleCount = 2000;
        private const float MinBurstDeltaTime = 0.00001f;
        private const float MinDuration = 0.0001f;

        public readonly SceneryParticleEmitterTemplate Template;
        public readonly SceneryParticleSystem ParentSystem;
        public readonly List<SceneryParticle> ListParticle;
        public readonly Random RandomSource;

        public float EmitterTime;
        public int NextSourceParticleIndex;
        public int SoundStartCount { get; private set; }

        private readonly float Duration;
        private readonly bool[] ArrayBurstFired;
        private float SecondsSinceCreation;
        private int LoopCount;
        private float SpawnFraction;
        private bool IsFirstSpawn;

        public SceneryParticleEmitterInstance(SceneryParticleEmitterTemplate Template, SceneryParticleSystem ParentSystem, Random RandomSource)
        {
            this.Template = Template;
            this.ParentSystem = ParentSystem;
            this.RandomSource = RandomSource;
            ListParticle = new List<SceneryParticle>();
            ArrayBurstFired = new bool[Template.ListBurst.Count];
            Duration = Template.Duration;
            if (Template.UseDurationRange)
            {
                Duration = Template.DurationLow + (Template.Duration - Template.DurationLow) * RandomSource.NextSingle();
            }

            IsFirstSpawn = true;
        }

        /// <summary>
        /// Where particles are born: the component's location in the world, or the origin of the component's space.
        /// </summary>
        public Vector3 SpawnOrigin
        {
            get
            {
                if (Template.UseLocalSpace)
                {
                    return Vector3.Zero;
                }

                return ParentSystem.ComponentToWorld.Translation;
            }
        }

        /// <summary>
        /// Starts the emitter's first loop again, its bursts unfired.
        /// </summary>
        public void Restart()
        {
            SecondsSinceCreation = 0f;
            LoopCount = 0;
            SpawnFraction = 0f;
            IsFirstSpawn = true;
            Array.Clear(ArrayBurstFired, 0, ArrayBurstFired.Length);
        }

        /// <summary>
        /// Whether the emitter has played all of its loops; one that loops forever never has, and one without a duration has after its first spawn.
        /// </summary>
        public bool HasFinishedSpawning()
        {
            if (Template.Loops == 0)
            {
                return false;
            }

            if (Duration + Template.Delay <= MinDuration)
            {
                return !IsFirstSpawn;
            }

            return LoopCount >= Template.Loops;
        }

        public void Tick(float DeltaTime)
        {
            bool IsFirstTick = SecondsSinceCreation <= 0f;
            bool HasCompletedLoop = false;
            SecondsSinceCreation += DeltaTime;
            float LoopDuration = Duration + Template.Delay;
            EmitterTime = SecondsSinceCreation;
            if (LoopDuration > MinDuration)
            {
                EmitterTime = SecondsSinceCreation % LoopDuration;
                if (SecondsSinceCreation - LoopDuration * LoopCount >= LoopDuration)
                {
                    LoopCount++;
                    HasCompletedLoop = true;
                    Array.Clear(ArrayBurstFired, 0, ArrayBurstFired.Length);
                }
            }

            if (Template.SoundFilePath.Length > 0 && (HasCompletedLoop || (IsFirstTick && ParentSystem.IsActive)))
            {
                ++SoundStartCount;
            }

            EmitterTime -= Template.Delay;
            KillParticles();
            ResetParticles(DeltaTime);
            foreach (SceneryParticleModule ActiveModule in Template.ListModule)
            {
                foreach (SceneryParticle ActiveParticle in ListParticle)
                {
                    ActiveModule.Update(this, ActiveParticle, DeltaTime);
                }
            }

            foreach (SceneryParticle ActiveParticle in ListParticle)
            {
                PickRandomImage(ActiveParticle);
            }

            bool IsSpawning = ParentSystem.IsActive && (Template.Loops == 0 || LoopCount < Template.Loops || IsFirstSpawn);
            if (IsSpawning && EmitterTime >= 0f)
            {
                IsFirstSpawn = false;
                float SpawnRate = Template.SpawnRate.GetFloat(EmitterTime, this) + GetBurstRate(ref DeltaTime);
                if (SpawnRate > 0f)
                {
                    SpawnFraction = Spawn(SpawnFraction, SpawnRate, DeltaTime);
                }
            }

            foreach (SceneryParticle ActiveParticle in ListParticle)
            {
                ActiveParticle.Location += DeltaTime * ActiveParticle.Velocity;
                ActiveParticle.Rotation += DeltaTime * ActiveParticle.RotationRate;
                ActiveParticle.MeshRotation += DeltaTime * ActiveParticle.MeshRotationRate;
            }

            if (Template.Kind == SceneryParticleEmitterTemplate.EmitterKinds.Trail && Template.TrailMaxParticleCount > 0 && ListParticle.Count > Template.TrailMaxParticleCount)
            {
                ListParticle.RemoveRange(0, ListParticle.Count - Template.TrailMaxParticleCount);
            }
        }

        public Vector3 TransformNormal(Vector3 Direction)
        {
            return Vector3.TransformNormal(Direction, ParentSystem.ComponentToWorld);
        }

        public Vector3 InverseTransformNormal(Vector3 Direction)
        {
            return Vector3.TransformNormal(Direction, ParentSystem.WorldToComponent);
        }

        private void KillParticles()
        {
            int LivingParticleCount = 0;
            for (int P = 0; P < ListParticle.Count; P++)
            {
                if (ListParticle[P].RelativeTime <= 1f)
                {
                    ListParticle[LivingParticleCount] = ListParticle[P];
                    LivingParticleCount++;
                }
            }

            ListParticle.RemoveRange(LivingParticleCount, ListParticle.Count - LivingParticleCount);
        }

        private void ResetParticles(float DeltaTime)
        {
            foreach (SceneryParticle ActiveParticle in ListParticle)
            {
                ActiveParticle.OldLocation = ActiveParticle.Location;
                ActiveParticle.Velocity = ActiveParticle.BaseVelocity;
                ActiveParticle.Size = ActiveParticle.BaseSize;
                ActiveParticle.RotationRate = ActiveParticle.BaseRotationRate;
                ActiveParticle.RelativeTime += ActiveParticle.OneOverMaxLifetime * DeltaTime;
            }
        }

        /// <summary>
        /// A random SubUV emitter picks a new image for a particle each RandomImageTime of its life, or every tick when it is 0.
        /// </summary>
        private void PickRandomImage(SceneryParticle ActiveParticle)
        {
            SceneryParticleEmitterTemplate.SubImageMethods SubImageMethod = Template.SubImageMethod;
            if (SubImageMethod != SceneryParticleEmitterTemplate.SubImageMethods.Random && SubImageMethod != SceneryParticleEmitterTemplate.SubImageMethods.RandomBlend)
            {
                return;
            }

            if (Template.RandomImageTime == 0f || ActiveParticle.RelativeTime - ActiveParticle.LastImageTime > Template.RandomImageTime || ActiveParticle.LastImageTime == 0f)
            {
                ActiveParticle.SubImageIndex = RandomSource.Next(Math.Max(Template.SubImagesHorizontal * Template.SubImagesVertical, 1));
                ActiveParticle.LastImageTime = ActiveParticle.RelativeTime;
            }
        }

        /// <summary>
        /// The bursts whose time has come in this loop, as a rate that spawns them over the tick.
        /// </summary>
        private float GetBurstRate(ref float DeltaTime)
        {
            float BurstRate = 0f;
            for (int B = 0; B < Template.ListBurst.Count; B++)
            {
                SceneryParticleBurst ActiveBurst = Template.ListBurst[B];
                if (ArrayBurstFired[B] || EmitterTime < ActiveBurst.Time * Duration)
                {
                    continue;
                }

                DeltaTime = Math.Max(DeltaTime, MinBurstDeltaTime);
                int Count = ActiveBurst.Count;
                if (ActiveBurst.CountLow != 0)
                {
                    Count = ActiveBurst.CountLow + Convert.ToInt32(Math.Floor(RandomSource.NextDouble() * (ActiveBurst.Count - ActiveBurst.CountLow)));
                }

                BurstRate += Count / DeltaTime;
                ArrayBurstFired[B] = true;
            }

            return BurstRate;
        }

        /// <summary>
        /// Spawns the particles the rate gives over the tick, each SpawnTime seconds before its end, and returns the fraction of a particle left over.
        /// </summary>
        private float Spawn(float OldLeftover, float Rate, float DeltaTime)
        {
            float NewLeftover = OldLeftover + DeltaTime * Rate;
            int Number = Convert.ToInt32(MathF.Floor(NewLeftover));
            float Increment = 1f / Rate;
            float StartTime = DeltaTime + OldLeftover * Increment - Increment;
            NewLeftover -= Number;
            Number = Math.Min(Number, MaxParticleCount - ListParticle.Count);
            for (int S = 0; S < Number; S++)
            {
                float SpawnTime = StartTime - S * Increment;
                SceneryParticle SpawnedParticle = new SceneryParticle(Template.ModuleVectorCount);
                SpawnedParticle.Location = SpawnOrigin;
                foreach (SceneryParticleModule ActiveModule in Template.ListModule)
                {
                    ActiveModule.Spawn(this, SpawnedParticle, SpawnTime);
                }

                PickRandomImage(SpawnedParticle);
                SpawnedParticle.OldLocation = SpawnedParticle.Location;
                SpawnedParticle.Location += SpawnTime * SpawnedParticle.Velocity;
                ListParticle.Add(SpawnedParticle);
            }

            return NewLeftover;
        }
    }
}
