using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The picture the opening's scenes are drawn into, for what the game does to its whole frame: the depth of field (DepthOfField in
    /// game/effectmacro.cpp), which draws a shrunk copy of the frame over the pixels past a depth, and the frame shown before laid over every
    /// new one, which leaves a trail behind what moves.
    /// </summary>
    public class OpeningFrame
    {
        private const float FullIntensity = 128f;
        private const int HalfDivisor = 2;
        private const int QuarterDivisor = 4;

        private readonly SpriteBatch CopyBatch;
        private readonly BasicEffect CoverEffect;
        private readonly VertexPositionTexture[] ArrayCoverVertex;
        private readonly BlendState ColorBlend;
        private readonly Texture2D PixelTexture;
        private RenderTarget2D SceneTarget;
        private RenderTarget2D PreviousTarget;
        private RenderTarget2D HalfTarget;
        private RenderTarget2D QuarterTarget;
        private RenderTarget2D FarTarget;
        private RenderTarget2D CopyTarget;
        private RenderTargetBinding[] ArrayOldTarget;
        private Viewport OldViewport;

        public OpeningFrame(GraphicsDevice g)
        {
            CopyBatch = new SpriteBatch(g);
            CoverEffect = new BasicEffect(g);
            CoverEffect.TextureEnabled = true;
            CoverEffect.LightingEnabled = false;
            CoverEffect.VertexColorEnabled = false;
            CoverEffect.World = Matrix.Identity;
            CoverEffect.View = Matrix.Identity;
            CoverEffect.Projection = Matrix.Identity;
            ArrayCoverVertex = new VertexPositionTexture[6];
            ColorBlend = new BlendState();
            ColorBlend.ColorSourceBlend = Blend.BlendFactor;
            ColorBlend.ColorDestinationBlend = Blend.InverseBlendFactor;
            ColorBlend.AlphaSourceBlend = Blend.Zero;
            ColorBlend.AlphaDestinationBlend = Blend.One;
            PixelTexture = new Texture2D(g, 1, 1);
            PixelTexture.SetData(new Color[] { Color.White });
            SceneTarget = null;
            PreviousTarget = null;
            HalfTarget = null;
            QuarterTarget = null;
            FarTarget = null;
            CopyTarget = null;
            ArrayOldTarget = null;
        }

        /// <summary>
        /// The scene is drawn into the frame's own target from here, the size of the device's viewport.
        /// </summary>
        public void Begin(GraphicsDevice g, Color BackgroundColor)
        {
            ArrayOldTarget = g.GetRenderTargets();
            OldViewport = g.Viewport;
            int Width = OldViewport.Width;
            int Height = OldViewport.Height;
            if (SceneTarget == null || SceneTarget.Width != Width || SceneTarget.Height != Height)
            {
                Release();
                SceneTarget = new RenderTarget2D(g, Width, Height, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8, DungeonHeatShimmer.EdgeSampleCount,
                    RenderTargetUsage.PreserveContents);
                PreviousTarget = CreateCopy(g, Width, Height);
                HalfTarget = CreateCopy(g, Width / HalfDivisor, Height / HalfDivisor);
                QuarterTarget = CreateCopy(g, Width / QuarterDivisor, Height / QuarterDivisor);
                FarTarget = CreateCopy(g, Width / HalfDivisor, Height / HalfDivisor);
                CopyTarget = CreateCopy(g, Width, Height);
                Clear(g);
            }

            g.SetRenderTarget(SceneTarget);
            g.Clear(ClearOptions.Target | ClearOptions.DepthBuffer | ClearOptions.Stencil, BackgroundColor, 1f, 0);
        }

        /// <summary>
        /// The frame shown before is black: nothing trails into the opening's first one.
        /// </summary>
        public void Clear(GraphicsDevice g)
        {
            if (PreviousTarget == null)
            {
                return;
            }

            RenderTargetBinding[] ArrayTarget = g.GetRenderTargets();
            Viewport ShownViewport = g.Viewport;
            g.SetRenderTarget(PreviousTarget);
            g.Clear(Color.Black);
            g.SetRenderTargets(ArrayTarget);
            g.Viewport = ShownViewport;
        }

        /// <summary>
        /// DepthOfField: a copy of the frame at half its size over the pixels past the first depth, and at level 2 a copy shrunk to a quarter
        /// over those past the second, each at Alpha (128 opaque).
        /// </summary>
        public void DrawDepthOfField(GraphicsDevice g, Matrix Projection, float NearFocus, float FarFocus, int Level, float Alpha)
        {
            Copy(g, SceneTarget, HalfTarget);
            if (Level > 1)
            {
                Copy(g, HalfTarget, QuarterTarget);
                Copy(g, QuarterTarget, FarTarget);
            }

            g.SetRenderTarget(SceneTarget);
            DrawCover(g, HalfTarget, GetDepth(Projection, NearFocus), Alpha);
            if (Level > 1)
            {
                DrawCover(g, FarTarget, GetDepth(Projection, FarFocus), Alpha);
            }
        }

        /// <summary>
        /// A copy of what is drawn so far, for a surface it is seen through. The frame's target is the device's again.
        /// </summary>
        public Texture2D GetSceneCopy(GraphicsDevice g)
        {
            Copy(g, SceneTarget, CopyTarget);
            g.SetRenderTarget(SceneTarget);
            return CopyTarget;
        }

        /// <summary>
        /// The frame shown before, laid over this one at Alpha (128 opaque).
        /// </summary>
        public void DrawTrail(float Alpha)
        {
            float Share = Alpha / FullIntensity;
            GraphicsDevice g = CopyBatch.GraphicsDevice;
            CopyBatch.Begin(SpriteSortMode.Immediate, ColorBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
            g.BlendFactor = new Color(Share, Share, Share, Share);
            CopyBatch.Draw(PreviousTarget, new Rectangle(0, 0, SceneTarget.Width, SceneTarget.Height), Color.White);
            CopyBatch.End();
        }

        /// <summary>
        /// A fade's cover (CDispFade): part of the frame shown, so of the next one's trail too.
        /// </summary>
        public void DrawFade(Color CoverColor, float Alpha)
        {
            CopyBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
            CopyBatch.Draw(PixelTexture, new Rectangle(0, 0, SceneTarget.Width, SceneTarget.Height), CoverColor * MathHelper.Clamp(Alpha / FullIntensity, 0f, 1f));
            CopyBatch.End();
        }

        /// <summary>
        /// The finished frame goes where the device drew before Begin, and is kept for the next one's trail.
        /// </summary>
        public void End(GraphicsDevice g)
        {
            Copy(g, SceneTarget, PreviousTarget);
            g.SetRenderTargets(ArrayOldTarget);
            g.Viewport = OldViewport;
            CopyBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
            CopyBatch.Draw(SceneTarget, new Rectangle(0, 0, SceneTarget.Width, SceneTarget.Height), Color.White);
            CopyBatch.End();
        }

        public void Release()
        {
            if (SceneTarget == null)
            {
                return;
            }

            SceneTarget.Dispose();
            PreviousTarget.Dispose();
            HalfTarget.Dispose();
            QuarterTarget.Dispose();
            FarTarget.Dispose();
            CopyTarget.Dispose();
            SceneTarget = null;
            PreviousTarget = null;
        }

        private static RenderTarget2D CreateCopy(GraphicsDevice g, int Width, int Height)
        {
            return new RenderTarget2D(g, Width, Height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }

        private static float GetDepth(Matrix Projection, float Distance)
        {
            Vector4 Clip = Vector4.Transform(new Vector4(0f, 0f, -Distance, 1f), Projection);
            return Clip.Z / Clip.W;
        }

        private void Copy(GraphicsDevice g, RenderTarget2D Source, RenderTarget2D Destination)
        {
            g.SetRenderTarget(Destination);
            CopyBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
            CopyBatch.Draw(Source, new Rectangle(0, 0, Destination.Width, Destination.Height), Color.White);
            CopyBatch.End();
        }

        /// <summary>
        /// A copy of the frame over the whole screen at a depth: the pixels nearer than it keep theirs.
        /// </summary>
        private void DrawCover(GraphicsDevice g, Texture2D Picture, float Depth, float Alpha)
        {
            VertexPositionTexture TopLeft = new VertexPositionTexture(new Vector3(-1f, 1f, Depth), new Vector2(0f, 0f));
            VertexPositionTexture TopRight = new VertexPositionTexture(new Vector3(1f, 1f, Depth), new Vector2(1f, 0f));
            VertexPositionTexture BottomLeft = new VertexPositionTexture(new Vector3(-1f, -1f, Depth), new Vector2(0f, 1f));
            VertexPositionTexture BottomRight = new VertexPositionTexture(new Vector3(1f, -1f, Depth), new Vector2(1f, 1f));
            ArrayCoverVertex[0] = TopLeft;
            ArrayCoverVertex[1] = TopRight;
            ArrayCoverVertex[2] = BottomLeft;
            ArrayCoverVertex[3] = BottomLeft;
            ArrayCoverVertex[4] = TopRight;
            ArrayCoverVertex[5] = BottomRight;

            float Share = Alpha / FullIntensity;
            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            SamplerState OldSampler = g.SamplerStates[0];
            g.BlendState = ColorBlend;
            g.BlendFactor = new Color(Share, Share, Share, Share);
            g.DepthStencilState = DepthStencilState.DepthRead;
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearClamp;
            CoverEffect.Texture = Picture;
            CoverEffect.CurrentTechnique.Passes[0].Apply();
            g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayCoverVertex, 0, ArrayCoverVertex.Length / 3);
            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
            g.SamplerStates[0] = OldSampler;
        }
    }
}
