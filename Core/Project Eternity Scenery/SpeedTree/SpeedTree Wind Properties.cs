namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The wind settings of a USpeedTree export (floats at +0x5C to +0xB8 of the object), with the values of Default__SpeedTree in Engine.xxx.
    /// A tree's tagged properties override the ones it sets.
    /// </summary>
    public sealed class SpeedTreeWindProperties
    {
        public float MaxBendAngle;
        public float BranchExponent;
        public float LeafExponent;
        public float Response;
        public float ResponseLimiter;
        public float GustingStrength;
        public float GustingFrequency;
        public float GustingDuration;
        public float BranchHorizontalLowWindAngle;
        public float BranchHorizontalLowWindSpeed;
        public float BranchHorizontalHighWindAngle;
        public float BranchHorizontalHighWindSpeed;
        public float BranchVerticalLowWindAngle;
        public float BranchVerticalLowWindSpeed;
        public float BranchVerticalHighWindAngle;
        public float BranchVerticalHighWindSpeed;
        public float LeafRockingLowWindAngle;
        public float LeafRockingLowWindSpeed;
        public float LeafRockingHighWindAngle;
        public float LeafRockingHighWindSpeed;
        public float LeafRustlingLowWindAngle;
        public float LeafRustlingLowWindSpeed;
        public float LeafRustlingHighWindAngle;
        public float LeafRustlingHighWindSpeed;

        public SpeedTreeWindProperties()
        {
            MaxBendAngle = 60f;
            BranchExponent = 3f;
            LeafExponent = 1f;
            Response = 0.7f;
            ResponseLimiter = 0.2f;
            GustingStrength = 0.3f;
            GustingFrequency = 0.4f;
            GustingDuration = 5f;
            BranchHorizontalLowWindAngle = 5f;
            BranchHorizontalLowWindSpeed = 0.5f;
            BranchHorizontalHighWindAngle = 2f;
            BranchHorizontalHighWindSpeed = 7f;
            BranchVerticalLowWindAngle = 3f;
            BranchVerticalLowWindSpeed = 0.8f;
            BranchVerticalHighWindAngle = 5f;
            BranchVerticalHighWindSpeed = 8f;
            LeafRockingLowWindAngle = 7f;
            LeafRockingLowWindSpeed = 0.3f;
            LeafRockingHighWindAngle = 5f;
            LeafRockingHighWindSpeed = 0.75f;
            LeafRustlingLowWindAngle = 7f;
            LeafRustlingLowWindSpeed = 0.1f;
            LeafRustlingHighWindAngle = 5f;
            LeafRustlingHighWindSpeed = 15f;
        }
    }
}
