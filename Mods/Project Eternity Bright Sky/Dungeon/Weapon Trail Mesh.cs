using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Draws a weapon trail as CWeaponEffect::Draw does: one coloured quad (set3DColSprite) between each pair of following steps, dcol0's
    /// colour along one edge and dcol1's along the other, each end as bright as its step. The GS adds the colour times its alpha over 128
    /// (ALPHA a 0, b 2, c 0, d 1) and tests depth without writing it. Here the vertex colour is the game's colour doubled, its alpha the step's
    /// over 255, and the blend adds the colour times its alpha, so the screen gets the same colour x alpha / 128. A piece with a step behind
    /// the camera is left out, as MGRotTransPers refuses it.
    /// </summary>
    public class WeaponTrailMesh
    {
        private const int VerticesPerPiece = 6;
        private const int ColorScale = 2;

        private readonly VertexPositionColor[] ArrayVertex;
        private readonly BasicEffect TrailEffect;
        private readonly BlendState AddByAlpha;

        public WeaponTrailMesh(GraphicsDevice g)
        {
            ArrayVertex = new VertexPositionColor[DungeonWeaponTrail.StepCount * VerticesPerPiece];
            TrailEffect = new BasicEffect(g);
            TrailEffect.VertexColorEnabled = true;
            TrailEffect.LightingEnabled = false;
            TrailEffect.TextureEnabled = false;
            TrailEffect.FogEnabled = false;
            TrailEffect.World = Matrix.Identity;

            AddByAlpha = new BlendState();
            AddByAlpha.ColorSourceBlend = Blend.SourceAlpha;
            AddByAlpha.ColorDestinationBlend = Blend.One;
            AddByAlpha.AlphaSourceBlend = Blend.Zero;
            AddByAlpha.AlphaDestinationBlend = Blend.One;
        }

        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection, DungeonWeaponTrail Trail)
        {
            Matrix ViewProjection = View * Projection;
            int VertexCount = 0;
            for (int S = 0; S < DungeonWeaponTrail.StepCount; ++S)
            {
                if (!Trail.HasPiece(S))
                {
                    continue;
                }

                int Previous = DungeonWeaponTrail.GetPreviousSlot(S);
                Vector3 NearRoot = Trail.GetRoot(Previous);
                Vector3 NearTip = Trail.GetTip(Previous);
                Vector3 FarRoot = Trail.GetRoot(S);
                Vector3 FarTip = Trail.GetTip(S);
                if (IsBehindCamera(NearRoot, ViewProjection) || IsBehindCamera(NearTip, ViewProjection) || IsBehindCamera(FarRoot, ViewProjection)
                    || IsBehindCamera(FarTip, ViewProjection))
                {
                    continue;
                }

                VertexPositionColor NearRootVertex = new VertexPositionColor(NearRoot, GetColor(Trail.RootColor, Trail.GetAlpha(Previous)));
                VertexPositionColor FarRootVertex = new VertexPositionColor(FarRoot, GetColor(Trail.RootColor, Trail.GetAlpha(S)));
                VertexPositionColor NearTipVertex = new VertexPositionColor(NearTip, GetColor(Trail.TipColor, Trail.GetAlpha(Previous)));
                VertexPositionColor FarTipVertex = new VertexPositionColor(FarTip, GetColor(Trail.TipColor, Trail.GetAlpha(S)));
                ArrayVertex[VertexCount] = NearRootVertex;
                ArrayVertex[VertexCount + 1] = FarRootVertex;
                ArrayVertex[VertexCount + 2] = NearTipVertex;
                ArrayVertex[VertexCount + 3] = FarRootVertex;
                ArrayVertex[VertexCount + 4] = FarTipVertex;
                ArrayVertex[VertexCount + 5] = NearTipVertex;
                VertexCount += VerticesPerPiece;
            }

            if (VertexCount == 0)
            {
                return;
            }

            TrailEffect.View = View;
            TrailEffect.Projection = Projection;

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            g.BlendState = AddByAlpha;
            g.DepthStencilState = DepthStencilState.DepthRead;
            g.RasterizerState = RasterizerState.CullNone;

            foreach (EffectPass ActivePass in TrailEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, VertexCount / 3);
            }

            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
        }

        /// <summary>
        /// The game's colour doubled, with the step's alpha: blended by alpha over 255 it adds colour x alpha / 128.
        /// </summary>
        public static Color GetColor(Color ShadeColor, int Alpha)
        {
            return new Color(ShadeColor.R * ColorScale, ShadeColor.G * ColorScale, ShadeColor.B * ColorScale, Alpha);
        }

        private static bool IsBehindCamera(Vector3 Position, Matrix ViewProjection)
        {
            Vector4 Clip = Vector4.Transform(new Vector4(Position, 1f), ViewProjection);
            return Clip.W <= 0f || Clip.Z < 0f;
        }
    }
}
