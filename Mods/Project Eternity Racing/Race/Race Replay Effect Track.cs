using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One particle system or mesh the race started through its effects, from the time it started to the time it was dropped: where it was and the
    /// parameters it was given. The replay starts it again at its start, moves it along its samples and drops it at its end.
    /// </summary>
    public class RaceReplayEffectTrack
    {
        /// <summary>
        /// Two samples further apart than this, in simulation units, are a jump: the effect stays on the first until the second.
        /// </summary>
        private const float JumpDistance = 60f * ShipSimulationSpace.UnitsPerWorldUnit;

        /// <summary>
        /// Whether the effect is a mesh the race placed, a particle system otherwise.
        /// </summary>
        public readonly bool IsMesh;
        /// <summary>
        /// Whether a mesh is one of the map scenery's own, one of the effects file's otherwise.
        /// </summary>
        public readonly bool IsMapMesh;
        public readonly string Name;
        public readonly float StartTime;
        public float EndTime;
        public readonly List<RaceReplayEffectSample> ListSample;
        public readonly List<RaceReplayEffectParameter> ListParameter;

        public RaceReplayEffectTrack(bool IsMesh, bool IsMapMesh, string Name, float StartTime)
        {
            this.IsMesh = IsMesh;
            this.IsMapMesh = IsMapMesh;
            this.Name = Name;
            this.StartTime = StartTime;
            EndTime = float.MaxValue;
            ListSample = new List<RaceReplayEffectSample>();
            ListParameter = new List<RaceReplayEffectParameter>();
        }

        public RaceReplayEffectTrack(BinaryReader BR)
        {
            IsMesh = BR.ReadBoolean();
            IsMapMesh = BR.ReadBoolean();
            Name = BR.ReadString();
            StartTime = BR.ReadSingle();
            EndTime = BR.ReadSingle();

            int SampleCount = BR.ReadInt32();
            ListSample = new List<RaceReplayEffectSample>(SampleCount);
            for (int S = 0; S < SampleCount; ++S)
            {
                ListSample.Add(new RaceReplayEffectSample(BR));
            }

            int ParameterCount = BR.ReadInt32();
            ListParameter = new List<RaceReplayEffectParameter>(ParameterCount);
            for (int P = 0; P < ParameterCount; ++P)
            {
                ListParameter.Add(new RaceReplayEffectParameter(BR));
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(IsMesh);
            BW.Write(IsMapMesh);
            BW.Write(Name);
            BW.Write(StartTime);
            BW.Write(EndTime);

            BW.Write(ListSample.Count);
            foreach (RaceReplayEffectSample SavedSample in ListSample)
            {
                SavedSample.Write(BW);
            }

            BW.Write(ListParameter.Count);
            foreach (RaceReplayEffectParameter SavedParameter in ListParameter)
            {
                SavedParameter.Write(BW);
            }
        }

        public bool IsAliveAt(float Time)
        {
            return Time >= StartTime && Time < EndTime;
        }

        /// <summary>
        /// Where the effect was at the time, between the samples around it, held on the first of two samples a jump apart.
        /// </summary>
        public Matrix GetPlacementAt(float Time)
        {
            int LowSampleIndex = GetLastPassedSampleIndex(Time);
            RaceReplayEffectSample LastPassedSample = ListSample[LowSampleIndex];
            if (LowSampleIndex + 1 >= ListSample.Count || Time <= LastPassedSample.Time)
            {
                return LastPassedSample.Placement;
            }

            RaceReplayEffectSample NextSample = ListSample[LowSampleIndex + 1];
            if (Vector3.Distance(LastPassedSample.Placement.Translation, NextSample.Placement.Translation) > JumpDistance)
            {
                return LastPassedSample.Placement;
            }

            float SampleShare = (Time - LastPassedSample.Time) / (NextSample.Time - LastPassedSample.Time);

            return Matrix.Lerp(LastPassedSample.Placement, NextSample.Placement, SampleShare);
        }

        /// <summary>
        /// Whether the system was emitting in the last sample taken at or before the time.
        /// </summary>
        public bool GetIsActiveAt(float Time)
        {
            return ListSample[GetLastPassedSampleIndex(Time)].IsActive;
        }

        /// <summary>
        /// The index of the last sample taken at or before the time, the first sample before them all.
        /// </summary>
        private int GetLastPassedSampleIndex(float Time)
        {
            int LowSampleIndex = 0;
            int HighSampleIndex = ListSample.Count - 1;
            while (HighSampleIndex > LowSampleIndex)
            {
                int MiddleSampleIndex = (LowSampleIndex + HighSampleIndex + 1) / 2;
                if (ListSample[MiddleSampleIndex].Time <= Time)
                {
                    LowSampleIndex = MiddleSampleIndex;
                }
                else
                {
                    HighSampleIndex = MiddleSampleIndex - 1;
                }
            }

            return LowSampleIndex;
        }
    }
}
