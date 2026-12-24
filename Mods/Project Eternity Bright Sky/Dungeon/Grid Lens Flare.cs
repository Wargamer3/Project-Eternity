using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The sun's glare over the scene (CScene::DrawLensFlare, LensFlare): what the picture shows of the sky, made three times smaller, brightened and
    /// spread in four passes, darkened away from the sun along a star of 24 rays, is added twice over the screen in the hour's colour, the more the
    /// nearer the sun is to the middle. Whatever stands in front of the sky cuts the light.
    /// </summary>
    public class GridLensFlare
    {
        private const int FrameWidth = 512;
        private const int FrameHeight = 416;
        private const int SmallWidth = FrameWidth / 3;
        private const int SmallHeight = FrameHeight / 3;

        /// <summary>
        /// mgTransZPrim(10000): nothing nearer than this lets the light through.
        /// </summary>
        private const float SkyDepth = 10000f;
        private const float FarthestDepth = 0.99999f;
        private const int SkyLevel = 0x20;

        /// <summary>
        /// The passes that spread the sky, each this much further (in 16ths of a pixel) and a quarter weaker.
        /// </summary>
        private const int PassCount = 4;
        private const float PassSpread = 10f / 16f;

        private const int RayCount = 24;
        private const float LongRay = (SmallWidth + SmallHeight) * 6f / 16f;
        private const float ShortRay = LongRay - SmallWidth / 16f;
        private const float OuterRay = 2000f;
        private const float Strength = 0.7f * 78f / 128f;

        private const int QuadVertexCount = 6;
        private const int RayVertexCount = 9;

        private readonly RenderTarget2D FrameTarget;
        private readonly RenderTarget2D[] ArraySmallTarget;
        private readonly BasicEffect Effect;
        private readonly BlendState AlphaBlendState;
        private readonly BlendState SkyBlend;
        private readonly BlendState SpreadBlend;
        private readonly BlendState RayBlend;
        private readonly BlendState LightBlend;
        private readonly VertexPositionColorTexture[] ArrayQuadVertex;
        private readonly VertexPositionColorTexture[] ArrayRayVertex;
        private Vector2 FrameSize;

        public GridLensFlare(GraphicsDevice g)
        {
            FrameTarget = CreateTarget(g, FrameWidth, FrameHeight);
            ArraySmallTarget = new RenderTarget2D[2];
            for (int T = 0; T < ArraySmallTarget.Length; ++T)
            {
                ArraySmallTarget[T] = CreateTarget(g, SmallWidth, SmallHeight);
            }

            Effect = new BasicEffect(g);
            Effect.VertexColorEnabled = true;
            Effect.LightingEnabled = false;
            Effect.FogEnabled = false;
            Effect.World = Matrix.Identity;
            Effect.View = Matrix.Identity;

            AlphaBlendState = CreateBlend(Blend.One, Blend.Zero, BlendFunction.Add);
            AlphaBlendState.ColorWriteChannels = ColorWriteChannels.Alpha;
            SkyBlend = CreateBlend(Blend.Zero, Blend.SourceAlpha, BlendFunction.Add);
            SpreadBlend = CreateBlend(Blend.One, Blend.One, BlendFunction.Add);
            RayBlend = CreateBlend(Blend.One, Blend.One, BlendFunction.ReverseSubtract);
            LightBlend = CreateBlend(Blend.One, Blend.One, BlendFunction.Add);
            LightBlend.ColorWriteChannels = ColorWriteChannels.Red | ColorWriteChannels.Green | ColorWriteChannels.Blue;
            ArrayQuadVertex = new VertexPositionColorTexture[QuadVertexCount];
            ArrayRayVertex = new VertexPositionColorTexture[RayCount * RayVertexCount];
        }

        private static RenderTarget2D CreateTarget(GraphicsDevice g, int Width, int Height)
        {
            return new RenderTarget2D(g, Width, Height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }

        private static BlendState CreateBlend(Blend SourceBlend, Blend DestinationBlend, BlendFunction ColorFunction)
        {
            BlendState NewState = new BlendState();
            NewState.ColorSourceBlend = SourceBlend;
            NewState.ColorDestinationBlend = DestinationBlend;
            NewState.ColorBlendFunction = ColorFunction;
            NewState.AlphaSourceBlend = Blend.One;
            NewState.AlphaDestinationBlend = Blend.Zero;
            NewState.AlphaBlendFunction = BlendFunction.Add;
            return NewState;
        }

        /// <summary>
        /// The light over Picture, the target the scene has just been drawn in, for the sun at SunPlace. LightColor is the hour's, 1 leaving the light as it is.
        /// </summary>
        public void Draw(GraphicsDevice g, RenderTarget2D Picture, Matrix View, Matrix Projection, Vector3 SunPlace, Vector3 LightColor)
        {
            Vector4 Clip = Vector4.Transform(new Vector4(SunPlace, 1f), View * Projection);
            if (Clip.W <= 0f)
            {
                return;
            }

            Vector2 FramePlace = new Vector2((Clip.X / Clip.W + 1f) * FrameWidth / 2f, (1f - Clip.Y / Clip.W) * FrameHeight / 2f);
            float Distance = Vector2.Distance(FramePlace, new Vector2(FrameWidth / 2f, FrameHeight / 2f));
            if (Distance > FrameWidth)
            {
                return;
            }

            BlendState OldBlend = g.BlendState;
            RasterizerState OldRasterizer = g.RasterizerState;
            SamplerState OldSampler = g.SamplerStates[0];
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearClamp;

            MarkSky(g, Projection);
            TakeSky(g, Picture);
            SpreadSky(g);
            DrawRays(g, FramePlace / 3f);

            g.SetRenderTarget(Picture);
            g.DepthStencilState = DepthStencilState.None;
            g.BlendState = AlphaBlendState;
            Effect.TextureEnabled = false;
            SetFrame(Picture.Width, Picture.Height);
            DrawQuad(g, Vector2.Zero, 0f, Color.White);

            float Nearness = 1f - Distance / FrameWidth;
            float Level = Strength * Nearness * Nearness;
            g.BlendState = LightBlend;
            Effect.TextureEnabled = true;
            Effect.Texture = ArraySmallTarget[0];
            Effect.DiffuseColor = LightColor;
            Effect.Alpha = Level;
            DrawQuad(g, Vector2.Zero, 0f, Color.White);
            DrawQuad(g, Vector2.Zero, 0f, Color.White);
            Effect.DiffuseColor = Vector3.One;
            Effect.Alpha = 1f;

            g.BlendState = OldBlend;
            g.DepthStencilState = DepthStencilState.Default;
            g.RasterizerState = OldRasterizer;
            g.SamplerStates[0] = OldSampler;
        }

        /// <summary>
        /// The picture's alpha becomes 1 where the sky shows and 0 behind everything else.
        /// </summary>
        private void MarkSky(GraphicsDevice g, Matrix Projection)
        {
            float Depth = Math.Min(FarthestDepth, (Projection.M43 - SkyDepth * Projection.M33) / SkyDepth);
            g.BlendState = AlphaBlendState;
            g.DepthStencilState = DepthStencilState.None;
            Effect.TextureEnabled = false;
            Effect.Projection = Matrix.Identity;
            SetQuad(new Vector2(-1f, 1f), new Vector2(1f, -1f), Depth, Color.Transparent);
            DrawTriangles(g, ArrayQuadVertex);
            g.DepthStencilState = DepthStencilState.DepthRead;
            SetQuad(new Vector2(-1f, 1f), new Vector2(1f, -1f), Depth, Color.White);
            DrawTriangles(g, ArrayQuadVertex);
        }

        /// <summary>
        /// The sky's share of the picture, made small in two steps.
        /// </summary>
        private void TakeSky(GraphicsDevice g, RenderTarget2D Picture)
        {
            g.SetRenderTarget(FrameTarget);
            g.Clear(new Color(SkyLevel, SkyLevel, SkyLevel));
            g.DepthStencilState = DepthStencilState.None;
            g.BlendState = SkyBlend;
            Effect.TextureEnabled = true;
            Effect.Texture = Picture;
            SetFrame(FrameWidth, FrameHeight);
            DrawQuad(g, Vector2.Zero, 0f, Color.White);

            g.BlendState = BlendState.Opaque;
            Effect.Texture = FrameTarget;
            for (int T = ArraySmallTarget.Length - 1; T >= 0; --T)
            {
                g.SetRenderTarget(ArraySmallTarget[T]);
                SetFrame(SmallWidth, SmallHeight);
                DrawQuad(g, Vector2.Zero, 0f, Color.White);
            }
        }

        private void SpreadSky(GraphicsDevice g)
        {
            g.BlendState = SpreadBlend;
            int Source = 0;
            for (int P = 0; P < PassCount; ++P)
            {
                float Brightness = (PassCount - P) / (float)PassCount;
                Color PassColor = new Color(Brightness, Brightness, Brightness);
                float Spread = PassSpread * (P + 1);
                g.SetRenderTarget(ArraySmallTarget[1 - Source]);
                Effect.Texture = ArraySmallTarget[Source];
                DrawQuad(g, new Vector2(Spread, Spread), 0f, PassColor);
                DrawQuad(g, new Vector2(-Spread, -Spread), 0f, PassColor);
                DrawQuad(g, new Vector2(Spread, -Spread), 0f, PassColor);
                DrawQuad(g, new Vector2(-Spread, Spread), 0f, PassColor);
                Source = 1 - Source;
            }
        }

        /// <summary>
        /// What is taken off the light: nothing at the sun, all of it from the end of the rays on, long and short in turn.
        /// </summary>
        private void DrawRays(GraphicsDevice g, Vector2 Center)
        {
            for (int R = 0; R < RayCount; ++R)
            {
                float Length = LongRay;
                float NextLength = ShortRay;
                if (R % 2 != 0)
                {
                    Length = ShortRay;
                    NextLength = LongRay;
                }

                Vector2 Side = GetRaySide(R);
                Vector2 NextSide = GetRaySide(R + 1);
                int Start = R * RayVertexCount;
                SetRayVertex(Start, Center, Color.Black);
                SetRayVertex(Start + 1, Center + Side * Length, Color.White);
                SetRayVertex(Start + 2, Center + NextSide * NextLength, Color.White);
                SetRayVertex(Start + 3, Center + Side * Length, Color.White);
                SetRayVertex(Start + 4, Center + Side * OuterRay, Color.White);
                SetRayVertex(Start + 5, Center + NextSide * OuterRay, Color.White);
                SetRayVertex(Start + 6, Center + Side * Length, Color.White);
                SetRayVertex(Start + 7, Center + NextSide * OuterRay, Color.White);
                SetRayVertex(Start + 8, Center + NextSide * NextLength, Color.White);
            }

            g.SetRenderTarget(ArraySmallTarget[0]);
            g.BlendState = RayBlend;
            Effect.TextureEnabled = false;
            DrawTriangles(g, ArrayRayVertex);
        }

        private static Vector2 GetRaySide(int Ray)
        {
            float Angle = Ray * MathHelper.TwoPi / RayCount;
            return new Vector2((float)Math.Sin(Angle), (float)Math.Cos(Angle));
        }

        private void SetRayVertex(int Vertex, Vector2 Place, Color VertexColor)
        {
            ArrayRayVertex[Vertex] = new VertexPositionColorTexture(new Vector3(Place, 0f), VertexColor, Vector2.Zero);
        }

        private void SetFrame(int Width, int Height)
        {
            FrameSize = new Vector2(Width, Height);
            Effect.Projection = Matrix.CreateOrthographicOffCenter(0f, Width, Height, 0f, 0f, 1f);
        }

        private void SetQuad(Vector2 Start, Vector2 End, float Depth, Color QuadColor)
        {
            ArrayQuadVertex[0] = new VertexPositionColorTexture(new Vector3(Start.X, Start.Y, Depth), QuadColor, new Vector2(0f, 0f));
            ArrayQuadVertex[1] = new VertexPositionColorTexture(new Vector3(End.X, Start.Y, Depth), QuadColor, new Vector2(1f, 0f));
            ArrayQuadVertex[2] = new VertexPositionColorTexture(new Vector3(Start.X, End.Y, Depth), QuadColor, new Vector2(0f, 1f));
            ArrayQuadVertex[3] = ArrayQuadVertex[2];
            ArrayQuadVertex[4] = ArrayQuadVertex[1];
            ArrayQuadVertex[5] = new VertexPositionColorTexture(new Vector3(End.X, End.Y, Depth), QuadColor, new Vector2(1f, 1f));
        }

        /// <summary>
        /// The effect's picture over the whole target, moved by Offset pixels.
        /// </summary>
        private void DrawQuad(GraphicsDevice g, Vector2 Offset, float Depth, Color QuadColor)
        {
            SetQuad(Offset, Offset + FrameSize, Depth, QuadColor);
            DrawTriangles(g, ArrayQuadVertex);
        }

        private void DrawTriangles(GraphicsDevice g, VertexPositionColorTexture[] ArrayVertex)
        {
            Effect.CurrentTechnique.Passes[0].Apply();
            g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, ArrayVertex.Length / 3);
        }

        public void Dispose()
        {
            FrameTarget.Dispose();
            foreach (RenderTarget2D ActiveTarget in ArraySmallTarget)
            {
                ActiveTarget.Dispose();
            }

            Effect.Dispose();
            AlphaBlendState.Dispose();
            SkyBlend.Dispose();
            SpreadBlend.Dispose();
            RayBlend.Dispose();
            LightBlend.Dispose();
        }
    }
}
