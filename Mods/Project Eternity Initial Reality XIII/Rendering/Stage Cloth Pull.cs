using System.Numerics;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A spring between a point of a cloth and a place that goes with a joint.
    /// </summary>
    public sealed class StageClothPull
    {
        public readonly int PointIndex;
        public readonly float Length;
        public readonly float Strength;
        private readonly int JointIndex;
        private readonly Vector3 Offset;
        // Where its joint had it on the step before.
        public Vector3 Place { get; private set; }

        public StageClothPull(JsonNode Settings, StageJointTree Tree)
        {
            PointIndex = StageClothesSettings.GetWhole(Settings, "Point");
            JointIndex = Tree.GetClothesIndex(StageClothesSettings.GetText(Settings, "Joint"));
            Offset = StageClothesSettings.GetPlace(Settings, "Place");
            Length = StageClothesSettings.GetNumber(Settings, "Length");
            Strength = StageClothesSettings.GetNumber(Settings, "Strength");
        }

        public void Follow(StageJointPose Pose)
        {
            Place = Pose.GetSpot(JointIndex, Offset);
        }
    }
}
