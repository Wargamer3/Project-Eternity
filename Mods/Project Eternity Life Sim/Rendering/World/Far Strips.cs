using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground strips of the chunks a finer ground covers, such as the grass over the cliffs. They are drawn with the far ground, where the chunks
    // do not draw their own.
    internal sealed class FarStrips
    {
        private readonly float ChunkSize;
        private readonly Dictionary<Point, List<GroundStrip>> DicStripByChunk;
        // The first index of a chunk's strips, and the one after its last.
        private readonly Dictionary<Point, Point> DicIndexRangeByChunk;
        private VertexBuffer Vertices;
        private IndexBuffer Indices;
        private int TriangleCount;
        private bool Stale;

        internal FarStrips(float ChunkSize)
        {
            this.ChunkSize = ChunkSize;
            DicStripByChunk = new Dictionary<Point, List<GroundStrip>>();
            DicIndexRangeByChunk = new Dictionary<Point, Point>();
        }

        internal void Read(BinaryReader BR)
        {
            int ChunkCount = BR.ReadInt32();
            for (int C = 0; C < ChunkCount; C++)
            {
                Point Cell = new Point(BR.ReadInt32(), BR.ReadInt32());
                DicStripByChunk.Add(Cell, GroundStrip.ReadList(BR));
            }

            Stale = true;
        }

        internal void Write(BinaryWriter BW)
        {
            BW.Write(DicStripByChunk.Count);
            foreach (KeyValuePair<Point, List<GroundStrip>> ChunkEntry in DicStripByChunk)
            {
                BW.Write(ChunkEntry.Key.X);
                BW.Write(ChunkEntry.Key.Y);
                GroundStrip.WriteList(BW, ChunkEntry.Value);
            }
        }

        // Takes the strips of a chunk. Returns whether one of them changed.
        internal bool SampleChunk(MapInfo Chunk)
        {
            Point Cell = new Point(Chunk.ChunkX, Chunk.ChunkZ);
            List<GroundStrip> ListStrip = new List<GroundStrip>();
            foreach (GroundStrip Strip in Chunk.Heights.ListStrip)
            {
                if (Strip.IsDrawn())
                {
                    ListStrip.Add(Strip);
                }
            }

            if (IsHeld(Cell, ListStrip))
            {
                return false;
            }

            DicStripByChunk.Remove(Cell);
            if (ListStrip.Count > 0)
            {
                DicStripByChunk.Add(Cell, ListStrip);
            }

            Stale = true;
            return true;
        }

        private bool IsHeld(Point Cell, List<GroundStrip> ListStrip)
        {
            if (!DicStripByChunk.TryGetValue(Cell, out List<GroundStrip> ListHeldStrip))
            {
                return ListStrip.Count == 0;
            }

            if (ListHeldStrip.Count != ListStrip.Count)
            {
                return false;
            }

            for (int S = 0; S < ListStrip.Count; S++)
            {
                if (!ListHeldStrip[S].IsSameAs(ListStrip[S]))
                {
                    return false;
                }
            }

            return true;
        }

        // Follows the drawing of the far ground they lie on, whose shade and rain they take.
        internal void Draw(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, float FogStart, float FogSpan, Vector3 FogTint)
        {
            if (Stale || (Vertices != null && Vertices.GraphicsDevice != Device))
            {
                CreateBuffers(Device);
            }

            if (TriangleCount == 0)
            {
                return;
            }

            Effect SheetEffect = HeightDraw.BindSheet(Device, View, Projection, Origin, FogStart, FogSpan, FogTint, Vector3.One, true);
            if (SheetEffect == null)
            {
                return;
            }

            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            SheetEffect.CurrentTechnique = SheetEffect.Techniques["FarStrip"];
            Device.SetVertexBuffer(Vertices);
            Device.Indices = Indices;
            foreach (EffectPass ActivePass in SheetEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, TriangleCount);
            }

            Device.SetVertexBuffer(null);
        }

        // Puts the strips of some chunks in the depth, as FarGround.DrawDepth does the ground they lie on, right after it.
        internal void DrawDepth(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, List<Point> ListChunk)
        {
            if (Stale || (Vertices != null && Vertices.GraphicsDevice != Device))
            {
                CreateBuffers(Device);
            }

            if (TriangleCount == 0)
            {
                return;
            }

            Effect SheetEffect = HeightDraw.BindSheet(Device, View, Projection, Origin, 0f, 1f, Vector3.One, Vector3.One, true);
            if (SheetEffect == null)
            {
                return;
            }

            Device.BlendState = FarGround.DepthOnly;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            SheetEffect.CurrentTechnique = SheetEffect.Techniques["Depth"];
            Device.SetVertexBuffer(Vertices);
            Device.Indices = Indices;
            foreach (EffectPass ActivePass in SheetEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                foreach (Point Chunk in ListChunk)
                {
                    if (DicIndexRangeByChunk.TryGetValue(Chunk, out Point IndexRange) && IndexRange.Y > IndexRange.X)
                    {
                        Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, IndexRange.X, (IndexRange.Y - IndexRange.X) / 3);
                    }
                }
            }

            Device.SetVertexBuffer(null);
        }

        private void CreateBuffers(GraphicsDevice Device)
        {
            Release();
            List<HeightVertex> ListVertex = new List<HeightVertex>();
            List<int> ListIndex = new List<int>();
            foreach (KeyValuePair<Point, List<GroundStrip>> ChunkEntry in DicStripByChunk)
            {
                Vector3 Corner = new Vector3(ChunkEntry.Key.X * ChunkSize, 0f, ChunkEntry.Key.Y * ChunkSize);
                int FirstIndex = ListIndex.Count;
                foreach (GroundStrip Strip in ChunkEntry.Value)
                {
                    Strip.AddTo(ListVertex, ListIndex, Corner);
                }

                DicIndexRangeByChunk.Add(ChunkEntry.Key, new Point(FirstIndex, ListIndex.Count));
            }

            Stale = false;
            TriangleCount = ListIndex.Count / 3;
            if (TriangleCount == 0)
            {
                return;
            }

            Vertices = new VertexBuffer(Device, HeightVertex.Declaration, ListVertex.Count, BufferUsage.WriteOnly);
            Vertices.SetData(ListVertex.ToArray());
            Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ListIndex.Count, BufferUsage.WriteOnly);
            Indices.SetData(ListIndex.ToArray());
        }

        internal void Release()
        {
            TriangleCount = 0;
            Stale = true;
            DicIndexRangeByChunk.Clear();
            if (Vertices != null)
            {
                Vertices.Dispose();
                Vertices = null;
            }

            if (Indices != null)
            {
                Indices.Dispose();
                Indices = null;
            }
        }
    }
}
