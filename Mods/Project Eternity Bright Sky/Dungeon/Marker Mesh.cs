using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A small coloured diamond that stands in for models not imported yet: drops on the floor and the exit gate.
    /// </summary>
    public class MarkerMesh
    {
        private readonly VertexPositionColor[] ArrayVertex;
        private readonly BasicEffect MarkerEffect;

        public MarkerMesh(GraphicsDevice g)
        {
            ArrayVertex = new VertexPositionColor[24];
            MarkerEffect = new BasicEffect(g);
            MarkerEffect.VertexColorEnabled = true;
            MarkerEffect.LightingEnabled = false;
            MarkerEffect.TextureEnabled = false;

            Vector3 Top = new Vector3(0f, 1f, 0f);
            Vector3 Bottom = new Vector3(0f, -1f, 0f);
            Vector3[] ArrayRing = new Vector3[] { new Vector3(0.6f, 0f, 0f), new Vector3(0f, 0f, 0.6f), new Vector3(-0.6f, 0f, 0f), new Vector3(0f, 0f, -0.6f) };

            for (int S = 0; S < 4; ++S)
            {
                Vector3 First = ArrayRing[S];
                Vector3 Second = ArrayRing[(S + 1) % 4];
                ArrayVertex[S * 6] = new VertexPositionColor(Top, Color.White);
                ArrayVertex[S * 6 + 1] = new VertexPositionColor(Second, Color.LightGray);
                ArrayVertex[S * 6 + 2] = new VertexPositionColor(First, Color.LightGray);
                ArrayVertex[S * 6 + 3] = new VertexPositionColor(Bottom, Color.Gray);
                ArrayVertex[S * 6 + 4] = new VertexPositionColor(First, Color.LightGray);
                ArrayVertex[S * 6 + 5] = new VertexPositionColor(Second, Color.LightGray);
            }
        }

        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 Position, float Size, float Spin, Color MarkerColor)
        {
            MarkerEffect.World = Matrix.CreateScale(Size) * Matrix.CreateRotationY(Spin) * Matrix.CreateTranslation(Position);
            MarkerEffect.View = View;
            MarkerEffect.Projection = Projection;
            MarkerEffect.DiffuseColor = MarkerColor.ToVector3();

            foreach (EffectPass ActivePass in MarkerEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, 8);
            }
        }
    }
}
