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
    /// (CFrame::SetPosition adds it to the frame's own translation), and a turned one takes the turn after its own (SetRotType(2) then
    /// SetRotation: about X, then Y, then Z), or in place of its own on Dark Cloud 2's grid maps.
    /// </summary>
    public class PlacedPartModel
    {
        public readonly Animated3DModel Model;

        /// <summary>
        /// Where the model stands; a script may move a part of the map.
        /// </summary>
        public Matrix World;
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
        /// The georama grid its part stands on (CMapParts::area), NoArea for any other model.
        /// </summary>
        public int AreaIndex;
        public const int NoArea = -1;

        /// <summary>
        /// A whole fixed part a script hid (_HOBJ_FIXPARTS with no frame name, then _OBJ_DRAW), as King Seda's room 400 years ago.
        /// </summary>
        public bool IsPartHidden;

        /// <summary>
        /// CEditGround::Draw's distances from which each level of detail is drawn, the part's extent more for a large one, seen in the view squeezed to
        /// the screen's shape (MGSetViewMatrix).
        /// </summary>
        private static readonly float[] ArrayDetailDistance = { 50f, 300f, 500f, 800f };
        private const float ViewHeightScale = 0.47f;

        /// <summary>
        /// The part's coarser models with the level of each; they follow what is done to this one's objects.
        /// </summary>
        private readonly List<PlacedPartModel> ListDetailModel;
        private readonly List<int> ListDetailLevel;
        private PlacedPartModel DrawnDetail;

        /// <summary>
        /// CMapParts::DrawParts' extent: the half of the part's mean width, the later its coarser models come.
        /// </summary>
        public float DetailExtent;

        /// <summary>
        /// A building of the map itself (BUILD, MainDraw's second pass): any level by its distance, in the building mode as well.
        /// </summary>
        public bool IsDetailFree;

        /// <summary>
        /// The alpha of the ambient light the part is drawn in, 1 leaving it as it is (the Moon Sea's far parts).
        /// </summary>
        public float Opacity;

        /// <summary>
        /// Whether a motion of the model carries its nodes out of its own bounds, so that it is drawn wherever the view turns.
        /// </summary>
        public bool IsMoving;

        /// <summary>
        /// Whether a node keeps its own turn and scale under those a script or an animation gives it, as the first game's frames do.
        /// </summary>
        public bool KeepsOwnTurn;

        /// <summary>
        /// The first node of each name of the model (before "__") a script may take a handle on, with its matrix in its parent.
        /// </summary>
        private readonly Dictionary<string, int> DicNodeIndex;
        private readonly Dictionary<string, System.Numerics.Matrix4x4> DicNodeLocal;

        /// <summary>
        /// What the materials of a Dark Cloud 2 part the party paints or points at look like, or those of a frame an animation colours, or null
        /// for the model's own look.
        /// </summary>
        public Dictionary<int, ModelMaterialSample> DicMaterialSample;

        /// <summary>
        /// How the model takes the map's lights, null for one drawn in its own colours.
        /// </summary>
        private readonly TownModelLight TownLight;

        /// <summary>
        /// The lamps that light the part and no other during their hours (CMapParts::DrawParts), the first from the last of the four lights down.
        /// </summary>
        public readonly List<DungeonTownFire> ListLamp;

        /// <summary>
        /// What the part darkens of a town's map, null for a part without any.
        /// </summary>
        public PlacedPartShadow Shadow;

        /// <summary>
        /// The light the part is drawn in, null until SetLighting.
        /// </summary>
        private SceneLighting DrawnLighting;

        /// <summary>
        /// The part of that light over full, which a second draw adds: the PS2 brightens a colour up to twice, the engine stops at its own.
        /// </summary>
        private SceneLighting ExcessLighting;

        /// <summary>
        /// The light of a piece of a Dark Cloud 2 map, null for any other model.
        /// </summary>
        private GridPieceLight PieceLight;
        private bool HasExcess;
        private Vector3 BoostColor;

        /// <summary>
        /// The materials of the frames an animation colours, by the frame's name.
        /// </summary>
        private readonly Dictionary<string, List<int>> DicObjectMaterial;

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
        private readonly PlacedModelPose Pose;

        /// <summary>
        /// The model's frames that face the camera, null without any.
        /// </summary>
        private readonly ModelBillboards Billboards;

        /// <summary>
        /// The model's materials the game subtracts from the screen, null without any. Such a model always has a DicMaterialSample.
        /// </summary>
        private readonly ModelSubtraction Subtraction;

        /// <summary>
        /// What the materials of a model with subtracted ones look like in the draw under way.
        /// </summary>
        private readonly Dictionary<int, ModelMaterialSample> DicShownSample;

        public PlacedPartModel(Animated3DModel Model, Matrix World, Vector3 CellCenter)
        {
            this.Model = Model;
            this.World = World;
            this.CellCenter = CellCenter;
            Pose = PlacedModelPose.Get(Model);
            Billboards = ModelBillboards.Get(Model);
            Subtraction = ModelSubtraction.Get(Model);
            DicShownSample = new Dictionary<int, ModelMaterialSample>();
            DicSwitchNodeIndex = new Dictionary<string, List<int>>();
            DicSwitchNodeLocal = new Dictionary<int, System.Numerics.Matrix4x4>();
            ListHiddenObjectName = new List<string>();
            ListTimerHiddenObjectName = new List<string>();
            ListElementHiddenObjectName = new List<string>();
            DicObjectOffset = new Dictionary<string, Vector3>();
            DicObjectRotation = new Dictionary<string, Vector3>();
            DicObjectScale = new Dictionary<string, Vector3>();
            DicObjectMaterial = new Dictionary<string, List<int>>();
            AreaIndex = NoArea;
            DicNodeIndex = new Dictionary<string, int>();
            DicNodeLocal = new Dictionary<string, System.Numerics.Matrix4x4>();
            KeepsOwnTurn = false;
            DicNodeTurn = null;
            IsPartHidden = false;
            ListDetailModel = new List<PlacedPartModel>();
            ListDetailLevel = new List<int>();
            DrawnDetail = null;
            DetailExtent = 0f;
            IsDetailFree = false;
            Opacity = 1f;
            IsMoving = false;
            DicMaterialSample = null;
            TownLight = TownModelLight.Get(Model);
            ListLamp = new List<DungeonTownFire>();
            Shadow = null;
            DrawnLighting = null;
            ExcessLighting = null;
            HasExcess = false;
            BoostColor = Vector3.One;
            PieceLight = null;
        }

        /// <summary>
        /// Has a piece of a Dark Cloud 2 map take the light of its part from now on.
        /// </summary>
        public void SetPieceLight(GridPieceLight NewPieceLight)
        {
            PieceLight = NewPieceLight;
        }

        public bool HasSubtraction
        {
            get
            {
                return Subtraction != null;
            }
        }

        public bool HasHiddenNodes
        {
            get
            {
                return DicNodeTurn != null;
            }
        }

        /// <summary>
        /// Whether the map's lights reach the model.
        /// </summary>
        public bool TakesLighting
        {
            get
            {
                if (DrawnDetail != null)
                {
                    return DrawnDetail.TakesLighting;
                }

                return TownLight != null;
            }
        }

        /// <summary>
        /// The next draws take these lights with that ambient; nothing for a model drawn in its own colours.
        /// </summary>
        public void SetLighting(DungeonLighting Lighting, Vector3 Ambient)
        {
            if (DrawnDetail != null)
            {
                DrawnDetail.SetLighting(Lighting, Ambient);
                return;
            }

            if (TownLight == null)
            {
                return;
            }

            if (DrawnLighting == null)
            {
                DrawnLighting = Lighting.CreateSceneLighting(Ambient, World, 0f);
                ExcessLighting = Lighting.CreateSceneLighting(Ambient, World, 1f);
            }
            else
            {
                Lighting.FillSceneLighting(DrawnLighting, Ambient, World, 0f);
                Lighting.FillSceneLighting(ExcessLighting, Ambient, World, 1f);
            }

            HasExcess = TownLight.HasLitMaterial && Lighting.CanPassFull(Ambient);
            BoostColor = Lighting.GetBoostLight(Ambient);
        }

        /// <summary>
        /// The coarser model of the part at that level of detail, from its lightest use of the file: its objects that this one can switch, move or
        /// colour do so together from now on.
        /// </summary>
        public void AddDetailModel(int Level, PlacedPartModel DetailModel, DungeonModelNodes Nodes)
        {
            DetailModel.KeepsOwnTurn = KeepsOwnTurn;
            for (int N = 0; N < Nodes.ListName.Count; ++N)
            {
                string ObjectName = Nodes.ListName[N];
                DetailModel.AddNamedNode(ObjectName, Nodes.ListIndex[N], Nodes.ListLocal[N]);
                if (DicSwitchNodeIndex.ContainsKey(ObjectName))
                {
                    DetailModel.AddSwitchNode(ObjectName, Nodes.ListIndex[N], Nodes.ListLocal[N]);
                }

                if (DicObjectMaterial.ContainsKey(ObjectName) && !DetailModel.DicObjectMaterial.ContainsKey(ObjectName))
                {
                    DetailModel.SetObjectMaterials(ObjectName, Nodes.ListMaterialIndex[N]);
                }
            }

            ListDetailModel.Add(DetailModel);
            ListDetailLevel.Add(Level);
        }

        /// <summary>
        /// CObjectFrame::DrawLOD's level for a part that far away: Lowest when the bounds leave no choice, else the last one whose distance is
        /// reached, kept within them.
        /// </summary>
        public static int GetDetailLevel(float Distance, float Extent, int Lowest, int Highest)
        {
            if (Lowest >= Highest)
            {
                return Lowest;
            }

            int Level = 0;
            for (int L = 0; L < ArrayDetailDistance.Length; ++L)
            {
                if (Distance < Extent + ArrayDetailDistance[L])
                {
                    break;
                }

                Level = L;
            }

            return MathHelper.Clamp(Level, Lowest, Highest);
        }

        /// <summary>
        /// The next draws show the level of detail the view asks for, or the nearest finer one the part has.
        /// </summary>
        public void SelectDetail(Matrix View, int Lowest, int Highest)
        {
            DrawnDetail = null;
            if (ListDetailModel.Count == 0)
            {
                return;
            }

            Vector3 Seen = Vector3.Transform(World.Translation, View);
            Seen.Y *= ViewHeightScale;
            int Level = GetDetailLevel(Seen.Length(), DetailExtent, Lowest, Highest);
            int DrawnLevel = 0;
            for (int D = 0; D < ListDetailModel.Count; ++D)
            {
                if (ListDetailLevel[D] <= Level && ListDetailLevel[D] > DrawnLevel)
                {
                    DrawnLevel = ListDetailLevel[D];
                    DrawnDetail = ListDetailModel[D];
                }
            }

            if (DrawnDetail != null)
            {
                DrawnDetail.World = World;
                DrawnDetail.Opacity = Opacity;
                DrawnDetail.IsMoving = IsMoving;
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

        public bool HasSwitchNode(string ObjectName)
        {
            return DicSwitchNodeIndex.ContainsKey(ObjectName);
        }

        /// <summary>
        /// A node of the model a script may name later (UseNode); only the first of a name counts, as SearchFrame stops there.
        /// </summary>
        public void AddNamedNode(string ObjectName, int NodeIndex, System.Numerics.Matrix4x4 LocalMatrix)
        {
            if (!DicNodeIndex.ContainsKey(ObjectName))
            {
                DicNodeIndex.Add(ObjectName, NodeIndex);
                DicNodeLocal.Add(ObjectName, LocalMatrix);
            }
        }

        /// <summary>
        /// A script takes a handle on a node: it is switchable from now on. False when the model has no such node.
        /// </summary>
        public bool UseNode(string ObjectName)
        {
            foreach (PlacedPartModel ActiveDetail in ListDetailModel)
            {
                ActiveDetail.UseNode(ObjectName);
            }

            if (HasSwitchObject(ObjectName))
            {
                return true;
            }

            string BaseName = DungeonCollisionMesh.GetBaseName(ObjectName);
            int NodeIndex;
            if (!DicNodeIndex.TryGetValue(BaseName, out NodeIndex))
            {
                return false;
            }

            AddSwitchNode(BaseName, NodeIndex, DicNodeLocal[BaseName]);
            return true;
        }

        /// <summary>
        /// The next draws show or leave out one switchable object, the others staying as they are.
        /// </summary>
        public void SetObjectShown(string ObjectName, bool IsShown)
        {
            foreach (PlacedPartModel ActiveDetail in ListDetailModel)
            {
                ActiveDetail.SetObjectShown(ObjectName, IsShown);
            }

            ObjectName = GetSwitchName(ObjectName);
            bool WasShown = !ListHiddenObjectName.Contains(ObjectName);
            if (WasShown == IsShown)
            {
                return;
            }

            if (IsShown)
            {
                ListHiddenObjectName.Remove(ObjectName);
            }
            else
            {
                ListHiddenObjectName.Add(ObjectName);
            }

            UpdateNodeTurns();
        }

        /// <summary>
        /// The next draws leave out the switchable objects named.
        /// </summary>
        public void SetHiddenObjects(List<string> ListNewHiddenObjectName)
        {
            foreach (PlacedPartModel ActiveDetail in ListDetailModel)
            {
                ActiveDetail.SetHiddenObjects(ListNewHiddenObjectName);
            }

            ListHiddenObjectName.Clear();
            ListHiddenObjectName.AddRange(ListNewHiddenObjectName);
            UpdateNodeTurns();
        }

        /// <summary>
        /// The next draws also leave out the switchable objects the clock's object timers switch off. Nothing changes when the list is the same.
        /// </summary>
        public void SetTimerHiddenObjects(List<string> ListNewHiddenObjectName)
        {
            foreach (PlacedPartModel ActiveDetail in ListDetailModel)
            {
                ActiveDetail.SetTimerHiddenObjects(ListNewHiddenObjectName);
            }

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
            foreach (PlacedPartModel ActiveDetail in ListDetailModel)
            {
                ActiveDetail.SetElementHiddenObjects(ListNewHiddenObjectName);
            }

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
            foreach (PlacedPartModel ActiveDetail in ListDetailModel)
            {
                ActiveDetail.SetObjectOffset(ObjectName, Offset);
            }

            ObjectName = GetSwitchName(ObjectName);
            if (!DicSwitchNodeIndex.ContainsKey(ObjectName))
            {
                return;
            }

            DicObjectOffset[ObjectName] = Offset;
            UpdateNodeTurns();
        }

        /// <summary>
        /// The next draws turn a switchable object by Rotation (radians about X, Y and Z), after its own turn or in place of it (KeepsOwnTurn).
        /// </summary>
        public void SetObjectRotation(string ObjectName, Vector3 Rotation)
        {
            foreach (PlacedPartModel ActiveDetail in ListDetailModel)
            {
                ActiveDetail.SetObjectRotation(ObjectName, Rotation);
            }

            ObjectName = GetSwitchName(ObjectName);
            if (!DicSwitchNodeIndex.ContainsKey(ObjectName))
            {
                return;
            }

            DicObjectRotation[ObjectName] = Rotation;
            UpdateNodeTurns();
        }

        /// <summary>
        /// The next draws scale a switchable object by Scale, before its own scale or in place of it (CFrame::SetScale, a cfg's PT_SCALE).
        /// </summary>
        public void SetObjectScale(string ObjectName, Vector3 Scale)
        {
            foreach (PlacedPartModel ActiveDetail in ListDetailModel)
            {
                ActiveDetail.SetObjectScale(ObjectName, Scale);
            }

            ObjectName = GetSwitchName(ObjectName);
            if (!DicSwitchNodeIndex.ContainsKey(ObjectName))
            {
                return;
            }

            DicObjectScale[ObjectName] = Scale;
            UpdateNodeTurns();
        }

        /// <summary>
        /// The materials of a frame whose colour an animation sets.
        /// </summary>
        public void SetObjectMaterials(string ObjectName, List<int> ListMaterialIndex)
        {
            DicObjectMaterial[ObjectName] = ListMaterialIndex;
        }

        /// <summary>
        /// The next draws show the frame's materials in that colour (CFrameAttr's color, a frame of glows that no light reaches).
        /// </summary>
        public void SetObjectColor(string ObjectName, Vector3 ObjectColor)
        {
            foreach (PlacedPartModel ActiveDetail in ListDetailModel)
            {
                ActiveDetail.SetObjectColor(ObjectName, ObjectColor);
            }

            List<int> ListMaterialIndex;
            if (!DicObjectMaterial.TryGetValue(ObjectName, out ListMaterialIndex))
            {
                return;
            }

            if (DicMaterialSample == null)
            {
                DicMaterialSample = new Dictionary<int, ModelMaterialSample>();
            }

            foreach (int MaterialIndex in ListMaterialIndex)
            {
                DicMaterialSample[MaterialIndex] = new ModelMaterialSample(ObjectColor);
            }
        }

        /// <summary>
        /// The next draws show the frame's materials with that part of their alpha (CFrameAttr's obj_alpha).
        /// </summary>
        public void SetObjectAlpha(string ObjectName, float ObjectAlpha)
        {
            foreach (int MaterialIndex in DicObjectMaterial[ObjectName])
            {
                DicMaterialSample[MaterialIndex] = new ModelMaterialSample(null, Vector2.Zero, ObjectAlpha, false);
            }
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

            Pose.ApplyTurns(Model, DicNodeTurn);
            ObjectWorld = Model.GetNodeModelTransform(ListNodeIndex[0]) * World;
            return true;
        }

        /// <summary>
        /// What a switchable object hangs from: the place of its holder in the world, and its own place in that holder before any script moved it;
        /// false for an object the model does not hold.
        /// </summary>
        public bool GetObjectHolder(string ObjectName, out Matrix HolderWorld, out Vector3 OwnPlace)
        {
            HolderWorld = World;
            OwnPlace = Vector3.Zero;
            List<int> ListNodeIndex;
            if (!DicSwitchNodeIndex.TryGetValue(GetSwitchName(ObjectName), out ListNodeIndex) || ListNodeIndex.Count == 0)
            {
                return false;
            }

            System.Numerics.Vector3 OwnTranslation = DicSwitchNodeLocal[ListNodeIndex[0]].Translation;
            OwnPlace = new Vector3(OwnTranslation.X, OwnTranslation.Y, OwnTranslation.Z);
            Pose.ApplyTurns(Model, DicNodeTurn);
            int HoldingNode = Model.GetHoldingNode(ListNodeIndex[0]);
            if (HoldingNode >= 0)
            {
                HolderWorld = Model.GetNodeModelTransform(HoldingNode) * World;
            }

            return true;
        }

        /// <summary>
        /// The turns put on the nodes: a hidden node shrinks to nothing; a moved or turned one turns by NewLocal * Local⁻¹, NewLocal being its
        /// own scale, its own and the script's turn (or the script's alone), then its own translation plus the offset, so that once the model puts the turn before the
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
                    if (KeepsOwnTurn)
                    {
                        if (!HasScale)
                        {
                            NewScale = Vector3.One;
                        }

                        if (System.Numerics.Matrix4x4.Invert(Local, out InverseLocal))
                        {
                            AddNodeTurn(NodeIndex, GetFrameLocal(Local, Offset, Rotation, NewScale) * InverseLocal);
                        }

                        continue;
                    }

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
                    AddNodeTurn(NodeIndex, NewLocal * InverseLocal);
                }
            }

            foreach (KeyValuePair<string, List<int>> ActiveObject in DicSwitchNodeIndex)
            {
                List<int> ListNodeIndex = ActiveObject.Value;
                if (!IsObjectHidden(ActiveObject.Key))
                {
                    continue;
                }

                foreach (int NodeIndex in ListNodeIndex)
                {
                    AddNodeTurn(NodeIndex, System.Numerics.Matrix4x4.CreateScale(0f));
                }
            }
        }

        private void AddNodeTurn(int NodeIndex, System.Numerics.Matrix4x4 NodeTurn)
        {
            if (DicNodeTurn == null)
            {
                DicNodeTurn = new Dictionary<int, System.Numerics.Matrix4x4>();
            }

            DicNodeTurn[NodeIndex] = NodeTurn;
        }

        private Dictionary<int, System.Numerics.Matrix4x4> GetDrawnTurns(Matrix View)
        {
            if (Billboards == null)
            {
                return DicNodeTurn;
            }

            return Billboards.GetTurns(DicNodeTurn, World, View);
        }

        /// <summary>
        /// DungeonMapPartFrame.GetLocal on a model's node.
        /// </summary>
        private static System.Numerics.Matrix4x4 GetFrameLocal(System.Numerics.Matrix4x4 Local, Vector3 Offset, Vector3 Rotation, Vector3 Scale)
        {
            System.Numerics.Vector3 Translation = Local.Translation + new System.Numerics.Vector3(Offset.X, Offset.Y, Offset.Z);
            Local.Translation = System.Numerics.Vector3.Zero;
            return System.Numerics.Matrix4x4.CreateScale(Scale.X, Scale.Y, Scale.Z) * Local * System.Numerics.Matrix4x4.CreateRotationX(Rotation.X)
                * System.Numerics.Matrix4x4.CreateRotationY(Rotation.Y) * System.Numerics.Matrix4x4.CreateRotationZ(Rotation.Z)
                * System.Numerics.Matrix4x4.CreateTranslation(Translation);
        }

        /// <summary>
        /// The model at its place, its hidden and moved nodes turned; other placements may share the model, so each draw asks for its own pose.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection)
        {
            DrawStage(g, ModelEffect, View, Projection, Animated3DModel.DrawStages.All);
        }

        /// <summary>
        /// Draws the solid parts of the model or the blended ones, which a map draws once all its solid parts are there. Returns whether the model has blended ones.
        /// </summary>
        public bool DrawStage(GraphicsDevice g, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Animated3DModel.DrawStages Stage)
        {
            if (DrawnDetail != null)
            {
                return DrawnDetail.DrawStage(g, ModelEffect, View, Projection, Stage);
            }

            if (DrawnLighting == null)
            {
                if (Subtraction != null)
                {
                    Subtraction.ShowOthers(DicMaterialSample, DicShownSample);
                    Pose.ApplySamples(Model, DicShownSample);
                }
                else if (DicMaterialSample != null)
                {
                    Pose.ApplySamples(Model, DicMaterialSample);
                }

                Pose.ApplyTurns(Model, GetDrawnTurns(View));
                if (PieceLight != null)
                {
                    PieceLight.Update(World);
                    Model.Lighting = PieceLight.Lighting;
                }

                return Model.DrawStage(g, ModelEffect, View, Projection, World, 1f, Stage);
            }

            // A node a script or an animation moved can stand out of the model's own bounds.
            if (DicNodeTurn == null && !IsMoving && !TownLight.IsInView(World, View, Projection))
            {
                return false;
            }

            TownLight.ShowModel(DicMaterialSample, BoostColor);
            Pose.ApplySamples(Model, TownLight.GetSamples());
            Pose.ApplyTurns(Model, GetDrawnTurns(View));
            Model.Lighting = DrawnLighting;
            bool HasBlendedPart = Model.DrawStage(g, ModelEffect, View, Projection, World, Opacity, Stage);
            if (!HasExcess)
            {
                return HasBlendedPart;
            }

            // The fog takes its share of the added light and gives none of its colour a second time.
            Vector3 FogColor = ModelEffect.FogColor;
            ModelEffect.FogColor = Vector3.Zero;
            TownLight.ShowExcess();
            Pose.ApplySamples(Model, TownLight.GetSamples());
            Model.Lighting = ExcessLighting;
            Model.DrawStage(g, ModelEffect, View, Projection, World, Opacity, Stage);
            ModelEffect.FogColor = FogColor;
            return HasBlendedPart;
        }

        /// <summary>
        /// Adds the subtracted materials alone to the inverted screen (see ScreenInversion).
        /// </summary>
        public void DrawSubtracted(GraphicsDevice g, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection)
        {
            Subtraction.ShowSubtracted(DicMaterialSample, DicShownSample);
            Pose.ApplySamples(Model, DicShownSample);
            Pose.ApplyTurns(Model, GetDrawnTurns(View));
            Model.DrawStage(g, ModelEffect, View, Projection, World, 1f, Animated3DModel.DrawStages.Blended);
        }
    }
}
