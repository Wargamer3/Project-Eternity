using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The wind UE3 keeps for each SpeedTree resource (825EF998 builds it with three wind matrices and three leaf angles) and moves once per frame time
    /// (825F23B8, called from 8256F3A8). Before each move it copies the tree's properties into the wind, with one quirk of the game: the horizontal
    /// branch oscillator takes its high speed from BranchVertical_HighWindSpeed. The strength is always 0.5 and the direction always +X.
    /// </summary>
    public sealed class SpeedTreeResourceWind
    {
        public const int WindMatrixCount = 3;
        public const int LeafAngleCount = 3;

        private const float LongestFrameStep = 1f;
        private const float WindStrength = 0.5f;

        public readonly SpeedTreeWind Wind;
        public readonly SpeedTreeWindProperties Properties;
        public float LastFrameTime;
        public float TimeOffset;

        public SpeedTreeResourceWind(SpeedTreeWindProperties TreeProperties)
        {
            Properties = TreeProperties;
            Wind = new SpeedTreeWind();
            Wind.SetQuantities(WindMatrixCount, LeafAngleCount);
        }

        /// <summary>
        /// Moves the wind to the frame's time. The wind's own clock advances by the frame's step, at most one second, so a pause does not jump the trees.
        /// Nothing moves when the time has not changed.
        /// </summary>
        public void Update(float FrameTime)
        {
            if (LastFrameTime == FrameTime)
            {
                return;
            }

            float LastWindTime = TimeOffset + LastFrameTime;
            float WindTime = TimeOffset + FrameTime;
            float LatestWindTime = LastWindTime + LongestFrameStep;
            if (WindTime < LastWindTime)
            {
                WindTime = LastWindTime;
            }
            else if (WindTime >= LatestWindTime)
            {
                WindTime = LatestWindTime;
            }

            TimeOffset = WindTime - FrameTime;
            LastFrameTime = FrameTime;
            ApplyProperties();
            Wind.SetStrengthAndDirection(WindStrength, Vector3.UnitX);
            Wind.Advance(FrameTime + TimeOffset, true);
        }

        private void ApplyProperties()
        {
            Wind.MaxBendAngle = Properties.MaxBendAngle;
            Wind.Response = Properties.Response;
            Wind.ResponseLimiter = Properties.ResponseLimiter;
            Wind.GustMinimumStrength = Properties.GustingStrength;
            Wind.GustMaximumStrength = Properties.GustingStrength;
            Wind.GustFrequency = Properties.GustingFrequency;
            Wind.GustMinimumDuration = Properties.GustingDuration;
            Wind.GustMaximumDuration = Properties.GustingDuration;
            Wind.BranchExponent = Properties.BranchExponent;
            Wind.LeafExponent = Properties.LeafExponent;
            Wind.BranchHorizontal.SetRanges(Properties.BranchHorizontalLowWindAngle, Properties.BranchHorizontalHighWindAngle, Properties.BranchHorizontalLowWindSpeed, Properties.BranchVerticalHighWindSpeed);
            Wind.BranchVertical.SetRanges(Properties.BranchVerticalLowWindAngle, Properties.BranchVerticalHighWindAngle, Properties.BranchVerticalLowWindSpeed, Properties.BranchVerticalHighWindSpeed);
            Wind.LeafRocking.SetRanges(Properties.LeafRockingLowWindAngle, Properties.LeafRockingHighWindAngle, Properties.LeafRockingLowWindSpeed, Properties.LeafRockingHighWindSpeed);
            Wind.LeafRustling.SetRanges(Properties.LeafRustlingLowWindAngle, Properties.LeafRustlingHighWindAngle, Properties.LeafRustlingLowWindSpeed, Properties.LeafRustlingHighWindSpeed);
        }
    }
}
