using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// An animation of a character, that the clothes can look at before the scene gets there.
    /// </summary>
    public sealed class StageClip
    {
        private readonly List<StageClipTrack> ListTrack;
        // The joints that the clip turns all along, and not only once at its start.
        private readonly HashSet<int> SetTurnedJointIndex;
        // The character turns as a whole: its joint at the feet turns with it, but the ground doesn't.
        public readonly bool TurnsWhole;

        public StageClip(Animation FileAnimation, StageJointTree Tree)
        {
            ListTrack = new List<StageClipTrack>();
            SetTurnedJointIndex = new HashSet<int>();
            foreach (AnimationChannel Channel in FileAnimation.Channels)
            {
                int JointIndex = Tree.GetIndex(Channel.TargetNode.Name);
                List<float> ListSecond = new List<float>();
                List<Vector4> ListValue = new List<Vector4>();
                if (Channel.TargetNodePath == PropertyPath.rotation)
                {
                    foreach ((float Second, Quaternion Turn) in Channel.GetRotationSampler().GetLinearKeys())
                    {
                        ListSecond.Add(Second);
                        ListValue.Add(new Vector4(Turn.X, Turn.Y, Turn.Z, Turn.W));
                    }

                    TurnsWhole |= JointIndex == Tree.FeetIndex;
                    if (ListSecond.Count > 1)
                    {
                        SetTurnedJointIndex.Add(JointIndex);
                    }
                }
                else if (Channel.TargetNodePath == PropertyPath.translation)
                {
                    foreach ((float Second, Vector3 Place) in Channel.GetTranslationSampler().GetLinearKeys())
                    {
                        ListSecond.Add(Second);
                        ListValue.Add(new Vector4(Place, 0));
                    }
                }

                if (ListSecond.Count > 0)
                {
                    ListTrack.Add(new StageClipTrack(JointIndex, Channel.TargetNodePath == PropertyPath.rotation, ListSecond, ListValue));
                }
            }
        }

        public bool Turns(int JointIndex)
        {
            return SetTurnedJointIndex.Contains(JointIndex);
        }

        /// <summary>
        /// Poses the joints as the clip has them at a moment; the others are at rest.
        /// </summary>
        public void ApplyTo(StageJointPose Pose, float Seconds)
        {
            Pose.Rest();
            foreach (StageClipTrack JointTrack in ListTrack)
            {
                JointTrack.ApplyTo(Pose, Seconds);
            }
        }
    }
}
