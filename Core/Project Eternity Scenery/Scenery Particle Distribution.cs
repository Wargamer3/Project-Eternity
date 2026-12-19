using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A float or vector distribution as Unreal Engine 3 bakes it into a RawDistribution's lookup table: two floats of range, then
    /// ElementCount entries of ChunkSize floats, entry I standing at time StartTime + I * (1 / TimeScale), the values in between interpolated.
    /// The entry of a uniform distribution holds its two bounds, the value picked between them at random, one random share per axis;
    /// an extreme one picks one bound or the other. A distribution no object sets is zero.
    /// A distribution that reads a particle parameter has no table: it maps the value the emitter's system holds for the parameter, or the
    /// parameter's constant when the system holds none, as Parameter says.
    /// </summary>
    public sealed class SceneryParticleDistribution
    {
        public enum Operations { Uninitialized, None, Random, Extreme }

        private const int RangeSize = 2;

        private readonly float[] ArrayTable;
        private readonly Operations Operation;
        private readonly int ValueCount;
        private readonly int ElementCount;
        private readonly int ChunkSize;
        private readonly float TimeScale;
        private readonly float StartTime;

        /// <summary>
        /// The particle parameter the distribution reads, or null when it reads its table.
        /// </summary>
        private readonly SceneryParticleParameterMapping Parameter;

        public SceneryParticleDistribution(float[] ArrayTable, Operations Operation, int ValueCount, int ElementCount, int ChunkSize, float TimeScale, float StartTime,
            SceneryParticleParameterMapping Parameter)
        {
            this.Parameter = Parameter;
            this.ArrayTable = ArrayTable;
            this.Operation = Operation;
            this.ValueCount = ValueCount;
            this.ElementCount = ElementCount;
            this.ChunkSize = ChunkSize;
            this.TimeScale = TimeScale;
            this.StartTime = StartTime;
        }

        public float GetFloat(float Time, SceneryParticleEmitterInstance Owner)
        {
            if (Parameter != null)
            {
                return Parameter.GetFloat(Owner.ParentSystem);
            }

            if (ElementCount <= 0)
            {
                return 0f;
            }

            int FirstEntry;
            int SecondEntry;
            float EntryShare;
            GetEntries(Time, out FirstEntry, out SecondEntry, out EntryShare);
            if (Operation == Operations.Random || Operation == Operations.Extreme)
            {
                float RandomShare = GetRandomShare(Owner.RandomSource);
                float FirstValue = MathHelper.Lerp(ArrayTable[FirstEntry], ArrayTable[FirstEntry + 1], RandomShare);
                float SecondValue = MathHelper.Lerp(ArrayTable[SecondEntry], ArrayTable[SecondEntry + 1], RandomShare);
                return MathHelper.Lerp(FirstValue, SecondValue, EntryShare);
            }

            return MathHelper.Lerp(ArrayTable[FirstEntry], ArrayTable[SecondEntry], EntryShare);
        }

        public Vector3 GetVector(float Time, SceneryParticleEmitterInstance Owner)
        {
            if (Parameter != null)
            {
                return Parameter.GetVector(Owner.ParentSystem);
            }

            if (ElementCount <= 0)
            {
                return Vector3.Zero;
            }

            int FirstEntry;
            int SecondEntry;
            float EntryShare;
            GetEntries(Time, out FirstEntry, out SecondEntry, out EntryShare);
            if (Operation == Operations.Random || Operation == Operations.Extreme)
            {
                Vector3 RandomShare = new Vector3(GetRandomShare(Owner.RandomSource), GetRandomShare(Owner.RandomSource), GetRandomShare(Owner.RandomSource));
                Vector3 FirstValue = LerpAxes(ReadVector(FirstEntry), ReadVector(FirstEntry + ValueCount), RandomShare);
                Vector3 SecondValue = LerpAxes(ReadVector(SecondEntry), ReadVector(SecondEntry + ValueCount), RandomShare);
                return Vector3.Lerp(FirstValue, SecondValue, EntryShare);
            }

            return Vector3.Lerp(ReadVector(FirstEntry), ReadVector(SecondEntry), EntryShare);
        }

        /// <summary>
        /// The two entries around the time, as offsets in the table, and how far the time lies from the first to the second.
        /// </summary>
        private void GetEntries(float Time, out int FirstEntry, out int SecondEntry, out float EntryShare)
        {
            float EntryPosition = Math.Max((Time - StartTime) * TimeScale, 0f);
            float FirstPosition = MathF.Floor(EntryPosition);
            int FirstIndex = Convert.ToInt32(FirstPosition);
            int SecondIndex = Math.Min(FirstIndex + 1, ElementCount - 1);
            EntryShare = EntryPosition - FirstPosition;
            FirstIndex = Math.Min(FirstIndex, ElementCount - 1);
            FirstEntry = RangeSize + FirstIndex * ChunkSize;
            SecondEntry = RangeSize + SecondIndex * ChunkSize;
        }

        private float GetRandomShare(Random RandomSource)
        {
            float RandomShare = RandomSource.NextSingle();
            if (Operation == Operations.Extreme)
            {
                if (RandomShare > 0.5f)
                {
                    return 1f;
                }

                return 0f;
            }

            return RandomShare;
        }

        private Vector3 ReadVector(int Offset)
        {
            return new Vector3(ArrayTable[Offset], ArrayTable[Offset + 1], ArrayTable[Offset + 2]);
        }

        private static Vector3 LerpAxes(Vector3 FirstValue, Vector3 SecondValue, Vector3 Share)
        {
            return FirstValue + (SecondValue - FirstValue) * Share;
        }
    }
}
