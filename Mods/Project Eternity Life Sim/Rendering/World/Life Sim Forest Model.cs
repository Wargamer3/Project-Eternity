using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Runtime;
using SharpGLTF.Schema2;
using SharpGLTF.Transforms;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class LifeSimForestModel : LifeSimModel
    {
        private DynamicVertexBuffer Instances;
        private InstanceVertex[] ArrayInstanceScratch;
        private readonly Dictionary<MeshPart, ForestMeshData> DicForestMesh;
        private readonly List<ClusteredMesh> ListVisibleMesh;
        private readonly Effect LeafEffect;

        private sealed class ForestMeshData
        {
            public readonly ClusteredMesh DrawMesh;
            public readonly bool IsLeaf;
            public IndexBuffer DetailIndices;
            public IndexBuffer FarIndices;
            public int DetailPrimitives;
            public int FarPrimitives;
            public FoliageImpostor Impostor;
            public Vector3 Center;

            public ForestMeshData(MeshPart Part, bool IsLeaf)
            {
                DrawMesh = new ClusteredMesh(Part, Matrix.Identity, false);
                this.IsLeaf = IsLeaf;
            }
        }

        private sealed class ClusteredMesh
        {
            public readonly MeshPart Part;
            public Matrix Node;
            public bool InverseCull;

            public ClusteredMesh(MeshPart Part, Matrix Node, bool InverseCull)
            {
                this.Part = Part;
                this.Node = Node;
                this.InverseCull = InverseCull;
            }
        }

        public LifeSimForestModel(GraphicsDevice Device, Microsoft.Xna.Framework.Content.ContentManager Content, string FilePath, Effect LeafEffect)
            : base(Device, Content, FilePath, new GltfModelImportOptions { KeepMeshVertices = true, SkinnedEffectAsset = LifeSimModelLighting.ShaderAsset })
        {
            this.LeafEffect = LeafEffect;
            ArrayInstanceScratch = new InstanceVertex[64];
            DicForestMesh = new Dictionary<MeshPart, ForestMeshData>();
            ListVisibleMesh = new List<ClusteredMesh>();
            try
            {
                foreach (DrawableGroup Group in Groups)
                {
                    foreach (MeshPart Part in Group.Parts)
                    {
                        bool IsLeaf = !Group.Skinned && Part.Material.Alpha == AlphaMode.BLEND && Part.Material.DoubleSided;
                        ForestMeshData MeshData = new ForestMeshData(Part, IsLeaf);
                        DicForestMesh.Add(Part, MeshData);
                        if (IsLeaf)
                        {
                            PrepareLeafGeometry(Device, Part);
                        }
                        PrepareMeshLevels(Device, Part, Part.ShadowIndices);
                        Part.ArrayBindVertex = null;
                    }
                }
                if (HasMorphs && AnimationNames.Count > 0)
                {
                    SetAnimationSeconds(AnimationSeconds);
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public override void Dispose()
        {
            // A failed base load can dispose the model before forest resources exist.
            if (DicForestMesh != null)
            {
                foreach (ForestMeshData MeshData in DicForestMesh.Values)
                {
                    if (MeshData.DetailIndices != null)
                    {
                        MeshData.DetailIndices.Dispose();
                    }
                    if (MeshData.FarIndices != null)
                    {
                        MeshData.FarIndices.Dispose();
                    }
                    if (MeshData.Impostor != null)
                    {
                        MeshData.Impostor.Dispose();
                    }
                }
                DicForestMesh.Clear();
            }
            if (Instances != null)
            {
                Instances.Dispose();
                Instances = null;
            }
            base.Dispose();
        }

        private void UpdateForestVertices()
        {
            PoseCorrectives();
            foreach (DrawableGroup Group in Groups)
            {
                foreach (MeshPart Part in Group.Parts)
                {
                    UpdateMaterialVertices(Part, out _);
                }
            }
        }

        private void PrepareLeafGeometry(GraphicsDevice Device, MeshPart Part)
        {
            RigidVertex[] ArrayFrontVertex = Part.ArrayBindVertex;
            int[] ArrayFrontIndex = Part.ShadowIndices;
            BakeFoliageOcclusion(Part, ArrayFrontVertex, ArrayFrontIndex, Part.ColorMap);
            RigidVertex[] ArrayLeafVertex = MirrorLeaves(ArrayFrontVertex);
            Part.BindPositions = new Vector3[ArrayLeafVertex.Length];
            for (int V = 0; V < ArrayLeafVertex.Length; V++)
            {
                Part.BindPositions[V] = ArrayLeafVertex[V].Position;
            }

            // The back faces must receive the same morph displacement and the opposite normal change.
            Part.MorphBasePosition = CopyMirroredVectors(Part.MorphBasePosition, false);
            Part.MorphBaseNormal = CopyMirroredVectors(Part.MorphBaseNormal, true);
            Part.MorphPositionDelta = CopyMirroredDeltas(Part.MorphPositionDelta, false);
            Part.MorphNormalDelta = CopyMirroredDeltas(Part.MorphNormalDelta, true);
            Part.Vertices.Dispose();
            if (Part.RigidSource != null)
            {
                Part.RigidSource = ArrayLeafVertex;
                Part.RigidScratch = new RigidVertex[ArrayLeafVertex.Length];
                Array.Copy(ArrayLeafVertex, Part.RigidScratch, ArrayLeafVertex.Length);
                Part.Vertices = new DynamicVertexBuffer(Device, RigidVertex.Declaration, ArrayLeafVertex.Length, BufferUsage.WriteOnly);
            }
            else
            {
                Part.Vertices = new VertexBuffer(Device, RigidVertex.Declaration, ArrayLeafVertex.Length, BufferUsage.WriteOnly);
            }
            Part.Vertices.SetData(ArrayLeafVertex);
            if (Part.LitVertices != null)
            {
                SkinnedVertex[] ArrayBoth = new SkinnedVertex[Part.ShadowVertices.Length * 2];
                Array.Copy(Part.ShadowVertices, ArrayBoth, Part.ShadowVertices.Length);
                for (int V = 0; V < Part.ShadowVertices.Length; V++)
                {
                    ArrayBoth[Part.ShadowVertices.Length + V] = Part.ShadowVertices[V];
                    ArrayBoth[Part.ShadowVertices.Length + V].Normal = -Part.ShadowVertices[V].Normal;
                }
                Part.ShadowVertices = ArrayBoth;
                Part.LitVertices.Dispose();
                Part.LitVertices = new VertexBuffer(Device, SkinnedVertex.Declaration, ArrayBoth.Length, BufferUsage.WriteOnly);
                Part.LitVertices.SetData(ArrayBoth);
            }
            if (Part.ArraySourceVertexColor != null)
            {
                System.Numerics.Vector4[] ArrayBoth = new System.Numerics.Vector4[Part.ArraySourceVertexColor.Length * 2];
                Array.Copy(Part.ArraySourceVertexColor, ArrayBoth, Part.ArraySourceVertexColor.Length);
                Array.Copy(Part.ArraySourceVertexColor, 0, ArrayBoth, Part.ArraySourceVertexColor.Length, Part.ArraySourceVertexColor.Length);
                Part.ArraySourceVertexColor = ArrayBoth;
            }

            int[] ArrayLeafIndex = new int[ArrayFrontIndex.Length * 2];
            Array.Copy(ArrayFrontIndex, ArrayLeafIndex, ArrayFrontIndex.Length);
            for (int I = 0; I < ArrayFrontIndex.Length; I += 3)
            {
                ArrayLeafIndex[ArrayFrontIndex.Length + I] = ArrayFrontIndex[I] + ArrayFrontVertex.Length;
                ArrayLeafIndex[ArrayFrontIndex.Length + I + 1] = ArrayFrontIndex[I + 2] + ArrayFrontVertex.Length;
                ArrayLeafIndex[ArrayFrontIndex.Length + I + 2] = ArrayFrontIndex[I + 1] + ArrayFrontVertex.Length;
            }
            Part.Indices.Dispose();
            Part.Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ArrayLeafIndex.Length, BufferUsage.WriteOnly);
            Part.Indices.SetData(ArrayLeafIndex);
            Part.ShadowIndices = ArrayLeafIndex;
            Part.PrimitiveCount = ArrayLeafIndex.Length / 3;
            Part.WriteTranslucentDepth = true;
        }

        private static Vector3[] CopyMirroredVectors(Vector3[] ArraySource, bool Invert)
        {
            if (ArraySource == null)
            {
                return null;
            }
            Vector3[] ArrayBoth = new Vector3[ArraySource.Length * 2];
            Array.Copy(ArraySource, ArrayBoth, ArraySource.Length);
            for (int V = 0; V < ArraySource.Length; V++)
            {
                ArrayBoth[ArraySource.Length + V] = ArraySource[V];
                if (Invert)
                {
                    ArrayBoth[ArraySource.Length + V] = -ArraySource[V];
                }
            }
            return ArrayBoth;
        }

        private static Vector3[][] CopyMirroredDeltas(Vector3[][] ArraySource, bool Invert)
        {
            if (ArraySource == null)
            {
                return null;
            }
            Vector3[][] ArrayBoth = new Vector3[ArraySource.Length][];
            for (int M = 0; M < ArraySource.Length; M++)
            {
                ArrayBoth[M] = CopyMirroredVectors(ArraySource[M], Invert);
            }
            return ArrayBoth;
        }

        private static Matrix CopyRigidWorldMatrix(DrawableInstance Drawable)
        {
            RigidTransform Transform = (RigidTransform)Drawable.Transform;
            return ToXna(Transform.WorldMatrix);
        }

        public void DrawDepth(Effect Depth, Matrix View, Matrix Projection, Matrix World, bool Leaves)
        {
            if (IsDisposed || Depth == null || Groups.Count == 0 || Scene == null)
            {
                return;
            }
            UpdateForestVertices();
            GraphicsDevice Device = Depth.GraphicsDevice;
            int G = 0;
            foreach (DrawableInstance Drawable in Scene)
            {
                DrawableGroup Group = Groups[G];
                G++;
                if (!Drawable.Transform.Visible)
                {
                    continue;
                }
                foreach (MeshPart Part in Group.Parts)
                {
                    if (!Leaves && DicForestMesh[Part].IsLeaf)
                    {
                        continue;
                    }
                    DrawPartDepth(Device, Depth, Part, Drawable.Transform, World, View, Projection);
                }
            }
        }

        protected override void DrawRigidDepth(GraphicsDevice Device, Effect Depth, MeshPart Part, Matrix Node, Matrix Instance, Matrix View, Matrix Projection)
        {
            UpdateMaterialVertices(Part, out _);
            if (DicForestMesh[Part].IsLeaf && Part.ColorMap != null && Part.Vertices != null && DrawLeafDepth(Device, Depth, Part, Node, Instance, View, Projection))
            {
                return;
            }
            base.DrawRigidDepth(Device, Depth, Part, Node, Instance, View, Projection);
        }

        protected override EffectPassCollection GetRigidPasses(MeshPart Part, Matrix World, Matrix View, Matrix Projection)
        {
            if (DicForestMesh[Part].IsLeaf && LeafEffect != null && Part.ColorMap != null)
            {
                EffectTechnique Technique = FindTechnique(LeafEffect, "Leaf");
                if (Technique != null)
                {
                    BindLeaf(LeafEffect, World, View, Projection, Part);
                    LeafEffect.CurrentTechnique = Technique;
                    return Technique.Passes;
                }
            }
            else if (Part.BasicEffect != null && BarkPasses(World, View, Projection, Part.ColorMap, out EffectPassCollection Passes))
            {
                return Passes;
            }
            EffectPassCollection DefaultPasses = base.GetRigidPasses(Part, World, View, Projection);
            if (Part.BasicEffect != null)
            {
                LifeSimModelLighting.World.SetEffectLighting(Part.BasicEffect);
            }
            return DefaultPasses;
        }

        public void DrawMany(Matrix View, Matrix Projection, Matrix[] ArrayWorld, int Count, bool Translucent)
        {
            if (IsDisposed || Count <= 0 || ArrayWorld == null || Groups.Count == 0 || Scene == null)
            {
                return;
            }
            UpdateForestVertices();

            if (LeafEffect == null || FindTechnique(LeafEffect, "LeafInst") == null || FindTechnique(LeafEffect, "BarkInst") == null || HasSkinned())
            {
                for (int W = 0; W < Count; W++)
                {
                    DrawPass(View, Projection, ArrayWorld[W], Translucent);
                }

                return;
            }

            GraphicsDevice Device = LeafEffect.GraphicsDevice;
            EffectTechnique Previous = LeafEffect.CurrentTechnique;
            UploadInstances(Device, ArrayWorld, Count);
            bool ViewReflects = View.Determinant() < 0f;
            int GroupIndex = 0;
            foreach (DrawableInstance Drawable in Scene)
            {
                DrawableGroup Group = Groups[GroupIndex];
                GroupIndex++;
                if (!Drawable.Transform.Visible || Group.Parts.Count == 0)
                {
                    continue;
                }

                Matrix Node = CopyRigidWorldMatrix(Drawable) * ReflectZ;
                bool InverseCull = Drawable.Transform.FlipFaces ^ UndoReflectZ ^ ViewReflects ^ ReverseCulling;
                foreach (MeshPart Part in Group.Parts)
                {
                    if (Part.Translucent != Translucent || Part.Vertices == null || Part.Indices == null || Part.PrimitiveCount < 1 || Part.ColorMap == null)
                    {
                        continue;
                    }

                    string TechniqueName = "BarkInst";
                    if (DicForestMesh[Part].IsLeaf)
                    {
                        TechniqueName = "LeafInst";
                    }
                    EffectTechnique Technique = FindTechnique(LeafEffect, TechniqueName);
                    if (Technique == null)
                    {
                        continue;
                    }

                    BindLeaf(LeafEffect, Node, View, Projection, Part);
                    LeafEffect.Parameters["PartWorld"].SetValue(Node);
                    LeafEffect.CurrentTechnique = Technique;
                    RasterizerState Cull;
                    if (Part.Translucent || Part.DoubleSided || DicForestMesh[Part].IsLeaf)
                    {
                        Cull = RasterizerState.CullNone;
                    }
                    else if (InverseCull)
                    {
                        Cull = RasterizerState.CullClockwise;
                    }
                    else
                    {
                        Cull = RasterizerState.CullCounterClockwise;
                    }
                    BlendState Blend;
                    if (Part.Translucent)
                    {
                        Blend = BlendState.NonPremultiplied;
                    }
                    else
                    {
                        Blend = BlendState.Opaque;
                    }
                    DepthStencilState Depth;
                    if (Part.Translucent && !DicForestMesh[Part].IsLeaf)
                    {
                        Depth = DepthStencilState.DepthRead;
                    }
                    else
                    {
                        Depth = DepthStencilState.Default;
                    }
                    DrawInstanced(Device, Part, Technique, Cull, Blend, Depth, Count);
                }
            }

            LeafEffect.CurrentTechnique = Previous;
        }

        public void DrawDepthMany(Effect Depth, Matrix View, Matrix Projection, Matrix[] ArrayWorld, int Count, bool Leaves)
        {
            if (IsDisposed || Depth == null || Count <= 0 || ArrayWorld == null || Groups.Count == 0 || Scene == null)
            {
                return;
            }
            UpdateForestVertices();

            if (FindTechnique(Depth, "RigidInst") == null || HasSkinned())
            {
                for (int W = 0; W < Count; W++)
                {
                    DrawDepth(Depth, View, Projection, ArrayWorld[W], Leaves);
                }

                return;
            }

            GraphicsDevice Device = Depth.GraphicsDevice;
            EffectTechnique Previous = Depth.CurrentTechnique;
            UploadInstances(Device, ArrayWorld, Count);
            Depth.Parameters["ViewProj"].SetValue(View * Projection);
            int GroupIndex = 0;
            foreach (DrawableInstance Drawable in Scene)
            {
                DrawableGroup Group = Groups[GroupIndex];
                GroupIndex++;
                if (!Drawable.Transform.Visible || Group.Parts.Count == 0 || !(Drawable.Transform is RigidTransform))
                {
                    continue;
                }

                Matrix Node = CopyRigidWorldMatrix(Drawable) * ReflectZ;
                Depth.Parameters["PartWorld"].SetValue(Node);
                foreach (MeshPart Part in Group.Parts)
                {
                    if (Part.Vertices == null || Part.Indices == null || Part.PrimitiveCount < 1)
                    {
                        continue;
                    }

                    if (DicForestMesh[Part].IsLeaf)
                    {
                        if (!Leaves || Part.ColorMap == null)
                        {
                            continue;
                        }

                        EffectTechnique LeavesTechnique = FindTechnique(Depth, "FoliageInst");
                        if (LeavesTechnique == null)
                        {
                            continue;
                        }

                        Depth.Parameters["World"].SetValue(Node);
                        if (Depth.Parameters["Pivot"] != null)
                        {
                            Depth.Parameters["Pivot"].SetValue(Node.Translation);
                        }
                        if (Depth.Parameters["WindTime"] != null)
                        {
                            Depth.Parameters["WindTime"].SetValue(LeafEffect.Parameters["WindTime"].GetValueSingle());
                        }
                        if (Depth.Parameters["WindDir"] != null)
                        {
                            Depth.Parameters["WindDir"].SetValue(LeafEffect.Parameters["WindDir"].GetValueVector2());
                        }
                        if (Depth.Parameters["WindStrength"] != null)
                        {
                            Depth.Parameters["WindStrength"].SetValue(LeafEffect.Parameters["WindStrength"].GetValueSingle());
                        }
                        if (Depth.Parameters["AlphaCut"] != null)
                        {
                            Depth.Parameters["AlphaCut"].SetValue(0.4f);
                        }
                        if (Depth.Parameters["ColorMap"] != null)
                        {
                            Depth.Parameters["ColorMap"].SetValue(Part.ColorMap);
                        }
                        Depth.CurrentTechnique = LeavesTechnique;
                        DrawInstanced(Device, Part, LeavesTechnique, RasterizerState.CullNone, BlendState.Opaque, DepthStencilState.Default, Count);
                        continue;
                    }

                    EffectTechnique Trunks = FindTechnique(Depth, "RigidInst");
                    if (Trunks == null)
                    {
                        continue;
                    }

                    Depth.CurrentTechnique = Trunks;
                    DrawInstanced(Device, Part, Trunks, RasterizerState.CullNone, BlendState.Opaque, DepthStencilState.Default, Count);
                }
            }

            Depth.CurrentTechnique = Previous;
        }

        public bool ClusterReady
        {
            get
            {
                return !HasSkinned();
            }
        }

        public int WriteClusterArgs(Effect Effect, uint[] ArrayArguments, bool Translucent, bool Depth, bool Leaves)
        {
            int Slot = 0;
            foreach (ClusteredMesh ActiveMesh in GetClusteredMeshes(Effect, false, Translucent, Depth, Leaves))
            {
                MeshPart Part = ActiveMesh.Part;
                int Index = Slot * 5;
                ArrayArguments[Index] = Convert.ToUInt32(Part.PrimitiveCount * 3);
                ArrayArguments[Index + 1] = 0;
                ArrayArguments[Index + 2] = 0;
                ArrayArguments[Index + 3] = 0;
                ArrayArguments[Index + 4] = 0;
                Slot++;
            }
            return Slot;
        }

        public void DrawClustered(Effect Effect, Matrix View, Matrix Projection, VertexBuffer Instances, ComputeBuffer Arguments, bool Translucent, bool Depth, bool Leaves)
        {
            if (IsDisposed || Effect == null || Instances == null || Arguments == null || Groups.Count == 0 || Scene == null || HasSkinned())
            {
                return;
            }

            GraphicsDevice Device = Effect.GraphicsDevice;
            EffectTechnique Previous = Effect.CurrentTechnique;
            if (Depth)
            {
                Effect.Parameters["ViewProj"].SetValue(View * Projection);
            }

            int Slot = 0;
            bool ViewReflects = !Depth && View.Determinant() < 0f;
            foreach (ClusteredMesh ActiveMesh in GetClusteredMeshes(Effect, ViewReflects, Translucent, Depth, Leaves))
            {
                MeshPart Part = ActiveMesh.Part;
                Matrix Node = ActiveMesh.Node;
                bool InverseCull = ActiveMesh.InverseCull;
                int Offset = Slot * 20;
                Slot++;
                if (Depth)
                {
                    Effect.Parameters["PartWorld"].SetValue(Node);
                    if (DicForestMesh[Part].IsLeaf)
                    {
                        Effect.Parameters["World"].SetValue(Node);
                        if (Effect.Parameters["Pivot"] != null)
                        {
                            Effect.Parameters["Pivot"].SetValue(Node.Translation);
                        }
                        if (Effect.Parameters["WindTime"] != null)
                        {
                            Effect.Parameters["WindTime"].SetValue(LeafEffect.Parameters["WindTime"].GetValueSingle());
                        }
                        if (Effect.Parameters["WindDir"] != null)
                        {
                            Effect.Parameters["WindDir"].SetValue(LeafEffect.Parameters["WindDir"].GetValueVector2());
                        }
                        if (Effect.Parameters["WindStrength"] != null)
                        {
                            Effect.Parameters["WindStrength"].SetValue(LeafEffect.Parameters["WindStrength"].GetValueSingle());
                        }
                        if (Effect.Parameters["AlphaCut"] != null)
                        {
                            Effect.Parameters["AlphaCut"].SetValue(0.4f);
                        }
                        if (Effect.Parameters["ColorMap"] != null)
                        {
                            Effect.Parameters["ColorMap"].SetValue(Part.ColorMap);
                        }
                        Effect.CurrentTechnique = FindTechnique(Effect, "FoliageInst");
                        DrawIndirect(Device, Part, Effect.CurrentTechnique, RasterizerState.CullNone, BlendState.Opaque, DepthStencilState.Default, Instances, Arguments, Offset);
                        continue;
                    }

                    Effect.CurrentTechnique = FindTechnique(Effect, "RigidInst");
                    DrawIndirect(Device, Part, Effect.CurrentTechnique, RasterizerState.CullNone, BlendState.Opaque, DepthStencilState.Default, Instances, Arguments, Offset);
                    continue;
                }

                string TechniqueName = "BarkInst";
                if (DicForestMesh[Part].IsLeaf)
                {
                    TechniqueName = "LeafInst";
                }
                EffectTechnique Technique = FindTechnique(Effect, TechniqueName);
                BindLeaf(Effect, Node, View, Projection, Part);
                Effect.Parameters["PartWorld"].SetValue(Node);
                Effect.CurrentTechnique = Technique;
                RasterizerState Cull;
                if (Part.Translucent || Part.DoubleSided || DicForestMesh[Part].IsLeaf)
                {
                    Cull = RasterizerState.CullNone;
                }
                else if (InverseCull)
                {
                    Cull = RasterizerState.CullClockwise;
                }
                else
                {
                    Cull = RasterizerState.CullCounterClockwise;
                }
                BlendState Blend;
                if (Part.Translucent)
                {
                    Blend = BlendState.NonPremultiplied;
                }
                else
                {
                    Blend = BlendState.Opaque;
                }
                DepthStencilState DepthState;
                if (Part.Translucent && !DicForestMesh[Part].IsLeaf)
                {
                    DepthState = DepthStencilState.DepthRead;
                }
                else
                {
                    DepthState = DepthStencilState.Default;
                }
                DrawIndirect(Device, Part, Technique, Cull, Blend, DepthState, Instances, Arguments, Offset);
            }
            Effect.CurrentTechnique = Previous;
        }

        private List<ClusteredMesh> GetClusteredMeshes(Effect Effect, bool ViewReflects, bool Translucent, bool Depth, bool Leaves)
        {
            ListVisibleMesh.Clear();
            if (IsDisposed || Groups.Count == 0 || Scene == null || HasSkinned())
            {
                return ListVisibleMesh;
            }
            UpdateForestVertices();

            int GroupIndex = 0;
            foreach (DrawableInstance Drawable in Scene)
            {
                DrawableGroup Group = Groups[GroupIndex];
                GroupIndex++;
                if (!Drawable.Transform.Visible || Group.Parts.Count == 0 || !(Drawable.Transform is RigidTransform))
                {
                    continue;
                }

                Matrix Node = CopyRigidWorldMatrix(Drawable) * ReflectZ;
                bool InverseCull = Drawable.Transform.FlipFaces ^ UndoReflectZ ^ ViewReflects ^ ReverseCulling;
                foreach (MeshPart Part in Group.Parts)
                {
                    if (Part.Vertices == null || Part.Indices == null || Part.PrimitiveCount < 1 || !ClusterPart(Effect, Part, Translucent, Depth, Leaves))
                    {
                        continue;
                    }

                    ClusteredMesh ActiveMesh = DicForestMesh[Part].DrawMesh;
                    ActiveMesh.Node = Node;
                    ActiveMesh.InverseCull = InverseCull;
                    ListVisibleMesh.Add(ActiveMesh);
                }
            }
            return ListVisibleMesh;
        }

        bool ClusterPart(Effect Effect, MeshPart Part, bool Translucent, bool Depth, bool Leaves)
        {
            if (Depth)
            {
                if (DicForestMesh[Part].IsLeaf)
                {
                    return Leaves && Part.ColorMap != null && FindTechnique(Effect, "FoliageInst") != null;
                }

                return FindTechnique(Effect, "RigidInst") != null;
            }

            if (Part.Translucent != Translucent || Part.ColorMap == null)
            {
                return false;
            }

            string TechniqueName = "BarkInst";
            if (DicForestMesh[Part].IsLeaf)
            {
                TechniqueName = "LeafInst";
            }
            return FindTechnique(Effect, TechniqueName) != null;
        }

        static void DrawIndirect(GraphicsDevice Device, MeshPart Part, EffectTechnique Technique, RasterizerState Cull, BlendState Blend, DepthStencilState Depth, VertexBuffer Instances,
            ComputeBuffer Arguments, int Offset)
        {
            DrawIndirect(Device, Part, Technique, Cull, Blend, Depth, Instances, Arguments, Offset, Part.Indices);
        }

        static void DrawIndirect(GraphicsDevice Device, MeshPart Part, EffectTechnique Technique, RasterizerState Cull, BlendState Blend, DepthStencilState Depth, VertexBuffer Instances,
            ComputeBuffer Arguments, int Offset, IndexBuffer Indices)
        {
            if (Technique == null || Indices == null)
            {
                return;
            }

            foreach (EffectPass Pass in Technique.Passes)
            {
                Pass.Apply();
                Device.SetVertexBuffers(new VertexBufferBinding(Part.Vertices, 0, 0), new VertexBufferBinding(Instances, 0, 1));
                Device.Indices = Indices;
                Device.RasterizerState = Cull;
                Device.BlendState = Blend;
                Device.DepthStencilState = Depth;
                Device.DrawIndexedInstancedIndirect(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, Arguments, Offset);
            }
        }

        bool DrawLeafDepth(GraphicsDevice Device, Effect Depth, MeshPart Part, Matrix Node, Matrix Instance, Matrix View, Matrix Projection)
        {
            // The shadow effect is already loaded. Its Foliage pass cuts on the leaf texture.
            if (Depth == null)
            {
                return false;
            }

            EffectTechnique Technique = null;
            foreach (EffectTechnique ActiveTechnique in Depth.Techniques)
            {
                if (ActiveTechnique.Name == "Foliage")
                {
                    Technique = ActiveTechnique;
                    break;
                }
            }

            if (Technique == null)
            {
                return false;
            }

            Matrix World = Node * Instance;
            EffectParameter WorldParameter = Depth.Parameters["World"];
            EffectParameter ViewParameter = Depth.Parameters["ViewProj"];
            EffectParameter PivotParameter = Depth.Parameters["Pivot"];
            EffectParameter TimeParameter = Depth.Parameters["WindTime"];
            EffectParameter DirParameter = Depth.Parameters["WindDir"];
            EffectParameter StrengthParameter = Depth.Parameters["WindStrength"];
            EffectParameter CutParameter = Depth.Parameters["AlphaCut"];
            EffectParameter MapParameter = Depth.Parameters["ColorMap"];
            if (WorldParameter == null || ViewParameter == null || MapParameter == null)
            {
                return false;
            }

            WorldParameter.SetValue(World);
            ViewParameter.SetValue(View * Projection);
            if (PivotParameter != null)
            {
                PivotParameter.SetValue(World.Translation);
            }
            if (TimeParameter != null)
            {
                TimeParameter.SetValue(LeafEffect.Parameters["WindTime"].GetValueSingle());
            }
            if (DirParameter != null)
            {
                DirParameter.SetValue(LeafEffect.Parameters["WindDir"].GetValueVector2());
            }
            if (StrengthParameter != null)
            {
                StrengthParameter.SetValue(LeafEffect.Parameters["WindStrength"].GetValueSingle());
            }
            if (CutParameter != null)
            {
                CutParameter.SetValue(0.4f);
            }
            MapParameter.SetValue(Part.ColorMap);

            EffectTechnique Previous = Depth.CurrentTechnique;
            Depth.CurrentTechnique = Technique;
            Device.SetVertexBuffer(Part.Vertices);
            Device.Indices = Part.Indices;
            foreach (EffectPass Pass in Technique.Passes)
            {
                Pass.Apply();
                Device.RasterizerState = RasterizerState.CullNone;
                Device.BlendState = BlendState.Opaque;
                Device.DepthStencilState = DepthStencilState.Default;
                Device.DrawIndexedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, 0, 0, Part.PrimitiveCount);
            }

            Depth.CurrentTechnique = Previous;
            return true;
        }

        void DrawInstanced(GraphicsDevice Device, MeshPart Part, EffectTechnique Technique, RasterizerState Cull, BlendState Blend, DepthStencilState Depth, int Count)
        {
            foreach (EffectPass Pass in Technique.Passes)
            {
                Pass.Apply();
                Device.SetVertexBuffers(new VertexBufferBinding(Part.Vertices, 0, 0), new VertexBufferBinding(Instances, 0, 1));
                Device.Indices = Part.Indices;
                Device.RasterizerState = Cull;
                Device.BlendState = Blend;
                Device.DepthStencilState = Depth;
                Device.DrawInstancedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, 0, 0, Part.PrimitiveCount, Count);
            }
        }

        void UploadInstances(GraphicsDevice Device, Matrix[] ArrayWorld, int Count)
        {
            if (ArrayInstanceScratch.Length < Count)
            {
                ArrayInstanceScratch = new InstanceVertex[Math.Max(Count, ArrayInstanceScratch.Length * 2)];
            }

            for (int W = 0; W < Count; W++)
            {
                Matrix World = ArrayWorld[W];
                ArrayInstanceScratch[W].Row0 = new Vector4(World.M11, World.M12, World.M13, World.M14);
                ArrayInstanceScratch[W].Row1 = new Vector4(World.M21, World.M22, World.M23, World.M24);
                ArrayInstanceScratch[W].Row2 = new Vector4(World.M31, World.M32, World.M33, World.M34);
                ArrayInstanceScratch[W].Row3 = new Vector4(World.M41, World.M42, World.M43, World.M44);
            }

            if (Instances == null || Instances.IsDisposed || Instances.GraphicsDevice != Device || Instances.VertexCount < Count)
            {
                if (Instances != null && !Instances.IsDisposed)
                {
                    Instances.Dispose();
                }

                Instances = new DynamicVertexBuffer(Device, InstanceVertex.Declaration, Math.Max(Count, 256), BufferUsage.WriteOnly);
            }

            Instances.SetData(ArrayInstanceScratch, 0, Count, SetDataOptions.Discard);
        }

        void BindLeaf(Effect Effect, Matrix World, Matrix View, Matrix Projection, MeshPart Part)
        {
            BindLeaf(Effect, World, View, Projection, Part.ColorMap);
            EffectParameter CenterParameter = Effect.Parameters["FoliageCenter"];
            if (CenterParameter != null)
            {
                CenterParameter.SetValue(DicForestMesh[Part].Center);
            }
        }

        void BindLeaf(Effect Effect, Matrix World, Matrix View, Matrix Projection, Texture2D Texture)
        {
            Effect.Parameters["World"].SetValue(World);
            Effect.Parameters["ViewProj"].SetValue(View * Projection);
            Effect.Parameters["Pivot"].SetValue(World.Translation);
            Effect.Parameters["WindTime"].SetValue(LeafEffect.Parameters["WindTime"].GetValueSingle());
            Effect.Parameters["WindDir"].SetValue(LeafEffect.Parameters["WindDir"].GetValueVector2());
            Effect.Parameters["WindStrength"].SetValue(LeafEffect.Parameters["WindStrength"].GetValueSingle());
            Effect.Parameters["SunDir"].SetValue(LeafEffect.Parameters["SunDir"].GetValueVector3());
            Effect.Parameters["SunColor"].SetValue(LeafEffect.Parameters["SunColor"].GetValueVector3());
            Effect.Parameters["Ambient"].SetValue(LeafEffect.Parameters["Ambient"].GetValueVector3());
            EffectParameter FillDirection = Effect.Parameters["FillDir"];
            if (FillDirection != null)
            {
                FillDirection.SetValue(LeafEffect.Parameters["FillDir"].GetValueVector3());
            }

            EffectParameter FillTint = Effect.Parameters["FillColor"];
            if (FillTint != null)
            {
                FillTint.SetValue(LeafEffect.Parameters["FillColor"].GetValueVector3());
            }

            Effect.Parameters["AlphaCut"].SetValue(0.4f);
            Effect.Parameters["ColorMap"].SetValue(Texture);
        }

        bool BarkPasses(Matrix World, Matrix View, Matrix Projection, Texture2D Texture, out EffectPassCollection Passes)
        {
            Passes = null;
            if (LeafEffect == null || Texture == null)
            {
                return false;
            }

            BindLeaf(LeafEffect, World, View, Projection, Texture);
            foreach (EffectTechnique ActiveTechnique in LeafEffect.Techniques)
            {
                if (ActiveTechnique.Name != "Bark")
                {
                    continue;
                }

                LeafEffect.CurrentTechnique = ActiveTechnique;
                Passes = ActiveTechnique.Passes;
                return true;
            }

            return false;
        }

        private void PrepareMeshLevels(GraphicsDevice Device, MeshPart Part, int[] ArrayIndices)
        {
            if (Part.BindPositions == null)
            {
                return;
            }

            int[] ArrayDetail;
            int[] ArrayFar;
            if (Part.AlphaEffect != null || Part.Translucent)
            {
                ForestLod.SplitFoliage(Part.BindPositions, ArrayIndices, out ArrayDetail, out ArrayFar);
            }
            else
            {
                ForestLod.Split(Part.BindPositions, ArrayIndices, out ArrayDetail, out ArrayFar);
            }
            if (ArrayDetail != null && ArrayDetail.Length >= 3 && ArrayDetail.Length < ArrayIndices.Length)
            {
                DicForestMesh[Part].DetailIndices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ArrayDetail.Length, BufferUsage.WriteOnly);
                DicForestMesh[Part].DetailIndices.SetData(ArrayDetail);
                DicForestMesh[Part].DetailPrimitives = ArrayDetail.Length / 3;
            }

            if (ArrayFar != null && ArrayFar.Length >= 3 && ArrayFar.Length < ArrayIndices.Length)
            {
                DicForestMesh[Part].FarIndices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ArrayFar.Length, BufferUsage.WriteOnly);
                DicForestMesh[Part].FarIndices.SetData(ArrayFar);
                DicForestMesh[Part].FarPrimitives = ArrayFar.Length / 3;
            }
        }

        public void PrepareForestImpostors(Effect Effect)
        {
            int PartCount = 0;
            foreach (DrawableGroup Group in Groups)
            {
                PartCount += Group.Parts.Count;
            }
            uint[] ArrayArguments = new uint[PartCount * 15];
            WriteForestArgs(Effect, ArrayArguments, 1, true, false, true);
            foreach (DrawableGroup Group in Groups)
            {
                foreach (MeshPart Part in Group.Parts)
                {
                    if (DicForestMesh[Part].Impostor != null)
                    {
                        DicForestMesh[Part].Impostor.PrepareDuringLoading();
                    }
                }
            }
        }

        public int WriteForestArgs(Effect Effect, uint[] ArrayArguments, int Capacity, bool Translucent, bool Depth, bool Leaves)
        {
            if (ArrayArguments == null || Capacity < 1)
            {
                return 0;
            }

            int Parts = 0;
            foreach (ClusteredMesh ActiveMesh in GetClusteredMeshes(Effect, false, Translucent, Depth, Leaves))
            {
                MeshPart Part = ActiveMesh.Part;
                Matrix Node = ActiveMesh.Node;
                if (!Depth && Leaves && DicForestMesh[Part].IsLeaf && !HasMorphs && FindTechnique(Effect, "ImpostorCapture") != null && FindTechnique(Effect, "ImpostorInst") != null)
                {
                    if (DicForestMesh[Part].Impostor == null)
                    {
                        DicForestMesh[Part].Impostor = new FoliageImpostor(Effect, Part.Vertices, Part.Indices, Part.PrimitiveCount, Part.BindPositions, Node, Part.ColorMap);
                    }
                    DicForestMesh[Part].Impostor.CaptureNextView(LeafEffect.Parameters["WindTime"].GetValueSingle());
                }
                for (int L = 0; L < 3; L++)
                {
                    int Slot = (Parts * 3 + L) * 5;
                    if (Slot + 5 > ArrayArguments.Length)
                    {
                        return Parts;
                    }

                    int TriangleCount = Part.PrimitiveCount;
                    if (L == 1 && DicForestMesh[Part].DetailPrimitives > 0)
                    {
                        TriangleCount = DicForestMesh[Part].DetailPrimitives;
                    }
                    else if (L == 2 && DicForestMesh[Part].FarPrimitives > 0)
                    {
                        TriangleCount = DicForestMesh[Part].FarPrimitives;
                    }
                    else if (L == 2 && DicForestMesh[Part].DetailPrimitives > 0)
                    {
                        TriangleCount = DicForestMesh[Part].DetailPrimitives;
                    }

                    if (L == 2 && !Depth && Leaves && DicForestMesh[Part].Impostor != null && DicForestMesh[Part].Impostor.Ready)
                    {
                        TriangleCount = 2;
                    }
                    ArrayArguments[Slot] = Convert.ToUInt32(TriangleCount * 3);
                    ArrayArguments[Slot + 1] = 0;
                    ArrayArguments[Slot + 2] = 0;
                    ArrayArguments[Slot + 3] = 0;
                    ArrayArguments[Slot + 4] = Convert.ToUInt32(L * Capacity);
                }

                Parts++;
            }
            return Parts;
        }

        public void DrawForestLevels(Effect Effect, Matrix View, Matrix Projection, VertexBuffer Instances, ComputeBuffer Arguments, bool Translucent, bool Depth, bool Leaves)
        {
            if (IsDisposed || Effect == null || Instances == null || Arguments == null || Groups.Count == 0 || Scene == null || HasSkinned())
            {
                return;
            }

            GraphicsDevice Device = Effect.GraphicsDevice;
            EffectTechnique Previous = Effect.CurrentTechnique;
            if (Depth)
            {
                Effect.Parameters["ViewProj"].SetValue(View * Projection);
            }

            int PartIndex = 0;
            bool ViewReflects = !Depth && View.Determinant() < 0f;
            foreach (ClusteredMesh ActiveMesh in GetClusteredMeshes(Effect, ViewReflects, Translucent, Depth, Leaves))
            {
                MeshPart Part = ActiveMesh.Part;
                Matrix Node = ActiveMesh.Node;
                bool InverseCull = ActiveMesh.InverseCull;
                for (int L = 0; L < 3; L++)
                {
                    if (L == 2 && !Depth && Leaves && DicForestMesh[Part].Impostor != null && DicForestMesh[Part].Impostor.Ready)
                    {
                        BindLeaf(Effect, Node, View, Projection, Part);
                        DicForestMesh[Part].Impostor.Draw(Effect, View, Projection, Instances, Arguments, (PartIndex * 3 + L) * 20);
                        continue;
                    }
                    IndexBuffer Indices = Part.Indices;
                    if (L == 1 && DicForestMesh[Part].DetailIndices != null)
                    {
                        Indices = DicForestMesh[Part].DetailIndices;
                    }
                    else if (L == 2 && DicForestMesh[Part].FarIndices != null)
                    {
                        Indices = DicForestMesh[Part].FarIndices;
                    }
                    else if (L == 2 && DicForestMesh[Part].DetailIndices != null)
                    {
                        Indices = DicForestMesh[Part].DetailIndices;
                    }

                    int Offset = (PartIndex * 3 + L) * 20;
                    if (Depth)
                    {
                        Effect.Parameters["PartWorld"].SetValue(Node);
                        if (DicForestMesh[Part].IsLeaf)
                        {
                            Effect.Parameters["World"].SetValue(Node);
                            if (Effect.Parameters["Pivot"] != null)
                            {
                                Effect.Parameters["Pivot"].SetValue(Node.Translation);
                            }
                            if (Effect.Parameters["WindTime"] != null)
                            {
                                Effect.Parameters["WindTime"].SetValue(LeafEffect.Parameters["WindTime"].GetValueSingle());
                            }
                            if (Effect.Parameters["WindDir"] != null)
                            {
                                Effect.Parameters["WindDir"].SetValue(LeafEffect.Parameters["WindDir"].GetValueVector2());
                            }
                            if (Effect.Parameters["WindStrength"] != null)
                            {
                                Effect.Parameters["WindStrength"].SetValue(LeafEffect.Parameters["WindStrength"].GetValueSingle());
                            }
                            if (Effect.Parameters["AlphaCut"] != null)
                            {
                                Effect.Parameters["AlphaCut"].SetValue(0.4f);
                            }
                            if (Effect.Parameters["ColorMap"] != null)
                            {
                                Effect.Parameters["ColorMap"].SetValue(Part.ColorMap);
                            }
                            Effect.CurrentTechnique = FindTechnique(Effect, "FoliageInst");
                            DrawIndirect(Device, Part, Effect.CurrentTechnique, RasterizerState.CullNone, BlendState.Opaque, DepthStencilState.Default, Instances, Arguments, Offset, Indices);
                            continue;
                        }

                        Effect.CurrentTechnique = FindTechnique(Effect, "RigidInst");
                        DrawIndirect(Device, Part, Effect.CurrentTechnique, RasterizerState.CullNone, BlendState.Opaque, DepthStencilState.Default, Instances, Arguments, Offset, Indices);
                        continue;
                    }

                    string TechniqueName = "BarkInst";
                    if (DicForestMesh[Part].IsLeaf)
                    {
                        TechniqueName = "LeafInst";
                    }
                    EffectTechnique Technique = FindTechnique(Effect, TechniqueName);
                    BindLeaf(Effect, Node, View, Projection, Part);
                    Effect.Parameters["PartWorld"].SetValue(Node);
                    Effect.CurrentTechnique = Technique;
                    RasterizerState Cull;
                    if (Part.Translucent || Part.DoubleSided || DicForestMesh[Part].IsLeaf)
                    {
                        Cull = RasterizerState.CullNone;
                    }
                    else if (InverseCull)
                    {
                        Cull = RasterizerState.CullClockwise;
                    }
                    else
                    {
                        Cull = RasterizerState.CullCounterClockwise;
                    }
                    BlendState Blend;
                    if (Part.Translucent)
                    {
                        Blend = BlendState.NonPremultiplied;
                    }
                    else
                    {
                        Blend = BlendState.Opaque;
                    }
                    DepthStencilState DepthState;
                    if (Part.Translucent && !DicForestMesh[Part].IsLeaf)
                    {
                        DepthState = DepthStencilState.DepthRead;
                    }
                    else
                    {
                        DepthState = DepthStencilState.Default;
                    }
                    DrawIndirect(Device, Part, Technique, Cull, Blend, DepthState, Instances, Arguments, Offset, Indices);
                }

                PartIndex++;
            }
            Effect.CurrentTechnique = Previous;
        }

        private void BakeFoliageOcclusion(MeshPart Part, RigidVertex[] ArrayVertices, int[] ArrayIndices, Texture2D Texture)
        {
            Vector3 Minimum = new Vector3(float.MaxValue);
            Vector3 Maximum = new Vector3(float.MinValue);
            Vector3[] ArrayPositions = new Vector3[ArrayVertices.Length];
            Vector2[] ArrayUv = new Vector2[ArrayVertices.Length];
            for (int V = 0; V < ArrayVertices.Length; V++)
            {
                ArrayPositions[V] = ArrayVertices[V].Position;
                Minimum = Vector3.Min(Minimum, ArrayPositions[V]);
                Maximum = Vector3.Max(Maximum, ArrayPositions[V]);
                ArrayUv[V] = ArrayVertices[V].TextureCoordinate;
            }
            DicForestMesh[Part].Center = (Minimum + Maximum) * 0.5f;
            Color[] ArrayPixels = new Color[Texture.Width * Texture.Height];
            Texture.GetData(ArrayPixels);
            FoliageOcclusion Bake = new FoliageOcclusion(ArrayPositions, ArrayUv, ArrayIndices, ArrayPixels, Texture.Width, Texture.Height);
            Dictionary<Vector3, float> DicExposure = new Dictionary<Vector3, float>();
            for (int V = 0; V < ArrayVertices.Length; V++)
            {
                float Exposure;
                if (!DicExposure.TryGetValue(ArrayPositions[V], out Exposure))
                {
                    Exposure = Bake.GetExposure(ArrayPositions[V]);
                    DicExposure.Add(ArrayPositions[V], Exposure);
                }
                ArrayVertices[V].Occlusion = Exposure;
            }
        }

        static RigidVertex[] MirrorLeaves(RigidVertex[] ArraySource)
        {
            RigidVertex[] ArrayBoth = new RigidVertex[ArraySource.Length * 2];
            Array.Copy(ArraySource, ArrayBoth, ArraySource.Length);
            for (int S = 0; S < ArraySource.Length; S++)
            {
                ArrayBoth[ArraySource.Length + S] = ArraySource[S];
                ArrayBoth[ArraySource.Length + S].Normal = -ArraySource[S].Normal;
            }

            return ArrayBoth;
        }

        private struct InstanceVertex : IVertexType
        {
            public Vector4 Row0;
            public Vector4 Row1;
            public Vector4 Row2;
            public Vector4 Row3;

            public static readonly VertexDeclaration Declaration;

            VertexDeclaration IVertexType.VertexDeclaration => Declaration;

            static InstanceVertex()
            {
                Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1), new VertexElement(16, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2), new VertexElement(32, VertexElementFormat.Vector4,
                    VertexElementUsage.TextureCoordinate, 3), new VertexElement(48, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 4));
            }

        }

    }
}
