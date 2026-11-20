using System;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Rendering
{
    public class MeshPart : IDisposable
    {
        public VertexBuffer Vertices;
        public IndexBuffer Indices;
        public Texture2D Texture;
        public int TriangleCount;
        public bool OwnsTexture = true;

        public void Dispose()
        {
            if (Vertices != null)
            {
                Vertices.Dispose();
            }
            if (Indices != null)
            {
                Indices.Dispose();
            }
            if (OwnsTexture)
            {
                if (Texture != null)
                {
                    Texture.Dispose();
                }
            }
        }
    }
}