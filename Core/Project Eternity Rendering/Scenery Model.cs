using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Memory;
using SharpGLTF.Runtime;
using SharpGLTF.Schema2;
using SharpGLTF.Transforms;

namespace ProjectEternity.Core.Rendering
{
    // A board tile or a battle background. It plays its only animation in a loop from load.
    public sealed class SceneryModel : IDisposable
    {
        [StructLayout(LayoutKind.Explicit)]
        private struct TriangleDepthBits
        {
            [FieldOffset(0)]
            public float Value;
            [FieldOffset(0)]
            public int Bits;
        }

        private const int SceneryAnimationIndex = 0;
        private const int RenderModeAlpha = 0;

        public readonly List<SceneryPart> ListPart;
        public readonly BlendState AdditiveBlend;
        private readonly List<SceneryPart> ListTranslucentPart;
        private readonly List<SceneryPart> ListAdditivePart;
        private readonly Vector3[] ArrayClusterCentroidSum;
        private readonly int[] ArrayClusterPartCount;
        private readonly Dictionary<int, GltfImage> DicImageByIndex;
        private readonly Dictionary<IDrawableTemplate, IGeometryTransform> DicTransformByDrawable;
        private readonly SceneInstance AnimatedScene;
        private readonly SceneLighting Lighting;
        private readonly bool HasNodeAnimation;
        private readonly float AnimationDuration;
        private double Seconds;

        public SceneryModel(GraphicsDevice GraphicsDevice, string ModelPath, SceneLighting Lighting)
        {
            this.Lighting = Lighting;
            ListPart = new List<SceneryPart>();
            ListTranslucentPart = new List<SceneryPart>();
            ListAdditivePart = new List<SceneryPart>();
            DicImageByIndex = new Dictionary<int, GltfImage>();
            DicTransformByDrawable = new Dictionary<IDrawableTemplate, IGeometryTransform>();
            AdditiveBlend = new BlendState();
            AdditiveBlend.ColorSourceBlend = Blend.One;
            AdditiveBlend.ColorDestinationBlend = Blend.One;
            AdditiveBlend.AlphaSourceBlend = Blend.Zero;
            AdditiveBlend.AlphaDestinationBlend = Blend.One;

            GltfSceneData ModelData = new GltfSceneData(ModelPath, new GltfModelImportOptions());
            LoadImages(GraphicsDevice, ModelData.Root);

            AnimatedScene = ModelData.CreateScene(false);
            if (ModelData.ListAnimationName.Count > 0)
            {
                HasNodeAnimation = !ModelData.ArrayUvOnlyAnimation[SceneryAnimationIndex];
                AnimationDuration = ModelData.ArrayAnimationDuration[SceneryAnimationIndex];
            }

            if (HasNodeAnimation)
            {
                AnimatedScene.Armature.SetAnimationFrame(SceneryAnimationIndex, 0f, false);
            }

            UpdateDrawableTransforms();
            Dictionary<int, GltfUvAnimation> DicUVAnimationByMaterial = GetUVAnimations(ModelData);
            foreach (IDrawableTemplate Drawable in DicTransformByDrawable.Keys)
            {
                LoadParts(GraphicsDevice, ModelData, Drawable, DicUVAnimationByMaterial);
            }

            ArrayClusterCentroidSum = new Vector3[ListPart.Count];
            ArrayClusterPartCount = new int[ListPart.Count];
        }

        private void LoadImages(GraphicsDevice GraphicsDevice, ModelRoot Root)
        {
            foreach (SharpGLTF.Schema2.Texture ActiveTexture in Root.LogicalTextures)
            {
                SharpGLTF.Schema2.Image TextureImage = ActiveTexture.PrimaryImage;
                if (!DicImageByIndex.ContainsKey(TextureImage.LogicalIndex))
                {
                    byte[] ArrayImage = TextureImage.Content.Content.ToArray();
                    DicImageByIndex.Add(TextureImage.LogicalIndex, new GltfImage(GraphicsDevice, ArrayImage, TextureImage.Name, GltfImage.ColorProcessings.Premultiplied, 0f));
                }
            }
        }

        private static Dictionary<int, GltfUvAnimation> GetUVAnimations(GltfSceneData ModelData)
        {
            Dictionary<int, GltfUvAnimation> DicUVAnimationByMaterial = new Dictionary<int, GltfUvAnimation>();
            foreach (GltfMaterialAnimation ActiveMaterialAnimation in ModelData.ListMaterialAnimation)
            {
                DicUVAnimationByMaterial.Add(ActiveMaterialAnimation.MaterialIndex, ActiveMaterialAnimation.CreateUvAnimation());
            }

            return DicUVAnimationByMaterial;
        }

        private void LoadParts(GraphicsDevice GraphicsDevice, GltfSceneData ModelData, IDrawableTemplate Drawable, Dictionary<int, GltfUvAnimation> DicUVAnimationByMaterial)
        {
            Mesh DrawableMesh = ModelData.Root.LogicalMeshes[Drawable.LogicalMeshIndex];
            GltfMeshGeometry MeshGeometry = new GltfMeshGeometry(ModelData, DrawableMesh);
            for (int P = 0; P < DrawableMesh.Primitives.Count; P++)
            {
                MeshPrimitive ActivePrimitive = DrawableMesh.Primitives[P];
                GltfMaterialData MaterialData = ModelData.GetMaterial(ActivePrimitive.Material);
                SceneryPart NewPart = new SceneryPart(MaterialData);
                NewPart.Drawable = Drawable;
                NewPart.Geometry = MeshGeometry.ListPrimitive[P];
                NewPart.DrawOrder = ListPart.Count;
                LoadVertices(NewPart, ModelData.GetMesh(ActivePrimitive), MaterialData.TextureCoordinate);
                LoadMaterial(NewPart, ModelData.Root, ActivePrimitive.Material, MaterialData);
                DicUVAnimationByMaterial.TryGetValue(MaterialData.Index, out NewPart.UVAnimation);

                UpdatePositions(NewPart);
                LightPart(NewPart);
                UpdateTextureCoordinates(NewPart);
                NewPart.VertexBuffer = new DynamicVertexBuffer(GraphicsDevice, VertexPositionColorTexture.VertexDeclaration, NewPart.ArrayVertex.Length, BufferUsage.WriteOnly);
                SendVertices(NewPart);
                ListPart.Add(NewPart);
            }
        }

        private static void LoadVertices(SceneryPart NewPart, GltfMeshData MeshData, int TextureCoordinate)
        {
            IAccessorArray<System.Numerics.Vector2> ArrayUV = MeshData.GetTextureCoordinates(TextureCoordinate);
            NewPart.ArraySourceIndex = MeshData.ListVertexIndex.ToArray();
            NewPart.TriangleCount = NewPart.ArraySourceIndex.Length / 3;
            NewPart.ArrayVertex = new VertexPositionColorTexture[NewPart.ArraySourceIndex.Length];
            NewPart.ArraySourceColor = new System.Numerics.Vector4[NewPart.ArraySourceIndex.Length];
            NewPart.ArraySourceUV = new Vector2[NewPart.ArraySourceIndex.Length];
            for (int V = 0; V < NewPart.ArraySourceIndex.Length; V++)
            {
                int SourceIndex = NewPart.ArraySourceIndex[V];
                NewPart.ArraySourceColor[V] = System.Numerics.Vector4.One;
                if (MeshData.Colors != null)
                {
                    NewPart.ArraySourceColor[V] = MeshData.Colors[SourceIndex];
                }

                System.Numerics.Vector2 SourceUV = ArrayUV[SourceIndex];
                NewPart.ArraySourceUV[V] = new Vector2(SourceUV.X, SourceUV.Y);
            }
        }

        private void LoadMaterial(SceneryPart NewPart, ModelRoot Root, Material PartMaterial, GltfMaterialData MaterialData)
        {
            JsonObject MaterialMetadata = NeutralEffectMetadata.Instance.Material(PartMaterial);
            float Opacity = MaterialMetadata["opacity"].GetValue<float>();
            GltfImage PartImage = DicImageByIndex[MaterialData.Texture.PrimaryImage.LogicalIndex];

            NewPart.Texture = PartImage.Texture;
            NewPart.SelfIllumination = MaterialMetadata["selfIllumination"].GetValue<float>();
            NewPart.RenderMode = NeutralEffectMetadata.Instance.RenderMode(PartMaterial);
            NewPart.IsAdditive = NewPart.RenderMode == Animated3DModel.RenderModeAdditive || NewPart.RenderMode == Animated3DModel.RenderModeAdditiveWithAlpha;
            NewPart.IsTranslucent = MaterialData.Color.W < 1f || Animated3DModel.IsBlended(NewPart.RenderMode, Opacity, PartImage.HasTransparency, NewPart.ArraySourceColor);
            NewPart.MaterialColor = MaterialData.Color;
            NewPart.MaterialColor.W *= Opacity;
            NewPart.UVOffset = MaterialData.UvOffset;
            NewPart.UVScale = MaterialData.UvScale;
            NewPart.UVRotation = MaterialData.UvRotation;

            JsonObject TextureSequence = NeutralEffectMetadata.Instance.Playlist(PartMaterial);
            if (TextureSequence != null)
            {
                JsonArray ArrayTextureIndex = TextureSequence["textures"].AsArray();
                NewPart.TextureFramesPerSecond = TextureSequence["framesPerSecond"].GetValue<float>();
                NewPart.ArrayTextureFrame = new Texture2D[ArrayTextureIndex.Count];
                for (int F = 0; F < ArrayTextureIndex.Count; F++)
                {
                    SharpGLTF.Schema2.Texture FrameTexture = Root.LogicalTextures[ArrayTextureIndex[F].GetValue<int>()];
                    NewPart.ArrayTextureFrame[F] = DicImageByIndex[FrameTexture.PrimaryImage.LogicalIndex].Texture;
                }
            }
        }

        public void Update(GameTime gameTime)
        {
            Seconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (HasNodeAnimation)
            {
                AnimatedScene.Armature.SetAnimationFrame(SceneryAnimationIndex, Convert.ToSingle(Seconds % AnimationDuration), false);
                UpdateDrawableTransforms();
            }

            foreach (SceneryPart ActivePart in ListPart)
            {
                if (HasNodeAnimation)
                {
                    UpdatePositions(ActivePart);
                    if (IsLit(ActivePart))
                    {
                        LightPart(ActivePart);
                    }
                }

                if (ActivePart.UVAnimation != null)
                {
                    UpdateTextureCoordinates(ActivePart);
                }

                if (HasNodeAnimation || ActivePart.UVAnimation != null)
                {
                    SendVertices(ActivePart);
                }

                if (ActivePart.ArrayTextureFrame != null)
                {
                    long Frame = Convert.ToInt64(Math.Floor(Seconds * ActivePart.TextureFramesPerSecond));
                    ActivePart.Texture = ActivePart.ArrayTextureFrame[Frame % ActivePart.ArrayTextureFrame.Length];
                }
            }
        }

        // Call this after changing the SceneLighting given to the constructor.
        public void UpdateLighting()
        {
            foreach (SceneryPart ActivePart in ListPart)
            {
                LightPart(ActivePart);
                SendVertices(ActivePart);
            }
        }

        private void UpdateDrawableTransforms()
        {
            DicTransformByDrawable.Clear();
            foreach (DrawableInstance ActiveDrawable in AnimatedScene)
            {
                DicTransformByDrawable.Add(ActiveDrawable.Template, ActiveDrawable.Transform);
            }
        }

        // The geometry applies the drawable's node pose and morph weights.
        private void UpdatePositions(SceneryPart ActivePart)
        {
            IGeometryTransform PartTransform = DicTransformByDrawable[ActivePart.Drawable];
            Vector3 PositionSum = Vector3.Zero;
            Vector3 Minimum = new Vector3(float.MaxValue);
            Vector3 Maximum = new Vector3(float.MinValue);
            for (int V = 0; V < ActivePart.ArrayVertex.Length; V++)
            {
                System.Numerics.Vector3 SourcePosition = ActivePart.Geometry.GetPosition(ActivePart.ArraySourceIndex[V], PartTransform);
                Vector3 Position = new Vector3(SourcePosition.X, SourcePosition.Y, SourcePosition.Z);
                ActivePart.ArrayVertex[V].Position = Position;
                PositionSum += Position;
                Minimum = Vector3.Min(Minimum, Position);
                Maximum = Vector3.Max(Maximum, Position);
            }

            ActivePart.Centroid = PositionSum / ActivePart.ArrayVertex.Length;
            ActivePart.Bounds = new BoundingBox(Minimum, Maximum);
        }

        private bool IsLit(SceneryPart ActivePart)
        {
            return Lighting.Enabled && ActivePart.SelfIllumination < 1f;
        }

        private void LightPart(SceneryPart ActivePart)
        {
            IGeometryTransform PartTransform = DicTransformByDrawable[ActivePart.Drawable];
            bool IsPartLit = IsLit(ActivePart);
            bool IsTwoSided = ActivePart.IsTranslucent || ActivePart.IsAdditive;
            for (int V = 0; V < ActivePart.ArrayVertex.Length; V++)
            {
                System.Numerics.Vector4 Source = ActivePart.ArraySourceColor[V] * ActivePart.MaterialColor;
                Vector3 VertexColor = new Vector3(Source.X, Source.Y, Source.Z);
                if (IsPartLit)
                {
                    System.Numerics.Vector3 SourceNormal = ActivePart.Geometry.GetNormal(ActivePart.ArraySourceIndex[V], PartTransform);
                    Vector3 Normal = new Vector3(SourceNormal.X, SourceNormal.Y, SourceNormal.Z);
                    VertexColor = Lighting.Apply(VertexColor, Normal, ActivePart.SelfIllumination, IsTwoSided, Vector3.Zero, Vector3.Zero);
                }

                VertexColor = Vector3.Clamp(VertexColor, Vector3.Zero, Vector3.One);
                if (ActivePart.IsTranslucent)
                {
                    ActivePart.ArrayVertex[V].Color = new Color(VertexColor.X * Source.W, VertexColor.Y * Source.W, VertexColor.Z * Source.W, Source.W);
                }
                else
                {
                    ActivePart.ArrayVertex[V].Color = new Color(VertexColor.X, VertexColor.Y, VertexColor.Z, 1f);
                }
            }
        }

        private void UpdateTextureCoordinates(SceneryPart ActivePart)
        {
            Vector2 Offset = ActivePart.UVOffset;
            if (ActivePart.UVAnimation != null)
            {
                double AnimationTime = Seconds;
                if (!ActivePart.UVAnimation.AccumulateLoops)
                {
                    AnimationTime = Seconds % ActivePart.UVAnimation.Duration;
                }

                Offset = ActivePart.UVAnimation.Sample(AnimationTime);
            }

            Offset = GltfTextureCoordinates.Wrap(Offset);
            for (int V = 0; V < ActivePart.ArrayVertex.Length; V++)
            {
                ActivePart.ArrayVertex[V].TextureCoordinate = GltfTextureCoordinates.Transform(ActivePart.ArraySourceUV[V], ActivePart.UVScale, ActivePart.UVRotation, Offset);
            }
        }

        private static void SendVertices(SceneryPart ActivePart)
        {
            ActivePart.VertexBuffer.SetData(ActivePart.ArrayVertex, 0, ActivePart.ArrayVertex.Length, SetDataOptions.Discard);
        }

        // The textures carry the alpha, so a part is drawn up to twice:
        // 1. Every part, writing depth, keeping only the opaque texels.
        // 2. The translucent parts back to front, blended, keeping only the other texels.
        // 3. The additive parts, without writing depth.
        public void Draw(GraphicsDevice GraphicsDevice, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Matrix World)
        {
            BlendState PreviousBlend = GraphicsDevice.BlendState;
            DepthStencilState PreviousDepth = GraphicsDevice.DepthStencilState;
            RasterizerState PreviousRasterizer = GraphicsDevice.RasterizerState;
            SamplerState PreviousSampler = GraphicsDevice.SamplerStates[0];

            Animated3DModel.SetModelDrawMatrices(ModelEffect, View, Projection, World);
            ModelEffect.Alpha = 1f;
            ModelEffect.ReferenceAlpha = byte.MaxValue;
            ModelEffect.AlphaFunction = CompareFunction.Equal;
            GraphicsDevice.BlendState = BlendState.Opaque;
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            ListTranslucentPart.Clear();
            ListAdditivePart.Clear();
            foreach (SceneryPart ActivePart in ListPart)
            {
                if (ActivePart.IsAdditive)
                {
                    ListAdditivePart.Add(ActivePart);
                    continue;
                }

                DrawPart(GraphicsDevice, ModelEffect, ActivePart);
                if (ActivePart.IsTranslucent)
                {
                    ListTranslucentPart.Add(ActivePart);
                }
            }

            Matrix ModelView = World * View;
            SortTranslucentParts(ModelView);
            ModelEffect.AlphaFunction = CompareFunction.Less;
            GraphicsDevice.BlendState = BlendState.AlphaBlend;
            GraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
            foreach (SceneryPart TranslucentPart in ListTranslucentPart)
            {
                DrawSortedPart(GraphicsDevice, ModelEffect, TranslucentPart, ModelView);
            }

            ModelEffect.AlphaFunction = CompareFunction.Always;
            GraphicsDevice.BlendState = AdditiveBlend;
            foreach (SceneryPart AdditivePart in ListAdditivePart)
            {
                DrawPart(GraphicsDevice, ModelEffect, AdditivePart);
            }

            GraphicsDevice.BlendState = PreviousBlend;
            GraphicsDevice.DepthStencilState = PreviousDepth;
            GraphicsDevice.RasterizerState = PreviousRasterizer;
            GraphicsDevice.SamplerStates[0] = PreviousSampler;
        }

        public void DrawPart(GraphicsDevice GraphicsDevice, AlphaTestEffect ModelEffect, SceneryPart ActivePart)
        {
            SetCullMode(GraphicsDevice, ModelEffect, ActivePart);
            ModelEffect.Texture = ActivePart.Texture;
            GraphicsDevice.SetVertexBuffer(ActivePart.VertexBuffer);
            foreach (EffectPass ActivePass in ModelEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                GraphicsDevice.SamplerStates[0] = ActivePart.TextureSampler;
                GraphicsDevice.DrawPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, 0, ActivePart.TriangleCount);
            }
        }

        private void DrawSortedPart(GraphicsDevice GraphicsDevice, AlphaTestEffect ModelEffect, SceneryPart TranslucentPart, Matrix ModelView)
        {
            SortTriangles(TranslucentPart, ModelView);
            if (TranslucentPart.SortedIndexBuffer == null)
            {
                TranslucentPart.SortedIndexBuffer = new DynamicIndexBuffer(GraphicsDevice, IndexElementSize.ThirtyTwoBits, TranslucentPart.ArraySortedIndex.Length, BufferUsage.WriteOnly);
            }

            TranslucentPart.SortedIndexBuffer.SetData(TranslucentPart.ArraySortedIndex, 0, TranslucentPart.ArraySortedIndex.Length, SetDataOptions.Discard);

            SetCullMode(GraphicsDevice, ModelEffect, TranslucentPart);
            ModelEffect.Texture = TranslucentPart.Texture;
            GraphicsDevice.SetVertexBuffer(TranslucentPart.VertexBuffer);
            GraphicsDevice.Indices = TranslucentPart.SortedIndexBuffer;
            foreach (EffectPass ActivePass in ModelEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                GraphicsDevice.SamplerStates[0] = TranslucentPart.TextureSampler;
                GraphicsDevice.DrawIndexedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, 0, 0, TranslucentPart.TriangleCount);
            }

            GraphicsDevice.Indices = null;
        }

        private static void SetCullMode(GraphicsDevice GraphicsDevice, AlphaTestEffect ModelEffect, SceneryPart ActivePart)
        {
            if (ActivePart.RenderMode != RenderModeAlpha)
            {
                GraphicsDevice.RasterizerState = RasterizerState.CullNone;
            }
            else if ((ModelEffect.World * ModelEffect.View * ModelEffect.Projection).Determinant() > 0f)
            {
                GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
            }
            else
            {
                GraphicsDevice.RasterizerState = RasterizerState.CullClockwise;
            }
        }

        // Parts whose bounds intersect, such as a water surface and its foam, form a cluster that keeps the file's draw order.
        // Sorting them by their own centroid would flip them as the camera turns. The clusters are sorted back to front.
        private void SortTranslucentParts(Matrix ModelView)
        {
            for (int P = 0; P < ListTranslucentPart.Count; P++)
            {
                ListTranslucentPart[P].Cluster = P;
                ArrayClusterCentroidSum[P] = Vector3.Zero;
                ArrayClusterPartCount[P] = 0;
            }

            for (int P = 0; P < ListTranslucentPart.Count; P++)
            {
                for (int O = P + 1; O < ListTranslucentPart.Count; O++)
                {
                    if (ListTranslucentPart[P].Bounds.Intersects(ListTranslucentPart[O].Bounds))
                    {
                        int PartCluster = GetCluster(P);
                        int OtherCluster = GetCluster(O);
                        ListTranslucentPart[Math.Max(PartCluster, OtherCluster)].Cluster = Math.Min(PartCluster, OtherCluster);
                    }
                }
            }

            // A cluster is numbered after its first part, so going up gives every part its final cluster.
            for (int P = 0; P < ListTranslucentPart.Count; P++)
            {
                SceneryPart TranslucentPart = ListTranslucentPart[P];
                TranslucentPart.Cluster = GetCluster(P);
                ArrayClusterCentroidSum[TranslucentPart.Cluster] += TranslucentPart.Centroid;
                ArrayClusterPartCount[TranslucentPart.Cluster]++;
            }

            foreach (SceneryPart TranslucentPart in ListTranslucentPart)
            {
                Vector3 ClusterCentroid = ArrayClusterCentroidSum[TranslucentPart.Cluster] / ArrayClusterPartCount[TranslucentPart.Cluster];
                TranslucentPart.ViewDepth = Vector3.Transform(ClusterCentroid, ModelView).Z;
            }

            ListTranslucentPart.Sort(CompareBackToFront);
        }

        private int GetCluster(int PartIndex)
        {
            int Cluster = PartIndex;
            while (ListTranslucentPart[Cluster].Cluster != Cluster)
            {
                Cluster = ListTranslucentPart[Cluster].Cluster;
            }

            return Cluster;
        }

        // View space looks down -Z, so the most negative depth is the farthest.
        private static int CompareBackToFront(SceneryPart FirstPart, SceneryPart SecondPart)
        {
            int DepthOrder = FirstPart.ViewDepth.CompareTo(SecondPart.ViewDepth);
            if (DepthOrder != 0)
            {
                return DepthOrder;
            }

            int ClusterOrder = FirstPart.Cluster.CompareTo(SecondPart.Cluster);
            if (ClusterOrder != 0)
            {
                return ClusterOrder;
            }

            return FirstPart.DrawOrder.CompareTo(SecondPart.DrawOrder);
        }

        // Blended parts don't write depth, so a closed shell needs its far side drawn before its near side.
        private static void SortTriangles(SceneryPart TranslucentPart, Matrix ModelView)
        {
            if (TranslucentPart.ArrayTriangleOrder == null)
            {
                TranslucentPart.ArrayTriangleOrder = new int[TranslucentPart.TriangleCount];
                TranslucentPart.ArrayTriangleSortKey = new long[TranslucentPart.TriangleCount];
                TranslucentPart.ArraySortedIndex = new int[TranslucentPart.TriangleCount * 3];
            }

            for (int T = 0; T < TranslucentPart.TriangleCount; T++)
            {
                int FirstVertex = T * 3;
                Vector3 PositionSum = TranslucentPart.ArrayVertex[FirstVertex].Position + TranslucentPart.ArrayVertex[FirstVertex + 1].Position + TranslucentPart.ArrayVertex[FirstVertex + 2].Position;
                TriangleDepthBits DepthBits = new TriangleDepthBits();
                DepthBits.Value = PositionSum.X * ModelView.M13 + PositionSum.Y * ModelView.M23 + PositionSum.Z * ModelView.M33;
                int OrderedDepth = DepthBits.Bits;
                if (OrderedDepth < 0)
                {
                    OrderedDepth = int.MinValue - OrderedDepth;
                }

                // The low bits keep the file's order when two triangles have the same depth.
                TranslucentPart.ArrayTriangleSortKey[T] = (Convert.ToInt64(OrderedDepth) << 32) + T;
                TranslucentPart.ArrayTriangleOrder[T] = T;
            }

            Array.Sort(TranslucentPart.ArrayTriangleSortKey, TranslucentPart.ArrayTriangleOrder);
            for (int T = 0; T < TranslucentPart.TriangleCount; T++)
            {
                int FirstVertex = TranslucentPart.ArrayTriangleOrder[T] * 3;
                TranslucentPart.ArraySortedIndex[T * 3] = FirstVertex;
                TranslucentPart.ArraySortedIndex[T * 3 + 1] = FirstVertex + 1;
                TranslucentPart.ArraySortedIndex[T * 3 + 2] = FirstVertex + 2;
            }
        }

        public void Dispose()
        {
            foreach (SceneryPart ActivePart in ListPart)
            {
                ActivePart.VertexBuffer.Dispose();
                if (ActivePart.SortedIndexBuffer != null)
                {
                    ActivePart.SortedIndexBuffer.Dispose();
                }

                if (ActivePart.TextureSampler != SamplerState.LinearWrap)
                {
                    ActivePart.TextureSampler.Dispose();
                }
            }

            foreach (GltfImage ActiveImage in DicImageByIndex.Values)
            {
                ActiveImage.Texture.Dispose();
            }

            AdditiveBlend.Dispose();
        }
    }
}
