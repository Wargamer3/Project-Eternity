using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// How a map's model takes its lights (AMBIENT and LIGHT_C): which of its materials they reach, and the look its
    /// materials have for the draw under way. The game lights a face from its normal's side only, whichever side is seen, but the engine lights
    /// a two-sided material on both: such a material is made one-sided, each of its triangles also drawn the other way round with the same
    /// normals. A frame with the code C keeps its colours; one with the code T takes the ambient and a part of the first light, whatever its
    /// normals (ambient_boost).
    /// </summary>
    public class TownModelLight
    {
        private const string UnlitMaterialMark = "unlit";
        private const string BoostMaterialMark = "boost";
        private const string SourceFlagsName = "rsm";
        private const string SelfIlluminationName = "selfIllumination";
        private const int TriangleCorners = 3;

        /// <summary>
        /// The part of the first light a frame with the code T adds to the ambient.
        /// </summary>
        public const float BoostRate = 0.3f;

        private static readonly ConditionalWeakTable<Animated3DModel, TownModelLight> TableLightByModel = new ConditionalWeakTable<Animated3DModel, TownModelLight>();

        private readonly List<int> ListLitMaterial;
        private readonly List<int> ListUnlitMaterial;
        private readonly List<int> ListBoostMaterial;

        /// <summary>
        /// The materials that blend and still write their depth (see BrightSkyModelMetadata.IsBlendedWithDepth): a crate whose picture also
        /// holds cut-out parts hides what is behind it.
        /// </summary>
        private readonly List<int> ListDepthMaterial;

        /// <summary>
        /// The look of the materials, changed in place: a new one given to the model would have it pose its nodes again.
        /// </summary>
        private readonly Dictionary<int, ModelMaterialSample> DicSample;

        /// <summary>
        /// A sphere around the model in its own space, its nodes turned any way about their own places (a billboard is).
        /// </summary>
        private readonly BoundingSphere Bounds;

        private TownModelLight(ModelRoot Root)
        {
            ListLitMaterial = new List<int>();
            ListUnlitMaterial = new List<int>();
            ListBoostMaterial = new List<int>();
            ListDepthMaterial = new List<int>();
            DicSample = new Dictionary<int, ModelMaterialSample>();
            foreach (Material ActiveMaterial in Root.LogicalMaterials)
            {
                if (BrightSkyModelMetadata.IsBlendedWithDepth(ActiveMaterial))
                {
                    ListDepthMaterial.Add(ActiveMaterial.LogicalIndex);
                }

                if (IsBoosted(ActiveMaterial))
                {
                    ListBoostMaterial.Add(ActiveMaterial.LogicalIndex);
                }
                else if (IsUnlit(ActiveMaterial))
                {
                    ListUnlitMaterial.Add(ActiveMaterial.LogicalIndex);
                }
                else
                {
                    ListLitMaterial.Add(ActiveMaterial.LogicalIndex);
                }
            }

            Bounds = GetBounds(Root);
        }

        /// <summary>
        /// Keeps how a model made from that prepared root takes the lights.
        /// </summary>
        public static void Add(Animated3DModel Model, ModelRoot Root)
        {
            TableLightByModel.AddOrUpdate(Model, new TownModelLight(Root));
        }

        /// <summary>
        /// Null for a model the first game's lights do not reach, such as one of Dark Cloud 2's.
        /// </summary>
        public static TownModelLight Get(Animated3DModel Model)
        {
            TownModelLight Light;
            if (Model != null && TableLightByModel.TryGetValue(Model, out Light))
            {
                return Light;
            }

            return null;
        }

        /// <summary>
        /// Makes the model's materials ready for the lights, before the engine builds it.
        /// </summary>
        public static void Prepare(ModelRoot Root)
        {
            foreach (Material ActiveMaterial in Root.LogicalMaterials)
            {
                if (IsBoosted(ActiveMaterial))
                {
                    // Its light is a plain colour, which its look carries.
                    JsonObject SourceFlags = (JsonObject)((JsonObject)ActiveMaterial.Extras)[SourceFlagsName];
                    SourceFlags[SelfIlluminationName] = 1f;
                }
            }

            AddBackFaces(Root);
        }

        /// <summary>
        /// Has the lights reach the two-sided materials from their normals' side only.
        /// </summary>
        public static void AddBackFaces(ModelRoot Root)
        {
            HashSet<int> SetTurnedMaterial = new HashSet<int>();
            foreach (Mesh ActiveMesh in Root.LogicalMeshes)
            {
                foreach (MeshPrimitive ActivePrimitive in ActiveMesh.Primitives)
                {
                    Material ActiveMaterial = ActivePrimitive.Material;
                    if (ActiveMaterial == null || !ActiveMaterial.DoubleSided || BrightSkyModelMetadata.IsDrawnFromFlags(ActiveMaterial)
                        || ActivePrimitive.DrawPrimitiveType != PrimitiveType.TRIANGLES)
                    {
                        continue;
                    }

                    AddBackFaces(Root, ActivePrimitive);
                    SetTurnedMaterial.Add(ActiveMaterial.LogicalIndex);
                }
            }

            foreach (int MaterialIndex in SetTurnedMaterial)
            {
                Root.LogicalMaterials[MaterialIndex].DoubleSided = false;
            }
        }

        /// <summary>
        /// Sets the materials for the model's own draw: those a script or an animation colours (null for none), and the boosted ones in
        /// BoostColor.
        /// </summary>
        public void ShowModel(Dictionary<int, ModelMaterialSample> DicOwnSample, Vector3 BoostColor)
        {
            DicSample.Clear();
            if (DicOwnSample != null)
            {
                foreach (KeyValuePair<int, ModelMaterialSample> ActiveSample in DicOwnSample)
                {
                    DicSample.Add(ActiveSample.Key, ActiveSample.Value);
                }
            }

            AddDepth(DicSample);
            foreach (int MaterialIndex in ListBoostMaterial)
            {
                DicSample[MaterialIndex] = new ModelMaterialSample(BoostColor);
            }
        }

        /// <summary>
        /// Has the materials that blend and write their depth do so, whatever look they were given.
        /// </summary>
        public void AddDepth(Dictionary<int, ModelMaterialSample> DicShownSample)
        {
            foreach (int MaterialIndex in ListDepthMaterial)
            {
                ModelMaterialSample ShownSample;
                if (!DicShownSample.TryGetValue(MaterialIndex, out ShownSample))
                {
                    DicShownSample.Add(MaterialIndex, new ModelMaterialSample(null, Vector2.Zero, 1f, false, true));
                }
                else if (!ShownSample.Additive && !ShownSample.ReplaceOpacity)
                {
                    DicShownSample[MaterialIndex] = new ModelMaterialSample(ShownSample.Texture, ShownSample.TextureOffset, ShownSample.Opacity, false, true)
                        .MultiplyColor(ShownSample.Color);
                }
            }
        }

        /// <summary>
        /// Sets the materials for the draw that adds the light over full: only those the lights reach, added to the picture.
        /// </summary>
        public void ShowExcess()
        {
            foreach (int MaterialIndex in ListLitMaterial)
            {
                DicSample[MaterialIndex] = new ModelMaterialSample(null, Vector2.Zero, 1f, true);
            }

            foreach (int MaterialIndex in ListUnlitMaterial)
            {
                DicSample[MaterialIndex] = new ModelMaterialSample(0f);
            }

            foreach (int MaterialIndex in ListBoostMaterial)
            {
                DicSample[MaterialIndex] = new ModelMaterialSample(0f);
            }
        }

        /// <summary>
        /// Whether a model placed at World can show in the picture: a map can draw its parts twice, so those out of the view are left out.
        /// </summary>
        public bool IsInView(Matrix World, Matrix View, Matrix Projection)
        {
            return IsInView(Bounds, World, View, Projection);
        }

        /// <summary>
        /// Only a view in perspective, centred on its picture, leaves a sphere out.
        /// </summary>
        public static bool IsInView(BoundingSphere Sphere, Matrix World, Matrix View, Matrix Projection)
        {
            if (Projection.M34 != -1f || Projection.M31 != 0f || Projection.M32 != 0f)
            {
                return true;
            }

            BoundingSphere Seen = Sphere.Transform(World).Transform(View);
            float Depth = -Seen.Center.Z;
            if (Depth < -Seen.Radius)
            {
                return false;
            }

            float SideRadius = Seen.Radius * (float)System.Math.Sqrt(1f + Projection.M11 * Projection.M11);
            float TopRadius = Seen.Radius * (float)System.Math.Sqrt(1f + Projection.M22 * Projection.M22);
            return System.Math.Abs(Seen.Center.X * Projection.M11) <= Depth + SideRadius && System.Math.Abs(Seen.Center.Y * Projection.M22) <= Depth + TopRadius;
        }

        /// <summary>
        /// Whether the lights reach one of the model's materials.
        /// </summary>
        public bool HasLitMaterial
        {
            get
            {
                return ListLitMaterial.Count > 0;
            }
        }

        /// <summary>
        /// Whether one of the model's materials blends and writes its depth.
        /// </summary>
        public bool HasDepthMaterial
        {
            get
            {
                return ListDepthMaterial.Count > 0;
            }
        }

        public Dictionary<int, ModelMaterialSample> GetSamples()
        {
            return DicSample;
        }

        public static bool IsUnlit(Material ActiveMaterial)
        {
            return HasMark(ActiveMaterial, UnlitMaterialMark);
        }

        private static bool IsBoosted(Material ActiveMaterial)
        {
            JsonObject Extras = ActiveMaterial.Extras as JsonObject;
            return HasMark(ActiveMaterial, BoostMaterialMark) && Extras != null && Extras[SourceFlagsName] is JsonObject;
        }

        /// <summary>
        /// The export writes a frame's codes after the picture's name and an @.
        /// </summary>
        private static bool HasMark(Material ActiveMaterial, string Mark)
        {
            if (ActiveMaterial.Name == null)
            {
                return false;
            }

            int CodeStart = ActiveMaterial.Name.IndexOf('@');
            return CodeStart >= 0 && ActiveMaterial.Name.IndexOf(Mark, CodeStart, System.StringComparison.Ordinal) >= 0;
        }

        /// <summary>
        /// The sphere that holds the model whichever way its nodes turn on themselves.
        /// </summary>
        public static BoundingSphere GetBounds(ModelRoot Root)
        {
            bool HasMesh = false;
            BoundingSphere ModelBounds = new BoundingSphere(Vector3.Zero, 0f);
            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                if (ActiveNode.Mesh == null)
                {
                    continue;
                }

                System.Numerics.Matrix4x4 NodeWorld = ActiveNode.WorldMatrix;
                System.Numerics.Vector3 NodePlace = NodeWorld.Translation;
                float Radius = 0f;
                foreach (MeshPrimitive ActivePrimitive in ActiveNode.Mesh.Primitives)
                {
                    foreach (System.Numerics.Vector3 ActivePosition in ActivePrimitive.GetVertexAccessor("POSITION").AsVector3Array())
                    {
                        Radius = System.Math.Max(Radius, System.Numerics.Vector3.Distance(System.Numerics.Vector3.Transform(ActivePosition, NodeWorld), NodePlace));
                    }
                }

                BoundingSphere NodeBounds = new BoundingSphere(new Vector3(NodePlace.X, NodePlace.Y, NodePlace.Z), Radius);
                if (HasMesh)
                {
                    ModelBounds = BoundingSphere.CreateMerged(ModelBounds, NodeBounds);
                }
                else
                {
                    ModelBounds = NodeBounds;
                }

                HasMesh = true;
            }

            return ModelBounds;
        }

        /// <summary>
        /// Each triangle a second time, its corners the other way round.
        /// </summary>
        private static void AddBackFaces(ModelRoot Root, MeshPrimitive ActivePrimitive)
        {
            List<uint> ListIndex = new List<uint>(ActivePrimitive.GetIndices());
            int FrontCount = ListIndex.Count - ListIndex.Count % TriangleCorners;
            byte[] ArrayIndexData = new byte[FrontCount * 2 * sizeof(uint)];
            for (int I = 0; I < FrontCount; ++I)
            {
                System.BitConverter.GetBytes(ListIndex[I]).CopyTo(ArrayIndexData, I * sizeof(uint));
                int Turned = I - I % TriangleCorners + TriangleCorners - 1 - I % TriangleCorners;
                System.BitConverter.GetBytes(ListIndex[Turned]).CopyTo(ArrayIndexData, (FrontCount + I) * sizeof(uint));
            }

            BufferView IndexView = Root.UseBufferView(ArrayIndexData, 0, ArrayIndexData.Length, 0, BufferMode.ELEMENT_ARRAY_BUFFER);
            Accessor IndexAccessor = Root.CreateAccessor();
            IndexAccessor.SetIndexData(IndexView, 0, FrontCount * 2, IndexEncodingType.UNSIGNED_INT);
            ActivePrimitive.SetIndexAccessor(IndexAccessor);
        }
    }
}
