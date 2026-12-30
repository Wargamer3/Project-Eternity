using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the bones of one body are in the list of its nodes, by their names, so that nothing goes through the whole list to find one.
    internal sealed class BoneIndex
    {
        private const string MixamoPrefix = "mixamorig:";

        private static readonly ConditionalWeakTable<IReadOnlyList<NodeInstance>, BoneIndex> DicIndexByNodes;
        // The body asked for last on this thread: a pose asks for many bones of the same one.
        [ThreadStatic]
        private static IReadOnlyList<NodeInstance> ListLastNode;
        [ThreadStatic]
        private static BoneIndex LastIndex;

        private readonly Dictionary<string, int> DicPlaceByName;
        // The same without the prefix of the Mixamo skeletons.
        private readonly Dictionary<string, int> DicPlaceByMixamoName;

        static BoneIndex()
        {
            DicIndexByNodes = new ConditionalWeakTable<IReadOnlyList<NodeInstance>, BoneIndex>();
        }

        private BoneIndex(IReadOnlyList<NodeInstance> ListNode)
        {
            DicPlaceByName = new Dictionary<string, int>(ListNode.Count, StringComparer.Ordinal);
            DicPlaceByMixamoName = new Dictionary<string, int>(ListNode.Count, StringComparer.Ordinal);
            for (int N = 0; N < ListNode.Count; N++)
            {
                string Name = ListNode[N].Name;
                if (string.IsNullOrEmpty(Name) || DicPlaceByName.ContainsKey(Name))
                {
                    continue;
                }

                DicPlaceByName.Add(Name, N);
                if (Name.StartsWith(MixamoPrefix, StringComparison.Ordinal))
                {
                    DicPlaceByMixamoName.Add(Name.Substring(MixamoPrefix.Length), N);
                }
            }
        }

        // The place of a bone of a Mixamo skeleton, named without the prefix, or -1.
        public static int FindMixamo(IReadOnlyList<NodeInstance> ListNode, string Name)
        {
            int Place;
            if (GetIndex(ListNode).DicPlaceByMixamoName.TryGetValue(Name, out Place))
            {
                return Place;
            }

            return -1;
        }

        // The bone of that name, or null.
        public static NodeInstance GetBone(ArmatureInstance Armature, string Name)
        {
            IReadOnlyList<NodeInstance> ListNode = Armature.LogicalNodes;
            int Place;
            if (GetIndex(ListNode).DicPlaceByName.TryGetValue(Name, out Place))
            {
                return ListNode[Place];
            }

            return null;
        }

        private static BoneIndex GetIndex(IReadOnlyList<NodeInstance> ListNode)
        {
            if (ListNode != ListLastNode)
            {
                BoneIndex Found;
                if (!DicIndexByNodes.TryGetValue(ListNode, out Found))
                {
                    Found = DicIndexByNodes.GetValue(ListNode, Create);
                }

                LastIndex = Found;
                ListLastNode = ListNode;
            }

            return LastIndex;
        }

        private static BoneIndex Create(IReadOnlyList<NodeInstance> ListNode)
        {
            return new BoneIndex(ListNode);
        }
    }
}
