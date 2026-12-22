using System;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The parts of the wakes that one technique of Wake Map.fx draws together.
    public class WakeBatch
    {
        readonly string TechniqueName;
        public WakeVertex[] ArrayVertex;
        public int VertexCount;

        public WakeBatch(string TechniqueName)
        {
            this.TechniqueName = TechniqueName;
            ArrayVertex = new WakeVertex[96];
        }

        public void Clear()
        {
            VertexCount = 0;
        }

        // Adds the quad whose corners go around it in this order.
        public void AddQuad(WakeVertex First, WakeVertex Second, WakeVertex Third, WakeVertex Fourth)
        {
            if (VertexCount + 6 > ArrayVertex.Length)
            {
                Array.Resize(ref ArrayVertex, ArrayVertex.Length * 2);
            }

            ArrayVertex[VertexCount] = First;
            ArrayVertex[VertexCount + 1] = Second;
            ArrayVertex[VertexCount + 2] = Third;
            ArrayVertex[VertexCount + 3] = First;
            ArrayVertex[VertexCount + 4] = Third;
            ArrayVertex[VertexCount + 5] = Fourth;
            VertexCount += 6;
        }

        public void Draw(GraphicsDevice Device, Effect MapEffect)
        {
            if (VertexCount == 0)
            {
                return;
            }

            MapEffect.CurrentTechnique = MapEffect.Techniques[TechniqueName];
            foreach (EffectPass ActivePass in MapEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, VertexCount / 3, WakeVertex.Declaration);
            }
        }
    }
}
