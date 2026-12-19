using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What surrounds the ship in a ship preview, so that it does not float in a flat color: a sky gradient behind it,
    /// a ground grid under it that fades with distance, a soft shadow where it hovers, and the edges of the hull box that collides.
    /// Everything is in the hull's frame: X along the nose, Y to the left and Z up, in simulation units from the hull's center.
    /// It is drawn into the race's linear scene with the ship, so its colors, picked for the display, are made linear.
    /// </summary>
    public class ShipPreviewStage
    {
        private const int ShadowTextureSize = 64;
        /// <summary>
        /// The ground lies this share of the hull's height under the hull box, as the ship hovers.
        /// </summary>
        private const float HoverShare = 0.35f;
        /// <summary>
        /// The grid reaches this many hull lengths from the hull's center, where it has faded out.
        /// </summary>
        private const float GridReachShare = 2f;
        private const int GridLineCount = 24;
        /// <summary>
        /// Each grid line is cut in pieces so that it can fade along its length.
        /// </summary>
        private const int GridPieceCount = 16;
        private const float ShadowLengthShare = 1.1f;
        private const float ShadowWidthShare = 0.9f;
        private const float ShadowOpacity = 0.85f;

        private static readonly Color SkyTopColor = new Color(92, 100, 118);
        private static readonly Color SkyBottomColor = new Color(30, 32, 38);
        private static readonly Color GridColor = new Color(150, 158, 175);
        private static readonly Color HullEdgeColor = new Color(255, 255, 255) * 0.35f;

        private readonly GraphicsDevice StageGraphicsDevice;
        private readonly SpriteBatch SkyBatch;
        private readonly Texture2D SkyTexture;
        private readonly Texture2D ShadowTexture;
        private readonly BasicEffect LineEffect;
        private readonly BasicEffect ShadowEffect;
        private readonly List<VertexPositionColor> ListGridVertex;
        private readonly List<VertexPositionColor> ListHullEdgeVertex;
        private readonly VertexPositionTexture[] ArrayShadowVertex;

        public ShipPreviewStage(GraphicsDevice StageGraphicsDevice)
        {
            this.StageGraphicsDevice = StageGraphicsDevice;

            SkyBatch = new SpriteBatch(StageGraphicsDevice);
            SkyTexture = new Texture2D(StageGraphicsDevice, 1, 2, false, SurfaceFormat.HalfVector4);
            HalfVector4[] ArraySkyTexel = new HalfVector4[2];
            ArraySkyTexel[0] = new HalfVector4(new Vector4(LinearColor.FromDisplay(SkyTopColor.ToVector3()), 1f));
            ArraySkyTexel[1] = new HalfVector4(new Vector4(LinearColor.FromDisplay(SkyBottomColor.ToVector3()), 1f));
            SkyTexture.SetData(ArraySkyTexel);
            ShadowTexture = CreateShadowTexture(StageGraphicsDevice);

            LineEffect = new BasicEffect(StageGraphicsDevice);
            LineEffect.VertexColorEnabled = true;

            ShadowEffect = new BasicEffect(StageGraphicsDevice);
            ShadowEffect.TextureEnabled = true;
            ShadowEffect.Texture = ShadowTexture;
            ShadowEffect.Alpha = ShadowOpacity;

            ListGridVertex = new List<VertexPositionColor>();
            ListHullEdgeVertex = new List<VertexPositionColor>();
            ArrayShadowVertex = new VertexPositionTexture[4];
        }

        /// <summary>
        /// Sizes the ground, the shadow and the hull box's edges to the hull.
        /// </summary>
        public void ShowHull(PhysicsConstants Physics)
        {
            Vector3 HalfHull = new Vector3(Physics.HullLength, Physics.HullWidth, Physics.HullHeight) * 0.5f;
            float GroundHeight = -HalfHull.Z - HoverShare * Physics.HullHeight;

            BuildGrid(GroundHeight, GridReachShare * Physics.HullLength);
            BuildHullEdges(HalfHull);

            float ShadowHalfLength = ShadowLengthShare * HalfHull.X;
            float ShadowHalfWidth = ShadowWidthShare * HalfHull.Y;
            float ShadowHeight = GroundHeight + Physics.HullHeight * 0.01f;
            ArrayShadowVertex[0] = new VertexPositionTexture(new Vector3(-ShadowHalfLength, -ShadowHalfWidth, ShadowHeight), new Vector2(0f, 0f));
            ArrayShadowVertex[1] = new VertexPositionTexture(new Vector3(ShadowHalfLength, -ShadowHalfWidth, ShadowHeight), new Vector2(1f, 0f));
            ArrayShadowVertex[2] = new VertexPositionTexture(new Vector3(-ShadowHalfLength, ShadowHalfWidth, ShadowHeight), new Vector2(0f, 1f));
            ArrayShadowVertex[3] = new VertexPositionTexture(new Vector3(ShadowHalfLength, ShadowHalfWidth, ShadowHeight), new Vector2(1f, 1f));
        }

        /// <summary>
        /// Fills the viewport with the sky, then sets the device back up for opaque drawing with depth.
        /// </summary>
        public void DrawSky()
        {
            Viewport ActiveViewport = StageGraphicsDevice.Viewport;
            SkyBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
            SkyBatch.Draw(SkyTexture, new Rectangle(0, 0, ActiveViewport.Width, ActiveViewport.Height), Color.White);
            SkyBatch.End();

            StageGraphicsDevice.BlendState = BlendState.Opaque;
            StageGraphicsDevice.DepthStencilState = DepthStencilState.Default;
            StageGraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
        }

        /// <summary>
        /// Draws the grid and the shadow over it, before the ship, so that the ship covers them.
        /// </summary>
        public void DrawGround(Matrix View, Matrix Projection)
        {
            StageGraphicsDevice.BlendState = BlendState.AlphaBlend;
            StageGraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
            StageGraphicsDevice.RasterizerState = RasterizerState.CullNone;

            DrawLines(ListGridVertex, View, Projection);

            ShadowEffect.View = View;
            ShadowEffect.Projection = Projection;
            ShadowEffect.CurrentTechnique.Passes[0].Apply();
            StageGraphicsDevice.SamplerStates[0] = SamplerState.LinearClamp;
            StageGraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, ArrayShadowVertex, 0, 2);

            StageGraphicsDevice.BlendState = BlendState.Opaque;
            StageGraphicsDevice.DepthStencilState = DepthStencilState.Default;
            StageGraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
        }

        /// <summary>
        /// Draws the hull box's edges after the ship, hidden where the ship is in front of them.
        /// </summary>
        public void DrawHullEdges(Matrix View, Matrix Projection)
        {
            StageGraphicsDevice.BlendState = BlendState.AlphaBlend;
            StageGraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;

            DrawLines(ListHullEdgeVertex, View, Projection);

            StageGraphicsDevice.BlendState = BlendState.Opaque;
            StageGraphicsDevice.DepthStencilState = DepthStencilState.Default;
        }

        private void DrawLines(List<VertexPositionColor> ListLineVertex, Matrix View, Matrix Projection)
        {
            LineEffect.View = View;
            LineEffect.Projection = Projection;
            LineEffect.CurrentTechnique.Passes[0].Apply();
            StageGraphicsDevice.DrawUserPrimitives(PrimitiveType.LineList, ListLineVertex.ToArray(), 0, ListLineVertex.Count / 2);
        }

        /// <summary>
        /// Lines across and along the nose, each fading from full at the hull's center to nothing at the reach.
        /// </summary>
        private void BuildGrid(float GroundHeight, float Reach)
        {
            ListGridVertex.Clear();
            float LineGap = Reach * 2f / GridLineCount;
            float PieceLength = Reach * 2f / GridPieceCount;

            for (int L = 0; L <= GridLineCount; ++L)
            {
                float LineOffset = -Reach + L * LineGap;
                for (int P = 0; P < GridPieceCount; ++P)
                {
                    float PieceStart = -Reach + P * PieceLength;
                    float PieceEnd = PieceStart + PieceLength;
                    AddGridPiece(new Vector3(PieceStart, LineOffset, GroundHeight), new Vector3(PieceEnd, LineOffset, GroundHeight), Reach);
                    AddGridPiece(new Vector3(LineOffset, PieceStart, GroundHeight), new Vector3(LineOffset, PieceEnd, GroundHeight), Reach);
                }
            }
        }

        private void AddGridPiece(Vector3 PieceStart, Vector3 PieceEnd, float Reach)
        {
            ListGridVertex.Add(new VertexPositionColor(PieceStart, LinearColor.FromDisplayPremultiplied(GridColor * GetGridFade(PieceStart, Reach))));
            ListGridVertex.Add(new VertexPositionColor(PieceEnd, LinearColor.FromDisplayPremultiplied(GridColor * GetGridFade(PieceEnd, Reach))));
        }

        private static float GetGridFade(Vector3 GridPoint, float Reach)
        {
            float Distance = new Vector2(GridPoint.X, GridPoint.Y).Length();
            float Fade = MathHelper.Clamp(1f - Distance / Reach, 0f, 1f);

            return Fade * Fade * 0.6f;
        }

        private void BuildHullEdges(Vector3 HalfHull)
        {
            ListHullEdgeVertex.Clear();
            Color LinearHullEdgeColor = LinearColor.FromDisplayPremultiplied(HullEdgeColor);
            for (int C = 0; C < 8; ++C)
            {
                Vector3 Corner = GetHullCorner(C, HalfHull);
                for (int A = 0; A < 3; ++A)
                {
                    int OtherCornerIndex = C | (1 << A);
                    if (OtherCornerIndex != C)
                    {
                        ListHullEdgeVertex.Add(new VertexPositionColor(Corner, LinearHullEdgeColor));
                        ListHullEdgeVertex.Add(new VertexPositionColor(GetHullCorner(OtherCornerIndex, HalfHull), LinearHullEdgeColor));
                    }
                }
            }
        }

        /// <summary>
        /// Bit 0 of the corner index picks the front, bit 1 the left and bit 2 the top.
        /// </summary>
        private static Vector3 GetHullCorner(int CornerIndex, Vector3 HalfHull)
        {
            Vector3 Corner = -HalfHull;
            if ((CornerIndex & 1) != 0)
            {
                Corner.X = HalfHull.X;
            }

            if ((CornerIndex & 2) != 0)
            {
                Corner.Y = HalfHull.Y;
            }

            if ((CornerIndex & 4) != 0)
            {
                Corner.Z = HalfHull.Z;
            }

            return Corner;
        }

        /// <summary>
        /// A black disc whose opacity falls from the center to nothing at its edge, premultiplied as the alpha blend expects.
        /// </summary>
        private static Texture2D CreateShadowTexture(GraphicsDevice ShadowGraphicsDevice)
        {
            Color[] ArrayShadowColor = new Color[ShadowTextureSize * ShadowTextureSize];
            float HalfSize = ShadowTextureSize * 0.5f;
            for (int Y = 0; Y < ShadowTextureSize; ++Y)
            {
                for (int X = 0; X < ShadowTextureSize; ++X)
                {
                    Vector2 FromCenter = new Vector2(X + 0.5f - HalfSize, Y + 0.5f - HalfSize) / HalfSize;
                    float Opacity = MathHelper.Clamp(1f - FromCenter.Length(), 0f, 1f);
                    ArrayShadowColor[Y * ShadowTextureSize + X] = new Color(0f, 0f, 0f, (float)Math.Sqrt(Opacity));
                }
            }

            Texture2D NewShadowTexture = new Texture2D(ShadowGraphicsDevice, ShadowTextureSize, ShadowTextureSize);
            NewShadowTexture.SetData(ArrayShadowColor);

            return NewShadowTexture;
        }
    }
}
