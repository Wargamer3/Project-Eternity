using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The SHADOW_MODEL of a Dark Cloud 2 character: a simple model without motions of its own, whose frames follow the body's frames of the same
    /// name; the frames the body lacks hang from their parents as the file has them.
    /// </summary>
    public class ActionShadow
    {
        private const int NoNode = -1;

        public readonly ShadowMesh Mesh;

        /// <summary>
        /// The world of each node of the shadow's file, by its number there, since the last Pose.
        /// </summary>
        public readonly Matrix[] ArrayNodeWorld;
        private readonly CharacterModel BodyModel;
        private readonly List<int> ListNode;
        private readonly string[] ArrayBodyNode;
        private readonly int[] ArrayParent;
        private readonly Matrix[] ArrayLocal;

        public ActionShadow(string ShadowPath, CharacterModel BodyModel)
        {
            this.BodyModel = BodyModel;
            ModelRoot Root = ModelRoot.Load(ShadowPath);
            Mesh = new ShadowMesh(Root);
            int NodeCount = Root.LogicalNodes.Count;
            ArrayNodeWorld = new Matrix[NodeCount];
            ArrayBodyNode = new string[NodeCount];
            ArrayParent = new int[NodeCount];
            ArrayLocal = new Matrix[NodeCount];
            ListNode = new List<int>();
            foreach (Node ActiveNode in CharacterModel.GetSceneNodes(Root))
            {
                int NodeIndex = ActiveNode.LogicalIndex;
                ListNode.Add(NodeIndex);
                ArrayBodyNode[NodeIndex] = string.Empty;
                if (ActiveNode.Name != null && BodyModel.HasNode(ActiveNode.Name))
                {
                    ArrayBodyNode[NodeIndex] = ActiveNode.Name;
                }

                ArrayParent[NodeIndex] = NoNode;
                if (ActiveNode.VisualParent != null)
                {
                    ArrayParent[NodeIndex] = ActiveNode.VisualParent.LogicalIndex;
                }

                ArrayLocal[NodeIndex] = ShadowMesh.ToXna(ActiveNode.LocalMatrix);
            }
        }

        /// <summary>
        /// Takes the frames of the body as it is posed now, standing at World.
        /// </summary>
        public void Pose(Matrix World)
        {
            foreach (int ActiveNode in ListNode)
            {
                if (ArrayBodyNode[ActiveNode] != string.Empty)
                {
                    ArrayNodeWorld[ActiveNode] = BodyModel.GetNodeMatrix(ArrayBodyNode[ActiveNode]) * World;
                }
                else if (ArrayParent[ActiveNode] == NoNode)
                {
                    ArrayNodeWorld[ActiveNode] = ArrayLocal[ActiveNode] * World;
                }
                else
                {
                    ArrayNodeWorld[ActiveNode] = ArrayLocal[ActiveNode] * ArrayNodeWorld[ArrayParent[ActiveNode]];
                }
            }
        }
    }
}
