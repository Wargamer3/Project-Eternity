using System.Collections.Generic;
using SharpGLTF.Runtime;
using SharpGLTF.Transforms;

namespace ProjectEternity.Core.Rendering
{
    /// <summary>
    /// The nodes of a skeleton as a scene or an editor asks for them, and the blend between two poses of a node.
    /// </summary>
    public static class ArmatureNodes
    {
        /// <summary>
        /// The nodes with those names and everything attached to them, or the whole skeleton when no name is given. A name several nodes share stands for the first one,
        /// and one the skeleton doesn't have is left out.
        /// </summary>
        public static List<int> GetAttachedNodes(ArmatureInstance Armature, List<string> ListNodeName)
        {
            IReadOnlyList<NodeInstance> ListNode = Armature.LogicalNodes;
            List<int> ListAttachedNode = new List<int>();
            HashSet<NodeInstance> SetAttachedNode = new HashSet<NodeInstance>();
            HashSet<string> SetAwaitedName = new HashSet<string>(ListNodeName);
            // A node always comes after the one it is attached to.
            for (int N = 0; N < ListNode.Count; N++)
            {
                bool IsNamedNode = SetAwaitedName.Remove(ListNode[N].Name);
                if (ListNodeName.Count == 0 || IsNamedNode || (ListNode[N].VisualParent != null && SetAttachedNode.Contains(ListNode[N].VisualParent)))
                {
                    SetAttachedNode.Add(ListNode[N]);
                    ListAttachedNode.Add(N);
                }
            }

            return ListAttachedNode;
        }

        /// <summary>
        /// The names nodes can be asked by, each node followed by those attached to it. A name several nodes share stands for the first one.
        /// </summary>
        public static List<string> GetNodeNames(ArmatureInstance Armature)
        {
            List<string> ListNodeName = new List<string>();
            foreach (NodeInstance RootNode in Armature.LogicalNodes)
            {
                if (RootNode.VisualParent == null)
                {
                    AddNodeNames(Armature, ListNodeName, RootNode);
                }
            }

            return ListNodeName;
        }

        private static void AddNodeNames(ArmatureInstance Armature, List<string> ListNodeName, NodeInstance NamedNode)
        {
            if (!string.IsNullOrEmpty(NamedNode.Name) && !ListNodeName.Contains(NamedNode.Name))
            {
                ListNodeName.Add(NamedNode.Name);
            }

            foreach (NodeInstance AttachedNode in Armature.LogicalNodes)
            {
                if (AttachedNode.VisualParent == NamedNode)
                {
                    AddNodeNames(Armature, ListNodeName, AttachedNode);
                }
            }
        }

        /// <summary>
        /// The node another one is attached to; -1 for a node of its own.
        /// </summary>
        public static int GetHoldingNode(ArmatureInstance Armature, int NodeIndex)
        {
            IReadOnlyList<NodeInstance> ListNode = Armature.LogicalNodes;
            for (int N = 0; N < NodeIndex; N++)
            {
                if (ListNode[N] == ListNode[NodeIndex].VisualParent)
                {
                    return N;
                }
            }

            return -1;
        }

        public static AffineTransform BlendPoses(AffineTransform PreviousPose, AffineTransform NextPose, float Weight)
        {
            return new AffineTransform(
                System.Numerics.Vector3.Lerp(PreviousPose.Scale, NextPose.Scale, Weight),
                System.Numerics.Quaternion.Slerp(PreviousPose.Rotation, NextPose.Rotation, Weight),
                System.Numerics.Vector3.Lerp(PreviousPose.Translation, NextPose.Translation, Weight));
        }
    }
}
