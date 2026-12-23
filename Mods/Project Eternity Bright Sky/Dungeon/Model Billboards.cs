using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The frames of a map model that always face the camera (CFrame's matrix with attr.billboard), as the export marks them from the code B of
    /// their name: BY turns the frame about the vertical only, such as a far tree's trunk, and BA all the way, such as a lamp's glow. It goes with
    /// its model.
    /// </summary>
    public class ModelBillboards
    {
        private static readonly ConditionalWeakTable<Animated3DModel, ModelBillboards> TableBillboardByModel = new ConditionalWeakTable<Animated3DModel, ModelBillboards>();
        private const string BillboardName = "dcBillboard";
        private const string UprightKind = "vertical";

        private readonly List<int> ListNodeIndex;
        private readonly List<bool> ListIsUpright;

        /// <summary>
        /// The nodes from each billboard up to the root, with each one's own matrix.
        /// </summary>
        private readonly List<List<int>> ListChainIndex;
        private readonly List<List<System.Numerics.Matrix4x4>> ListChainLocal;

        private ModelBillboards()
        {
            ListNodeIndex = new List<int>();
            ListIsUpright = new List<bool>();
            ListChainIndex = new List<List<int>>();
            ListChainLocal = new List<List<System.Numerics.Matrix4x4>>();
        }

        /// <summary>
        /// Keeps the billboards of a model made from Root, if it has any.
        /// </summary>
        public static void Add(Animated3DModel Model, ModelRoot Root)
        {
            ModelBillboards Billboards = new ModelBillboards();
            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                if (!IsBillboard(ActiveNode))
                {
                    continue;
                }

                List<int> ListIndex = new List<int>();
                List<System.Numerics.Matrix4x4> ListLocal = new List<System.Numerics.Matrix4x4>();
                Node ChainNode = ActiveNode;
                while (ChainNode != null)
                {
                    ListIndex.Add(ChainNode.LogicalIndex);
                    ListLocal.Add(ChainNode.LocalMatrix);
                    ChainNode = ChainNode.VisualParent;
                }

                Billboards.ListNodeIndex.Add(ActiveNode.LogicalIndex);
                Billboards.ListIsUpright.Add(IsUpright(ActiveNode));
                Billboards.ListChainIndex.Add(ListIndex);
                Billboards.ListChainLocal.Add(ListLocal);
            }

            if (Billboards.ListNodeIndex.Count > 0)
            {
                TableBillboardByModel.AddOrUpdate(Model, Billboards);
            }
        }

        public static bool IsBillboard(Node ActiveNode)
        {
            JsonObject Extras = ActiveNode.Extras as JsonObject;
            return Extras != null && Extras[BillboardName] != null;
        }

        /// <summary>
        /// Whether a billboard turns about the vertical only.
        /// </summary>
        public static bool IsUpright(Node Billboard)
        {
            JsonObject Extras = Billboard.Extras as JsonObject;
            return Extras[BillboardName].ToString() == UprightKind;
        }

        /// <summary>
        /// Null for a model without billboards.
        /// </summary>
        public static ModelBillboards Get(Animated3DModel Model)
        {
            ModelBillboards Billboards;
            if (Model != null && TableBillboardByModel.TryGetValue(Model, out Billboards))
            {
                return Billboards;
            }

            return null;
        }

        /// <summary>
        /// The turns DicNodeTurn (null for none) puts on the model at World, with those that face its billboards to the camera.
        /// </summary>
        public Dictionary<int, System.Numerics.Matrix4x4> GetTurns(Dictionary<int, System.Numerics.Matrix4x4> DicNodeTurn, Matrix World, Matrix View)
        {
            Dictionary<int, System.Numerics.Matrix4x4> DicTurn = new Dictionary<int, System.Numerics.Matrix4x4>();
            if (DicNodeTurn != null)
            {
                foreach (KeyValuePair<int, System.Numerics.Matrix4x4> ActiveTurn in DicNodeTurn)
                {
                    DicTurn.Add(ActiveTurn.Key, ActiveTurn.Value);
                }
            }

            Vector3 Eye = Matrix.Invert(View).Translation;
            for (int B = 0; B < ListNodeIndex.Count; ++B)
            {
                System.Numerics.Matrix4x4 NodeWorld = System.Numerics.Matrix4x4.Identity;
                for (int N = 0; N < ListChainIndex[B].Count; ++N)
                {
                    System.Numerics.Matrix4x4 NodeTurn;
                    if (DicNodeTurn != null && DicNodeTurn.TryGetValue(ListChainIndex[B][N], out NodeTurn))
                    {
                        NodeWorld *= NodeTurn;
                    }

                    NodeWorld *= ListChainLocal[B][N];
                }

                NodeWorld *= World.ToNumerics();
                System.Numerics.Matrix4x4 InverseWorld;
                if (!System.Numerics.Matrix4x4.Invert(NodeWorld, out InverseWorld))
                {
                    // Hidden: nothing of it is drawn.
                    continue;
                }

                System.Numerics.Matrix4x4 FacingTurn = GetFacingWorld(NodeWorld, Eye, ListIsUpright[B]).ToNumerics() * InverseWorld;
                System.Numerics.Matrix4x4 OwnTurn;
                if (DicTurn.TryGetValue(ListNodeIndex[B], out OwnTurn))
                {
                    FacingTurn *= OwnTurn;
                }

                DicTurn[ListNodeIndex[B]] = FacingTurn;
            }

            return DicTurn;
        }

        /// <summary>
        /// The frame at NodeWorld's place and size with its Z axis toward the eye, kept upright or not.
        /// </summary>
        public static Matrix GetFacingWorld(Matrix NodeWorld, Vector3 Eye, bool IsUpright)
        {
            Vector3 Position = NodeWorld.Translation;
            if (IsUpright)
            {
                Eye.Y = Position.Y;
            }

            Vector3 Size = new Vector3(NodeWorld.Right.Length(), NodeWorld.Up.Length(), NodeWorld.Backward.Length());
            return Matrix.CreateScale(Size) * DungeonSky.GetFacingWorld(Position, Eye);
        }
    }
}
