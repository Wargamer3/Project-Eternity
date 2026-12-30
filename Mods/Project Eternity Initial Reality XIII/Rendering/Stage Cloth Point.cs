using System.Numerics;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A point of a cloth: where the character has it before it hangs, and what the settings say of it.
    /// </summary>
    public sealed class StageClothPoint
    {
        public readonly int JointIndex;
        // Its place on its joint.
        public readonly Vector3 Offset;
        public readonly float Radius;
        // How much the weight of the cloth pulls it.
        public readonly float Weight;
        // The obstacles of the whole strand don't stop it.
        public readonly bool IsAlone;
        // The turn of its joint at rest and the way of its bone, on the joint that holds it; without them, they are those of the character when the calculation starts.
        public readonly bool HasRest;
        public readonly Quaternion RestTurn;
        public readonly Vector3 RestWay;

        public StageClothPoint(JsonNode Settings, StageJointTree Tree)
        {
            JointIndex = Tree.GetClothesIndex(StageClothesSettings.GetText(Settings, "Joint"));
            if (Settings["Place"] != null)
            {
                Offset = StageClothesSettings.GetPlace(Settings, "Place");
            }

            Radius = StageClothesSettings.GetNumber(Settings, "Radius");
            Weight = StageClothesSettings.GetNumber(Settings, "Weight");
            IsAlone = Settings["IsAlone"] != null;
            HasRest = Settings["RestTurn"] != null;
            if (HasRest)
            {
                RestTurn = StageClothesSettings.GetTurn(Settings, "RestTurn");
                RestWay = StageClothesSettings.GetPlace(Settings, "RestWay");
            }
        }

        public Vector3 GetPlace(StageJointPose Pose)
        {
            return Pose.GetSpot(JointIndex, Offset);
        }
    }
}
