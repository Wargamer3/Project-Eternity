using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public struct WaterSample
    {
        public bool Hit;
        public float Surface;
        public float Bed;
        public Vector2 Flow;
    }

    public struct WaterShift
    {
        public Vector3 Position;
        public bool InWater;
        public float Surface;
        public float Submerged;
    }

    public struct WaterVertex : IVertexType
    {
        public Vector3 Position;
        public Vector2 WorldXZ;
        public Vector2 Flow;
        public Vector4 Shallow;
        public Vector4 Deep;
        public Vector4 Strengths;
        // The share of the sky the rock over the water hides, 0 in the open: water in a cave is lit as the dug ground around it.
        public float UnderRock;
        // Where the vertex lies along and across the river it belongs to, in units, then how much the current and the pebbles of the bed show there.
        public Vector4 Current;
        // The place of its look in WorldWater.ListLook.
        public float Look;

        public static readonly VertexDeclaration Declaration;

        public VertexDeclaration VertexDeclaration
        {
            get
            {
                return Declaration;
            }
        }

        static WaterVertex()
        {
            Declaration = new VertexDeclaration(
                new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
                new VertexElement(12, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
                new VertexElement(20, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 1),
                new VertexElement(28, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2),
                new VertexElement(44, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 3),
                new VertexElement(60, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 4),
                new VertexElement(76, VertexElementFormat.Single, VertexElementUsage.TextureCoordinate, 5),
                new VertexElement(80, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 6),
                new VertexElement(96, VertexElementFormat.Single, VertexElementUsage.TextureCoordinate, 7));
        }

    }

    public class WaterSheet
    {
        public WaterVertex[] Vertices;
        public int[] Indices;

        private VertexBuffer _vertices;
        private IndexBuffer _indices;

        public WaterSheet()
        {
            Vertices = Array.Empty<WaterVertex>();
            Indices = Array.Empty<int>();
        }

        internal void DrawBuffered(GraphicsDevice Device)
        {
            if (_indices == null || _vertices == null)
            {
                ReleaseBuffers();
                try
                {
                    _vertices = new VertexBuffer(Device, WaterVertex.Declaration, Vertices.Length, BufferUsage.WriteOnly);
                    _vertices.SetData(Vertices);
                    _indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, Indices.Length, BufferUsage.WriteOnly);
                    _indices.SetData(Indices);
                }
                catch
                {
                    ReleaseBuffers();
                    throw;
                }
            }

            Device.SetVertexBuffer(_vertices);
            Device.Indices = _indices;
            Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Indices.Length / 3);
        }

        internal void ReleaseBuffers()
        {
            if (_indices != null)
            {
                _indices.Dispose();
                _indices = null;
            }
            if (_vertices != null)
            {
                _vertices.Dispose();
                _vertices = null;
            }
        }

    }

}
