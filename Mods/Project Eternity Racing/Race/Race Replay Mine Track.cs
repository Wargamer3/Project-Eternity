using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What happened to a mine of the map during the race: each change of its state and each step of its blast.
    /// </summary>
    public class RaceReplayMineTrack
    {
        public readonly List<RaceReplayMineSample> ListSample;

        public RaceReplayMineTrack()
        {
            ListSample = new List<RaceReplayMineSample>();
        }

        public RaceReplayMineTrack(BinaryReader BR)
        {
            int SampleCount = BR.ReadInt32();
            ListSample = new List<RaceReplayMineSample>(SampleCount);
            for (int S = 0; S < SampleCount; ++S)
            {
                ListSample.Add(new RaceReplayMineSample(BR));
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(ListSample.Count);
            foreach (RaceReplayMineSample SavedSample in ListSample)
            {
                SavedSample.Write(BW);
            }
        }

        /// <summary>
        /// Keeps the mine's state when it is not the one last kept.
        /// </summary>
        public void Record(float Time, RaceTrackMine RecordedMine)
        {
            if (ListSample.Count > 0)
            {
                RaceReplayMineSample LastSample = ListSample[ListSample.Count - 1];
                if (LastSample.State == RecordedMine.State && LastSample.BlastRadius == RecordedMine.BlastRadius && LastSample.Opacity == RecordedMine.Opacity)
                {
                    return;
                }
            }
            else if (RecordedMine.State == RaceTrackMine.MineStates.Impact || RecordedMine.State == RaceTrackMine.MineStates.Proxy)
            {
                return;
            }

            ListSample.Add(new RaceReplayMineSample(Time, RecordedMine.State, RecordedMine.BlastRadius, RecordedMine.Opacity));
        }

        /// <summary>
        /// The last sample taken at or before the time, or null while the mine has not changed.
        /// </summary>
        public RaceReplayMineSample GetSampleAt(float Time)
        {
            int LowSampleIndex = -1;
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

            if (LowSampleIndex < 0)
            {
                return null;
            }

            return ListSample[LowSampleIndex];
        }
    }
}
