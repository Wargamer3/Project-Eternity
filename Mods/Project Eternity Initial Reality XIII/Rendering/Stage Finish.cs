using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The last touch of a place on the picture of a scene: the glow of the bright parts, the colours of the place and darker edges.
    /// Begin has the scene drawn into a picture, End lays it finished over the screen. The texts of the scene come after it.
    /// </summary>
    public sealed class StageFinish
    {
        private const int GlowCount = 6;
        // The first glow is a quarter of the picture, and each one is half of the one before.
        private const int FirstGlowDivider = 4;
        // The game blurs a picture of this height. A larger one is blurred further, so the glow keeps its size.
        private const float BlurredHeight = 720;
        // How many samples smooth the edges of the scene, on any screen. The shader of the hair counts on four.
        private const int EdgeSampleCount = 4;

        // How much light each blur keeps, from the smallest glow to the widest.
        private static readonly float[] ArrayGlowLight = new float[GlowCount] { 1, 1.1f, 1.2f, 1.4f, 1.6f, 2 };

        private static readonly VertexPositionTexture[] ArrayCorner = new VertexPositionTexture[]
        {
            new VertexPositionTexture(new Vector3(-1, 1, 0), new Vector2(0, 0)),
            new VertexPositionTexture(new Vector3(1, 1, 0), new Vector2(1, 0)),
            new VertexPositionTexture(new Vector3(-1, -1, 0), new Vector2(0, 1)),
            new VertexPositionTexture(new Vector3(1, -1, 0), new Vector2(1, 1)),
        };

        private readonly GraphicsDevice Device;
        private readonly StageEffect FinishEffect;
        private readonly StageGlowCurve GlowCurve;
        private readonly RenderTarget2D[] ArrayGlow;
        private readonly RenderTarget2D[] ArrayHalfBlurredGlow;
        private RenderTarget2D ScenePicture;
        private RenderTargetBinding[] ArrayPreviousTarget;
        private Viewport PreviousViewport;
        private Texture PlaceColors;

        // False when the place leaves the picture as it is.
        public bool HasColors => PlaceColors != null;
        public int SampleCount => EdgeSampleCount;
        // True between Begin and End.
        public bool HasBegun => ArrayPreviousTarget != null;
        // How far each point of the stage is, once the glow is measured.
        public Texture2D Distances => GlowCurve.Distances;

        public StageFinish(GraphicsDevice Device, ContentManager Content)
        {
            this.Device = Device;
            FinishEffect = new StageEffect(Device, Content, "StageFinish");
            GlowCurve = new StageGlowCurve(Device);
            ArrayGlow = new RenderTarget2D[GlowCount];
            ArrayHalfBlurredGlow = new RenderTarget2D[GlowCount];
        }

        public void SetPlace(Texture PlaceColors, Vector4 GlowSettings, Vector4 GlowCurves, Vector4 EdgeSettings)
        {
            this.PlaceColors = PlaceColors;
            FinishEffect.SetPicture("ColorsPicture", PlaceColors);
            FinishEffect.SetValue("GlowSettings", GlowSettings);
            GlowCurve.SetPlace(GlowCurves);
            FinishEffect.SetValue("EdgeSettings", EdgeSettings);
        }

        public void SetGlow(Vector4 GlowSettings)
        {
            FinishEffect.SetValue("GlowSettings", GlowSettings);
        }

        public void SetGlowCurves(Vector4 GlowCurves)
        {
            GlowCurve.SetPlace(GlowCurves);
        }

        public void ClearPlace()
        {
            PlaceColors = null;
        }

        public void Begin()
        {
            ArrayPreviousTarget = Device.GetRenderTargets();
            PreviousViewport = Device.Viewport;
            if (ScenePicture == null || ScenePicture.Width != PreviousViewport.Width || ScenePicture.Height != PreviousViewport.Height)
            {
                DisposePictures();
                CreatePictures(PreviousViewport.Width, PreviousViewport.Height);
            }

            Device.SetRenderTarget(ScenePicture);
        }

        private void CreatePictures(int Width, int Height)
        {
            // It keeps the colours brighter than white for the glow.
            ScenePicture = RenderTarget2D.CreateReadableDepth(Device, Width, Height, SurfaceFormat.HalfVector4, DepthFormat.Depth24Stencil8,
                EdgeSampleCount, RenderTargetUsage.PreserveContents);
            int Divider = FirstGlowDivider;
            for (int G = 0; G < GlowCount; G++)
            {
                int GlowWidth = Math.Max(1, Width / Divider);
                int GlowHeight = Math.Max(1, Height / Divider);
                ArrayGlow[G] = new RenderTarget2D(Device, GlowWidth, GlowHeight, false, SurfaceFormat.HalfVector4, DepthFormat.None);
                ArrayHalfBlurredGlow[G] = new RenderTarget2D(Device, GlowWidth, GlowHeight, false, SurfaceFormat.HalfVector4, DepthFormat.None);
                Divider *= 2;
            }

            GlowCurve.SetSize(ArrayGlow[0].Width, ArrayGlow[0].Height);
        }

        /// <summary>
        /// Keeps from the stage that was just drawn what the glow needs to know of its distances.
        /// </summary>
        public void MeasureGlow(Matrix Projection)
        {
            GlowCurve.Measure(Projection);
        }

        public void End()
        {
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            FinishEffect.SetPicture("CurvePicture", GlowCurve.Picture);
            DrawPicture("Bright", ScenePicture, ArrayGlow[0]);
            for (int G = 1; G < GlowCount; G++)
            {
                DrawPicture("Copy", ArrayGlow[G - 1], ArrayGlow[G]);
            }

            float BlurScale = Convert.ToSingle(ScenePicture.Height) / BlurredHeight;
            for (int G = 0; G < GlowCount; G++)
            {
                FinishEffect.SetValue("BlurStep", new Vector4(BlurScale / ArrayGlow[G].Width, 0, ArrayGlowLight[G], 0));
                DrawPicture("Blur", ArrayGlow[G], ArrayHalfBlurredGlow[G]);
                FinishEffect.SetValue("BlurStep", new Vector4(0, BlurScale / ArrayGlow[G].Height, ArrayGlowLight[G], 0));
                DrawPicture("Blur", ArrayHalfBlurredGlow[G], ArrayGlow[G]);
            }

            Device.SetRenderTargets(ArrayPreviousTarget);
            ArrayPreviousTarget = null;
            Device.Viewport = PreviousViewport;
            for (int G = 0; G < GlowCount; G++)
            {
                FinishEffect.SetPicture("Glow" + G + "Picture", ArrayGlow[G]);
            }

            DrawCorners("Finish", ScenePicture);
            for (int S = 0; S < GlowCount + 2; S++)
            {
                Device.Textures[S] = null;
            }

            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullCounterClockwise;
        }

        private void DrawPicture(string TechniqueName, RenderTarget2D Source, RenderTarget2D Target)
        {
            Device.SetRenderTarget(Target);
            DrawCorners(TechniqueName, Source);
        }

        private void DrawCorners(string TechniqueName, RenderTarget2D Source)
        {
            FinishEffect.SetPicture("SourcePicture", Source);
            FinishEffect.SetValue("SourcePixel", new Vector4(1f / Source.Width, 1f / Source.Height, 0, 0));
            FinishEffect.ApplyTechnique(TechniqueName);
            Device.DrawUserPrimitives(PrimitiveType.TriangleStrip, ArrayCorner, 0, 2);
        }

        private void DisposePictures()
        {
            if (ScenePicture != null)
            {
                ScenePicture.Dispose();
                for (int G = 0; G < GlowCount; G++)
                {
                    ArrayGlow[G].Dispose();
                    ArrayHalfBlurredGlow[G].Dispose();
                }
            }
        }

        public void Dispose()
        {
            DisposePictures();
            GlowCurve.Dispose();
            FinishEffect.Dispose();
        }
    }
}
