using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A character or a piece of scenery the stage lends to a scene and draws itself.
    /// </summary>
    public sealed class StageModel
    {
        // What is seen less than this is not drawn itself: it only carries the effects that draw it again.
        private const float LeastOpacity = 0.015f;
        // From here on, it hides what is behind it from the blur of the focus.
        private const float SolidOpacity = 0.5f;

        // What says in a model which character wears the outfits of the wardrobe, and how a material is drawn, dry or under the rain.
        private const string WardrobeKey = "Wardrobe";
        private const string ShaderKey = "Shader";
        private const string WetShaderKey = "WetShader";
        private const string WetPrefix = "Wet";
        // The bone that the spark of both eyes follows, and where the light of the spark is beside it.
        private const string SparkBoneName = "R_eye";
        private static readonly Vector3 SparkDirection = new Vector3(0.957826f, -0.287348f, 0);
        private const string RootNodeName = "sk";

        private readonly string ModelPath;
        private readonly DateTime WriteTime;
        // The model of the outfit; empty for the one of the scene.
        private readonly string WornPath;
        // The parts of the model of the scene, for one that wears an outfit.
        private readonly HashSet<string> SetScenePartName;
        private readonly StagePosedModel PosedModel;
        private readonly List<int> ListBoneNodeIndex;
        private readonly List<Matrix> ListBoneOffset;
        private readonly Matrix[] ArrayBone;
        // -1 for a model without eyes.
        private int SparkBoneIndex;
        private Vector3 PosedSparkDirection;
        // The base of the skeleton, -1 for a model without it: the light that was measured in a place doesn't reach it.
        private readonly int RootNodeIndex;
        // Null for a model without the shapes of a face.
        private readonly StageFace Face;

        public readonly List<StageModelPart> ListPart;
        // What an effect is made of, from the first layer drawn to the last; empty for the other models.
        public readonly List<StageVfxLayer> ListLayer;
        private int LayerBoneIndex;
        // The shaders its parts are drawn with.
        public readonly List<StageEffect> ListEffect;
        // A model that bends, unlike a piece of scenery that stays in one block.
        public readonly bool IsSkinned;
        public readonly StageLighting Lighting;
        // The place it is a part of; null for a character.
        public readonly StagePlace Place;

        // Those of its placement in the scene.
        public string LightingGroup { get; private set; }
        public CinematicWorldCharacter LentCharacter { get; private set; }
        // Who holds the model on the frame being drawn; null when it stands by itself.
        public StageModel Holder { get; private set; }
        public readonly string WardrobeName;
        public bool IsDrawn => LentCharacter.Opacity > LeastOpacity;
        // Somebody who appears or goes away. As in the game, they are drawn over the effects.
        public bool IsFaded => LentCharacter.Opacity < 1 && ListPart.Count > 0 && Place == null;
        public bool IsNearlyWhole => LentCharacter.Opacity >= SolidOpacity;
        public bool HasRoot => RootNodeIndex >= 0;

        /// <param name="WornPath">The model of the outfit that the player chose, with the same joints; empty for the one of the scene.</param>
        public StageModel(GraphicsDevice Device, ContentManager Content, string ModelPath, ModelRoot ModelFile, string WornPath, StagePictures Pictures, StageEffect[] ArrayEffect)
        {
            this.ModelPath = ModelPath;
            this.WornPath = WornPath;
            WriteTime = File.GetLastWriteTimeUtc(ModelPath);
            string FolderPath = Path.GetDirectoryName(ModelPath);
            WardrobeName = GetWardrobeName(ModelFile);
            ModelRoot WornFile = ModelFile;
            if (WornPath.Length > 0)
            {
                WornFile = ModelRoot.Load(WornPath);
                FolderPath = Path.GetDirectoryName(WornPath);
            }

            SetScenePartName = new HashSet<string>();
            foreach (Node SceneNode in ModelFile.LogicalNodes)
            {
                if (SceneNode.Mesh != null)
                {
                    SetScenePartName.Add(SceneNode.Name);
                }
            }

            PosedModel = new StagePosedModel(new Animated3DModel(Device, Content, ModelFile), ModelFile, WornFile);
            if (StageFace.IsIn(ModelFile))
            {
                Face = new StageFace(ModelFile, PosedModel);
            }

            RootNodeIndex = -1;
            List<int> ListRootNode = PosedModel.GetAttachedNodes(new List<string>() { RootNodeName });
            if (ListRootNode.Count > 0)
            {
                RootNodeIndex = ListRootNode[0];
            }

            SparkBoneIndex = -1;
            ListBoneNodeIndex = new List<int>();
            ListBoneOffset = new List<Matrix>();
            ListPart = new List<StageModelPart>();
            ListLayer = new List<StageVfxLayer>();
            ListEffect = new List<StageEffect>();
            Lighting = new StageLighting();
            IsSkinned = WornFile.LogicalSkins.Count > 0;
            bool IsWet = IsRainedOn(ModelFile);
            if (StagePlace.IsIn(ModelFile))
            {
                Place = new StagePlace(ModelFile, FolderPath, Pictures);
            }

            Dictionary<Material, StageMaterial> DicMaterial = new Dictionary<Material, StageMaterial>();
            foreach (Material FileMaterial in WornFile.LogicalMaterials)
            {
                if (IsStageMaterial(FileMaterial))
                {
                    string TechniqueName = GetTechniqueName(FileMaterial, IsWet);
                    StageEffect DrawEffect = GetEffect(ArrayEffect, TechniqueName);
                    if (!ListEffect.Contains(DrawEffect))
                    {
                        ListEffect.Add(DrawEffect);
                    }

                    DicMaterial.Add(FileMaterial, new StageMaterial(FileMaterial, TechniqueName, FolderPath, Pictures, DrawEffect));
                }
            }

            Dictionary<Skin, int> DicFirstBoneBySkin = new Dictionary<Skin, int>();
            foreach (Skin FileSkin in WornFile.LogicalSkins)
            {
                DicFirstBoneBySkin.Add(FileSkin, ListBoneNodeIndex.Count);
                AddBones(FileSkin);
            }

            foreach (Node MeshNode in WornFile.LogicalNodes)
            {
                if (MeshNode.Mesh != null)
                {
                    int FirstBone = ListBoneNodeIndex.Count;
                    if (MeshNode.Skin == null)
                    {
                        AddBone(MeshNode, Matrix.Identity);
                    }
                    else
                    {
                        FirstBone = DicFirstBoneBySkin[MeshNode.Skin];
                    }

                    foreach (MeshPrimitive Triangles in MeshNode.Mesh.Primitives)
                    {
                        if (DicMaterial.ContainsKey(Triangles.Material))
                        {
                            ListPart.Add(new StageModelPart(Device, MeshNode, Triangles, DicMaterial[Triangles.Material], FirstBone));
                        }
                        else if (IsLayer(Triangles.Material))
                        {
                            AddLayer(new StageVfxLayer(Triangles, FolderPath, Pictures));
                            LayerBoneIndex = FirstBone;
                        }
                    }
                }
            }

            ArrayBone = new Matrix[ListBoneNodeIndex.Count];
        }

        private void AddLayer(StageVfxLayer Layer)
        {
            int LayerIndex = ListLayer.Count;
            while (LayerIndex > 0 && ListLayer[LayerIndex - 1].Order > Layer.Order)
            {
                LayerIndex--;
            }

            ListLayer.Insert(LayerIndex, Layer);
        }

        private static StageEffect GetEffect(StageEffect[] ArrayEffect, string TechniqueName)
        {
            foreach (StageEffect DrawEffect in ArrayEffect)
            {
                if (DrawEffect.HasTechnique(TechniqueName))
                {
                    return DrawEffect;
                }
            }

            throw new InvalidDataException("No shader of the stage draws " + TechniqueName + ".");
        }

        /// <summary>
        /// Tells whether a model file carries what the stage draws with.
        /// </summary>
        public static bool IsStageFile(ModelRoot ModelFile)
        {
            foreach (Material FileMaterial in ModelFile.LogicalMaterials)
            {
                if (IsStageMaterial(FileMaterial) || IsLayer(FileMaterial))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Tells whether the model was made from that file, as the file is now.
        /// </summary>
        public bool IsMadeFrom(string ModelPath, StageWardrobe Wardrobe)
        {
            return this.ModelPath == ModelPath && WriteTime == File.GetLastWriteTimeUtc(ModelPath) && WornPath == Wardrobe.GetWornPath(WardrobeName);
        }

        /// <summary>
        /// Who chooses their outfit in the wardrobe; empty for a model that always looks the same.
        /// </summary>
        public static string GetWardrobeName(ModelRoot ModelFile)
        {
            JsonNode Settings = ModelFile.DefaultScene.Extras;
            if (Settings == null || Settings[WardrobeKey] == null)
            {
                return string.Empty;
            }

            return Settings[WardrobeKey].GetValue<string>();
        }

        // A scene under the rain gives the wet looks to its own models: an outfit takes its own then.
        private static bool IsRainedOn(ModelRoot ModelFile)
        {
            foreach (Material FileMaterial in ModelFile.LogicalMaterials)
            {
                if (IsStageMaterial(FileMaterial) && FileMaterial.Extras[ShaderKey].GetValue<string>().StartsWith(WetPrefix, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static string GetTechniqueName(Material FileMaterial, bool IsWet)
        {
            if (IsWet && FileMaterial.Extras[WetShaderKey] != null)
            {
                return FileMaterial.Extras[WetShaderKey].GetValue<string>();
            }

            return FileMaterial.Extras[ShaderKey].GetValue<string>();
        }

        /// <summary>
        /// Puts the model where a scene has it. One that was in another scene before starts over.
        /// </summary>
        public void PlaceInScene(SceneModel Placement)
        {
            Holder = null;
            PosedModel.Rest();
            LightingGroup = Placement.LightingGroup;
            Vector3 Position = CinematicScene.ReadVector(Placement.PositionText, Vector3.Zero);
            LentCharacter = new CinematicWorldCharacter(Placement.Name, PosedModel, Position, Placement.GetPlacedRotation(), new Vector3(Placement.Scale));
        }

        private static bool IsStageMaterial(Material FileMaterial)
        {
            JsonNode Settings = FileMaterial.Extras;
            return Settings != null && Settings["Shader"] != null;
        }

        private static bool IsLayer(Material FileMaterial)
        {
            JsonNode Settings = FileMaterial.Extras;
            return Settings != null && Settings["Layer"] != null;
        }

        private void AddBones(Skin FileSkin)
        {
            for (int J = 0; J < FileSkin.JointsCount; J++)
            {
                (Node JointNode, System.Numerics.Matrix4x4 JointOffset) = FileSkin.GetJoint(J);
                AddBone(JointNode, ReadMatrix(JointOffset));
            }
        }

        private void AddBone(Node BoneNode, Matrix BoneOffset)
        {
            if (BoneNode.Name == SparkBoneName)
            {
                SparkBoneIndex = ListBoneNodeIndex.Count;
            }

            List<int> ListAttachedNode = PosedModel.GetAttachedNodes(new List<string>() { BoneNode.Name });
            ListBoneNodeIndex.Add(ListAttachedNode[0]);
            ListBoneOffset.Add(BoneOffset);
        }

        public static Matrix ReadMatrix(System.Numerics.Matrix4x4 FileMatrix)
        {
            return new Matrix(
                FileMatrix.M11, FileMatrix.M12, FileMatrix.M13, FileMatrix.M14,
                FileMatrix.M21, FileMatrix.M22, FileMatrix.M23, FileMatrix.M24,
                FileMatrix.M31, FileMatrix.M32, FileMatrix.M33, FileMatrix.M34,
                FileMatrix.M41, FileMatrix.M42, FileMatrix.M43, FileMatrix.M44);
        }

        /// <summary>
        /// Where the model stands. What is held follows the node that holds it.
        /// </summary>
        public Matrix GetWorldMatrix()
        {
            return LentCharacter.GetWorldMatrix();
        }

        /// <summary>
        /// Where the base of the skeleton is, which is where a character stands for the light of a place.
        /// </summary>
        public Vector3 GetRootPosition()
        {
            return Vector3.Transform(PosedModel.GetNodeModelTransform(RootNodeIndex).Translation, GetWorldMatrix());
        }

        /// <summary>
        /// Where the layers of an effect stand.
        /// </summary>
        public Matrix GetLayerWorld()
        {
            return ArrayBone[LayerBoneIndex] * GetWorldMatrix();
        }

        /// <summary>
        /// Reads the pose the scene gave to the model, and who holds it.
        /// </summary>
        public void ReadPose(StageModel Holder)
        {
            this.Holder = Holder;
            Matrix World = GetWorldMatrix();
            PosedModel.TurnHead(LentCharacter.Face, World);
            if (Face != null)
            {
                Face.Pose(LentCharacter.Face);
            }

            for (int B = 0; B < ArrayBone.Length; B++)
            {
                Matrix BonePose = PosedModel.GetNodeModelTransform(ListBoneNodeIndex[B]);
                if (Face != null)
                {
                    BonePose = Face.GetShownPose(LentCharacter.Face, ListBoneNodeIndex[B], BonePose, World);
                }

                if (B == SparkBoneIndex)
                {
                    PosedSparkDirection = Vector3.Normalize(Vector3.TransformNormal(SparkDirection, BonePose * World));
                }

                ArrayBone[B] = ListBoneOffset[B] * BonePose;
            }
        }

        /// <summary>
        /// Where a part without a skin stands in the scene, wherever its animation moved it.
        /// </summary>
        public BoundingSphere GetPlacedBounds(StageModelPart ModelPart)
        {
            return ModelPart.Bounds.Transform(ArrayBone[ModelPart.BoneIndex] * GetWorldMatrix());
        }

        /// <summary>
        /// The box around the bones of the model where it stands.
        /// </summary>
        public BoundingBox GetPosedBounds()
        {
            Matrix World = GetWorldMatrix();
            Vector3 Lowest = new Vector3(float.MaxValue);
            Vector3 Highest = new Vector3(float.MinValue);
            foreach (int NodeIndex in ListBoneNodeIndex)
            {
                Vector3 BonePosition = Vector3.Transform(PosedModel.GetNodeModelTransform(NodeIndex).Translation, World);
                Lowest = Vector3.Min(Lowest, BonePosition);
                Highest = Vector3.Max(Highest, BonePosition);
            }

            return new BoundingBox(Lowest, Highest);
        }

        /// <summary>
        /// The box around the parts of a piece of scenery where it stands, as its bones do not tell its size.
        /// </summary>
        public BoundingBox GetSceneryBounds()
        {
            Matrix World = GetWorldMatrix();
            BoundingBox Bounds = BoundingBox.CreateFromSphere(ListPart[0].Bounds.Transform(World));
            foreach (StageModelPart ModelPart in ListPart)
            {
                Bounds = BoundingBox.CreateMerged(Bounds, BoundingBox.CreateFromSphere(ModelPart.Bounds.Transform(World)));
            }

            return Bounds;
        }

        public void ApplyPose(StageEffect DrawEffect)
        {
            DrawEffect.SetValue("World", GetWorldMatrix());
            DrawEffect.SetValues("Bones", ArrayBone);
            if (SparkBoneIndex >= 0)
            {
                DrawEffect.SetValue("CatchDirection", new Vector4(PosedSparkDirection, 0));
            }
        }

        /// <summary>
        /// How much of an effect is seen. It stays when the one who carries it goes away little by little: it is often what makes them go away.
        /// </summary>
        public float GetEffectOpacity()
        {
            if (Holder != null && Holder.LentCharacter.Opacity > 0)
            {
                return LentCharacter.Opacity / Holder.LentCharacter.Opacity;
            }

            return LentCharacter.Opacity;
        }

        /// <summary>
        /// Whether a part belongs to an outfit, under a name that nothing in the scene can know.
        /// </summary>
        public bool IsOfOutfit(StageModelPart ModelPart)
        {
            return WornPath.Length > 0 && !SetScenePartName.Contains(ModelPart.Name);
        }

        // What a scene asks of a material goes to those of its own model.
        public float GetOpacity(StageMaterial DrawMaterial)
        {
            if (WornPath.Length > 0)
            {
                return LentCharacter.Opacity;
            }

            return LentCharacter.Opacity * PosedModel.GetOpacity(DrawMaterial.MaterialIndex);
        }

        public Vector2 GetTextureOffset(StageMaterial DrawMaterial)
        {
            if (WornPath.Length > 0)
            {
                return Vector2.Zero;
            }

            return PosedModel.GetTextureOffset(DrawMaterial.MaterialIndex);
        }

        public Texture2D GetReplacedTexture(StageMaterial DrawMaterial)
        {
            if (WornPath.Length > 0)
            {
                return null;
            }

            return PosedModel.GetReplacedTexture(DrawMaterial.MaterialIndex);
        }

        public void Dispose()
        {
            PosedModel.Dispose();
            foreach (StageModelPart DrawnPart in ListPart)
            {
                DrawnPart.Dispose();
            }

            foreach (StageVfxLayer Layer in ListLayer)
            {
                Layer.Dispose();
            }
        }
    }
}
