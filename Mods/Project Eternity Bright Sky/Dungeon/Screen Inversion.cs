using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Turns every colour of the bound target into one minus itself, leaving alpha and depth as they are. Twice gives back the same picture,
    /// exactly on an 8-bit target. Between the two, an additive draw that stops at white becomes the game's subtraction (aNN, Cd - Cs x As, stopping
    /// at black): 1 - min(1, (1 - Cd) + Cs x As) = max(0, Cd - Cs x As).
    /// </summary>
    public class ScreenInversion
    {
        private readonly VertexPositionColor[] ArrayVertex;
        private readonly BasicEffect InversionEffect;
        private readonly BlendState WhiteMinusScreen;

        public ScreenInversion(GraphicsDevice g)
        {
            // Two triangles over the whole screen, given straight in clip space.
            ArrayVertex = new VertexPositionColor[6];
            ArrayVertex[0] = new VertexPositionColor(new Vector3(-1f, 1f, 0f), Color.White);
            ArrayVertex[1] = new VertexPositionColor(new Vector3(1f, 1f, 0f), Color.White);
            ArrayVertex[2] = new VertexPositionColor(new Vector3(-1f, -1f, 0f), Color.White);
            ArrayVertex[3] = new VertexPositionColor(new Vector3(-1f, -1f, 0f), Color.White);
            ArrayVertex[4] = new VertexPositionColor(new Vector3(1f, 1f, 0f), Color.White);
            ArrayVertex[5] = new VertexPositionColor(new Vector3(1f, -1f, 0f), Color.White);

            InversionEffect = new BasicEffect(g);
            InversionEffect.VertexColorEnabled = true;
            InversionEffect.LightingEnabled = false;
            InversionEffect.TextureEnabled = false;
            InversionEffect.World = Matrix.Identity;
            InversionEffect.View = Matrix.Identity;
            InversionEffect.Projection = Matrix.Identity;

            WhiteMinusScreen = new BlendState();
            WhiteMinusScreen.ColorSourceBlend = Blend.One;
            WhiteMinusScreen.ColorDestinationBlend = Blend.One;
            WhiteMinusScreen.ColorBlendFunction = BlendFunction.Subtract;
            WhiteMinusScreen.AlphaSourceBlend = Blend.Zero;
            WhiteMinusScreen.AlphaDestinationBlend = Blend.One;
            WhiteMinusScreen.ColorWriteChannels = ColorWriteChannels.Red | ColorWriteChannels.Green | ColorWriteChannels.Blue;
        }

        public void Draw(GraphicsDevice g)
        {
            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            g.BlendState = WhiteMinusScreen;
            g.DepthStencilState = DepthStencilState.None;
            g.RasterizerState = RasterizerState.CullNone;

            foreach (EffectPass ActivePass in InversionEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, 2);
            }

            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
        }

        public void Dispose()
        {
            InversionEffect.Dispose();
            WhiteMinusScreen.Dispose();
        }
    }
}
