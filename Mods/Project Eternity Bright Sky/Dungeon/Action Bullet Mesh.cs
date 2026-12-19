using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Draws gun bullets as yellow streaks of their last move, added over the scene without writing depth: those without their 銃弾 effect
    /// (when Max's effect list does not have it).
    /// </summary>
    public class ActionBulletMesh
    {
        private const int MaximumBullets = 64;

        private readonly VertexPositionColor[] ArrayVertex;
        private readonly BasicEffect BulletEffect;

        public ActionBulletMesh(GraphicsDevice g)
        {
            ArrayVertex = new VertexPositionColor[MaximumBullets * 2];
            BulletEffect = new BasicEffect(g);
            BulletEffect.VertexColorEnabled = true;
            BulletEffect.LightingEnabled = false;
            BulletEffect.TextureEnabled = false;
            BulletEffect.FogEnabled = false;
            BulletEffect.World = Matrix.Identity;
        }

        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection, List<ActionBullet> ListBullet)
        {
            int VertexCount = 0;
            foreach (ActionBullet ActiveBullet in ListBullet)
            {
                if (VertexCount >= ArrayVertex.Length)
                {
                    break;
                }

                if (ActiveBullet.Effect != null)
                {
                    continue;
                }

                ArrayVertex[VertexCount] = new VertexPositionColor(ActiveBullet.LastPosition, new Color(255, 200, 80));
                ArrayVertex[VertexCount + 1] = new VertexPositionColor(ActiveBullet.Position, new Color(255, 255, 200));
                VertexCount += 2;
            }

            if (VertexCount == 0)
            {
                return;
            }

            BulletEffect.View = View;
            BulletEffect.Projection = Projection;

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            g.BlendState = BlendState.Additive;
            g.DepthStencilState = DepthStencilState.DepthRead;

            foreach (EffectPass ActivePass in BulletEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserPrimitives(PrimitiveType.LineList, ArrayVertex, 0, VertexCount / 2);
            }

            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
        }
    }
}
