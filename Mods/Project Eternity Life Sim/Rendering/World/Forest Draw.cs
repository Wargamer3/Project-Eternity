using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class ForestDraw : IDisposable
    {
        private readonly Microsoft.Xna.Framework.Content.ContentManager Content;
        // The vertex shader slot of the visible trees, past the forest shaders' own textures.
        const int VisibleTreeSlot = 8;
        // The bytes of one visible tree: its four rows.
        const int VisibleTreeSize = 80;
        const int CullConstantsSize = 160;
        const int SetEntrySize = 64;
        const int ModelEntrySize = 16;
        const int MaximumExcludedChunks = 32;
        // A ground disc is a grid of this many cells on a side, each corner set on the ground, so the disc follows slopes and bumps.
        const int DiscCells = 4;
        const int DiscCorners = DiscCells * DiscCells * 6;
        // How far a disc's corners sit above the ground under them.
        const float DiscLift = 10f;
        // A tree's impostor fades away from its mesh until the tree covers this many times the pixels where the mesh starts.
        const float ImpostorFadeReach = 1.4f;

        readonly Dictionary<MapInfo, ChunkTrees> Cache;
        readonly List<MapInfo> One;
        readonly List<ScatterSpot> ListEmptyPlacements;
        ForestPreparation Pending;
        bool Streaming;
        double FrameSeconds;
        readonly CullConstants[] Constants;
        ComputeShader CountShader;
        ComputeShader StartShader;
        ComputeShader PublishShader;
        ComputeShader ArgumentsShader;
        // The pass's tree sets in cull order. A pass culls them all before it draws them, so the draws never wait on each other's culls.
        readonly List<ForestCullEntry> ListCullEntry;
        int CullEntryCount;
        // The pass's tree models in draw order, each drawn once for all its sets.
        readonly List<ForestModelDraw> ListModelDraw;
        int ModelDrawCount;
        readonly Dictionary<LifeSimForestModel, ForestModelDraw> DicModelDrawByModel;
        // The pass's sets, the sets of each model following one another, and its models, uploaded before the cull.
        ForestSetGpu[] ArraySetEntries;
        ForestModelGpu[] ArrayModelEntries;
        // Each draw's index count and level counter, uploaded before the pass writes its draw arguments.
        uint[] ArrayDrawCounts;
        readonly uint[] ArrayDrawTotal;
        // Every uploaded tree set's rows, which one cull reads for all the pass's sets.
        ForestTreePool TreePool;
        // The pass being gathered, which AddTreeSet adds each tree set to.
        Effect PassEffect;
        BoundingFrustum PassSight;
        CullConstants PassFraming;
        bool PassDepth;
        bool PassLeaves;
        int PassViewHeight;
        // The pass's chunks that draw their own trees in place of the canopy's saved trees, as rectangles across the ground in the
        // pass's space: the lowest corner in xy and the highest in zw.
        readonly Vector4[] ArrayExcludedChunks;
        int ExcludedChunkCount;
        ComputeBuffer ExcludedChunks;

        ComputeBuffer ConstantBuffer;
        // Every culled model's visible trees, 80 bytes each, read by the forest vertex shaders: the tree's transform, then its wind terms.
        ComputeBuffer Visible;
        ComputeBuffer Arguments;
        ComputeBuffer SetEntries;
        ComputeBuffer ModelEntries;
        // One word per set and level: its trees, then where they start among its model's.
        ComputeBuffer SetLevels;
        // The triangles the main view's passes drew this frame, one word, and its copies for the CPU to read a few frames later.
        ComputeBuffer TriangleTotal;
        ComputeBufferReadback TriangleReadback;
        readonly uint[] ArrayTriangleTotal;
        bool CountsTriangles;
        public readonly ForestTriangleBudget TriangleBudget;
        // One counter per model of the pass and level: its visible trees.
        ComputeBuffer Counters;
        ComputeBuffer DrawCounts;
        ComputeBuffer ArgumentsConstants;


        [StructLayout(LayoutKind.Sequential)]
        struct CullConstants
        {
            public Vector4 Plane0;
            public Vector4 Plane1;
            public Vector4 Plane2;
            public Vector4 Plane3;
            public Vector4 Plane4;
            public Vector4 Plane5;
            public Vector2 LimitCenter;
            public float LimitRadius;
            public float WindReach;
            public Vector4 EyeScale;
            // 1 when EyeScale is a perspective eye, so a tree's size on screen falls with its distance. 0 for an orthographic shadow
            // camera, where EyeScale.w alone gives the texels per world unit.
            public float Perspective;
            public uint ModelCount;
            // The forest effect's wind for this frame, for the terms each visible tree's wind shares.
            public Vector2 WindDir;
            public float WindTime;
            public uint Pad0;
            public uint Pad1;
            public uint Pad2;
        }

        // One tree set of a pass, as the cull reads it.
        [StructLayout(LayoutKind.Sequential)]
        struct ForestSetGpu
        {
            // Where the set's rows start in the pass's space.
            public Vector4 Offset;
            public Vector4 ModelBounds;
            // The set's first cluster in the tree pool.
            public uint FirstCluster;
            public uint ClusterCount;
            // The set's model among the pass's models.
            public uint Model;
            // How many of the pass's excluded chunks apply: all of them to the canopy's sets, none to a chunk's own.
            public uint ExcludedCount;
            public float MeshRadiusPixels;
            // The pixels of radius from which a tree draws its full mesh rather than its middle level.
            public float DetailPixels;
            // The pixels of radius from which a tree draws its first lighter level rather than its second.
            public float MiddlePixels;
            // The pixels of radius up to which a tree that draws a mesh still draws its impostor over it, fading: 0 for a sudden change.
            public float FadePixels;
        }

        // One tree model of a pass, as the cull reads it.
        [StructLayout(LayoutKind.Sequential)]
        struct ForestModelGpu
        {
            public uint VisibleStart;
            public uint Capacity;
            public uint FirstSet;
            public uint SetCount;
        }

        // One tree set in a pass, culled into its model's visible trees.
        sealed class ForestCullEntry
        {
            public ForestTreeSet Trees;
            public ForestModelDraw ModelDraw;
            public ForestSetGpu Set;
        }

        // One tree model in a pass: its sets' visible trees follow one another in each level, so one draw per part and level shows
        // them all.
        sealed class ForestModelDraw
        {
            public LifeSimForestModel Model;
            public ForestLevelCounts Counts;
            // The model's trees across its sets in the pass.
            public int Capacity;
            public int VisibleStart;
            public int FirstDraw;
            public int FirstSet;
            // The pass's entries of the model's sets, in the order they were added.
            public readonly List<int> ListEntryIndex;
            // The middle of the model's first set, in the pass's space, where the render costs place the model.
            public Vector3 Center;
            // The smallest and largest radius of the model's trees across its sets, and the pixels of radius its sets sort the trees by.
            public float SmallestRadius;
            public float LargestRadius;
            public float DetailPixels;
            public float MiddlePixels;
            public float MeshRadiusPixels;

            public ForestModelDraw()
            {
                ListEntryIndex = new List<int>();
            }
        }

        sealed class ChunkTrees
        {
            public List<ScatterSpot> Source;
            public int Count;
            public readonly List<ForestTreeSet> Models;
            // The plants drawn one by one. The turf draws the grass, so none of these lists holds it.
            public readonly List<ScatterSpot> ListIndividualPlacements;
            // Those of them tall enough to cast a shadow. Finding them reads their models' names, too long to do for every shadow map.
            public readonly List<ScatterSpot> ListShadowPlacements;
            public double DetailReadyAt = double.MinValue;

            public ChunkTrees()
            {
                Models = new List<ForestTreeSet>();
                ListIndividualPlacements = new List<ScatterSpot>();
                ListShadowPlacements = new List<ScatterSpot>();
            }

        }

        public ForestDraw(Microsoft.Xna.Framework.Content.ContentManager Content)
        {
            this.Content = Content;
            Cache = new Dictionary<MapInfo, ChunkTrees>();
            One = new List<MapInfo>(1);
            ListEmptyPlacements = new List<ScatterSpot>();
            Constants = new CullConstants[1];
            ArrayExcludedChunks = new Vector4[MaximumExcludedChunks];
            ListCullEntry = new List<ForestCullEntry>();
            ListModelDraw = new List<ForestModelDraw>();
            DicModelDrawByModel = new Dictionary<LifeSimForestModel, ForestModelDraw>();
            ArraySetEntries = new ForestSetGpu[0];
            ArrayModelEntries = new ForestModelGpu[0];
            ArrayDrawCounts = new uint[0];
            ArrayDrawTotal = new uint[4];
            ArrayTriangleTotal = new uint[1];
            TriangleBudget = new ForestTriangleBudget();
        }

        // Starts counting the triangles of the main view's forest passes, after moving the level thresholds toward the tree triangle
        // setting from the count of an earlier frame.
        public void BeginTriangleCount(GraphicsDevice Device)
        {
            if (TriangleTotal == null || TriangleTotal.IsDisposed || TriangleTotal.GraphicsDevice != Device)
            {
                if (TriangleTotal != null)
                {
                    TriangleTotal.Dispose();
                    TriangleReadback.Dispose();
                }

                TriangleTotal = new ComputeBuffer(Device, ComputeBufferKind.Raw, 1, sizeof(uint));
                TriangleReadback = new ComputeBufferReadback(Device, sizeof(uint));
            }

            if (TriangleReadback.Read(ArrayTriangleTotal))
            {
                TriangleBudget.Adjust(ArrayTriangleTotal[0], PictureOptions.TreeTriangleLimit);
            }

            ArrayTriangleTotal[0] = 0;
            TriangleTotal.SetData(ArrayTriangleTotal);
            CountsTriangles = true;
        }

        // Ends the main view's count and sends it to be read back.
        public void EndTriangleCount()
        {
            CountsTriangles = false;
            if (TriangleTotal != null)
            {
                TriangleReadback.Copy(TriangleTotal);
            }
        }


        public void Reset()
        {
            foreach (ChunkTrees Chunk in Cache.Values)
            {
                Release(Chunk);
            }

            Streaming = false;
            Cache.Clear();
            DropPreparation();
        }

        public void Forget(MapInfo Info)
        {
            if (Pending != null && Pending.Target == Info)
            {
                DropPreparation();
            }
            ChunkTrees Chunk;
            if (Info == null || !Cache.TryGetValue(Info, out Chunk))
            {
                return;
            }

            Cache.Remove(Info);
            Release(Chunk);
        }

        public bool Takes(LifeSimForestModel Model)
        {
            return Model != null && Model.ClusterReady && ColorReady(Model.GraphicsDevice);
        }

        public bool TakesDepth(LifeSimForestModel Model, Effect Depth)
        {
            return Model != null && Model.ClusterReady && DepthReady(Depth);
        }

        public void Draw(GraphicsDevice Device, MapInfo Info, Matrix View, Matrix Projection, bool Leaves)
        {
            One.Clear();
            if (Info != null)
            {
                One.Add(Info);
            }

            Draw(Device, One, View, Projection, Leaves);
        }

        public void Draw(GraphicsDevice Device, IList<MapInfo> Maps, Matrix View, Matrix Projection, bool Leaves)
        {
            Draw(Device, Maps, View, Projection, Leaves, false);
        }

        // WithCanopy draws the canopy's saved trees around the eye with the chunks' other trees. A chunk whose trees the canopy saved
        // then leaves them to the canopy.
        public void Draw(GraphicsDevice Device, IList<MapInfo> Maps, Matrix View, Matrix Projection, bool Leaves, bool WithCanopy)
        {
            if (Device == null || !ColorReady(Device) || Maps == null)
            {
                return;
            }

            EnsureShaders(Device);
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            Vector3 Eye = Matrix.Invert(View).Translation;
            float Reach = 0f;
            Vector2 RoofRange = ForestCanopy.GetRoofRange();
            if (WithCanopy)
            {
                Reach = Math.Min(RoofRange.Y, ForestCanopy.SceneDepth);
            }

            Effect ForestEffect = LifeSimRenderResources.Get(Device).GetForestEffect();
            ForestEffect.Parameters["CanopyRange"].SetValue(RoofRange);
            BeginPass(ForestEffect, Sight, FramingOf(ForestEffect, Sight, Eye, Reach, View, Projection, Device.Viewport.Height), Device.Viewport.Height, false, Leaves);
            for (int M = 0; M < Maps.Count; M++)
            {
                AddChunk(Device, Maps[M], WithCanopy);
            }

            if (WithCanopy)
            {
                ForestCanopy.AddTreeSets(Device, this, Sight, Eye, Reach);
            }

            CullAndDraw(Device, ForestEffect, View, Projection);
        }

        // Draws the canopy's saved trees past the scene's depth, with the horizon's projection: the trunks and impostors, or the leaves.
        public void DrawHorizon(GraphicsDevice Device, Matrix View, Matrix Projection, bool Leaves)
        {
            if (Device == null || !ColorReady(Device))
            {
                return;
            }

            EnsureShaders(Device);
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            Matrix Camera = Matrix.Invert(View);
            Effect ForestEffect = LifeSimRenderResources.Get(Device).GetForestEffect();
            Vector2 RoofRange = ForestCanopy.GetRoofRange();
            ForestEffect.Parameters["CanopyRange"].SetValue(RoofRange);
            CullConstants Framing = FramingOf(ForestEffect, Sight, Camera.Translation, RoofRange.Y, View, Projection, Device.Viewport.Height);
            BeginPass(ForestEffect, Sight, Framing, Device.Viewport.Height, false, Leaves);
            ForestCanopy.AddTreeSets(Device, this, Sight, Camera.Translation, RoofRange.Y, Camera.Forward, ForestCanopy.SceneDepth);
            CullAndDraw(Device, ForestEffect, View, Projection);
        }

        // Draws the trees within Radius of Focus, the canopy's saved trees with the chunks' other trees.
        public void DrawShadows(Effect Depth, IList<MapInfo> Maps, Matrix View, Matrix Projection, Vector3 Focus, float Radius, bool Leaves)
        {
            if (!DepthReady(Depth) || Maps == null || Radius <= 0f)
            {
                return;
            }

            EnsureShaders(Depth.GraphicsDevice);
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            Effect ForestEffect = LifeSimRenderResources.Get(Depth.GraphicsDevice).GetForestEffect();
            CullConstants Framing = FramingOf(ForestEffect, Sight, Focus, Radius, View, Projection, Depth.GraphicsDevice.Viewport.Height);
            BeginPass(Depth, Sight, Framing, Depth.GraphicsDevice.Viewport.Height, true, Leaves);
            for (int M = 0; M < Maps.Count; M++)
            {
                AddChunk(Depth.GraphicsDevice, Maps[M], true);
            }

            ForestCanopy.AddTreeSets(Depth.GraphicsDevice, this, Sight, Focus, Radius);
            CullAndDraw(Depth.GraphicsDevice, Depth, View, Projection);
        }

        // Framing holds the pass's planes, eye and limit, the same for every tree set.
        void BeginPass(Effect Effect, BoundingFrustum Sight, CullConstants Framing, int ViewHeight, bool Depth, bool Leaves)
        {
            PassEffect = Effect;
            PassViewHeight = ViewHeight;
            PassSight = Sight;
            PassFraming = Framing;
            PassDepth = Depth;
            PassLeaves = Leaves;
            CullEntryCount = 0;
            ModelDrawCount = 0;
            DicModelDrawByModel.Clear();
            ExcludedChunkCount = 0;
        }

        void AddChunk(GraphicsDevice Device, MapInfo Info, bool WithCanopy)
        {
            ChunkTrees Chunk = TreesOf(Device, Info);
            if (Chunk == null)
            {
                return;
            }

            bool CanopyDrawsSaved = WithCanopy && ForestCanopy.HasSavedTrees(Info);
            Vector3 Offset = ChunkOrigin.Near(Info);
            // A chunk whose live trees differ from the saved ones draws them all, and the canopy leaves out its saved trees.
            if (WithCanopy && !CanopyDrawsSaved && ForestCanopy.DrawsSavedTrees() && ExcludedChunkCount < MaximumExcludedChunks)
            {
                float Size = WorldStream.Slot.ChunkSize;
                ArrayExcludedChunks[ExcludedChunkCount] = new Vector4(Offset.X, Offset.Z, Offset.X + Size, Offset.Z + Size);
                ExcludedChunkCount++;
            }

            foreach (ForestTreeSet ChunkSet in Chunk.Models)
            {
                if (CanopyDrawsSaved && ChunkSet.Saved)
                {
                    continue;
                }

                AddTreeSet(ChunkSet, Offset, false);
            }
        }

        // Adds one of the canopy's sets, whose trees in the pass's excluded chunks are left out.
        public void AddCanopyTreeSet(ForestTreeSet Trees, Vector3 Offset)
        {
            AddTreeSet(Trees, Offset, true);
        }

        // Adds the set to the pass when it is in sight, with its rows starting at Offset in the pass's space.
        void AddTreeSet(ForestTreeSet Trees, Vector3 Offset, bool Canopy)
        {
            if (Trees.TreeCount == 0 || !Trees.Uploaded)
            {
                return;
            }

            BoundingSphere Local = Trees.Model.RigidBounds;
            if (Local.Radius > 0f)
            {
                Vector3 Margin = new Vector3(PassFraming.WindReach);
                BoundingBox MovingBounds = new BoundingBox(Offset + Trees.Bounds.Min - Margin, Offset + Trees.Bounds.Max + Margin);
                if (PassSight.Contains(MovingBounds) == ContainmentType.Disjoint)
                {
                    return;
                }
            }

            ForestLevelCounts Counts = Trees.Model.GetForestLevelCounts(PassEffect, PassDepth, PassLeaves);
            if (Counts.Parts <= 0)
            {
                return;
            }

            ForestSetGpu Set = new ForestSetGpu();
            Set.Offset = new Vector4(Offset, 0f);
            Set.ModelBounds = new Vector4(Local.Center, Local.Radius);
            Set.FirstCluster = Convert.ToUInt32(Trees.FirstBlock);
            Set.ClusterCount = Convert.ToUInt32(Trees.ClusterCount);
            if (Canopy)
            {
                Set.ExcludedCount = Convert.ToUInt32(ExcludedChunkCount);
            }

            Set.MeshRadiusPixels = 14f;
            if (Counts.ImpostorReady && Counts.Depth)
            {
                // A shadow map shows a tree's crown as a whole below about 32 texels of radius, which the impostor's depth views hold.
                Set.MeshRadiusPixels = 32f;
            }
            else if (Counts.ImpostorReady)
            {
                // Each impostor view has 224 usable texels across the tree's diameter. The impostor takes over from 320 pixels across,
                // enlarged 1.4 times, where its views still match the meshes and the leaves cost far less.
                Set.MeshRadiusPixels = 160f;
            }

            // Without authored levels, the second lighter level is left empty.
            Set.DetailPixels = Math.Max(64f, Set.MeshRadiusPixels * 1.5f);
            if (PassDepth)
            {
                // The shadow maps draw the full mesh only from the tree shadow setting's size: below it, the tree's lighter card level.
                Set.DetailPixels = Math.Max(Set.DetailPixels, PictureOptions.TreeShadowFullTexels);
            }
            Set.MiddlePixels = Set.MeshRadiusPixels;
            if (!PassDepth && Trees.Model.DetailCoverage > 0f)
            {
                // The file's thresholds are shares of the screen's height, which the tree's height covers. The tree LOD setting scales them.
                float CoveragePixels = PassViewHeight * ForestTreeSet.RadiusPerHeight * PictureOptions.TreeLodScale;
                Set.DetailPixels = Math.Max(Set.MeshRadiusPixels, Trees.Model.DetailCoverage * CoveragePixels);
                Set.MiddlePixels = MathHelper.Clamp(Trees.Model.MiddleCoverage * CoveragePixels, Set.MeshRadiusPixels, Set.DetailPixels);
            }

            if (!PassDepth)
            {
                // The tree triangle setting moves every level closer to the eye when the trees draw more than it allows.
                Set.MeshRadiusPixels *= TriangleBudget.ImpostorScale;
                Set.DetailPixels = Math.Max(Set.DetailPixels * TriangleBudget.Scale, Set.MeshRadiusPixels);
                Set.MiddlePixels = MathHelper.Clamp(Set.MiddlePixels * TriangleBudget.Scale, Set.MeshRadiusPixels, Set.DetailPixels);
                if (Counts.ImpostorReady)
                {
                    Set.FadePixels = Set.MeshRadiusPixels * ImpostorFadeReach;
                }
            }

            if (CullEntryCount == ListCullEntry.Count)
            {
                ListCullEntry.Add(new ForestCullEntry());
            }

            ForestCullEntry Entry = ListCullEntry[CullEntryCount];
            Entry.Trees = Trees;
            Entry.ModelDraw = GetModelDraw(Trees, Counts, Offset);
            Entry.ModelDraw.Capacity += Trees.TreeCount;
            Entry.ModelDraw.SmallestRadius = Math.Min(Entry.ModelDraw.SmallestRadius, Trees.SmallestRadius);
            Entry.ModelDraw.LargestRadius = Math.Max(Entry.ModelDraw.LargestRadius, Trees.LargestRadius);
            Entry.ModelDraw.DetailPixels = Set.DetailPixels;
            Entry.ModelDraw.MiddlePixels = Set.MiddlePixels;
            Entry.ModelDraw.MeshRadiusPixels = Set.MeshRadiusPixels;
            Entry.ModelDraw.ListEntryIndex.Add(CullEntryCount);
            Entry.Set = Set;
            CullEntryCount++;
        }

        // The pass's draw of the set's model, started with the set's middle when the set is the model's first in the pass.
        ForestModelDraw GetModelDraw(ForestTreeSet Trees, ForestLevelCounts Counts, Vector3 Offset)
        {
            ForestModelDraw ModelDraw;
            if (DicModelDrawByModel.TryGetValue(Trees.Model, out ModelDraw))
            {
                return ModelDraw;
            }

            if (ModelDrawCount == ListModelDraw.Count)
            {
                ListModelDraw.Add(new ForestModelDraw());
            }

            ModelDraw = ListModelDraw[ModelDrawCount];
            ModelDrawCount++;
            ModelDraw.Model = Trees.Model;
            ModelDraw.Counts = Counts;
            ModelDraw.Capacity = 0;
            ModelDraw.SmallestRadius = float.MaxValue;
            ModelDraw.LargestRadius = 0f;
            ModelDraw.ListEntryIndex.Clear();

            ModelDraw.Center = Offset;
            if (Trees.Model.RigidBounds.Radius > 0f)
            {
                ModelDraw.Center += (Trees.Bounds.Min + Trees.Bounds.Max) * 0.5f;
            }

            DicModelDrawByModel.Add(Trees.Model, ModelDraw);
            return ModelDraw;
        }

        // The level the cull sorts a tree of Pixels of radius into, as ForestCull.hlsl's Level does: LevelCount for none.
        static int GetOrthographicLevel(ForestModelDraw ModelDraw, float Pixels)
        {
            if (Pixels >= ModelDraw.DetailPixels)
            {
                return 0;
            }

            if (Pixels >= ModelDraw.MiddlePixels)
            {
                return 1;
            }

            if (Pixels >= ModelDraw.MeshRadiusPixels)
            {
                return 2;
            }

            if (Pixels >= 2f)
            {
                return 3;
            }

            return ForestLevelCounts.LevelCount;
        }

        // Culls every tree set added to the pass in one go, then draws each model once for all its sets. The sets of a model follow one
        // another in the pass's set list, so the cull can place each set's visible trees after those of the model's sets before it.
        void CullAndDraw(GraphicsDevice Device, Effect Effect, Matrix View, Matrix Projection)
        {
            if (CullEntryCount == 0)
            {
                return;
            }

            int VisibleTrees = 0;
            int Draws = 0;
            int SetCount = 0;
            for (int D = 0; D < ModelDrawCount; D++)
            {
                ForestModelDraw ModelDraw = ListModelDraw[D];
                ModelDraw.VisibleStart = VisibleTrees;
                ModelDraw.FirstDraw = Draws;
                ModelDraw.FirstSet = SetCount;
                VisibleTrees += ModelDraw.Capacity * ForestLevelCounts.LevelCount;
                Draws += ModelDraw.Counts.Parts * ForestLevelCounts.LevelCount;
                SetCount += ModelDraw.ListEntryIndex.Count;
            }

            EnsureVisible(Device, VisibleTrees);
            EnsureArguments(Device, Draws);
            EnsureCullBuffers(Device, SetCount, ModelDrawCount, Draws);
            for (int D = 0; D < ModelDrawCount; D++)
            {
                ForestModelDraw ModelDraw = ListModelDraw[D];
                ForestModelGpu ModelEntry = new ForestModelGpu();
                ModelEntry.VisibleStart = Convert.ToUInt32(ModelDraw.VisibleStart);
                ModelEntry.Capacity = Convert.ToUInt32(ModelDraw.Capacity);
                ModelEntry.FirstSet = Convert.ToUInt32(ModelDraw.FirstSet);
                ModelEntry.SetCount = Convert.ToUInt32(ModelDraw.ListEntryIndex.Count);
                ArrayModelEntries[D] = ModelEntry;
                for (int S = 0; S < ModelDraw.ListEntryIndex.Count; S++)
                {
                    ForestSetGpu Set = ListCullEntry[ModelDraw.ListEntryIndex[S]].Set;
                    Set.Model = Convert.ToUInt32(D);
                    ArraySetEntries[ModelDraw.FirstSet + S] = Set;
                }

                uint[] ArrayIndexCounts = ModelDraw.Counts.ArrayIndexCounts;
                for (int I = 0; I < ArrayIndexCounts.Length; I++)
                {
                    ArrayDrawCounts[(ModelDraw.FirstDraw + I) * 2] = ArrayIndexCounts[I];
                    ArrayDrawCounts[(ModelDraw.FirstDraw + I) * 2 + 1] = Convert.ToUInt32(D * ForestLevelCounts.LevelCount + I % ForestLevelCounts.LevelCount);
                }
            }

            SetEntries.SetData(0, ArraySetEntries, 0, SetCount);
            ModelEntries.SetData(0, ArrayModelEntries, 0, ModelDrawCount);
            DrawCounts.SetData(0, ArrayDrawCounts, 0, Draws * 2);
            if (ExcludedChunkCount > 0)
            {
                ExcludedChunks.SetData(ArrayExcludedChunks);
            }

            Constants[0] = PassFraming;
            Constants[0].ModelCount = Convert.ToUInt32(ModelDrawCount);

            ConstantBuffer.SetData(Constants);
            LifeSimPassTimings PassTimings = LifeSimRenderResources.Get(Device).PassTimings;
            PassTimings.BeginPass(LifeSimPassTimings.Passes.TreeCull);
            ForestTreePool Pool = GetTreePool(Device);
            Device.SetComputeConstantBuffer(0, ConstantBuffer);
            Device.SetComputeResource(0, Pool.Clusters);
            Device.SetComputeResource(1, Pool.Instances);
            Device.SetComputeResource(2, Pool.Radii);
            Device.SetComputeResource(3, SetEntries);
            Device.SetComputeResource(4, ExcludedChunks);
            Device.SetComputeResource(5, ModelEntries);
            Device.SetComputeUnorderedAccess(0, Visible);
            Device.SetComputeUnorderedAccess(1, SetLevels);
            Device.SetComputeUnorderedAccess(2, Counters);

            // One group per set counts its trees in each level, then one thread per model and level places the model's sets one after
            // another, and one group per set writes its visible trees to their places.
            Device.SetComputeShader(CountShader);
            Device.DispatchCompute(SetCount, 1, 1);
            Device.SetComputeShader(StartShader);
            Device.DispatchCompute((ModelDrawCount * ForestLevelCounts.LevelCount + 63) / 64, 1, 1);
            Device.SetComputeShader(PublishShader);
            Device.DispatchCompute(SetCount, 1, 1);

            // Every draw then reads its model's count for its level.
            Device.SetComputeShader(ArgumentsShader);
            ArrayDrawTotal[0] = Convert.ToUInt32(Draws);
            ArrayDrawTotal[1] = 0;
            if (CountsTriangles && !PassDepth)
            {
                ArrayDrawTotal[1] = 1;
                Device.SetComputeUnorderedAccess(3, TriangleTotal);
            }

            ArgumentsConstants.SetData(ArrayDrawTotal);
            Device.SetComputeConstantBuffer(0, ArgumentsConstants);
            Device.SetComputeResource(0, DrawCounts);
            Device.SetComputeUnorderedAccess(0, Arguments);
            Device.SetComputeUnorderedAccess(2, Counters);
            Device.DispatchCompute((Draws + 63) / 64, 1, 1);
            PassTimings.EndPass();
            // The color pass shows each tree model's draws in the editor's render costs. The GPU picks their triangles.
            RenderCostFrame Costs = LifeSimRenderResources.Get(Device).Costs;
            bool CountsCosts = Costs.Enabled && !PassDepth;
            Device.SetVertexShaderResource(VisibleTreeSlot, Visible);
            for (int D = 0; D < ModelDrawCount; D++)
            {
                ForestModelDraw ModelDraw = ListModelDraw[D];
                if (CountsCosts)
                {
                    BeginCostGroup(Device, Costs, ModelDraw);
                }
                // An orthographic pass sees a tree at the same size at any distance, so the model's smallest and largest trees bound the
                // levels the cull can sort its trees into, and the draws of the other levels are left out. A perspective pass draws them all.
                int FirstLevel = 0;
                int LastLevel = ForestLevelCounts.LevelCount - 1;
                if (PassFraming.Perspective == 0f)
                {
                    FirstLevel = GetOrthographicLevel(ModelDraw, ModelDraw.LargestRadius * PassFraming.EyeScale.W * 1.001f);
                    LastLevel = Math.Min(ForestLevelCounts.LevelCount - 1, GetOrthographicLevel(ModelDraw, ModelDraw.SmallestRadius * PassFraming.EyeScale.W * 0.999f));
                }

                if (FirstLevel > LastLevel)
                {
                    continue;
                }

                ModelDraw.Model.DrawForestLevels(Effect, View, Projection, ModelDraw.Counts, Arguments, ModelDraw.FirstDraw, ModelDraw.VisibleStart, ModelDraw.Capacity, FirstLevel, LastLevel);
                if (CountsCosts)
                {
                    Costs.EndGroup(Device, ModelDraw.Capacity, true);
                }
            }

            Device.SetVertexShaderResource(VisibleTreeSlot, null);
            for (int E = 0; E < CullEntryCount; E++)
            {
                ListCullEntry[E].Trees = null;
                ListCullEntry[E].ModelDraw = null;
            }

            for (int D = 0; D < ModelDrawCount; D++)
            {
                ListModelDraw[D].Model = null;
                ListModelDraw[D].Counts = null;
            }

            DicModelDrawByModel.Clear();
            PassEffect = null;
            PassSight = null;
        }

        // Starts the tree model's render cost group, named after the model and placed at the middle of its first set.
        void BeginCostGroup(GraphicsDevice Device, RenderCostFrame Costs, ForestModelDraw ModelDraw)
        {
            Vector3 Center = ModelDraw.Center;
            string Label = ModelDraw.Model.FileName;
            if (PassLeaves)
            {
                Label += " leaves";
            }
            Costs.BeginGroup(Device, Label, RenderCostFrame.Categories.Trees, "Trees (GPU culled)", null, RenderCostFrame.GetWorldPoint(Center));
        }

        // Radius above 0 keeps the trees within Radius of Focus across the ground.
        // WindEffect is the forest effect, whose wind the frame's trees bend with.
        CullConstants FramingOf(Effect WindEffect, BoundingFrustum Sight, Vector3 Focus, float Radius, Matrix View, Matrix Projection, int ViewHeight)
        {
            CullConstants Framing = new CullConstants();
            Framing.WindReach = Math.Max(22f, 12f + Climate.Now.Strength * 1.8f) * 1.28f;
            Framing.WindTime = WindEffect.Parameters["WindTime"].GetValueSingle();
            Framing.WindDir = WindEffect.Parameters["WindDir"].GetValueVector2();
            Framing.Plane0 = PlaneOf(Sight.Near);
            Framing.Plane1 = PlaneOf(Sight.Far);
            Framing.Plane2 = PlaneOf(Sight.Left);
            Framing.Plane3 = PlaneOf(Sight.Right);
            Framing.Plane4 = PlaneOf(Sight.Top);
            Framing.Plane5 = PlaneOf(Sight.Bottom);
            Framing.LimitCenter = new Vector2(Focus.X, Focus.Z);
            Framing.LimitRadius = Radius;

            Matrix Inverse = Matrix.Invert(View);
            float Scale = Projection.M22 * Math.Max(ViewHeight, 1) * 0.5f;
            Framing.EyeScale = new Vector4(Inverse.Translation, Scale);
            if (Projection.M44 == 0f)
            {
                Framing.Perspective = 1f;
            }

            return Framing;
        }

        Vector4 PlaneOf(Plane Value)
        {
            return new Vector4(Value.Normal.X, Value.Normal.Y, Value.Normal.Z, Value.D);
        }

        ChunkTrees TreesOf(GraphicsDevice Device, MapInfo Info)
        {
            if (Info == null || Info.Scatter == null || Info.Scatter.Count == 0)
            {
                return null;
            }

            if (Cache.TryGetValue(Info, out ChunkTrees Cached))
            {
                if (Cached.Source == Info.Scatter && Cached.Count == Info.Scatter.Count)
                {
                    return Cached;
                }
                Forget(Info);
            }
            if (Streaming && ForestCanopy.HasSavedTrees(Info) && ColorReady(Device))
            {
                Prepare(Device, Info);
                return null;
            }
            return BuildDetail(Device, Info);
        }

        internal void WarmStartingTrees(GraphicsDevice Device)
        {
            if (!ColorReady(Device))
            {
                return;
            }
            foreach (MapInfo StartingChunk in WorldStream.ByCoord.Values)
            {
                if (StartingChunk.BodyReady && StartingChunk.Scatter != null && StartingChunk.Scatter.Count > 0 && AwaitingDetail(StartingChunk))
                {
                    Forget(StartingChunk);
                    BuildDetail(Device, StartingChunk);
                }
            }
        }

        ChunkTrees BuildDetail(GraphicsDevice Device, MapInfo Info)
        {
            ForestPreparation Immediate = new ForestPreparation(Device, Info);
            Immediate.Build();
            foreach (ForestTreeSet Section in Immediate.Result.Models)
            {
                Section.Upload(Device);
            }
            Cache.Add(Info, Immediate.Result);
            return Immediate.Result;
        }

        internal bool AwaitingDetail(MapInfo Info)
        {
            return !Cache.TryGetValue(Info, out ChunkTrees Detail) || Detail.Source != Info.Scatter || Detail.Count != Info.Scatter.Count;
        }

        internal void Prepare(GraphicsDevice Device, MapInfo Info)
        {
            if (Device == null || Pending != null || Info.Scatter == null || Info.Scatter.Count == 0 || !AwaitingDetail(Info) || !ColorReady(Device))
            {
                return;
            }
            Pending = new ForestPreparation(Device, Info);
            Pending.Work = System.Threading.Tasks.Task.Run(Pending.Build);
        }

        void DropPreparation()
        {
            if (Pending != null && Pending.Uploaded > 0)
            {
                Release(Pending.Result);
            }
            Pending = null;
        }

        // How far the chunk's streamed detail has come in around the eye, from 0 to 1. The treeline's shrubs grow in with it.
        internal float GetDetailAmount(MapInfo Info, Vector3 WorldEye)
        {
            if (!Streaming)
            {
                return 1f;
            }
            if (AwaitingDetail(Info))
            {
                return 0f;
            }
            float Proximity = WorldStream.GetDetailCoverage(NavMapGameManager.ChunkDistance(Info, WorldEye));
            double Age = Math.Clamp((FrameSeconds - Cache[Info].DetailReadyAt) / 0.85, 0.0, 1.0);
            return Proximity * MathHelper.SmoothStep(0f, 1f, Convert.ToSingle(Age));
        }

        internal void UploadPrepared(GraphicsDevice Device, double Seconds)
        {
            FrameSeconds = Seconds;
            Streaming = true;
            if (Pending == null || !Pending.Work.IsCompleted)
            {
                return;
            }
            Pending.Work.GetAwaiter().GetResult();
            ChunkTrees Result = Pending.Result;
            MapInfo Target = Pending.Target;
            if (Target.Scatter != Result.Source || Target.Scatter.Count != Result.Count || Cache.ContainsKey(Target))
            {
                DropPreparation();
                return;
            }
            if (Pending.Uploaded < Result.Models.Count)
            {
                Result.Models[Pending.Uploaded].Upload(Device);
                Pending.Uploaded++;
            }
            if (Pending.Uploaded == Result.Models.Count)
            {
                Result.DetailReadyAt = FrameSeconds;
                Cache.Add(Target, Result);
                WorldStream.DetailPrepared(Target);
                Pending = null;
            }
        }

        sealed class ForestPreparation
        {
            internal readonly MapInfo Target;
            internal readonly ChunkTrees Result;
            internal System.Threading.Tasks.Task Work;
            internal int Uploaded;
            readonly ScatterSpot[] ArraySpots;
            readonly Dictionary<string, LifeSimForestModel> DicModel;

            internal ForestPreparation(GraphicsDevice Device, MapInfo Target)
            {
                this.Target = Target;
                Result = new ChunkTrees();
                Result.Source = Target.Scatter;
                Result.Count = Target.Scatter.Count;
                ArraySpots = Target.Scatter.ToArray();
                DicModel = new Dictionary<string, LifeSimForestModel>();
                foreach (ScatterSpot PlantedSpot in ArraySpots)
                {
                    if (!string.IsNullOrEmpty(PlantedSpot.Model) && !DicModel.ContainsKey(PlantedSpot.Model) && ForestScatter.GlbWorld(PlantedSpot, Vector3.Zero, out _))
                    {
                        LifeSimForestModel Model = ForestScatter.TreeModel(Device, PlantedSpot.Model);
                        if (Model != null && Model.ClusterReady)
                        {
                            DicModel.Add(PlantedSpot.Model, Model);
                        }
                        else
                        {
                            DicModel.Add(PlantedSpot.Model, null);
                        }
                    }
                }
            }

            static int CompareCells(ScatterSpot First, ScatterSpot Second)
            {
                int Row = Math.Floor(First.Position.Y / 512f).CompareTo(Math.Floor(Second.Position.Y / 512f));
                if (Row != 0)
                {
                    return Row;
                }
                return First.Position.X.CompareTo(Second.Position.X);
            }

            internal void Build()
            {
                Array.Sort(ArraySpots, CompareCells);
                Dictionary<string, ForestTreeSet> DicTreeSetByModel = new Dictionary<string, ForestTreeSet>();
                foreach (ScatterSpot Spot in ArraySpots)
                {
                    if (string.IsNullOrEmpty(Spot.Model) || !DicModel.TryGetValue(Spot.Model, out LifeSimForestModel Model) || Model == null || !ForestScatter.GlbWorld(Spot, Vector3.Zero, out Matrix World))
                    {
                        AddIndividualPlacement(Spot);
                        continue;
                    }

                    if (!DicTreeSetByModel.TryGetValue(Spot.Model, out ForestTreeSet Trees) || Trees.Full)
                    {
                        Trees = new ForestTreeSet(Model, ForestCanopy.IsSavedModel(Spot.Model));
                        DicTreeSetByModel[Spot.Model] = Trees;
                        Result.Models.Add(Trees);
                    }

                    Trees.Add(World, Spot.Height);
                }
            }

            void AddIndividualPlacement(ScatterSpot Spot)
            {
                if (!ForestScatter.IsDrawnAlone(Spot))
                {
                    return;
                }

                Result.ListIndividualPlacements.Add(Spot);
                if (!ForestScatter.IsLow(Spot.Model))
                {
                    Result.ListShadowPlacements.Add(Spot);
                }
            }
        }

        internal List<ScatterSpot> GetIndividualPlacements(GraphicsDevice Device, MapInfo Info)
        {
            ChunkTrees Prepared = TreesOf(Device, Info);
            if (Prepared == null)
            {
                return ListEmptyPlacements;
            }
            return Prepared.ListIndividualPlacements;
        }

        // The same, without the bushes and flowers, too low for a shadow map.
        public List<ScatterSpot> GetShadowPlacements(GraphicsDevice Device, MapInfo Info)
        {
            ChunkTrees Prepared = TreesOf(Device, Info);
            if (Prepared == null)
            {
                return ListEmptyPlacements;
            }

            return Prepared.ListShadowPlacements;
        }

        void EnsureShaders(GraphicsDevice Device)
        {
            if (CountShader != null && !CountShader.IsDisposed && CountShader.GraphicsDevice == Device)
            {
                return;
            }

            CountShader = new ComputeShader(Device, ShaderBytes("ForestCountLevels.cso"));
            StartShader = new ComputeShader(Device, ShaderBytes("ForestStartLevels.cso"));
            PublishShader = new ComputeShader(Device, ShaderBytes("ForestPublishLevels.cso"));
            ArgumentsShader = new ComputeShader(Device, ShaderBytes("ForestArguments.cso"));
            ConstantBuffer = new ComputeBuffer(Device, ComputeBufferKind.Constant, 1, CullConstantsSize);
            ArgumentsConstants = new ComputeBuffer(Device, ComputeBufferKind.Constant, 1, 16);
            ExcludedChunks = new ComputeBuffer(Device, ComputeBufferKind.Structured, MaximumExcludedChunks, 16);
        }

        // Visible grows to the largest pass, with room to spare so a slightly larger pass does not rebuild it.
        void EnsureVisible(GraphicsDevice Device, int Trees)
        {
            int Words = Trees * VisibleTreeSize / sizeof(uint);
            if (Visible != null && !Visible.IsDisposed && Visible.GraphicsDevice == Device && Visible.ElementCount >= Words)
            {
                return;
            }

            if (Visible != null && !Visible.IsDisposed)
            {
                Visible.Dispose();
            }

            Visible = new ComputeBuffer(Device, ComputeBufferKind.Raw, Math.Max(Words + Words / 2, 1024), sizeof(uint));
        }

        void EnsureArguments(GraphicsDevice Device, int Draws)
        {
            if (Arguments != null && !Arguments.IsDisposed && Arguments.GraphicsDevice == Device && Arguments.ElementCount >= Draws)
            {
                return;
            }

            if (Arguments != null && !Arguments.IsDisposed)
            {
                Arguments.Dispose();
            }

            Arguments = new ComputeBuffer(Device, ComputeBufferKind.IndirectArguments, Math.Max(Draws + Draws / 2, 64), 20);
        }

        // The tree pool of the device, which every tree set uploads its rows to.
        public ForestTreePool GetTreePool(GraphicsDevice Device)
        {
            if (TreePool == null)
            {
                TreePool = new ForestTreePool(Device);
            }

            return TreePool;
        }

        static bool HasRoom(ComputeBuffer Buffer, GraphicsDevice Device, int ElementCount)
        {
            return Buffer != null && !Buffer.IsDisposed && Buffer.GraphicsDevice == Device && Buffer.ElementCount >= ElementCount;
        }

        // The cull's set, model, level and draw buffers grow to the largest pass, with room to spare.
        void EnsureCullBuffers(GraphicsDevice Device, int SetCount, int ModelCount, int Draws)
        {
            if (!HasRoom(SetEntries, Device, SetCount))
            {
                if (SetEntries != null)
                {
                    SetEntries.Dispose();
                    SetLevels.Dispose();
                }

                int Room = Math.Max(SetCount + SetCount / 2, 256);
                SetEntries = new ComputeBuffer(Device, ComputeBufferKind.Structured, Room, SetEntrySize);
                SetLevels = new ComputeBuffer(Device, ComputeBufferKind.Raw, Room * ForestLevelCounts.LevelCount, sizeof(uint));
                ArraySetEntries = new ForestSetGpu[Room];
            }

            if (!HasRoom(ModelEntries, Device, ModelCount))
            {
                if (ModelEntries != null)
                {
                    ModelEntries.Dispose();
                    Counters.Dispose();
                }

                int Room = Math.Max(ModelCount + ModelCount / 2, 64);
                ModelEntries = new ComputeBuffer(Device, ComputeBufferKind.Structured, Room, ModelEntrySize);
                Counters = new ComputeBuffer(Device, ComputeBufferKind.Raw, Room * ForestLevelCounts.LevelCount, sizeof(uint));
                ArrayModelEntries = new ForestModelGpu[Room];
            }

            if (!HasRoom(DrawCounts, Device, Draws))
            {
                if (DrawCounts != null)
                {
                    DrawCounts.Dispose();
                }

                int Room = Math.Max(Draws + Draws / 2, 256);
                DrawCounts = new ComputeBuffer(Device, ComputeBufferKind.Structured, Room, sizeof(uint) * 2);
                ArrayDrawCounts = new uint[Room * 2];
            }
        }

        byte[] ShaderBytes(string Name)
        {
            using (Stream Stream = typeof(ForestDraw).Assembly.GetManifestResourceStream(Name))
            {
                if (Stream == null)
                {
                    throw new InvalidOperationException("Missing forest cull shader " + Name + ".");
                }

                byte[] ArrayData = new byte[Stream.Length];
                int Read = 0;
                while (Read < ArrayData.Length)
                {
                    int Step = Stream.Read(ArrayData, Read, ArrayData.Length - Read);
                    if (Step <= 0)
                    {
                        break;
                    }

                    Read += Step;
                }

                return ArrayData;
            }
        }

        internal bool ColorReady(GraphicsDevice Device)
        {
            return HasTechnique(LifeSimRenderResources.Get(Device).GetForestEffect(), "LeafVisible") && HasTechnique(LifeSimRenderResources.Get(Device).GetForestEffect(), "BarkVisible");
        }

        internal bool DepthReady(Effect Depth)
        {
            return HasTechnique(Depth, "RigidVisible") && HasTechnique(Depth, "FoliageVisible");
        }

        bool HasTechnique(Effect Effect, string Name)
        {
            if (Effect == null)
            {
                return false;
            }

            return Effect.Techniques[Name] != null;
        }

        void Release(ChunkTrees Chunk)
        {
            foreach (ForestTreeSet ChunkSet in Chunk.Models)
            {
                ChunkSet.Dispose();
            }

            Chunk.Models.Clear();
            Chunk.ListIndividualPlacements.Clear();
            Chunk.ListShadowPlacements.Clear();
        }

        public void Dispose()
        {
            Reset();
            if (TreePool != null)
            {
                TreePool.Dispose();
            }
            if (CountShader != null)
            {
                CountShader.Dispose();
                StartShader.Dispose();
                PublishShader.Dispose();
            }
            if (ArgumentsShader != null)
            {
                ArgumentsShader.Dispose();
            }
            if (SetEntries != null)
            {
                SetEntries.Dispose();
                SetLevels.Dispose();
            }
            if (ModelEntries != null)
            {
                ModelEntries.Dispose();
            }
            if (ConstantBuffer != null)
            {
                ConstantBuffer.Dispose();
            }
            if (ArgumentsConstants != null)
            {
                ArgumentsConstants.Dispose();
            }
            if (Counters != null)
            {
                Counters.Dispose();
            }
            if (DrawCounts != null)
            {
                DrawCounts.Dispose();
            }
            if (TriangleTotal != null)
            {
                TriangleTotal.Dispose();
                TriangleReadback.Dispose();
            }
            if (ExcludedChunks != null)
            {
                ExcludedChunks.Dispose();
            }
            if (Visible != null)
            {
                Visible.Dispose();
            }
            if (Arguments != null)
            {
                Arguments.Dispose();
            }
        }
    }
}
