using System;
using System.Numerics;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A joint whose movement changes what others do: a knee, an elbow. It is measured from where it stands at rest on another joint.
    /// </summary>
    public sealed class StageWatchedJoint
    {
        private readonly int JointIndex;
        private readonly int FromIndex;
        private readonly Vector3 RestPlace;
        private readonly Quaternion FromRestTurn;
        // Its bend since the last time the rules started.
        private StageJointBend Bend;
        private bool IsMeasured;
        // A rule moves it: it is measured each time.
        private bool IsMovedByRules;

        public StageWatchedJoint(JsonNode Settings, StageJointTree Tree)
        {
            JointIndex = Tree.GetIndex(StageClothesSettings.GetText(Settings, "Joint"));
            FromIndex = Tree.GetIndex(StageClothesSettings.GetText(Settings, "From"));
            RestPlace = StageClothesSettings.GetPlace(Settings, "Place");
            FromRestTurn = Quaternion.Conjugate(StageClothesSettings.GetTurn(Settings, "Turn"));
        }

        public void FollowRule(int RuleJointIndex, StageJointTree Tree)
        {
            IsMovedByRules |= IsHeldBy(JointIndex, RuleJointIndex, Tree) || IsHeldBy(FromIndex, RuleJointIndex, Tree);
        }

        private static bool IsHeldBy(int HeldIndex, int HolderIndex, StageJointTree Tree)
        {
            return HeldIndex == HolderIndex || Array.IndexOf(Tree.ArrayAttachedIndex[HolderIndex], HeldIndex) >= 0;
        }

        public void Forget()
        {
            IsMeasured = false;
        }

        public StageJointBend GetBend(StageJointPose Pose)
        {
            if (!IsMeasured || IsMovedByRules)
            {
                Bend = new StageJointBend(GetTurn(Pose));
                IsMeasured = true;
            }

            return Bend;
        }

        public Vector3 GetMove(StageJointPose Pose)
        {
            Vector3 Place = Vector3.Transform(Pose.GetModelPlace(JointIndex) - Pose.GetModelPlace(FromIndex), Quaternion.Conjugate(Pose.GetModelTurn(FromIndex)));
            return Vector3.Transform(Place - RestPlace, FromRestTurn);
        }

        private Quaternion GetTurn(StageJointPose Pose)
        {
            return FromRestTurn * (Quaternion.Conjugate(Pose.GetModelTurn(FromIndex)) * Pose.GetModelTurn(JointIndex));
        }
    }
}
