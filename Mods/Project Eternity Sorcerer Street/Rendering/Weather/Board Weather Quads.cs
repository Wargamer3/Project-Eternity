using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// One quad for each seed, placed by the weather shader.
    /// </summary>
    public class BoardWeatherQuads
    {
        private readonly VertexBuffer QuadVertexBuffer;
        private readonly IndexBuffer QuadIndexBuffer;
        public readonly int Count;

        public BoardWeatherQuads(GraphicsDevice g, List<Vector4> ListSeed)
        {
            Count = ListSeed.Count;
            BoardWeatherVertex[] ArrayVertex = new BoardWeatherVertex[Count * 4];
            int[] ArrayIndex = new int[Count * 6];
            for (int S = 0; S < Count; S++)
            {
                int FirstVertex = S * 4;
                ArrayVertex[FirstVertex] = new BoardWeatherVertex(ListSeed[S], new Vector2(-1f, -1f));
                ArrayVertex[FirstVertex + 1] = new BoardWeatherVertex(ListSeed[S], new Vector2(1f, -1f));
                ArrayVertex[FirstVertex + 2] = new BoardWeatherVertex(ListSeed[S], new Vector2(1f, 1f));
                ArrayVertex[FirstVertex + 3] = new BoardWeatherVertex(ListSeed[S], new Vector2(-1f, 1f));

                int FirstIndex = S * 6;
                ArrayIndex[FirstIndex] = FirstVertex;
                ArrayIndex[FirstIndex + 1] = FirstVertex + 1;
                ArrayIndex[FirstIndex + 2] = FirstVertex + 2;
                ArrayIndex[FirstIndex + 3] = FirstVertex;
                ArrayIndex[FirstIndex + 4] = FirstVertex + 2;
                ArrayIndex[FirstIndex + 5] = FirstVertex + 3;
            }

            QuadVertexBuffer = new VertexBuffer(g, typeof(BoardWeatherVertex), ArrayVertex.Length, BufferUsage.WriteOnly);
            QuadVertexBuffer.SetData(ArrayVertex);
            QuadIndexBuffer = new IndexBuffer(g, IndexElementSize.ThirtyTwoBits, ArrayIndex.Length, BufferUsage.WriteOnly);
            QuadIndexBuffer.SetData(ArrayIndex);
        }

        public void Draw(GraphicsDevice g, Effect WeatherEffect, string Technique, int DrawnCount)
        {
            if (DrawnCount == 0)
            {
                return;
            }

            g.SetVertexBuffer(QuadVertexBuffer);
            g.Indices = QuadIndexBuffer;
            WeatherEffect.CurrentTechnique = WeatherEffect.Techniques[Technique];
            WeatherEffect.CurrentTechnique.Passes[0].Apply();
            g.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, DrawnCount * 2);
        }

        public void Unload()
        {
            QuadVertexBuffer.Dispose();
            QuadIndexBuffer.Dispose();
        }
    }
}
