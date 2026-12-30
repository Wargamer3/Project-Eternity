using System.Numerics;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// One of the joints that another one stays between, or turns with.
    /// </summary>
    public sealed class StageJointSource
    {
        public readonly int JointIndex;
        // A place that goes with the joint, or a turn after its own.
        public readonly Vector4 Offset;
        public readonly float Share;

        public StageJointSource(JsonNode Settings, StageJointTree Tree)
        {
            JointIndex = Tree.GetIndex(StageClothesSettings.GetText(Settings, "Joint"));
            Quaternion Numbers = StageClothesSettings.GetTurn(Settings, "Offset");
            Offset = new Vector4(Numbers.X, Numbers.Y, Numbers.Z, Numbers.W);
            Share = StageClothesSettings.GetNumber(Settings, "Share");
        }

        public Vector3 GetPlace(StageJointPose Pose)
        {
            return Pose.GetSpot(JointIndex, new Vector3(Offset.X, Offset.Y, Offset.Z) * Pose.ArraySize[JointIndex]);
        }

        public Quaternion GetTurn(StageJointPose Pose)
        {
            return Pose.GetModelTurn(JointIndex) * new Quaternion(Offset.X, Offset.Y, Offset.Z, Offset.W);
        }
    }
}
