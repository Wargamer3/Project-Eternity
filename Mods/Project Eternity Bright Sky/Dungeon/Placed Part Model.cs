using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One model of a map part, placed in a cell of the floor.
    /// The nodes a script can switch off (_SET_DRAW_FLAG), move (_SET_OBJHDL_POS) or turn (_SET_OBJHDL_ROT, the object animations) are kept by
    /// name; a hidden one, with the nodes under it, is drawn at no size, a moved one is drawn with the offset added to its place in its parent
    /// (CFrame::SetPosition adds it to the frame's own translation), and a turned one takes the turn in place of its own (SetRotType(2) then
    /// SetRotation: about X, then Y, then Z).
    /// </summary>
    public class PlacedPartModel
    {
        public readonly Animated3DModel Model;
        public readonly Matrix World;
        public readonly Vector3 CellCenter;

        /// <summary>
        /// A georama part placed by the player, which the ground's clip point can leave out.
        /// </summary>
        public bool IsGeoramaPart;

        /// <summary>
        /// A georama part with a flat cell, drawn whatever _SET_CLIP_POINT says (ChangeDigData).
        /// </summary>
        public bool IsNeverClipped;

        /// <summary>
        /// A whole fixed part a script hid (_HOBJ_FIXPARTS with no frame name, then _OBJ_DRAW), as King Seda's room 400 years ago.
        /// </summary>
        public bool IsPartHidden;

        /// <summary>
        /// The model's node indices of each switchable object, by the object's name.
        /// </summary>
        public readonly Dictionary<string, List<int>> DicSwitchNodeIndex;

        /// <summary>
        /// The matrix of each switchable node in its parent, as the model has it.
        /// </summary>
        private readonly Dictionary<int, System.Numerics.Matrix4x4> DicSwitchNodeLocal;
        private readonly List<string> ListHiddenObjectName;

        /// <summary>
        /// The objects a town's object timers (EDIT_OBJECT_TIMER) switch off at this hour, kept apart from the script's.
        /// </summary>
        private readonly List<string> ListTimerHiddenObjectName;

        /// <summary>
        /// The objects of a georama part's elements that are not set (EdPartsObjectOnOff), kept apart from the script's and the timers'.
        /// </summary>
        private readonly List<string> ListElementHiddenObjectName;
        private readonly Dictionary<string, Vector3> DicObjectOffset;
        private readonly Dictionary<string, Vector3> DicObjectRotation;
        private readonly Dictionary<string, Vector3> DicObjectScale;
        private Dictionary<int, System.Numerics.Matrix4x4> DicNodeTurn;

        public PlacedPartModel(Animated3DModel Model, Matrix World, Vector3 CellCenter)
        {
            this.Model = Model;
            this.World = World;
            this.CellCenter = CellCenter;
            DicSwitchNodeIndex = new Dictionary<string, List<int>>();
            DicSwitchNodeLocal = new Dictionary<int, System.Numerics.Matrix4x4>();
            ListHiddenObjectName = new List<string>();
            ListTimerHiddenObjectName = new List<string>();
            ListElementHiddenObjectName = new List<string>();
            DicObjectOffset = new Dictionary<string, Vector3>();
            DicObjectRotation = new Dictionary<string, Vector3>();
            DicObjectScale = new Dictionary<string, Vector3>();
            DicNodeTurn = null;
            IsPartHidden = false;
        }

        public bool HasHiddenNodes
        {
            get
            {
                return DicNodeTurn != null;
            }
        }

        public void AddSwitchNode(string ObjectName, int NodeIndex, System.Numerics.Matrix4x4 LocalMatrix)
        {
            List<int> ListNodeIndex;
            if (!DicSwitchNodeIndex.TryGetValue(ObjectName, out ListNodeIndex))
            {
                ListNodeIndex = new List<int>();
                DicSwitchNodeIndex.Add(ObjectName, ListNodeIndex);
            }

            ListNodeIndex.Add(NodeIndex);
            DicSwitchNodeLocal[NodeIndex] = LocalMatrix;
        }

        /// <summary>
        /// The next draws leave out the switchable objects named.
        /// </summary>
        public void SetHiddenObjects(List<string> ListNewHiddenObjectName)
        {
            ListHiddenObjectName.Clear();
            ListHiddenObjectName.AddRange(ListNewHiddenObjectName);
            UpdateNodeTurns();
        }

        /// <summary>
        /// The next draws also leave out the switchable objects the clock's object timers switch off. Nothing changes when the list is the same.
        /// </summary>
        public void SetTimerHiddenObjects(List<string> ListNewHiddenObjectName)
        {
            bool IsSame = ListNewHiddenObjectName.Count == ListTimerHiddenObjectName.Count;
            for (int N = 0; N < ListNewHiddenObjectName.Count && IsSame; ++N)
            {
                IsSame = ListTimerHiddenObjectName[N] == ListNewHiddenObjectName[N];
            }

            if (IsSame)
            {
                return;
            }

            ListTimerHiddenObjectName.Clear();
            ListTimerHiddenObjectName.AddRange(ListNewHiddenObjectName);
            UpdateNodeTurns();
        }

        /// <summary>
        /// The next draws also leave out the objects of a georama part's elements that are not set.
        /// </summary>
        public void SetElementHiddenObjects(List<string> ListNewHiddenObjectName)
        {
            ListElementHiddenObjectName.Clear();
            ListElementHiddenObjectName.AddRange(ListNewHiddenObjectName);
            UpdateNodeTurns();
        }

        public bool HasSwitchObject(string ObjectName)
        {
            return DicSwitchNodeIndex.ContainsKey(GetSwitchName(ObjectName));
        }

        public bool IsObjectHidden(string ObjectName)
        {
            return ListHiddenObjectName.Contains(ObjectName) || ListTimerHiddenObjectName.Contains(ObjectName) || ListElementHiddenObjectName.Contains(ObjectName);
        }

        /// <summary>
        /// The next draws move a switchable object by Offset in its parent; a zero offset puts it back.
        /// </summary>
        public void SetObjectOffset(string ObjectName, Vector3 Offset)
        {
            ObjectName = GetSwitchName(ObjectName);
            if (!DicSwitchNodeIndex.ContainsKey(ObjectName))
            {
                return;
            }

            DicObjectOffset[ObjectName] = Offset;
            UpdateNodeTurns();
        }

        /// <summary>
        /// The next draws turn a switchable object by Rotation (radians about X, Y and Z) in place of its own turn.
        /// </summary>
        public void SetObjectRotation(string ObjectName, Vector3 Rotation)
        {
            ObjectName = GetSwitchName(ObjectName);
            if (!DicSwitchNodeIndex.ContainsKey(ObjectName))
            {
                return;
            }

            DicObjectRotation[ObjectName] = Rotation;
            UpdateNodeTurns();
        }

        /// <summary>
        /// The next draws scale a switchable object by Scale in place of its own (CFrame::SetScale, a cfg's PT_SCALE).
        /// </summary>
        public void SetObjectScale(string ObjectName, Vector3 Scale)
        {
            ObjectName = GetSwitchName(ObjectName);
            if (!DicSwitchNodeIndex.ContainsKey(ObjectName))
            {
                return;
            }

            DicObjectScale[ObjectName] = Scale;
            UpdateNodeTurns();
        }

        /// <summary>
        /// The switchable object a script names: by its name before "__" when a script gives a frame's whole name, as the church scenes'
        /// door_l__s.
        /// </summary>
        private string GetSwitchName(string ObjectName)
        {
            if (DicSwitchNodeIndex.ContainsKey(ObjectName))
            {
                return ObjectName;
            }

            return DungeonCollisionMesh.GetBaseName(ObjectName);
        }

        /// <summary>
        /// Where a switchable object stands in the world, moved and turned as the script left it (CFrame::GetLWMatrix, its first node);
        /// false for an object the model does not hold.
        /// </summary>
        public bool GetObjectWorld(string ObjectName, out Matrix ObjectWorld)
        {
            ObjectWorld = Matrix.Identity;
            List<int> ListNodeIndex;
            if (!DicSwitchNodeIndex.TryGetValue(GetSwitchName(ObjectName), out ListNodeIndex) || ListNodeIndex.Count == 0)
            {
                return false;
            }

            Model.SetNodeTurns(DicNodeTurn);
            ObjectWorld = Model.GetNodeModelTransform(ListNodeIndex[0]) * World;
            Model.SetNodeTurns(null);
            Model.GetNodeModelTransform(0);
            return true;
        }

        /// <summary>
        /// The turns put on the nodes: a hidden node shrinks to nothing; a moved or turned one turns by NewLocal * Local⁻¹, NewLocal being its
        /// own scale, its own or the script's turn, then its own translation plus the offset, so that once the model puts the turn before the
        /// node's own matrix, the node stands as NewLocal in its parent.
        /// </summary>
        private void UpdateNodeTurns()
        {
            DicNodeTurn = null;
            foreach (KeyValuePair<string, List<int>> ActiveObject in DicSwitchNodeIndex)
            {
                Vector3 Offset;
                Vector3 Rotation;
                Vector3 NewScale;
                bool HasOffset = DicObjectOffset.TryGetValue(ActiveObject.Key, out Offset) && Offset != Vector3.Zero;
                bool HasRotation = DicObjectRotation.TryGetValue(ActiveObject.Key, out Rotation);
                bool HasScale = DicObjectScale.TryGetValue(ActiveObject.Key, out NewScale);
                if ((!HasOffset && !HasRotation && !HasScale) || IsObjectHidden(ActiveObject.Key))
                {
                    continue;
                }

                foreach (int NodeIndex in ActiveObject.Value)
                {
                    System.Numerics.Matrix4x4 Local = DicSwitchNodeLocal[NodeIndex];
                    System.Numerics.Matrix4x4 InverseLocal;
                    System.Numerics.Vector3 Scale;
                    System.Numerics.Quaternion Turn;
                    System.Numerics.Vector3 Translation;
                    if (!System.Numerics.Matrix4x4.Invert(Local, out InverseLocal) || !System.Numerics.Matrix4x4.Decompose(Local, out Scale, out Turn, out Translation))
                    {
                        continue;
                    }

                    System.Numerics.Matrix4x4 NewTurn = System.Numerics.Matrix4x4.CreateFromQuaternion(Turn);
                    if (HasRotation)
                    {
                        NewTurn = System.Numerics.Matrix4x4.CreateRotationX(Rotation.X) * System.Numerics.Matrix4x4.CreateRotationY(Rotation.Y)
                            * System.Numerics.Matrix4x4.CreateRotationZ(Rotation.Z);
                    }

                    if (HasScale)
                    {
                        Scale = new System.Numerics.Vector3(NewScale.X, NewScale.Y, NewScale.Z);
                    }

                    Translation += new System.Numerics.Vector3(Offset.X, Offset.Y, Offset.Z);
                    System.Numerics.Matrix4x4 NewLocal = System.Numerics.Matrix4x4.CreateScale(Scale) * NewTurn * System.Numerics.Matrix4x4.CreateTranslation(Translation);
                    if (DicNodeTurn == null)
                    {
                        DicNodeTurn = new Dictionary<int, System.Numerics.Matrix4x4>();
                    }

                    DicNodeTurn[NodeIndex] = NewLocal * InverseLocal;
                }
            }

            foreach (KeyValuePair<string, List<int>> ActiveObject in DicSwitchNodeIndex)
            {
                List<int> ListNodeIndex = ActiveObject.Value;
                if (!IsObjectHidden(ActiveObject.Key))
                {
                    continue;
                }

                if (DicNodeTurn == null)
                {
                    DicNodeTurn = new Dictionary<int, System.Numerics.Matrix4x4>();
                }

                foreach (int NodeIndex in ListNodeIndex)
                {
                    DicNodeTurn[NodeIndex] = System.Numerics.Matrix4x4.CreateScale(0f);
                }
            }
        }

        /// <summary>
        /// The model at its place; the hidden and moved nodes are turned for this draw only, as other placements may share the model. A part
        /// model is never updated, so reading a node builds its pose again with the turns, then without them.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection)
        {
            if (DicNodeTurn == null)
            {
                Model.Draw(g, gameTime, ModelEffect, View, Projection, World);
                return;
            }

            Model.SetNodeTurns(DicNodeTurn);
            Model.GetNodeModelTransform(0);
            Model.Draw(g, gameTime, ModelEffect, View, Projection, World);
            Model.SetNodeTurns(null);
            Model.GetNodeModelTransform(0);
        }
    }
}
