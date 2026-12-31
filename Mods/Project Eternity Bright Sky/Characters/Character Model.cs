using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;
using SharpGLTF.Animations;
using SharpGLTF.Schema2;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An exported Dark Cloud model shared by every character drawn with it. Each glTF animation is one KEY line of the model's
    /// motion, in the same order, so a motion index is an animation index. Before drawing or reading a node, pose it with a motion and a time.
    /// </summary>
    public class CharacterModel
    {
        /// <summary>
        /// The PS2's colour scale: a light of 128 leaves a colour as it is.
        /// </summary>
        public const float FullIntensity = 128f;

        /// <summary>
        /// GetCameraFieldOfView for a motion with no field of view keys.
        /// </summary>
        public const float NoFieldOfView = -1f;

        private const string FieldOfViewPointerEnd = "/perspective/yfov";

        /// <summary>
        /// LookAt: no turn for a target nearer the parent's origin than 1e-7 or for a cosine of 0.99999 or more, and a turn of a quarter of
        /// pi at most.
        /// </summary>
        private const float LookMinimumDistance = 0.0000001f;
        private const float LookStraightCosine = 0.99999f;
        private const float LookMaximumAngle = MathHelper.PiOver4;

        private readonly Animated3DModel Model;
        private readonly SceneLighting ModelLighting;
        private readonly Vector4[] ArrayLightDirection;
        private readonly Vector3[] ArrayLightColor;

        /// <summary>
        /// The light past full when the scene's bright rate goes over 1 (the Angel's coin): the PS2 doubles a colour up to 255, where the
        /// engine stops at the texture's own. The model is drawn a second time in the engine's additive pass lit by the light less one, so the
        /// two draws add up to the PS2's light up to twice. The same directions as the model's light; the samples of that draw.
        /// </summary>
        private readonly SceneLighting ExcessLighting;
        private readonly Vector3[] ArrayExcessLightColor;
        private readonly Dictionary<int, ModelMaterialSample> DicExcessSample;

        /// <summary>
        /// The look of the materials for the draw under way, changed in place: a new one given to the model would have it pose its nodes again.
        /// </summary>
        private readonly Dictionary<int, ModelMaterialSample> DicShownSample;
        private bool HasExcessLight;

        /// <summary>
        /// The game lights a face from its normal's side only, whichever side is seen, and brightens a colour up to twice. The second game's
        /// models keep the engine's light, on both sides and never over their own colours.
        /// </summary>
        private readonly bool IsLitAsGame;

        /// <summary>
        /// The materials no light reaches, which the light over full must not add again.
        /// </summary>
        private readonly HashSet<int> SetUnlitMaterialIndex;
        private readonly Dictionary<string, int> DicNodeIndexByName;
        private readonly List<float> ListMotionDuration;

        /// <summary>
        /// The two poses a blend between motions mixes, rebuilt each time the model is posed so.
        /// </summary>
        private readonly List<Animated3DModel.AnimationPoseSample> ListBlendSample;

        /// <summary>
        /// The turns put on frames after the motion (CActionChara::Step's pitch of L_arm), by node index.
        /// </summary>
        private readonly Dictionary<int, System.Numerics.Matrix4x4> DicNodeTurn;

        /// <summary>
        /// The frames that face the camera, by node index, whether each turns about the vertical only, and those turned for the last picture.
        /// </summary>
        private readonly Dictionary<int, bool> DicUprightByBillboard;
        private readonly List<int> ListFacingNodeIndex;

        /// <summary>
        /// Each node's own matrix in the file, before any motion, by node index.
        /// </summary>
        private readonly System.Numerics.Matrix4x4[] ArrayRestLocal;

        /// <summary>
        /// Each node's parent's index, -1 for a root.
        /// </summary>
        private readonly int[] ArrayParentIndex;

        /// <summary>
        /// The own offsets in the file of the nodes at the top of the model (a scene's root and its children), where a part model keeps its
        /// copy of the frame it hangs from (the ridepod arm's chn189, at the legs' body1).
        /// </summary>
        private readonly List<Vector3> ListTopRestTranslation;
        private readonly Vector3 TopChainRestTranslation;

        /// <summary>
        /// The materials of the meshes of each node and of the nodes under it, so a script can hide a frame and what hangs from it.
        /// </summary>
        private readonly Dictionary<string, List<int>> DicMaterialIndexByNodeName;

        /// <summary>
        /// The nodes whose meshes share a material with meshes outside them (the tram cart's light_off and its body): they are hidden by
        /// shrinking them to nothing, by node index, in place of their materials.
        /// </summary>
        private readonly HashSet<string> SetSharedMaterialNodeName;
        private readonly List<int> ListShrunkNodeIndex;
        private Dictionary<int, ModelMaterialSample> DicHiddenSample;

        /// <summary>
        /// The frame colour attribute (MG_FRAME_ATTR_COLOR) over 128, white when none; the samples that carry it, rebuilt each draw.
        /// </summary>
        private Vector3 FrameColor;
        private readonly int MaterialCount;

        /// <summary>
        /// The colours put on the materials of single frames (SetNodeColor), over 128, by material.
        /// </summary>
        private readonly Dictionary<int, Vector3> DicMaterialColor;

        /// <summary>
        /// Each material's name: the picture it wears, sometimes followed by @ and a draw mode (e101a01@unlit).
        /// </summary>
        public readonly string[] ArrayMaterialName;
        private readonly Dictionary<int, ModelMaterialSample> DicColorSample;

        /// <summary>
        /// The materials that blend and still write their depth, by index (see BrightSkyModelMetadata.IsBlendedWithDepth).
        /// </summary>
        private readonly HashSet<int> SetDepthMaterialIndex;

        /// <summary>
        /// For a model with subtractive parts only (aNN): the samples that hide them, the samples that show only them in the engine's additive
        /// pass, and the inversion drawn around that pass. All null otherwise.
        /// </summary>
        private readonly Dictionary<int, ModelMaterialSample> DicSubtractiveHiddenSample;
        private readonly Dictionary<int, ModelMaterialSample> DicSubtractiveOnlySample;
        private readonly ScreenInversion SubtractiveInversion;

        /// <summary>
        /// The cloths the character wears, or null. The lights fall on them from their directions in the world.
        /// </summary>
        private readonly CharacterCloths Cloths;
        private readonly Vector3[] ArrayWorldLightDirection;
        private bool IsLit;
        private IReadOnlyDictionary<int, Texture2D> DicMaterialTexture;

        /// <summary>
        /// The box of every mesh at the glTF's rest pose, which the item menu scales to its lens (MenuAdjustPolygonScale).
        /// </summary>
        public readonly BoundingBox RestBox;

        /// <summary>
        /// Per motion, its camera's field of view keys (MOTION_KEY_CAMERA_FOV, which the explorer exports as a KHR_animation_pointer track
        /// on the glTF camera's yfov), or null.
        /// </summary>
        private readonly List<ICurveSampler<float>> ListFieldOfViewCurve;

        /// <summary>
        /// The engine's model under it, for a scene of the scene editor.
        /// </summary>
        public IPosedModel PosedModel
        {
            get
            {
                return Model;
            }
        }

        /// <summary>
        /// The same for the preview of the scene editor, which draws it too.
        /// </summary>
        public Animated3DModel PreviewModel
        {
            get
            {
                return Model;
            }
        }

        public int MotionCount
        {
            get
            {
                return ListMotionDuration.Count;
            }
        }

        /// <summary>
        /// The model is skinned and lit on the GPU: posing it on the CPU recomputed every vertex each time its animation moved.
        /// The file is read once: the model and the node names come from the same glTF. Its materials' draw flags are the export's own,
        /// which BrightSkyModelMetadata reads for the engine.
        /// </summary>
        public CharacterModel(GraphicsDevice g, ContentManager Content, string ModelPath)
            : this(g, Content, ModelPath, new List<ModelRoot>(), 0, false, new List<CostumePiece>())
        {
        }

        /// <summary>
        /// IsBlendAdded: the parts blended by their alpha add their colour instead, for a model the game draws under its own GS_ALPHA.
        /// </summary>
        public CharacterModel(GraphicsDevice g, ContentManager Content, string ModelPath, bool IsBlendAdded)
            : this(g, Content, ModelPath, new List<ModelRoot>(), 0, IsBlendAdded, new List<CostumePiece>())
        {
        }

        /// <summary>
        /// The model with the motions of other exports of it, each from FirstAddedMotion, after its own.
        /// </summary>
        public CharacterModel(GraphicsDevice g, ContentManager Content, string ModelPath, List<string> ListMotionPath, int FirstAddedMotion)
            : this(g, Content, ModelPath, LoadMotions(ListMotionPath), FirstAddedMotion, false, new List<CostumePiece>())
        {
        }

        /// <summary>
        /// The model with the motions of other exports of it, wearing the pieces of ListPiece in place of its own clothes.
        /// </summary>
        public CharacterModel(GraphicsDevice g, ContentManager Content, string ModelPath, List<string> ListMotionPath, int FirstAddedMotion,
            List<CostumePiece> ListPiece)
            : this(g, Content, ModelPath, LoadMotions(ListMotionPath), FirstAddedMotion, false, ListPiece)
        {
        }

        /// <summary>
        /// The same with the exports of the motions already read, for a character that changes clothes often.
        /// </summary>
        public CharacterModel(GraphicsDevice g, ContentManager Content, string ModelPath, List<ModelRoot> ListMotionRoot, int FirstAddedMotion,
            List<CostumePiece> ListPiece)
            : this(g, Content, ModelPath, ListMotionRoot, FirstAddedMotion, false, ListPiece)
        {
        }

        private CharacterModel(GraphicsDevice g, ContentManager Content, string ModelPath, List<ModelRoot> ListMotionRoot, int FirstAddedMotion, bool IsBlendAdded,
            List<CostumePiece> ListPiece)
        {
            // The character loads keep the frames' S code (SetAttr's masks leave program_option), such as the forest vines' tree and the
            // church scene's e208ex2: those frames draw their front faces only.
            ModelRoot Root;
            if (ListPiece.Count > 0)
            {
                Root = DressedModel.Load(ModelPath, ListPiece);
            }
            else
            {
                Root = MapFrameCodes.Load(ModelPath);
            }

            foreach (ModelRoot MotionRoot in ListMotionRoot)
            {
                ModelMotions.Add(Root, MotionRoot, FirstAddedMotion);
            }

            if (IsBlendAdded)
            {
                BrightSkyModelMetadata.AddBlendedMaterials(Root);
            }

            List<CharacterCloth> ListCloth = CharacterCloth.Load(g, Root);
            if (ListCloth.Count > 0)
            {
                Cloths = new CharacterCloths(this, ListCloth);
                Cloths.RemoveMeshes(Root);
            }

            IsLitAsGame = !ModelPath.StartsWith(BrightSky2Content.ContentPath);
            SetUnlitMaterialIndex = new HashSet<int>();
            if (IsLitAsGame)
            {
                TownModelLight.AddBackFaces(Root);
                foreach (Material ActiveMaterial in Root.LogicalMaterials)
                {
                    if (TownModelLight.IsUnlit(ActiveMaterial))
                    {
                        SetUnlitMaterialIndex.Add(ActiveMaterial.LogicalIndex);
                    }
                }
            }

            Model = new Animated3DModel(g, Content, Root, true, BrightSkyModelMetadata.Instance, null);
            DicShownSample = new Dictionary<int, ModelMaterialSample>();
            Model.SetMaterialSamples(DicShownSample);
            if (Cloths != null)
            {
                Cloths.RestoreMeshes();
            }

            ArrayWorldLightDirection = new Vector3[DungeonLighting.LightCount];
            IsLit = false;
            DicMaterialTexture = null;
            Model.IsLooping = false;
            Model.IsPaused = true;
            ModelLighting = new SceneLighting();
            ArrayLightDirection = new Vector4[DungeonLighting.LightCount];
            ArrayLightColor = new Vector3[DungeonLighting.LightCount];
            ModelLighting.LightDirections = ArrayLightDirection;
            ModelLighting.LightColors = ArrayLightColor;
            ExcessLighting = new SceneLighting();
            ArrayExcessLightColor = new Vector3[DungeonLighting.LightCount];
            ExcessLighting.LightDirections = ArrayLightDirection;
            ExcessLighting.LightColors = ArrayExcessLightColor;
            DicExcessSample = new Dictionary<int, ModelMaterialSample>();
            HasExcessLight = false;
            DicNodeIndexByName = new Dictionary<string, int>();
            ListMotionDuration = new List<float>();
            ListBlendSample = new List<Animated3DModel.AnimationPoseSample>();
            DicNodeTurn = new Dictionary<int, System.Numerics.Matrix4x4>();
            DicUprightByBillboard = new Dictionary<int, bool>();
            ListFacingNodeIndex = new List<int>();
            DicMaterialIndexByNodeName = new Dictionary<string, List<int>>();
            SetSharedMaterialNodeName = new HashSet<string>();
            ListShrunkNodeIndex = new List<int>();
            DicHiddenSample = null;
            FrameColor = Vector3.One;
            MaterialCount = Root.LogicalMaterials.Count;
            ArrayMaterialName = new string[MaterialCount];
            for (int M = 0; M < MaterialCount; ++M)
            {
                ArrayMaterialName[M] = Root.LogicalMaterials[M].Name;
                if (ArrayMaterialName[M] == null)
                {
                    ArrayMaterialName[M] = string.Empty;
                }
            }

            DicColorSample = new Dictionary<int, ModelMaterialSample>();
            DicMaterialColor = new Dictionary<int, Vector3>();
            SetDepthMaterialIndex = new HashSet<int>();
            foreach (Material ActiveMaterial in Root.LogicalMaterials)
            {
                if (BrightSkyModelMetadata.IsBlendedWithDepth(ActiveMaterial))
                {
                    SetDepthMaterialIndex.Add(ActiveMaterial.LogicalIndex);
                }
            }

            // The model's armature orders its nodes as the scene walks them, each node before its children (SharpGLTF's ArmatureTemplate): the
            // file's order, unless a node was added under a root after another root (the explorer's GameCamera). Every node index here is the armature's.
            List<Node> ListSceneNode = GetSceneNodes(Root);
            ArrayRestLocal = new System.Numerics.Matrix4x4[ListSceneNode.Count];
            ArrayParentIndex = new int[ListSceneNode.Count];
            ListTopRestTranslation = new List<Vector3>();
            TopChainRestTranslation = Vector3.Zero;
            int TopChainDepth = int.MaxValue;
            for (int N = 0; N < ListSceneNode.Count; ++N)
            {
                Node SceneNode = ListSceneNode[N];
                ArrayRestLocal[N] = SceneNode.LocalMatrix;
                if (ModelBillboards.IsBillboard(SceneNode))
                {
                    DicUprightByBillboard.Add(N, ModelBillboards.IsUpright(SceneNode));
                }

                ArrayParentIndex[N] = -1;
                if (SceneNode.VisualParent != null)
                {
                    ArrayParentIndex[N] = ListSceneNode.IndexOf(SceneNode.VisualParent);
                }

                string ChainName = SceneNode.Name;
                if (ChainName != null && ChainName.StartsWith("chn"))
                {
                    int Depth = 0;
                    Node ActiveParent = SceneNode.VisualParent;
                    while (ActiveParent != null)
                    {
                        ++Depth;
                        ActiveParent = ActiveParent.VisualParent;
                    }

                    if (Depth < TopChainDepth)
                    {
                        TopChainDepth = Depth;
                        System.Numerics.Vector3 ChainTranslation = ArrayRestLocal[N].Translation;
                        TopChainRestTranslation = new Vector3(ChainTranslation.X, ChainTranslation.Y, ChainTranslation.Z);
                    }
                }

                Node TopParent = SceneNode.VisualParent;
                if (TopParent == null || TopParent.VisualParent == null)
                {
                    System.Numerics.Vector3 TopTranslation = ArrayRestLocal[N].Translation;
                    ListTopRestTranslation.Add(new Vector3(TopTranslation.X, TopTranslation.Y, TopTranslation.Z));
                }

                string NodeName = SceneNode.Name;
                if (NodeName != null && !DicNodeIndexByName.ContainsKey(NodeName))
                {
                    DicNodeIndexByName.Add(NodeName, N);
                }
            }

            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                if (ActiveNode.Name != null && !DicMaterialIndexByNodeName.ContainsKey(ActiveNode.Name))
                {
                    List<int> ListMaterialIndex = new List<int>();
                    AddNodeMaterials(ActiveNode, ListMaterialIndex);
                    DicMaterialIndexByNodeName.Add(ActiveNode.Name, ListMaterialIndex);
                }
            }

            Dictionary<int, int> DicMaterialNodeCount = new Dictionary<int, int>();
            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                CountNodeMaterials(ActiveNode, DicMaterialNodeCount, false);
            }

            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                if (ActiveNode.Name == null || SetSharedMaterialNodeName.Contains(ActiveNode.Name))
                {
                    continue;
                }

                Dictionary<int, int> DicSubtreeCount = new Dictionary<int, int>();
                CountNodeMaterials(ActiveNode, DicSubtreeCount, true);
                foreach (KeyValuePair<int, int> ActiveCount in DicSubtreeCount)
                {
                    if (ActiveCount.Value < DicMaterialNodeCount[ActiveCount.Key])
                    {
                        SetSharedMaterialNodeName.Add(ActiveNode.Name);
                        break;
                    }
                }
            }

            foreach (string MotionName in Model.AnimationNames)
            {
                ListMotionDuration.Add((float)Model.AnimationDuration(MotionName));
            }

            ListFieldOfViewCurve = new List<ICurveSampler<float>>();
            foreach (Animation LoadedAnimation in Root.LogicalAnimations)
            {
                ListFieldOfViewCurve.Add(GetFieldOfViewCurve(LoadedAnimation));
            }

            RestBox = GetRestBox(Root);

            bool HasSubtractivePart = false;
            foreach (Material ActiveMaterial in Root.LogicalMaterials)
            {
                if (BrightSkyModelMetadata.IsSubtractive(ActiveMaterial))
                {
                    HasSubtractivePart = true;
                }
            }

            if (HasSubtractivePart)
            {
                DicSubtractiveHiddenSample = new Dictionary<int, ModelMaterialSample>();
                DicSubtractiveOnlySample = new Dictionary<int, ModelMaterialSample>();
                foreach (Material ActiveMaterial in Root.LogicalMaterials)
                {
                    if (BrightSkyModelMetadata.IsSubtractive(ActiveMaterial))
                    {
                        DicSubtractiveHiddenSample.Add(ActiveMaterial.LogicalIndex, new ModelMaterialSample(0f));
                        DicSubtractiveOnlySample.Add(ActiveMaterial.LogicalIndex, new ModelMaterialSample(null, Vector2.Zero, 1f, true));
                    }
                    else
                    {
                        DicSubtractiveOnlySample.Add(ActiveMaterial.LogicalIndex, new ModelMaterialSample(0f));
                    }
                }

                SubtractiveInversion = new ScreenInversion(g);
            }
        }

        private static List<ModelRoot> LoadMotions(List<string> ListMotionPath)
        {
            List<ModelRoot> ListMotionRoot = new List<ModelRoot>();
            foreach (string MotionPath in ListMotionPath)
            {
                ListMotionRoot.Add(MapFrameCodes.Load(MotionPath));
            }

            return ListMotionRoot;
        }

        private static void AddNodeMaterials(Node ActiveNode, List<int> ListMaterialIndex)
        {
            if (ActiveNode.Mesh != null)
            {
                foreach (MeshPrimitive ActivePrimitive in ActiveNode.Mesh.Primitives)
                {
                    if (ActivePrimitive.Material != null && !ListMaterialIndex.Contains(ActivePrimitive.Material.LogicalIndex))
                    {
                        ListMaterialIndex.Add(ActivePrimitive.Material.LogicalIndex);
                    }
                }
            }

            foreach (Node ChildNode in ActiveNode.VisualChildren)
            {
                AddNodeMaterials(ChildNode, ListMaterialIndex);
            }
        }

        /// <summary>
        /// Counts, for each material, the nodes whose own mesh uses it: the node alone, or with the nodes under it.
        /// </summary>
        private static void CountNodeMaterials(Node ActiveNode, Dictionary<int, int> DicMaterialNodeCount, bool IsWithChildren)
        {
            if (ActiveNode.Mesh != null)
            {
                List<int> ListMaterialIndex = new List<int>();
                foreach (MeshPrimitive ActivePrimitive in ActiveNode.Mesh.Primitives)
                {
                    if (ActivePrimitive.Material != null && !ListMaterialIndex.Contains(ActivePrimitive.Material.LogicalIndex))
                    {
                        ListMaterialIndex.Add(ActivePrimitive.Material.LogicalIndex);
                    }
                }

                foreach (int MaterialIndex in ListMaterialIndex)
                {
                    int Count;
                    DicMaterialNodeCount.TryGetValue(MaterialIndex, out Count);
                    DicMaterialNodeCount[MaterialIndex] = Count + 1;
                }
            }

            if (!IsWithChildren)
            {
                return;
            }

            foreach (Node ChildNode in ActiveNode.VisualChildren)
            {
                CountNodeMaterials(ChildNode, DicMaterialNodeCount, true);
            }
        }

        /// <summary>
        /// _OBJ_DRAW: the next draws leave out the meshes of these nodes and of the nodes under them, by their materials, which the game's
        /// models mostly give each part; a node sharing a material with the rest of the model is shrunk to nothing instead. An empty list
        /// shows the whole model again.
        /// </summary>
        public void SetHiddenNodes(List<string> ListHiddenNode)
        {
            DicHiddenSample = null;
            ShowShrunkNodes();
            foreach (string HiddenNode in ListHiddenNode)
            {
                int NodeIndex;
                if (SetSharedMaterialNodeName.Contains(HiddenNode) && DicNodeIndexByName.TryGetValue(HiddenNode, out NodeIndex))
                {
                    DicNodeTurn[NodeIndex] = System.Numerics.Matrix4x4.CreateScale(0f);
                    ListShrunkNodeIndex.Add(NodeIndex);
                    Model.SetNodeTurns(DicNodeTurn);
                    continue;
                }

                List<int> ListMaterialIndex;
                if (!DicMaterialIndexByNodeName.TryGetValue(HiddenNode, out ListMaterialIndex))
                {
                    continue;
                }

                if (DicHiddenSample == null)
                {
                    DicHiddenSample = new Dictionary<int, ModelMaterialSample>();
                }

                foreach (int MaterialIndex in ListMaterialIndex)
                {
                    DicHiddenSample[MaterialIndex] = new ModelMaterialSample(0f);
                }
            }
        }

        public void ShowAllNodes()
        {
            DicHiddenSample = null;
            ShowShrunkNodes();
        }

        private void ShowShrunkNodes()
        {
            if (ListShrunkNodeIndex.Count == 0)
            {
                return;
            }

            foreach (int NodeIndex in ListShrunkNodeIndex)
            {
                DicNodeTurn.Remove(NodeIndex);
            }

            ListShrunkNodeIndex.Clear();
            if (DicNodeTurn.Count == 0)
            {
                Model.SetNodeTurns(null);
            }
            else
            {
                Model.SetNodeTurns(DicNodeTurn);
            }
        }

        /// <summary>
        /// The frame colour attribute (SetAttrParam with MG_FRAME_ATTR_COLOR), 128 full: it multiplies the model's colours, unlit parts included,
        /// until it is set again. The engine stops a colour at 1, so it can only darken or tint.
        /// </summary>
        public void SetColor(Vector3 Color)
        {
            FrameColor = Color / FullIntensity;
        }

        /// <summary>
        /// The same for one frame alone, 128 full, on the materials it and the frames under it wear. Nothing for a frame the model lacks.
        /// </summary>
        public void SetNodeColor(string NodeName, Vector3 Color)
        {
            List<int> ListMaterialIndex;
            if (!DicMaterialIndexByNodeName.TryGetValue(NodeName, out ListMaterialIndex))
            {
                return;
            }

            foreach (int MaterialIndex in ListMaterialIndex)
            {
                DicMaterialColor[MaterialIndex] = Color / FullIntensity;
            }
        }

        /// <summary>
        /// The vertical field of view, in radians, the motion's camera keys give at that time, or NoFieldOfView.
        /// </summary>
        public float GetCameraFieldOfView(int Motion, float Seconds)
        {
            if (Motion < 0 || Motion >= ListFieldOfViewCurve.Count || ListFieldOfViewCurve[Motion] == null)
            {
                return NoFieldOfView;
            }

            return ListFieldOfViewCurve[Motion].GetPoint(Seconds);
        }

        /// <summary>
        /// The curve of the field of view a motion's camera keys, or null.
        /// </summary>
        public static ICurveSampler<float> GetFieldOfViewCurve(Animation LoadedAnimation)
        {
            foreach (AnimationChannel ActiveChannel in LoadedAnimation.Channels)
            {
                string PointerPath = ActiveChannel.TargetPointerPath;
                if (PointerPath == null || !PointerPath.EndsWith(FieldOfViewPointerEnd))
                {
                    continue;
                }

                IAnimationSampler<float> FieldOfViewSampler = ActiveChannel.GetSamplerOrNull<float>();
                if (FieldOfViewSampler != null)
                {
                    return FieldOfViewSampler.CreateCurveSampler(true);
                }
            }

            return null;
        }

        public float GetMotionDuration(int Motion)
        {
            if (Motion < 0 || Motion >= ListMotionDuration.Count)
            {
                return 0f;
            }

            return ListMotionDuration[Motion];
        }

        /// <summary>
        /// Shows the motion at the given time. A looping motion wraps around its duration.
        /// </summary>
        public void Pose(int Motion, float Seconds, bool IsLooping)
        {
            if (Motion < 0 || Motion >= ListMotionDuration.Count)
            {
                return;
            }

            float Duration = ListMotionDuration[Motion];
            if (IsLooping && Duration > 0f)
            {
                Seconds = Seconds % Duration;
            }

            if (Seconds < 0f)
            {
                Seconds = 0f;
            }

            Model.PlayAnimation(Motion);
            Model.SetAnimationSeconds(Seconds);
        }

        /// <summary>
        /// Shows a pose between two motions (SetMotionEX while blending): each frame turns from the first pose toward the second by Weight,
        /// from 0 (the first pose) to 1 (the second).
        /// </summary>
        public void PoseBlend(int FromMotion, float FromSeconds, int ToMotion, float ToSeconds, float Weight)
        {
            if (FromMotion < 0 || FromMotion >= ListMotionDuration.Count)
            {
                Pose(ToMotion, ToSeconds, false);
                return;
            }

            if (ToMotion < 0 || ToMotion >= ListMotionDuration.Count)
            {
                return;
            }

            ListBlendSample.Clear();
            ListBlendSample.Add(new Animated3DModel.AnimationPoseSample(Model.AnimationNames[FromMotion], GetClampedSeconds(FromMotion, FromSeconds), 1f));
            ListBlendSample.Add(new Animated3DModel.AnimationPoseSample(Model.AnimationNames[ToMotion], GetClampedSeconds(ToMotion, ToSeconds), Weight));
            Model.SetAnimationPoseSequence(ListBlendSample);
        }

        /// <summary>
        /// Shows the pose of an edited scene: each step blends into the ones before it. Without a step, the pose of the file.
        /// </summary>
        public void PoseSequence(List<EditedScenePose> ListPose)
        {
            ListBlendSample.Clear();
            foreach (EditedScenePose ActivePose in ListPose)
            {
                if (ActivePose.Motion >= 0 && ActivePose.Motion < ListMotionDuration.Count)
                {
                    ListBlendSample.Add(new Animated3DModel.AnimationPoseSample(Model.AnimationNames[ActivePose.Motion],
                        GetClampedSeconds(ActivePose.Motion, ActivePose.Seconds), ActivePose.Weight));
                }
            }

            if (ListBlendSample.Count > 1)
            {
                Model.SetAnimationPoseSequence(ListBlendSample);
            }
            else if (ListBlendSample.Count == 1)
            {
                Model.PlayAnimation(ListBlendSample[0].Clip);
                Model.SetAnimationSeconds(ListBlendSample[0].Seconds);
            }
            else
            {
                Model.StopAnimation();
                Model.SetAnimationSeconds(0d);
            }
        }

        private float GetClampedSeconds(int Motion, float Seconds)
        {
            if (Seconds > ListMotionDuration[Motion])
            {
                return ListMotionDuration[Motion];
            }

            if (Seconds < 0f)
            {
                return 0f;
            }

            return Seconds;
        }

        /// <summary>
        /// Turns a frame about its own Z axis on top of the motion (sceVu0RotMatrixZ, then the frame's matrix), until set again; 0 takes
        /// the turn away. Nothing happens for a frame the model lacks.
        /// </summary>
        public void SetNodeTurnZ(string NodeName, float Angle)
        {
            SetNodeTurn(NodeName, Angle, System.Numerics.Matrix4x4.CreateRotationZ(Angle));
        }

        /// <summary>
        /// As SetNodeTurnZ about the frame's X axis (the ridepod bike's "katamuki" pitched to the slope).
        /// </summary>
        public void SetNodeTurnX(string NodeName, float Angle)
        {
            SetNodeTurn(NodeName, Angle, System.Numerics.Matrix4x4.CreateRotationX(Angle));
        }

        /// <summary>
        /// As SetNodeTurnZ about the frame's Y axis (the ridepod flyer's propellers).
        /// </summary>
        public void SetNodeTurnY(string NodeName, float Angle)
        {
            SetNodeTurn(NodeName, Angle, System.Numerics.Matrix4x4.CreateRotationY(Angle));
        }

        private void SetNodeTurn(string NodeName, float Angle, System.Numerics.Matrix4x4 Turn)
        {
            int NodeIndex;
            if (!DicNodeIndexByName.TryGetValue(NodeName, out NodeIndex))
            {
                return;
            }

            if (Angle == 0f)
            {
                if (!DicNodeTurn.Remove(NodeIndex))
                {
                    return;
                }
            }
            else
            {
                DicNodeTurn[NodeIndex] = Turn;
            }

            if (DicNodeTurn.Count == 0)
            {
                Model.SetNodeTurns(null);
            }
            else
            {
                Model.SetNodeTurns(DicNodeTurn);
            }
        }

        /// <summary>
        /// GetBBoardMatrix: the frames with a billboard code turned toward the camera, for the model posed and about to be drawn at World.
        /// </summary>
        private void FaceCamera(Matrix World, Matrix View)
        {
            if (DicUprightByBillboard.Count == 0)
            {
                return;
            }

            Vector3 Eye = Matrix.Invert(View).Translation;
            Dictionary<int, System.Numerics.Matrix4x4> DicFacingTurn = new Dictionary<int, System.Numerics.Matrix4x4>();
            foreach (KeyValuePair<int, bool> ActiveBillboard in DicUprightByBillboard)
            {
                Matrix NodeWorld = GetNodeMatrix(ActiveBillboard.Key) * World;
                System.Numerics.Matrix4x4 InverseWorld;
                if (!DicNodeTurn.ContainsKey(ActiveBillboard.Key) && System.Numerics.Matrix4x4.Invert(NodeWorld.ToNumerics(), out InverseWorld))
                {
                    DicFacingTurn.Add(ActiveBillboard.Key, ModelBillboards.GetFacingWorld(NodeWorld, Eye, ActiveBillboard.Value).ToNumerics() * InverseWorld);
                }
            }

            foreach (KeyValuePair<int, System.Numerics.Matrix4x4> ActiveTurn in DicFacingTurn)
            {
                DicNodeTurn.Add(ActiveTurn.Key, ActiveTurn.Value);
                ListFacingNodeIndex.Add(ActiveTurn.Key);
            }

            Model.SetNodeTurns(DicNodeTurn);
        }

        /// <summary>
        /// Takes the turns of FaceCamera away once the model is drawn, so that they never count as turns put on the frames.
        /// </summary>
        private void LeaveCamera()
        {
            if (ListFacingNodeIndex.Count == 0)
            {
                return;
            }

            foreach (int FacingNodeIndex in ListFacingNodeIndex)
            {
                DicNodeTurn.Remove(FacingNodeIndex);
            }

            ListFacingNodeIndex.Clear();
            if (DicNodeTurn.Count == 0)
            {
                Model.SetNodeTurns(null);
            }
            else
            {
                Model.SetNodeTurns(DicNodeTurn);
            }
        }

        /// <summary>
        /// ObjAnimePlay's SetRotType(2) and SetRotation(x, y, z): a frame turned about X, then Y, then Z about its own origin on top of the
        /// motion; no turn takes it away.
        /// </summary>
        public void SetNodeTurn(string NodeName, Vector3 Rotation)
        {
            System.Numerics.Matrix4x4 Turn = System.Numerics.Matrix4x4.CreateRotationX(Rotation.X) * System.Numerics.Matrix4x4.CreateRotationY(Rotation.Y)
                * System.Numerics.Matrix4x4.CreateRotationZ(Rotation.Z);
            float Angle = 0f;
            if (Rotation != Vector3.Zero)
            {
                Angle = 1f;
            }

            SetNodeTurn(NodeName, Angle, Turn);
        }

        /// <summary>
        /// Takes away the turn put on a frame on top of the motion. Nothing for a frame the model lacks or that has none.
        /// </summary>
        public void ClearNodeTurn(string NodeName)
        {
            SetNodeTurn(NodeName, 0f, System.Numerics.Matrix4x4.Identity);
        }

        /// <summary>
        /// LookAt with FRAME_CONSTRAINT_X on a frame as the motion posed it: ModelTarget is in the model's space. Nothing for a frame the
        /// model lacks.
        /// </summary>
        public void SetNodeLook(string NodeName, Vector3 ModelTarget)
        {
            int NodeIndex;
            if (!DicNodeIndexByName.TryGetValue(NodeName, out NodeIndex))
            {
                return;
            }

            ClearNodeTurn(NodeName);
            System.Numerics.Matrix4x4 NodeMatrix = ToNumerics(Model.GetNodeModelTransform(NodeIndex));
            System.Numerics.Matrix4x4 ParentMatrix = System.Numerics.Matrix4x4.Identity;
            if (ArrayParentIndex[NodeIndex] >= 0)
            {
                ParentMatrix = ToNumerics(Model.GetNodeModelTransform(ArrayParentIndex[NodeIndex]));
            }

            System.Numerics.Matrix4x4 InverseParent;
            if (!System.Numerics.Matrix4x4.Invert(ParentMatrix, out InverseParent))
            {
                return;
            }

            System.Numerics.Matrix4x4 Turn = GetLookTurn(NodeMatrix * InverseParent, ParentMatrix, new System.Numerics.Vector3(ModelTarget.X, ModelTarget.Y, ModelTarget.Z));
            if (Turn.IsIdentity)
            {
                return;
            }

            DicNodeTurn[NodeIndex] = Turn;
            Model.SetNodeTurns(DicNodeTurn);
        }

        /// <summary>
        /// LookAt (gameutil.cpp) with FRAME_CONSTRAINT_X, as the turn SetNodeTurns puts before a frame's own matrix Local, Parent being its
        /// parent's matrix in the same space as Target. The way to the target is taken from the parent's origin along the parent's axes. The
        /// frame's X axis is tilted about the side (axis x way) by the angle between the way and the plane across the axis, 45 degrees at
        /// most, so that it stands across the way; the tilt turns about the parent's origin. Nothing when the target sits on the origin or
        /// the axis already stands across the way (cosine 0.99999 or more).
        /// </summary>
        public static System.Numerics.Matrix4x4 GetLookTurn(System.Numerics.Matrix4x4 Local, System.Numerics.Matrix4x4 Parent, System.Numerics.Vector3 Target)
        {
            System.Numerics.Vector3 Delta = Target - Parent.Translation;
            System.Numerics.Vector3 InParent = new System.Numerics.Vector3(
                System.Numerics.Vector3.Dot(Delta, new System.Numerics.Vector3(Parent.M11, Parent.M12, Parent.M13)),
                System.Numerics.Vector3.Dot(Delta, new System.Numerics.Vector3(Parent.M21, Parent.M22, Parent.M23)),
                System.Numerics.Vector3.Dot(Delta, new System.Numerics.Vector3(Parent.M31, Parent.M32, Parent.M33)));

            if (InParent.Length() <= LookMinimumDistance)
            {
                return System.Numerics.Matrix4x4.Identity;
            }

            System.Numerics.Vector3 Direction = System.Numerics.Vector3.Normalize(InParent);
            System.Numerics.Vector3 Axis = System.Numerics.Vector3.Normalize(new System.Numerics.Vector3(Local.M11, Local.M12, Local.M13));
            System.Numerics.Vector3 Side = System.Numerics.Vector3.Normalize(System.Numerics.Vector3.Cross(Axis, Direction));
            System.Numerics.Vector3 Plane = System.Numerics.Vector3.Normalize(System.Numerics.Vector3.Cross(Side, Axis));
            float Cosine = System.Numerics.Vector3.Dot(Direction, Plane);
            if (!(Cosine < LookStraightCosine))
            {
                return System.Numerics.Matrix4x4.Identity;
            }

            float Angle = Math.Min((float)Math.Acos(Cosine), LookMaximumAngle);
            if (System.Numerics.Vector3.Dot(Axis, Direction) >= 0f)
            {
                Angle = -Angle;
            }

            System.Numerics.Matrix4x4 InverseLocal;
            if (!System.Numerics.Matrix4x4.Invert(Local, out InverseLocal))
            {
                return System.Numerics.Matrix4x4.Identity;
            }

            return Local * System.Numerics.Matrix4x4.CreateFromAxisAngle(Side, Angle) * InverseLocal;
        }

        private static System.Numerics.Matrix4x4 ToNumerics(Matrix Transform)
        {
            return new System.Numerics.Matrix4x4(Transform.M11, Transform.M12, Transform.M13, Transform.M14, Transform.M21, Transform.M22,
                Transform.M23, Transform.M24, Transform.M31, Transform.M32, Transform.M33, Transform.M34, Transform.M41, Transform.M42, Transform.M43,
                Transform.M44);
        }

        /// <summary>
        /// mgCFrame::SetPosition and SetRotation of a frame the game moves itself (a broken stone's pieces): its local matrix becomes Transform
        /// on top of its own, until the model is posed by a motion that keys it. Nothing for a frame the model lacks. A model without motions is
        /// posed again only when a node is read: call ApplyNodeTransforms once its frames are set.
        /// </summary>
        public void SetNodeTransform(string NodeName, Matrix Transform)
        {
            int NodeIndex;
            if (!DicNodeIndexByName.TryGetValue(NodeName, out NodeIndex))
            {
                return;
            }

            DicNodeTurn[NodeIndex] = new System.Numerics.Matrix4x4(Transform.M11, Transform.M12, Transform.M13, Transform.M14, Transform.M21, Transform.M22,
                Transform.M23, Transform.M24, Transform.M31, Transform.M32, Transform.M33, Transform.M34, Transform.M41, Transform.M42, Transform.M43,
                Transform.M44);
            Model.SetNodeTurns(DicNodeTurn);
        }

        /// <summary>
        /// The pose of a model without motions built again with the frames SetNodeTransform moved (reading a node poses it).
        /// </summary>
        public void ApplyNodeTransforms()
        {
            Model.GetNodeModelTransform(0);
        }

        /// <summary>
        /// mgCFrame::SetTransMatrix of one frame with another's: the moved frame takes the place frame's own matrix of the file from now on
        /// (SetupRobo: the arm's "ude" set to its frame for the body's type). Only for a frame its motions leave alone; nothing happens for a
        /// frame the model lacks.
        /// </summary>
        public void SetNodePlace(string MovedNodeName, string PlaceNodeName)
        {
            int MovedIndex;
            int PlaceIndex;
            if (!DicNodeIndexByName.TryGetValue(MovedNodeName, out MovedIndex) || !DicNodeIndexByName.TryGetValue(PlaceNodeName, out PlaceIndex))
            {
                return;
            }

            System.Numerics.Matrix4x4 InverseMoved;
            if (!System.Numerics.Matrix4x4.Invert(ArrayRestLocal[MovedIndex], out InverseMoved))
            {
                return;
            }

            // The frame's matrix becomes turn * moved, so the turn is place * inverse(moved).
            DicNodeTurn[MovedIndex] = ArrayRestLocal[PlaceIndex] * InverseMoved;
            Model.SetNodeTurns(DicNodeTurn);
        }

        /// <summary>
        /// A node's own offset in the file, or zero for a node the model lacks.
        /// </summary>
        public Vector3 GetRestTranslation(string NodeName)
        {
            int NodeIndex;
            if (!DicNodeIndexByName.TryGetValue(NodeName, out NodeIndex))
            {
                return Vector3.Zero;
            }

            System.Numerics.Vector3 RestTranslation = ArrayRestLocal[NodeIndex].Translation;
            return new Vector3(RestTranslation.X, RestTranslation.Y, RestTranslation.Z);
        }

        /// <summary>
        /// Whether a node at the top of the model has that own offset in the file (within a hundredth).
        /// </summary>
        public bool HasTopRestTranslation(Vector3 Translation)
        {
            foreach (Vector3 TopTranslation in ListTopRestTranslation)
            {
                if (Vector3.Distance(TopTranslation, Translation) < 0.01f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The rest translation of the model's first chain joint (the shallowest node named chn...), or zero without one: a ridepod arm keeps
        /// there a copy of the legs' joint it hangs from.
        /// </summary>
        public Vector3 GetTopChainRestTranslation()
        {
            return TopChainRestTranslation;
        }

        public bool HasNode(string NodeName)
        {
            return DicNodeIndexByName.ContainsKey(NodeName);
        }

        /// <summary>
        /// The node a frame of the game names, by its name before "__" (a sky's "sora1" for sora1__ca01), or empty when the model has none.
        /// </summary>
        public string FindNodeName(string FrameName)
        {
            foreach (string NodeName in DicNodeIndexByName.Keys)
            {
                if (DungeonCollisionMesh.GetBaseName(NodeName) == FrameName)
                {
                    return NodeName;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// The node a Dark Cloud 2 script names without its drawing codes (light for light--c0appz0n1), or the name itself when the model has none.
        /// </summary>
        public string FindCodedNodeName(string FrameName)
        {
            if (DicNodeIndexByName.ContainsKey(FrameName))
            {
                return FrameName;
            }

            foreach (string NodeName in DicNodeIndexByName.Keys)
            {
                if (NodeName.StartsWith(FrameName + MapFrameCodes.GridCodeSeparator, StringComparison.Ordinal))
                {
                    return NodeName;
                }
            }

            return FrameName;
        }

        /// <summary>
        /// The scene's nodes as the armature walks them: each root in turn, each node before its children, in their order.
        /// </summary>
        public static List<Node> GetSceneNodes(ModelRoot Root)
        {
            List<Node> ListSceneNode = new List<Node>();
            List<Node> ListPending = new List<Node>();
            foreach (Node ActiveRoot in Root.DefaultScene.VisualChildren)
            {
                ListPending.Add(ActiveRoot);
            }

            ListPending.Reverse();
            while (ListPending.Count > 0)
            {
                Node ActiveNode = ListPending[ListPending.Count - 1];
                ListPending.RemoveAt(ListPending.Count - 1);
                ListSceneNode.Add(ActiveNode);
                List<Node> ListChild = new List<Node>(ActiveNode.VisualChildren);
                for (int C = ListChild.Count - 1; C >= 0; --C)
                {
                    ListPending.Add(ListChild[C]);
                }
            }

            return ListSceneNode;
        }

        /// <summary>
        /// The model's nodes, in the armature's order, and the parent of each (-1 for a root).
        /// </summary>
        public int NodeCount
        {
            get
            {
                return ArrayParentIndex.Length;
            }
        }

        /// <summary>
        /// The place of a node in that order, or -1 when the model has none of its name.
        /// </summary>
        public int GetNodeIndex(string NodeName)
        {
            int NodeIndex;
            if (!DicNodeIndexByName.TryGetValue(NodeName, out NodeIndex))
            {
                return -1;
            }

            return NodeIndex;
        }

        public int GetNodeParent(int NodeIndex)
        {
            return ArrayParentIndex[NodeIndex];
        }

        /// <summary>
        /// The node's matrix in the model's space for the current pose, or the identity when the model has no such node.
        /// </summary>
        public Matrix GetNodeMatrix(int NodeIndex)
        {
            return Model.GetNodeModelTransform(NodeIndex);
        }

        /// <summary>
        /// The node's matrix in the model's space as the file has it, before any motion.
        /// </summary>
        public Matrix GetRestNodeMatrix(int NodeIndex)
        {
            System.Numerics.Matrix4x4 RestMatrix = ArrayRestLocal[NodeIndex];
            for (int N = ArrayParentIndex[NodeIndex]; N >= 0; N = ArrayParentIndex[N])
            {
                RestMatrix *= ArrayRestLocal[N];
            }

            return ShadowMesh.ToXna(RestMatrix);
        }

        /// <summary>
        /// The materials that wear the picture, whatever their draw mode.
        /// </summary>
        public List<int> GetPictureMaterials(string PictureName)
        {
            return GetPictureMaterials(ArrayMaterialName, PictureName);
        }

        public static List<int> GetPictureMaterials(string[] ArrayMaterialName, string PictureName)
        {
            List<int> ListMaterialIndex = new List<int>();
            for (int M = 0; M < ArrayMaterialName.Length; ++M)
            {
                if (ArrayMaterialName[M] == PictureName || ArrayMaterialName[M].StartsWith(PictureName + "@"))
                {
                    ListMaterialIndex.Add(M);
                }
            }

            return ListMaterialIndex;
        }

        /// <summary>
        /// Textures drawn in place of the materials' own until the next call; null gives them back. The caller keeps them.
        /// </summary>
        public void SetMaterialTextures(IReadOnlyDictionary<int, Texture2D> DicTexture)
        {
            DicMaterialTexture = DicTexture;
            Model.SetMaterialTextures(DicTexture);
        }

        public Matrix GetNodeMatrix(string NodeName)
        {
            int NodeIndex;
            if (DicNodeIndexByName.TryGetValue(NodeName, out NodeIndex))
            {
                return Model.GetNodeModelTransform(NodeIndex);
            }

            // SearchFrame compares names up to the codes of how a frame is drawn ("cam1--v0").
            foreach (KeyValuePair<string, int> ActiveNode in DicNodeIndexByName)
            {
                if (ActiveNode.Key.StartsWith(NodeName + MapFrameCodes.GridCodeSeparator, StringComparison.Ordinal))
                {
                    return Model.GetNodeModelTransform(ActiveNode.Value);
                }
            }

            return Matrix.Identity;
        }

        /// <summary>
        /// Lights the model as the game lights a character (CCharacter::Draw, MGSetPLight, MGSetAmbient): its colours times the ambient light
        /// plus each light by how much a surface faces it, on the PS2's scale. The lights' directions are turned into the model's own space by
        /// the inverse of World. The PS2 can brighten a colour up to twice, which the model's colours cannot: they stop at their own. So that a
        /// flash or an ailment brighter than that still shows its hue, an ambient light past 128 on a channel scales the whole light down by it.
        /// The scene's bright rate then multiplies the whole light, as DngMainDraw does with the map's light info; past 1 the part of the light
        /// over full is kept for the second draw (see ExcessLighting).
        /// </summary>
        public void SetLighting(DungeonLighting Lighting, Vector3 Ambient, Matrix World)
        {
            float Scale = GetLightScale(Ambient);
            if (IsLitAsGame)
            {
                Scale = 1f / FullIntensity;
            }

            Matrix ToModel = Matrix.Invert(World);

            for (int L = 0; L < DungeonLighting.LightCount; ++L)
            {
                Vector3 Direction = Vector3.TransformNormal(Lighting.ArrayLightDirection[L], ToModel);
                if (Direction.LengthSquared() > 0f)
                {
                    Direction.Normalize();
                }

                ArrayLightDirection[L] = new Vector4(Direction, 0f);
                ArrayWorldLightDirection[L] = Lighting.ArrayLightDirection[L];
                ArrayLightColor[L] = Lighting.ArrayLightColor[L] * Scale * Lighting.BrightRate;
            }

            ModelLighting.Ambient = Ambient * Scale * Lighting.BrightRate;
            Model.Lighting = ModelLighting;
            IsLit = true;
            HasExcessLight = Lighting.BrightRate > 1f || (IsLitAsGame && Lighting.CanPassFull(Ambient));
            if (!HasExcessLight)
            {
                return;
            }

            for (int L = 0; L < DungeonLighting.LightCount; ++L)
            {
                ArrayExcessLightColor[L] = ArrayLightColor[L];
            }

            ExcessLighting.Ambient = ModelLighting.Ambient - Vector3.One;
        }

        /// <summary>
        /// What turns the game's light into the model's: 1 over 128, or over the ambient's brightest channel past 128.
        /// </summary>
        public static float GetLightScale(Vector3 Ambient)
        {
            return 1f / MathHelper.Max(FullIntensity, MathHelper.Max(Ambient.X, MathHelper.Max(Ambient.Y, Ambient.Z)));
        }

        /// <summary>
        /// The model shows its own colours, unlit.
        /// </summary>
        public void SetUnlit()
        {
            Model.Lighting = SceneLighting.Unlit;
            IsLit = false;
            HasExcessLight = false;
        }

        public bool HasCloths
        {
            get
            {
                return Cloths != null;
            }
        }

        /// <summary>
        /// Draws the cloths alone, for the preview of the scene editor, which poses and draws the model itself: with the lights Lighting comes from,
        /// and without those of the materials the scene hides.
        /// </summary>
        public void DrawClothsAlone(GraphicsDevice g, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Matrix World, float Opacity,
            SceneLighting Lighting, DungeonLighting WorldLighting, Dictionary<int, ModelMaterialSample> DicSceneSample, bool IsAdded)
        {
            Dictionary<int, ModelMaterialSample> DicSceneHiddenSample = new Dictionary<int, ModelMaterialSample>();
            foreach (KeyValuePair<int, ModelMaterialSample> ActiveSample in DicSceneSample)
            {
                if (ActiveSample.Value.ReplaceOpacity && ActiveSample.Value.Opacity <= 0f)
                {
                    DicSceneHiddenSample.Add(ActiveSample.Key, ActiveSample.Value);
                }
            }

            DicHiddenSample = DicSceneHiddenSample;
            for (int L = 0; L < DungeonLighting.LightCount; ++L)
            {
                ArrayWorldLightDirection[L] = WorldLighting.ArrayLightDirection[L];
            }

            DrawCloths(g, ModelEffect, View, Projection, World, Opacity, Lighting, IsAdded);
        }

        /// <summary>
        /// CCharacter::ClothStep(0): one tick of the cloths on the pose shown, at the character's place World.
        /// </summary>
        public void StepCloths(Matrix World, DungeonWind Wind, bool HasFloor, float FloorHeight)
        {
            if (Cloths != null)
            {
                Cloths.Step(World, Wind, HasFloor, FloorHeight);
            }
        }

        /// <summary>
        /// CCharacter::ClothStep(-1): the cloths at rest on the pose shown.
        /// </summary>
        public void ClearCloths(Matrix World)
        {
            if (Cloths != null)
            {
                Cloths.Clear(World);
            }
        }

        /// <summary>
        /// The cloths start over from rest at their next step, for a character that was away.
        /// </summary>
        public void ForgetCloths()
        {
            if (Cloths != null)
            {
                Cloths.Forget();
            }
        }

        /// <summary>
        /// The cloths go on from those of another model of the character.
        /// </summary>
        public void TakeCloths(CharacterModel Other)
        {
            if (Cloths != null && Other.Cloths != null && Other != this)
            {
                Cloths.Take(Other.Cloths);
            }
        }

        /// <summary>
        /// Whether SetHiddenNodes leaves out a node wearing that material, itself or with a node it hangs from.
        /// </summary>
        public bool IsNodeHidden(string NodeName, int MaterialIndex)
        {
            if (DicHiddenSample != null && DicHiddenSample.ContainsKey(MaterialIndex))
            {
                return true;
            }

            int ActiveNode = GetNodeIndex(NodeName);
            while (ActiveNode >= 0)
            {
                if (ListShrunkNodeIndex.Contains(ActiveNode))
                {
                    return true;
                }

                ActiveNode = ArrayParentIndex[ActiveNode];
            }

            return false;
        }

        /// <summary>
        /// The colour SetColor and SetNodeColor give a material.
        /// </summary>
        public Vector3 GetShownColor(int MaterialIndex)
        {
            Vector3 MaterialColor;
            if (DicMaterialColor.TryGetValue(MaterialIndex, out MaterialColor))
            {
                return FrameColor * MaterialColor;
            }

            return FrameColor;
        }

        /// <summary>
        /// The picture SetMaterialTextures puts on a material, or its own.
        /// </summary>
        public Texture2D GetShownTexture(int MaterialIndex, Texture2D OwnTexture)
        {
            Texture2D ShownTexture;
            if (DicMaterialTexture != null && DicMaterialTexture.TryGetValue(MaterialIndex, out ShownTexture))
            {
                return ShownTexture;
            }

            return OwnTexture;
        }

        private void DrawCloths(GraphicsDevice g, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Matrix World, float Opacity,
            SceneLighting ClothLighting, bool IsAdded)
        {
            if (Cloths != null && Opacity > 0f)
            {
                Cloths.Draw(g, ModelEffect, View, Projection, World, Opacity, ClothLighting, ArrayWorldLightDirection, IsAdded);
            }
        }

        /// <summary>
        /// The box of the meshes' positions placed by their nodes' world matrices, or an empty box at the origin.
        /// </summary>
        private static BoundingBox GetRestBox(ModelRoot Root)
        {
            Vector3 Minimum = new Vector3(float.MaxValue);
            Vector3 Maximum = new Vector3(float.MinValue);
            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                if (ActiveNode.Mesh == null)
                {
                    continue;
                }

                System.Numerics.Matrix4x4 NodeWorld = ActiveNode.WorldMatrix;
                foreach (MeshPrimitive ActivePrimitive in ActiveNode.Mesh.Primitives)
                {
                    Accessor PositionAccessor = ActivePrimitive.GetVertexAccessor("POSITION");
                    if (PositionAccessor == null)
                    {
                        continue;
                    }

                    foreach (System.Numerics.Vector3 Position in PositionAccessor.AsVector3Array())
                    {
                        System.Numerics.Vector3 Placed = System.Numerics.Vector3.Transform(Position, NodeWorld);
                        Vector3 Point = new Vector3(Placed.X, Placed.Y, Placed.Z);
                        Minimum = Vector3.Min(Minimum, Point);
                        Maximum = Vector3.Max(Maximum, Point);
                    }
                }
            }

            if (Minimum.X > Maximum.X)
            {
                return new BoundingBox(Vector3.Zero, Vector3.Zero);
            }

            return new BoundingBox(Minimum, Maximum);
        }

        /// <summary>
        /// Frees the model's buffers and textures.
        /// </summary>
        public void Dispose()
        {
            Model.Dispose();
            if (Cloths != null)
            {
                Cloths.Dispose();
            }

            if (SubtractiveInversion != null)
            {
                SubtractiveInversion.Dispose();
            }
        }

        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Matrix World, float Opacity)
        {
            FaceCamera(World, View);
            DrawFacing(g, gameTime, ModelEffect, View, Projection, World, Opacity);
            LeaveCamera();
        }

        /// <summary>
        /// The game subtracts some parts from the screen (aNN), which the engine cannot: the model is drawn without them, then they alone are
        /// added to the inverted screen, which is inverted back (see ScreenInversion).
        /// </summary>
        private void DrawFacing(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Matrix World, float Opacity)
        {
            if (SubtractiveInversion == null)
            {
                ShowSamples(GetColoredSamples(DicHiddenSample));
                Model.Draw(g, gameTime, ModelEffect, View, Projection, World, Opacity);

                SceneLighting ClothLighting = null;
                if (IsLit)
                {
                    ClothLighting = ModelLighting;
                }

                DrawCloths(g, ModelEffect, View, Projection, World, Opacity, ClothLighting, false);
                DrawExcessLight(g, gameTime, ModelEffect, View, Projection, World, Opacity);
                return;
            }

            if (Opacity <= 0f)
            {
                return;
            }

            ShowSamples(GetColoredSamples(DicSubtractiveHiddenSample));
            Model.Draw(g, gameTime, ModelEffect, View, Projection, World, Opacity);
            SubtractiveInversion.Draw(g);
            ShowSamples(GetColoredSamples(DicSubtractiveOnlySample));
            Model.Draw(g, gameTime, ModelEffect, View, Projection, World, Opacity);
            SubtractiveInversion.Draw(g);
        }

        /// <summary>
        /// The second draw of a model lit past full: every shown material in the additive pass with the frame colour, lit by the light less one.
        /// </summary>
        private void DrawExcessLight(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Matrix World,
            float Opacity)
        {
            if (!HasExcessLight || Opacity <= 0f)
            {
                return;
            }

            DicExcessSample.Clear();
            for (int M = 0; M < MaterialCount; ++M)
            {
                ModelMaterialSample HiddenSample;
                if (DicHiddenSample != null && DicHiddenSample.TryGetValue(M, out HiddenSample))
                {
                    DicExcessSample.Add(M, HiddenSample);
                    continue;
                }

                if (SetUnlitMaterialIndex.Contains(M))
                {
                    DicExcessSample.Add(M, new ModelMaterialSample(0f));
                    continue;
                }

                DicExcessSample.Add(M, new ModelMaterialSample(null, Vector2.Zero, 1f, true).MultiplyColor(FrameColor));
            }

            // The fog takes its share of the added light and gives none of its colour a second time.
            Vector3 FogColor = ModelEffect.FogColor;
            ModelEffect.FogColor = Vector3.Zero;
            Model.Lighting = ExcessLighting;
            ShowSamples(DicExcessSample);
            Model.Draw(g, gameTime, ModelEffect, View, Projection, World, Opacity);
            Model.Lighting = ModelLighting;
            DrawCloths(g, ModelEffect, View, Projection, World, Opacity, ExcessLighting, true);
            ModelEffect.FogColor = FogColor;
        }

        private void ShowSamples(Dictionary<int, ModelMaterialSample> DicSample)
        {
            DicShownSample.Clear();
            if (DicSample == null)
            {
                return;
            }

            foreach (KeyValuePair<int, ModelMaterialSample> ActiveSample in DicSample)
            {
                DicShownSample.Add(ActiveSample.Key, ActiveSample.Value);
            }
        }

        /// <summary>
        /// The samples of a draw with the frame colour on every material: those given keep their own and take the colour too. The blended
        /// materials without one write the depth of their opaque texels. Without a colour nor such a material, the samples given.
        /// </summary>
        private Dictionary<int, ModelMaterialSample> GetColoredSamples(Dictionary<int, ModelMaterialSample> DicSample)
        {
            if (FrameColor == Vector3.One && SetDepthMaterialIndex.Count == 0 && DicMaterialColor.Count == 0)
            {
                return DicSample;
            }

            DicColorSample.Clear();
            for (int M = 0; M < MaterialCount; ++M)
            {
                Vector3 DrawnColor = FrameColor;
                Vector3 MaterialColor;
                if (DicMaterialColor.TryGetValue(M, out MaterialColor))
                {
                    DrawnColor *= MaterialColor;
                }

                ModelMaterialSample ActiveSample;
                if (DicSample != null && DicSample.TryGetValue(M, out ActiveSample))
                {
                    DicColorSample.Add(M, ActiveSample.MultiplyColor(DrawnColor));
                }
                else if (SetDepthMaterialIndex.Contains(M))
                {
                    DicColorSample.Add(M, new ModelMaterialSample(null, Vector2.Zero, 1f, false, true).MultiplyColor(DrawnColor));
                }
                else
                {
                    DicColorSample.Add(M, new ModelMaterialSample(DrawnColor));
                }
            }

            return DicColorSample;
        }
    }
}
