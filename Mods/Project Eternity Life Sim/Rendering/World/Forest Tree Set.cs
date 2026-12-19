using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Up to 1024 trees of one model in clusters of 16, which the forest cull tests before their trees. The rows are relative to the
    // offset the owner draws the set at: a chunk's corner, or a canopy tile's. Uploaded, the set holds a run of the forest's tree pool.
    public sealed class ForestTreeSet : IDisposable
    {
        public const int MaximumTrees = 1024;
        // A tree's radius for its size on screen, from its height. A tree covers RadiusPerHeight * ViewHeight * the share of the screen its
        // height covers, in pixels of radius.
        public const float RadiusPerHeight = 0.65f;
        const int TreesPerCluster = ForestTreePool.TreesPerBlock;
        const int InstanceStride = 64;
        const int ClusterStride = 32;

        [StructLayout(LayoutKind.Sequential)]
        struct InstanceGpu
        {
            public Vector4 Row0;
            public Vector4 Row1;
            public Vector4 Row2;
            public Vector4 Row3;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ClusterGpu
        {
            public Vector3 Center;
            public float Radius;
            public uint Start;
            public uint Count;
            public uint Pad0;
            public uint Pad1;
        }

        public readonly LifeSimForestModel Model;
        // The model is one of the saved trees the canopy draws.
        public readonly bool Saved;
        // The trees' crowns in the set's space, empty when the model has no rigid bounds.
        public BoundingBox Bounds;
        readonly List<InstanceGpu> ListPlanted;
        readonly List<float> ListRadii;
        // The smallest and largest of the trees' radii, which bound the levels an orthographic pass can sort them into.
        public float SmallestRadius = float.MaxValue;
        public float LargestRadius = 0f;
        readonly List<ClusterGpu> ListClusters;
        // The pool holding the set's rows once uploaded, and the first of its blocks there: one cluster per block.
        ForestTreePool Pool;
        public int FirstBlock;

        public bool Uploaded
        {
            get
            {
                return Pool != null;
            }
        }

        public int TreeCount
        {
            get
            {
                return ListPlanted.Count;
            }
        }

        public int ClusterCount
        {
            get
            {
                return ListClusters.Count;
            }
        }

        public bool Full
        {
            get
            {
                return ListPlanted.Count >= MaximumTrees;
            }
        }

        public ForestTreeSet(LifeSimForestModel Model, bool Saved)
        {
            this.Model = Model;
            this.Saved = Saved;
            Bounds = new BoundingBox(new Vector3(float.MaxValue), new Vector3(float.MinValue));
            ListPlanted = new List<InstanceGpu>();
            ListRadii = new List<float>();
            ListClusters = new List<ClusterGpu>();
        }

        // Adds a tree at World, relative to the set's offset. Trees added one after another share a cluster, so callers add them in
        // an order that keeps neighbors together.
        public void Add(Matrix World, float Height)
        {
            InstanceGpu Row = new InstanceGpu();
            Row.Row0 = new Vector4(World.M11, World.M12, World.M13, World.M14);
            Row.Row1 = new Vector4(World.M21, World.M22, World.M23, World.M24);
            Row.Row2 = new Vector4(World.M31, World.M32, World.M33, World.M34);
            Row.Row3 = new Vector4(World.M41, World.M42, World.M43, World.M44);
            ListPlanted.Add(Row);
            float Radius = Math.Max(1f, Height * RadiusPerHeight);
            ListRadii.Add(Radius);
            SmallestRadius = Math.Min(SmallestRadius, Radius);
            LargestRadius = Math.Max(LargestRadius, Radius);
            Vector3 Crown = World.Translation + new Vector3(0f, Height * 0.5f, 0f);
            float Reach = Math.Max(1f, Height * 0.65f);
            if (Model.RigidBounds.Radius > 0f)
            {
                BoundingSphere TreeBounds = Model.RigidBounds.Transform(World);
                Crown = TreeBounds.Center;
                Reach = TreeBounds.Radius;
                Vector3 Extent = new Vector3(Reach);
                Bounds.Min = Vector3.Min(Bounds.Min, Crown - Extent);
                Bounds.Max = Vector3.Max(Bounds.Max, Crown + Extent);
            }

            if (ListClusters.Count == 0 || ListClusters[ListClusters.Count - 1].Count >= TreesPerCluster)
            {
                ClusterGpu Opened = new ClusterGpu();
                Opened.Start = Convert.ToUInt32(ListPlanted.Count - 1);
                Opened.Count = 1;
                Opened.Center = Crown;
                Opened.Radius = Reach;
                ListClusters.Add(Opened);
                return;
            }

            ClusterGpu Group = ListClusters[ListClusters.Count - 1];
            BoundingSphere GroupBounds = BoundingSphere.CreateMerged(new BoundingSphere(Group.Center, Group.Radius), new BoundingSphere(Crown, Reach));
            Group.Center = GroupBounds.Center;
            Group.Radius = GroupBounds.Radius;
            Group.Count++;
            ListClusters[ListClusters.Count - 1] = Group;
        }

        public Vector3 GetFeet(int Tree)
        {
            Vector4 Row = ListPlanted[Tree].Row3;
            return new Vector3(Row.X, Row.Y, Row.Z);
        }

        public float GetRadius(int Tree)
        {
            return ListRadii[Tree];
        }

        public void Upload(GraphicsDevice Device)
        {
            if (ListClusters.Count == 0)
            {
                return;
            }

            Pool = LifeSimRenderResources.Get(Device).Forest.GetTreePool(Device);
            FirstBlock = Pool.Add(this, ListClusters.Count);
            WriteRows();
        }

        // Writes the set's trees, radii and clusters to its blocks of the pool, each cluster's first tree counted from the pool's start.
        public void WriteRows()
        {
            int FirstTree = FirstBlock * TreesPerCluster;
            ClusterGpu[] ArrayPooledClusters = ListClusters.ToArray();
            for (int C = 0; C < ArrayPooledClusters.Length; C++)
            {
                ArrayPooledClusters[C].Start += Convert.ToUInt32(FirstTree);
            }

            Pool.Instances.SetData(FirstTree * InstanceStride, ListPlanted.ToArray(), 0, ListPlanted.Count);
            Pool.Radii.SetData(FirstTree * sizeof(float), ListRadii.ToArray(), 0, ListRadii.Count);
            Pool.Clusters.SetData(FirstBlock * ClusterStride, ArrayPooledClusters, 0, ArrayPooledClusters.Length);
        }

        public void Dispose()
        {
            if (Pool != null)
            {
                Pool.Remove(this, FirstBlock, ListClusters.Count);
                Pool = null;
            }
        }
    }
}
