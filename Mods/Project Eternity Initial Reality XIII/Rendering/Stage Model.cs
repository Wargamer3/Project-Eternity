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
        private readonly string ModelPath;
        private readonly DateTime WriteTime;
        private readonly StagePosedModel PosedModel;
        private readonly List<int> ListBoneNodeIndex;
        private readonly List<Matrix> ListBoneOffset;
        private readonly Matrix[] ArrayBone;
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

        public StageModel(GraphicsDevice Device, ContentManager Content, string ModelPath, ModelRoot ModelFile, StagePictures Pictures, StageEffect[] ArrayEffect)
        {
            this.ModelPath = ModelPath;
            WriteTime = File.GetLastWriteTimeUtc(ModelPath);
            string FolderPath = Path.GetDirectoryName(ModelPath);
            PosedModel = new StagePosedModel(new Animated3DModel(Device, Content, ModelFile));
            if (StageFace.IsIn(ModelFile))
            {
                Face = new StageFace(ModelFile, PosedModel);
            }

            ListBoneNodeIndex = new List<int>();
            ListBoneOffset = new List<Matrix>();
            ListPart = new List<StageModelPart>();
            ListLayer = new List<StageVfxLayer>();
            ListEffect = new List<StageEffect>();
            Lighting = new StageLighting();
            IsSkinned = ModelFile.LogicalSkins.Count > 0;
            if (StagePlace.IsIn(ModelFile))
            {
                Place = new StagePlace(ModelFile, FolderPath, Pictures);
            }

            Dictionary<Material, StageMaterial> DicMaterial = new Dictionary<Material, StageMaterial>();
            foreach (Material FileMaterial in ModelFile.LogicalMaterials)
            {
                if (IsStageMaterial(FileMaterial))
                {
                    StageEffect DrawEffect = GetEffect(ArrayEffect, FileMaterial.Extras["Shader"].GetValue<string>());
                    if (!ListEffect.Contains(DrawEffect))
                    {
                        ListEffect.Add(DrawEffect);
                    }

                    DicMaterial.Add(FileMaterial, new StageMaterial(FileMaterial, FolderPath, Pictures, DrawEffect));
                }
            }

            Dictionary<Skin, int> DicFirstBoneBySkin = new Dictionary<Skin, int>();
            foreach (Skin FileSkin in ModelFile.LogicalSkins)
            {
                DicFirstBoneBySkin.Add(FileSkin, ListBoneNodeIndex.Count);
                AddBones(FileSkin);
            }

            foreach (Node MeshNode in ModelFile.LogicalNodes)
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
        public bool IsMadeFrom(string ModelPath)
        {
            return this.ModelPath == ModelPath && WriteTime == File.GetLastWriteTimeUtc(ModelPath);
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
            Matrix World = Matrix.Identity;
            if (Face != null)
            {
                Face.Pose(LentCharacter.Face);
                World = GetWorldMatrix();
            }

            for (int B = 0; B < ArrayBone.Length; B++)
            {
                Matrix BonePose = PosedModel.GetNodeModelTransform(ListBoneNodeIndex[B]);
                if (Face != null)
                {
                    BonePose = Face.GetShownPose(LentCharacter.Face, ListBoneNodeIndex[B], BonePose, World);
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
        }

        public float GetOpacity(StageMaterial DrawMaterial)
        {
            return LentCharacter.Opacity * PosedModel.GetOpacity(DrawMaterial.MaterialIndex);
        }

        public Vector2 GetTextureOffset(StageMaterial DrawMaterial)
        {
            return PosedModel.GetTextureOffset(DrawMaterial.MaterialIndex);
        }

        public Texture2D GetReplacedTexture(StageMaterial DrawMaterial)
        {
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
