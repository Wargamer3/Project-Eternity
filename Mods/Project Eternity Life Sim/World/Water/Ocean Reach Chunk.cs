using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One chunk's share of the sea: which of its ground samples the sea reaches, and the triangles of its ground mesh that touch them.
    public sealed class OceanReachChunk : IDisposable
    {
        public HeightField Field;
        public int Revision;
        public bool[] ArraySea;
        public IndexBuffer SeaIndices;

        public OceanReachChunk()
        {
            Revision = -1;
        }

        public bool IsReady(GraphicsDevice Device)
        {
            return SeaIndices == null || (!SeaIndices.IsDisposed && SeaIndices.GraphicsDevice == Device);
        }

        // Keeps the triangles of Ground's mesh with a corner the sea reaches, building them again only when that reach changed.
        public void Place(GraphicsDevice Device, HeightField Ground, bool[] ArrayNewSea)
        {
            bool Same = Field == Ground && Revision == Ground.Revision && IsReady(Device) && ArraySea != null && ArraySea.Length == ArrayNewSea.Length;
            if (Same)
            {
                for (int S = 0; S < ArrayNewSea.Length; S++)
                {
                    if (ArraySea[S] != ArrayNewSea[S])
                    {
                        Same = false;
                        break;
                    }
                }
            }

            Field = Ground;
            Revision = Ground.Revision;
            ArraySea = ArrayNewSea;
            if (Same)
            {
                return;
            }

            Dispose();
            List<int> ListSeaIndex = new List<int>();
            int[] ArrayIndex = Ground.DrawIndices;
            for (int I = 0; I + 2 < ArrayIndex.Length; I += 3)
            {
                if (ArrayNewSea[ArrayIndex[I]] || ArrayNewSea[ArrayIndex[I + 1]] || ArrayNewSea[ArrayIndex[I + 2]])
                {
                    ListSeaIndex.Add(ArrayIndex[I]);
                    ListSeaIndex.Add(ArrayIndex[I + 1]);
                    ListSeaIndex.Add(ArrayIndex[I + 2]);
                }
            }

            if (ListSeaIndex.Count == 0)
            {
                return;
            }

            SeaIndices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ListSeaIndex.Count, BufferUsage.WriteOnly);
            SeaIndices.SetData(ListSeaIndex.ToArray());
        }

        public void Dispose()
        {
            if (SeaIndices != null)
            {
                SeaIndices.Dispose();
                SeaIndices = null;
            }
        }
    }
}
