using System.Collections.Generic;

namespace ProjectEternity.Core.Graphics.Importing
{
    // The motion of a Mixamo file, before a body takes it: the same for all of them.
    public sealed class MixamoMotion
    {
        // A skeleton that shares fewer bones with the file is not one the motion is for.
        public const int FewestBones = 8;

        public readonly double TicksPerSecond;
        public readonly int LastFrame;
        public readonly List<MixamoBoneMotion> ListBone;

        public MixamoMotion(double TicksPerSecond, int LastFrame)
        {
            this.TicksPerSecond = TicksPerSecond;
            this.LastFrame = LastFrame;
            ListBone = new List<MixamoBoneMotion>();
        }

        public float GetSeconds(int Frame)
        {
            return (float)(Frame / TicksPerSecond);
        }
    }
}
