using System.Numerics;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A steady push on a point of a cloth, along a way of the model or of a joint.
    /// </summary>
    public sealed class StageClothForce
    {
        public readonly int PointIndex;
        // -1 for a way of the model.
        private readonly int JointIndex;
        private readonly Vector3 Way;

        public StageClothForce(JsonNode Settings, int PointIndex, StageJointTree Tree)
        {
            this.PointIndex = PointIndex;
            JointIndex = -1;
            string JointName = StageClothesSettings.GetText(Settings, "Joint");
            if (JointName.Length > 0)
            {
                JointIndex = Tree.GetClothesIndex(JointName);
            }

            Way = StageClothesSettings.GetPlace(Settings, "Way");
        }

        public Vector3 GetPush(StageJointPose Pose)
        {
            if (JointIndex < 0)
            {
                return Way;
            }

            return Vector3.Transform(Way, Pose.GetModelTurn(JointIndex));
        }
    }
}
