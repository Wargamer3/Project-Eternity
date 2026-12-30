using System;
using System.Collections.Generic;
using System.Numerics;
using ProjectEternity.Core.Rendering;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The joints of a character as its clothes see them: which one holds which, and where each one is on its holder before any animation. One more joint, that nothing holds, stands for
    /// the ground.
    /// </summary>
    public sealed class StageJointTree
    {
        // The joint at the feet of a character. The clothes meet the ground there.
        private const string GroundJointName = "trans";
        private const string HipJointName = "hip";

        private readonly Dictionary<string, int> DicIndexByName;

        // -1 for a joint that nothing holds.
        public readonly int[] ArrayHolderIndex;
        // Everything that hangs from each joint, however far.
        public readonly int[][] ArrayAttachedIndex;
        public readonly Vector3[] ArrayRestPlace;
        public readonly Quaternion[] ArrayRestTurn;
        // The ground comes after the joints of the model.
        public readonly int GroundIndex;
        // -1 for a character without that joint.
        public readonly int FeetIndex;
        public readonly int HipIndex;

        public StageJointTree(ModelRoot ModelFile, IPosedModel Skeleton)
        {
            DicIndexByName = new Dictionary<string, int>();
            GroundIndex = Skeleton.GetAttachedNodes(new List<string>()).Count;
            ArrayRestPlace = new Vector3[GroundIndex + 1];
            ArrayRestTurn = new Quaternion[GroundIndex + 1];
            Array.Fill(ArrayRestTurn, Quaternion.Identity);
            foreach (Node FileNode in ModelFile.LogicalNodes)
            {
                if (!string.IsNullOrEmpty(FileNode.Name) && !DicIndexByName.ContainsKey(FileNode.Name))
                {
                    int JointIndex = Skeleton.GetAttachedNodes(new List<string>() { FileNode.Name })[0];
                    DicIndexByName.Add(FileNode.Name, JointIndex);
                    ArrayRestPlace[JointIndex] = FileNode.LocalTransform.Translation;
                    ArrayRestTurn[JointIndex] = FileNode.LocalTransform.Rotation;
                }
            }

            ArrayHolderIndex = new int[GroundIndex + 1];
            ArrayHolderIndex[GroundIndex] = -1;
            List<int>[] ArrayListAttached = new List<int>[GroundIndex + 1];
            ArrayListAttached[GroundIndex] = new List<int>();
            for (int J = 0; J < GroundIndex; J++)
            {
                ArrayListAttached[J] = new List<int>();
                ArrayHolderIndex[J] = Skeleton.GetHoldingNode(J);
                // A joint always comes after the one that holds it.
                for (int H = ArrayHolderIndex[J]; H >= 0; H = ArrayHolderIndex[H])
                {
                    ArrayListAttached[H].Add(J);
                }
            }

            ArrayAttachedIndex = new int[GroundIndex + 1][];
            for (int J = 0; J <= GroundIndex; J++)
            {
                ArrayAttachedIndex[J] = ArrayListAttached[J].ToArray();
            }

            FeetIndex = GetIndex(GroundJointName);
            HipIndex = GetIndex(HipJointName);
        }

        /// <summary>
        /// -1 for a joint the character doesn't have.
        /// </summary>
        public int GetIndex(string JointName)
        {
            if (!DicIndexByName.TryGetValue(JointName, out int JointIndex))
            {
                return -1;
            }

            return JointIndex;
        }

        /// <summary>
        /// The joint something of the clothes hangs from or meets: what goes with the feet goes with the ground.
        /// </summary>
        public int GetClothesIndex(string JointName)
        {
            if (JointName == GroundJointName)
            {
                return GroundIndex;
            }

            return GetIndex(JointName);
        }
    }
}
