using System;
using System.Numerics;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The cloud a smoke bomb leaves, in simulation units, from the original game's smoke screen and the smoke emitter of its particle system.
    /// The emitter runs for its duration and bursts its particles at fractions of it. Each particle starts within the spawn distance of the
    /// emitter on each axis with its own size, velocity and lifetime.
    /// The cloud's center is the center of the box around the particles past 0.4 of their life, each counted with 2/7 of its size around it.
    /// Its radius is the larger half of the box's extent across the world's Y axis and along its height. The extent along the X axis is left out, as in the original.
    /// A ship within the radius is in the smoke while the smoke life time lasts, two thirds of the emitter's duration.
    /// A cannon ball exploding within the radius blows the particles away from it for a second.
    /// The cloud is gone once its emitter has run its duration and its last particle has died.
    /// </summary>
    public class SmokeScreen
    {
        private const float EmitterDuration = 20f;
        /// <summary>
        /// The original game sets the smoke life time to the first emitter's duration times this.
        /// </summary>
        private const float SmokeLifeTimeMultiplier = 0.666f;
        private const float ParticleLifetimeMin = 8f;
        private const float ParticleLifetimeMax = 10f;
        /// <summary>
        /// The largest start offset from the emitter along each axis.
        /// </summary>
        private const float SpawnDistance = 650f;
        /// <summary>
        /// Only the particles past this relative time make the cloud's box.
        /// </summary>
        private const float CountedRelativeTime = 0.4f;
        /// <summary>
        /// The share of a particle's size it adds around it in the cloud's box.
        /// </summary>
        private const float ParticleExtentMultiplier = 0.2857143f;
        /// <summary>
        /// A blasted particle moves away from the blast at this over its squared distance per second.
        /// </summary>
        private const float BlastPushStrength = 1e11f;
        private const float BlastPushTime = 1f;
        private const float MinimumBlastDistanceSquared = 1e-8f;
        /// <summary>
        /// A cloud with no larger squared radius holds no ship.
        /// </summary>
        private const float MinimumRadiusSquared = 0.01f;

        /// <summary>
        /// The bursts' particle counts, and their times as fractions of the emitter's duration.
        /// </summary>
        private static readonly int[] ArrayBurstCount = new int[] { 5, 15 };
        private static readonly float[] ArrayBurstTime = new float[] { 0f, 0.13f };
        private static readonly Vector3 StartSizeMin = new Vector3(175f, 230f, 175f);
        private static readonly Vector3 StartSizeMax = new Vector3(225f, 280f, 225f);
        private static readonly Vector3 StartVelocityMin = new Vector3(0f, -800f, 120f);
        private static readonly Vector3 StartVelocityMax = new Vector3(2000f, 800f, 135f);
        private static readonly ParticleLookupCurve SizeMultiplierCurve = CreateSizeMultiplierCurve();
        private static readonly ParticleLookupCurve VelocityMultiplierCurve = CreateVelocityMultiplierCurve();

        private readonly Random SmokeRandom;
        public readonly Vector3 EmitterLocation;
        public readonly List<SmokeParticle> ListParticle;
        /// <summary>
        /// The center of the cloud, the emitter's location until particles make its box.
        /// </summary>
        public Vector3 Location { get; private set; }
        /// <summary>
        /// Counts down from the smoke life time. Ships are only in the smoke while it is above 0.
        /// </summary>
        public float LifeTime { get; private set; }
        public float Radius { get; private set; }
        public float RadiusSquared { get; private set; }
        /// <summary>
        /// Counts down from the blast push time when a cannon ball explodes in the cloud, below 0 when no blast pushes it.
        /// </summary>
        private float BlastPushTimer = -1f;
        private Vector3 BlastPushLocation;
        private float EmitterTimer = 0f;
        /// <summary>
        /// The next burst to come.
        /// </summary>
        private int NextBurstIndex = 0;

        public bool IsFinished
        {
            get
            {
                return EmitterTimer >= EmitterDuration && ListParticle.Count == 0;
            }
        }

        public SmokeScreen(Vector3 EmitterLocation, Random SmokeRandom)
        {
            this.EmitterLocation = EmitterLocation;
            this.SmokeRandom = SmokeRandom;

            ListParticle = new List<SmokeParticle>();
            Location = EmitterLocation;
            LifeTime = EmitterDuration * SmokeLifeTimeMultiplier;
        }

        private static ParticleLookupCurve CreateSizeMultiplierCurve()
        {
            Vector3[] ArraySizeMultiplierSample = new Vector3[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(25.093967f, 32.691956f, 25.196981f),
                new Vector3(29.463045f, 38.25288f, 29.51078f),
                new Vector3(32.58f, 39.842365f, 32.56128f),
                new Vector3(33.769135f, 39.77628f, 33.718178f),
            };

            return new ParticleLookupCurve(ArraySizeMultiplierSample, 16.700418f, 0.009084978f);
        }

        private static ParticleLookupCurve CreateVelocityMultiplierCurve()
        {
            Vector3[] ArrayVelocityMultiplierSample = new Vector3[]
            {
                new Vector3(0f, 1f, 20.615387f),
                new Vector3(0.566352f, 1.0228565f, 14.506113f),
                new Vector3(1.5376344f, 1.0618826f, 3.9597144f),
                new Vector3(1.8598764f, 1.0737906f, 0.043607716f),
                new Vector3(1.5416288f, 1.0519341f, -0.13972175f),
                new Vector3(1.0850012f, 1.021387f, -0.0765496f),
                new Vector3(0.8522829f, 1.0059218f, -0.003016442f),
            };

            return new ParticleLookupCurve(ArrayVelocityMultiplierSample, 19.610043f, -0.0007377923f);
        }

        public void Update(float DeltaTime)
        {
            UpdateEmitter(DeltaTime);

            LifeTime -= DeltaTime;
            UpdateCloudBox(DeltaTime);
            if (BlastPushTimer >= 0f)
            {
                BlastPushTimer -= DeltaTime;
            }
        }

        public bool IsInSmoke(Vector3 ShipPosition)
        {
            return Vector3.DistanceSquared(ShipPosition, Location) < RadiusSquared && RadiusSquared > MinimumRadiusSquared && LifeTime > 0f;
        }

        /// <summary>
        /// A blast within the cloud's radius pushes its particles for the blast push time.
        /// </summary>
        public void PushFromBlast(Vector3 BlastLocation)
        {
            if (Vector3.DistanceSquared(BlastLocation, Location) <= RadiusSquared)
            {
                BlastPushTimer = BlastPushTime;
                BlastPushLocation = BlastLocation;
            }
        }

        private void UpdateEmitter(float DeltaTime)
        {
            EmitterTimer += DeltaTime;
            for (int P = ListParticle.Count - 1; P >= 0; --P)
            {
                SmokeParticle ActiveParticle = ListParticle[P];
                ActiveParticle.Update(DeltaTime, SizeMultiplierCurve, VelocityMultiplierCurve);
                if (ActiveParticle.IsDead)
                {
                    ListParticle.RemoveAt(P);
                }
            }

            while (NextBurstIndex < ArrayBurstTime.Length && EmitterTimer >= ArrayBurstTime[NextBurstIndex] * EmitterDuration)
            {
                for (int P = 0; P < ArrayBurstCount[NextBurstIndex]; ++P)
                {
                    ListParticle.Add(SpawnParticle());
                }

                ++NextBurstIndex;
            }
        }

        private SmokeParticle SpawnParticle()
        {
            Vector3 SpawnOffset = new Vector3(GetRandomSigned(), GetRandomSigned(), GetRandomSigned()) * SpawnDistance;
            Vector3 StartVelocity = GetRandomVector(StartVelocityMin, StartVelocityMax);
            Vector3 StartSize = GetRandomVector(StartSizeMin, StartSizeMax);
            float Lifetime = ParticleLifetimeMin + (float)SmokeRandom.NextDouble() * (ParticleLifetimeMax - ParticleLifetimeMin);

            return new SmokeParticle(EmitterLocation + SpawnOffset, StartVelocity, StartSize, Lifetime);
        }

        private float GetRandomSigned()
        {
            return (float)SmokeRandom.NextDouble() * 2f - 1f;
        }

        /// <summary>
        /// Each axis is drawn on its own between the bounds.
        /// </summary>
        private Vector3 GetRandomVector(Vector3 Min, Vector3 Max)
        {
            Vector3 Fraction = new Vector3((float)SmokeRandom.NextDouble(), (float)SmokeRandom.NextDouble(), (float)SmokeRandom.NextDouble());

            return Min + (Max - Min) * Fraction;
        }

        /// <summary>
        /// Builds the box from the particles as they are, then lets a blast push them. A cloud with no particle in its box keeps its last center and radius.
        /// </summary>
        private void UpdateCloudBox(float DeltaTime)
        {
            bool HasBox = false;
            Vector3 BoxMin = Vector3.Zero;
            Vector3 BoxMax = Vector3.Zero;

            foreach (SmokeParticle ActiveParticle in ListParticle)
            {
                if (ActiveParticle.RelativeTime > CountedRelativeTime)
                {
                    Vector3 ParticleExtent = ActiveParticle.Size * ParticleExtentMultiplier;
                    if (HasBox)
                    {
                        BoxMin = Vector3.Min(BoxMin, ActiveParticle.Position - ParticleExtent);
                        BoxMax = Vector3.Max(BoxMax, ActiveParticle.Position + ParticleExtent);
                    }
                    else
                    {
                        BoxMin = ActiveParticle.Position - ParticleExtent;
                        BoxMax = ActiveParticle.Position + ParticleExtent;
                        HasBox = true;
                    }
                }

                if (BlastPushTimer >= 0f)
                {
                    PushParticleFromBlast(ActiveParticle, DeltaTime);
                }
            }

            float HalfWidth = (BoxMax.Y - BoxMin.Y) * 0.5f;
            float HalfHeight = (BoxMax.Z - BoxMin.Z) * 0.5f;
            float BoxRadius = MathF.Max(HalfWidth, HalfHeight);
            if (BoxRadius > 0f)
            {
                Radius = BoxRadius;
                RadiusSquared = BoxRadius * BoxRadius;
                Location = (BoxMin + BoxMax) * 0.5f;
            }
        }

        private void PushParticleFromBlast(SmokeParticle BlastedParticle, float DeltaTime)
        {
            Vector3 BlastOffset = BlastedParticle.Position - BlastPushLocation;
            float BlastDistanceSquared = BlastOffset.LengthSquared();
            if (BlastDistanceSquared > MinimumBlastDistanceSquared)
            {
                BlastedParticle.Position += Vector3.Normalize(BlastOffset) * (BlastPushStrength / BlastDistanceSquared * DeltaTime);
            }
        }
    }
}
