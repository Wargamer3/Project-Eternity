using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Every uploaded tree set's trees, radii and clusters in three shared buffers, so one cull reads them all. A set takes a run of
    // blocks of 16 trees: its trees start at the run's first block times 16, and its clusters at the run's first block.
    public sealed class ForestTreePool : IDisposable
    {
        public const int TreesPerBlock = 16;
        const int InstanceStride = 64;
        const int ClusterStride = 32;
        const int FirstBlockCapacity = 1024;

        // A run of blocks no set holds.
        sealed class FreeRange
        {
            public int Start;
            public int Count;

            public FreeRange(int Start, int Count)
            {
                this.Start = Start;
                this.Count = Count;
            }
        }

        readonly GraphicsDevice Device;
        readonly List<ForestTreeSet> ListResidentSet;
        // The free runs in the order of their blocks, never touching each other.
        readonly List<FreeRange> ListFreeRange;
        int BlockCapacity;
        public ComputeBuffer Instances;
        public ComputeBuffer Radii;
        public ComputeBuffer Clusters;

        public ForestTreePool(GraphicsDevice Device)
        {
            this.Device = Device;
            ListResidentSet = new List<ForestTreeSet>();
            ListFreeRange = new List<FreeRange>();
            BlockCapacity = 0;
        }

        // Gives the set a run of BlockCount blocks and returns its first block. The set then writes its rows there.
        public int Add(ForestTreeSet Trees, int BlockCount)
        {
            int FirstBlock = TakeBlocks(BlockCount);
            if (FirstBlock < 0)
            {
                Grow(BlockCount);
                FirstBlock = TakeBlocks(BlockCount);
            }

            ListResidentSet.Add(Trees);
            return FirstBlock;
        }

        public void Remove(ForestTreeSet Trees, int FirstBlock, int BlockCount)
        {
            ListResidentSet.Remove(Trees);
            int Next = 0;
            while (Next < ListFreeRange.Count && ListFreeRange[Next].Start < FirstBlock)
            {
                Next++;
            }

            ListFreeRange.Insert(Next, new FreeRange(FirstBlock, BlockCount));
            if (Next + 1 < ListFreeRange.Count && ListFreeRange[Next].Start + ListFreeRange[Next].Count == ListFreeRange[Next + 1].Start)
            {
                ListFreeRange[Next].Count += ListFreeRange[Next + 1].Count;
                ListFreeRange.RemoveAt(Next + 1);
            }

            if (Next > 0 && ListFreeRange[Next - 1].Start + ListFreeRange[Next - 1].Count == ListFreeRange[Next].Start)
            {
                ListFreeRange[Next - 1].Count += ListFreeRange[Next].Count;
                ListFreeRange.RemoveAt(Next);
            }
        }

        // The first free run that holds BlockCount blocks gives its first blocks, or -1 when none does.
        int TakeBlocks(int BlockCount)
        {
            for (int R = 0; R < ListFreeRange.Count; R++)
            {
                FreeRange Run = ListFreeRange[R];
                if (Run.Count < BlockCount)
                {
                    continue;
                }

                int FirstBlock = Run.Start;
                Run.Start += BlockCount;
                Run.Count -= BlockCount;
                if (Run.Count == 0)
                {
                    ListFreeRange.RemoveAt(R);
                }

                return FirstBlock;
            }

            return -1;
        }

        // Makes room for at least BlockCount more blocks at the end. The new buffers take every resident set's rows again.
        void Grow(int BlockCount)
        {
            int NewCapacity = Math.Max(Math.Max(BlockCapacity * 2, BlockCapacity + BlockCount), FirstBlockCapacity);
            int Added = NewCapacity - BlockCapacity;
            if (ListFreeRange.Count > 0 && ListFreeRange[ListFreeRange.Count - 1].Start + ListFreeRange[ListFreeRange.Count - 1].Count == BlockCapacity)
            {
                ListFreeRange[ListFreeRange.Count - 1].Count += Added;
            }
            else
            {
                ListFreeRange.Add(new FreeRange(BlockCapacity, Added));
            }

            BlockCapacity = NewCapacity;
            DisposeBuffers();
            Instances = new ComputeBuffer(Device, ComputeBufferKind.Structured, BlockCapacity * TreesPerBlock, InstanceStride);
            Radii = new ComputeBuffer(Device, ComputeBufferKind.Structured, BlockCapacity * TreesPerBlock, sizeof(float));
            Clusters = new ComputeBuffer(Device, ComputeBufferKind.Structured, BlockCapacity, ClusterStride);
            foreach (ForestTreeSet ResidentSet in ListResidentSet)
            {
                ResidentSet.WriteRows();
            }
        }

        void DisposeBuffers()
        {
            if (Instances != null)
            {
                Instances.Dispose();
                Instances = null;
            }

            if (Radii != null)
            {
                Radii.Dispose();
                Radii = null;
            }

            if (Clusters != null)
            {
                Clusters.Dispose();
                Clusters = null;
            }
        }

        public void Dispose()
        {
            DisposeBuffers();
        }
    }
}
