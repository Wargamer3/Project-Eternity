using System.Numerics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The place, the turn and the size of a joint on the one that holds it.
    /// </summary>
    public struct StageJointKey
    {
        public readonly Vector3 Place;
        public Quaternion Turn;
        public readonly Vector3 Size;

        public StageJointKey(StageJointPose Pose, int JointIndex)
        {
            Place = Pose.GetPlace(JointIndex);
            Turn = Pose.GetTurn(JointIndex);
            Size = Pose.ArraySize[JointIndex];
        }

        /// <summary>
        /// On the way from one to another.
        /// </summary>
        public StageJointKey(StageJointKey StartKey, StageJointKey EndKey, float Progress)
        {
            Place = Vector3.Lerp(StartKey.Place, EndKey.Place, Progress);
            Turn = Quaternion.Lerp(StartKey.Turn, EndKey.Turn, Progress);
            Size = Vector3.Lerp(StartKey.Size, EndKey.Size, Progress);
        }

        public Matrix4x4 GetTransform()
        {
            Matrix4x4 Transform = Matrix4x4.CreateScale(Size) * Matrix4x4.CreateFromQuaternion(Turn);
            Transform.Translation = Place;
            return Transform;
        }
    }
}
