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
        // The picture that is mixed with the sharp one where the scene is out of focus is a quarter of it too.
        private const int FocusDivider = 4;
        // How many pictures the shader reads at once.
        private const int PictureSlotCount = GlowCount + 7;
        // The game blurs a picture of this height. A larger one is blurred further, so the glow keeps its size.
        private const float BlurredHeight = 720;
        // How many samples smooth the edges of the scene, on any screen. The shader of the hair counts on four.
        private const int EdgeSampleCount = 4;

        // How much light each blur keeps, from the smallest glow to the widest. The game has three kinds: soft and small, soft, strong and wide.
        private static readonly float[][] ArrayGlowLight = new float[][]
        {
            new float[GlowCount] { 1.4f, 1.3f, 1.2f, 1.2f, 0, 0 },
            new float[GlowCount] { 1.3f, 1.2f, 1.2f, 1.2f, 1.5f, 0.5f },
            new float[GlowCount] { 1, 1.1f, 1.2f, 1.4f, 1.6f, 2 },
        };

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
        // The finished picture when it is not drawn straight on the screen; made the first time.
        private RenderTarget2D FinishedPicture;
        private RenderTargetBinding[] ArrayPreviousTarget;
        private Viewport PreviousViewport;
        private Texture PlaceColors;
        // Whether the place has a cube of colours, and not a table for each channel.
        private bool HasColorCube;
        private int GlowKind;
        // What the place does to the whole picture, see PictureSettings in the shader.
        private Vector4 PictureSettings;
        // How much of its light the stage was drawn with.
        private float DrawnLight;
        // The stage is drawn in a picture that stops at white, as in the game, when it draws the whole scene. The engine needs one that keeps what is brighter.
        private SurfaceFormat SceneFormat;
        // Whether the glow of the frame is made already, see MakeGlow.
        private bool HasGlow;
        // How blurred each point is, and the blurred picture; made for the first scene that has a focus.
        private StageFocusAmount FocusAmount;
        private RenderTarget2D FocusPicture;
        private RenderTarget2D HalfBlurredFocusPicture;
        // Whether something of the frame is out of focus.
        private bool HasFocus;
        // How much air is in front of each point; made for the first place where the air changes the colours. It grows with the distance like a blur.
        private StageFocusAmount AirAmount;
        // Where the air starts, then where it is complete (0 without it).
        private float AirStart;
        private float AirEnd;
        // Whether the effects shine over the air, and the stage behind it; made for the first place like that.
        private bool IsAirUnderEffects;
        private RenderTarget2D AiredPicture;
        // The sun behind the clouds, null in a place that doesn't show it. Its rays are as small as the first glow; made for the first place that has them.
        private StageSunRays SunRays;
        private RenderTarget2D RayPicture;
        private RenderTarget2D OtherRayPicture;

        // False when the place leaves the picture as it is.
        public bool HasColors => PlaceColors != null;
        public int SampleCount => EdgeSampleCount;
        // The brightest colour the shaders of the stage draw. White is 1.
        public float BrightestColor => 1.375f;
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
            SceneFormat = SurfaceFormat.HalfVector4;
        }

        /// <param name="IsStageAlone">Whether the stage draws everything that is in the scene.</param>
        public void SetScene(bool IsStageAlone)
        {
            SceneFormat = SurfaceFormat.HalfVector4;
            if (IsStageAlone)
            {
                SceneFormat = SurfaceFormat.Color;
            }
        }

        /// <param name="ColorSteps">How many steps of each colour the cube of the place has, 0 for a table of 256 values for each channel.</param>
        /// <param name="ColorExposure">What the picture is multiplied by before its contrast and that cube.</param>
        /// <param name="GlowSettings">Brightness that glows fully, what is left out, strength, then the kind of glow.</param>
        public void SetPlace(Texture PlaceColors, float ColorSteps, float ColorExposure, Vector4 GlowSettings, Vector4 GlowCurves, Vector4 EdgeSettings)
        {
            this.PlaceColors = PlaceColors;
            HasColorCube = ColorSteps > 0;
            FinishEffect.SetPicture("ColorsPicture", PlaceColors);
            FinishEffect.SetValue("CubeSettings", new Vector4(ColorSteps, ColorExposure, 0, 0));
            SetGlow(GlowSettings);
            SetPicture(1, 0, 0);
            GlowCurve.SetPlace(GlowCurves);
            FinishEffect.SetValue("EdgeSettings", EdgeSettings);
        }

        /// <summary>
        /// Says what the air of the place does to the colours. Only a place with a cube of colours has one.
        /// </summary>
        /// <param name="AirSettings">How much of the colours stays, the blue and the red that are added to them, and how much of the light stays.</param>
        /// <param name="AirStart">The distance where the air starts.</param>
        /// <param name="AirEnd">The distance where the air is complete, 0 without it.</param>
        /// <param name="TintInLight">How much the blue and the red follow the light of the picture, from zero to one.</param>
        /// <param name="IsUnderEffects">Whether the effects shine over it, as the stars of a place without any light.</param>
        /// <param name="SunRays">The sun that is seen through it, null without it.</param>
        public void SetAir(Vector4 AirSettings, float AirStart, float AirEnd, float TintInLight, bool IsUnderEffects, StageSunRays SunRays)
        {
            this.AirStart = AirStart;
            this.AirEnd = AirEnd;
            IsAirUnderEffects = IsUnderEffects;
            this.SunRays = SunRays;
            FinishEffect.SetValue("AirSettings", AirSettings);
            FinishEffect.SetValue("AirTint", new Vector4(TintInLight, 0, 0, 0));
        }

        /// <param name="Exposure">How much brighter everything is before the glow.</param>
        /// <param name="Light">Light added to the finished picture, as a share of it.</param>
        /// <param name="Contrast">How far the colours are from the middle grey, from zero to one.</param>
        public void SetPicture(float Exposure, float Light, float Contrast)
        {
            float Spread = 1 / (1 - Contrast);
            PictureSettings = new Vector4(Exposure, (1 + Light) * Spread, -0.5f * Contrast * Spread, 0);
        }

        /// <param name="ColorLoss">How grey the picture gets, from zero to one.</param>
        public void SetColorLoss(float ColorLoss)
        {
            PictureSettings.W = ColorLoss;
        }

        /// <summary>
        /// Changes the colours of the picture once more, after what was set for it.
        /// </summary>
        /// <param name="ColorLoss">How grey the picture gets, from zero to one.</param>
        /// <param name="Light">Light added to the picture, as a share of it.</param>
        /// <param name="Contrast">How far the colours are from the middle grey, from zero to one.</param>
        public void AddFilter(float ColorLoss, float Light, float Contrast)
        {
            float Spread = 1 / (1 - Contrast);
            float Brightness = (1 + Light) * Spread;
            PictureSettings.Y *= Brightness;
            PictureSettings.Z = PictureSettings.Z * Brightness - 0.5f * Contrast * Spread;
            PictureSettings.W = 1 - (1 - PictureSettings.W) * (1 - ColorLoss);
        }

        /// <summary>
        /// Says that the stage draws with less light than it has, so that a picture that stops at white keeps its brightest colours. The end gives the light back.
        /// </summary>
        public void SetDrawnLight(float DrawnLight)
        {
            this.DrawnLight = DrawnLight;
        }

        public void SetGlow(Vector4 GlowSettings)
        {
            GlowKind = Math.Clamp(Convert.ToInt32(GlowSettings.W), 0, ArrayGlowLight.Length - 1);
            FinishEffect.SetValue("GlowSettings", GlowSettings);
        }

        public void SetGlowCurves(Vector4 GlowCurves)
        {
            GlowCurve.SetPlace(GlowCurves);
        }

        /// <summary>
        /// Says how much brighter than the threshold the nearest colours must be to glow. It goes away as the curves go from the one of what is near to the one of what is far.
        /// </summary>
        public void SetGlowRise(Vector4 GlowCurves, float Rise)
        {
            FinishEffect.SetValue("GlowRise", new Vector4(GlowCurves.X, 1 / Math.Max(0.001f, GlowCurves.X - GlowCurves.Y), Rise, 0));
        }

        public void ClearPlace()
        {
            PlaceColors = null;
        }

        public void Begin()
        {
            ArrayPreviousTarget = Device.GetRenderTargets();
            PreviousViewport = Device.Viewport;
            bool IsSameSize = ScenePicture != null && ScenePicture.Width == PreviousViewport.Width && ScenePicture.Height == PreviousViewport.Height;
            if (!IsSameSize || ScenePicture.Format != SceneFormat)
            {
                DisposePictures();
                CreatePictures(PreviousViewport.Width, PreviousViewport.Height);
            }

            Device.SetRenderTarget(ScenePicture);
            DrawnLight = 1;
            HasGlow = false;
            HasFocus = false;
        }

        /// <summary>
        /// Says what is sharp in the stage that was just drawn. The end blurs the rest, but the distances are read now: the texts of the scene clear them.
        /// </summary>
        public void MeasureFocus(StageFocus Focus, Matrix Projection)
        {
            HasFocus = Focus.Strength.X > 0 || Focus.Strength.Y > 0;
            if (HasFocus)
            {
                if (FocusAmount == null)
                {
                    CreateFocusPictures();
                }

                Viewport StageViewport = Device.Viewport;
                // A depth buffer can't be read while the device draws in it.
                Device.SetRenderTarget(null);
                FocusAmount.Measure(ScenePicture, Projection, Focus.Range, Focus.Strength);
                Device.SetRenderTarget(ScenePicture);
                Device.Viewport = StageViewport;
            }
        }

        /// <summary>
        /// Keeps from the stage that was just drawn how much air is in front of each point. It can be in the picture of the engine that blurs what is far.
        /// </summary>
        public void MeasureAir(Matrix Projection)
        {
            if (AirEnd <= 0)
            {
                return;
            }

            if (AirAmount == null)
            {
                AirAmount = new StageFocusAmount(Device, ScenePicture.Width, ScenePicture.Height);
            }

            RenderTargetBinding[] ArrayStageTarget = Device.GetRenderTargets();
            Viewport StageViewport = Device.Viewport;
            // A depth buffer can't be read while the device draws in it.
            Device.SetRenderTarget(null);
            AirAmount.Measure((RenderTarget2D)ArrayStageTarget[0].RenderTarget, Projection, new Vector4(0, AirStart, 1, AirEnd - AirStart), new Vector2(0, 1));
            Device.SetRenderTargets(ArrayStageTarget);
            Device.Viewport = StageViewport;
        }

        /// <summary>
        /// Puts the stage that was just drawn behind the air of the place, when its effects shine over it. The end does it for the other places, with the rest.
        /// </summary>
        public void PutAirUnderEffects()
        {
            if (AirEnd <= 0 || !IsAirUnderEffects)
            {
                return;
            }

            RenderTargetBinding[] ArrayStageTarget = Device.GetRenderTargets();
            Viewport StageViewport = Device.Viewport;
            RenderTarget2D StagePicture = (RenderTarget2D)ArrayStageTarget[0].RenderTarget;
            if (AiredPicture == null || AiredPicture.Format != StagePicture.Format)
            {
                if (AiredPicture != null)
                {
                    AiredPicture.Dispose();
                }

                AiredPicture = new RenderTarget2D(Device, StagePicture.Width, StagePicture.Height, false, StagePicture.Format, DepthFormat.None);
            }

            SetPictureStates();
            FinishEffect.SetValue("PictureSettings", new Vector4(PictureSettings.X / DrawnLight, PictureSettings.Y, PictureSettings.Z, PictureSettings.W));
            FinishEffect.SetPicture("AirPicture", AirAmount.Picture);
            DrawPicture("Air", StagePicture, AiredPicture);
            Device.SetRenderTargets(ArrayStageTarget);
            Device.Viewport = StageViewport;
            DrawCorners("Copy", AiredPicture);
        }

        /// <summary>
        /// Finds the sun of the place in the stage that is drawn.
        /// </summary>
        public void AimSun(Matrix View, Matrix Projection, int Frame)
        {
            if (SunRays != null)
            {
                SunRays.Read(View, Projection, Frame, Convert.ToSingle(ScenePicture.Width) / ScenePicture.Height);
            }
        }

        private void CreateFocusPictures()
        {
            FocusAmount = new StageFocusAmount(Device, ScenePicture.Width, ScenePicture.Height);
            int FocusWidth = Math.Max(1, ScenePicture.Width / FocusDivider);
            int FocusHeight = Math.Max(1, ScenePicture.Height / FocusDivider);
            FocusPicture = new RenderTarget2D(Device, FocusWidth, FocusHeight, false, SurfaceFormat.HalfVector4, DepthFormat.None);
            HalfBlurredFocusPicture = new RenderTarget2D(Device, FocusWidth, FocusHeight, false, SurfaceFormat.HalfVector4, DepthFormat.None);
        }

        private void CreatePictures(int Width, int Height)
        {
            ScenePicture = RenderTarget2D.CreateReadableDepth(Device, Width, Height, SceneFormat, DepthFormat.Depth24Stencil8, EdgeSampleCount, RenderTargetUsage.PreserveContents);
            int Divider = FirstGlowDivider;
            for (int G = 0; G < GlowCount; G++)
            {
                int GlowWidth = Math.Max(1, Width / Divider);
                int GlowHeight = Math.Max(1, Height / Divider);
                // Like in the game, no step of the glow goes over white.
                ArrayGlow[G] = new RenderTarget2D(Device, GlowWidth, GlowHeight, false, SurfaceFormat.Color, DepthFormat.None);
                ArrayHalfBlurredGlow[G] = new RenderTarget2D(Device, GlowWidth, GlowHeight, false, SurfaceFormat.Color, DepthFormat.None);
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

        /// <summary>
        /// Makes the glow from the stage as it was just drawn, before the engine blurs what is out of focus: as in the game, the glow comes from the sharp picture.
        /// Without it, the end makes the glow from the picture it gets.
        /// </summary>
        public void MakeGlow()
        {
            RenderTargetBinding[] ArrayStageTarget = Device.GetRenderTargets();
            Viewport StageViewport = Device.Viewport;
            BlurGlow((RenderTarget2D)ArrayStageTarget[0].RenderTarget);
            HasGlow = true;
            Device.SetRenderTargets(ArrayStageTarget);
            Device.Viewport = StageViewport;
        }

        public void End()
        {
            PrepareFinish();
            RestoreTarget();
            DrawFinished();
        }

        /// <summary>
        /// Ends without the screen: gives the finished picture, for what is done to it next.
        /// </summary>
        public Texture2D EndApart()
        {
            if (FinishedPicture == null)
            {
                FinishedPicture = new RenderTarget2D(Device, ScenePicture.Width, ScenePicture.Height, false, SurfaceFormat.Color, DepthFormat.None);
            }

            PrepareFinish();
            Device.SetRenderTarget(FinishedPicture);
            DrawFinished();
            RestoreTarget();
            return FinishedPicture;
        }

        private void RestoreTarget()
        {
            Device.SetRenderTargets(ArrayPreviousTarget);
            ArrayPreviousTarget = null;
            Device.Viewport = PreviousViewport;
        }

        private void PrepareFinish()
        {
            if (!HasGlow)
            {
                BlurGlow(ScenePicture);
            }

            SetPictureStates();
            if (HasFocus)
            {
                BlurFocus();
            }

            if (SunRays != null && SunRays.IsSeen)
            {
                StretchSun();
            }
        }

        // As in the game: the light of the sun over the sky, stretched a few times from the sun over what is in front of it.
        private void StretchSun()
        {
            if (RayPicture == null)
            {
                RayPicture = new RenderTarget2D(Device, ArrayGlow[0].Width, ArrayGlow[0].Height, false, SurfaceFormat.Color, DepthFormat.None);
                OtherRayPicture = new RenderTarget2D(Device, ArrayGlow[0].Width, ArrayGlow[0].Height, false, SurfaceFormat.Color, DepthFormat.None);
            }

            FinishEffect.SetValue("SunCenter", SunRays.Center);
            FinishEffect.SetValue("SunDiscColor", SunRays.DiscColor);
            FinishEffect.SetValue("SunSkyColor", SunRays.SkyColor);
            FinishEffect.SetValue("SunStrength", SunRays.Strength);
            DrawPicture("SunDisc", GlowCurve.Distances, RayPicture);
            for (int S = 0; S < SunRays.StretchCount; S++)
            {
                DrawRays("SunStretch");
            }

            if (SunRays.IsSoftened)
            {
                DrawRays("SunSoften");
            }
        }

        private void DrawRays(string TechniqueName)
        {
            DrawPicture(TechniqueName, RayPicture, OtherRayPicture);
            RenderTarget2D DrawnPicture = OtherRayPicture;
            OtherRayPicture = RayPicture;
            RayPicture = DrawnPicture;
        }

        // As in the game: a quarter of the picture, blurred, where what is in front of the focus spreads over what is behind it.
        private void BlurFocus()
        {
            FinishEffect.SetPicture("AmountPicture", FocusAmount.Picture);
            DrawPicture("FocusShrink", ScenePicture, HalfBlurredFocusPicture);
            float BlurScale = Convert.ToSingle(ScenePicture.Height) / BlurredHeight;
            FinishEffect.SetValue("BlurStep", new Vector4(BlurScale / FocusPicture.Width, BlurScale / FocusPicture.Height, 0, 0));
            DrawPicture("FocusBlur", HalfBlurredFocusPicture, FocusPicture);
            FinishEffect.SetValue("BlurStep", new Vector4(BlurScale / ScenePicture.Width, BlurScale / ScenePicture.Height, 0, 0));
            FinishEffect.SetPicture("BlurredPicture", FocusPicture);
        }

        private void SetPictureStates()
        {
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
        }

        private void BlurGlow(RenderTarget2D StagePicture)
        {
            SetPictureStates();
            FinishEffect.SetValue("PictureSettings", new Vector4(PictureSettings.X / DrawnLight, PictureSettings.Y, PictureSettings.Z, PictureSettings.W));
            FinishEffect.SetPicture("CurvePicture", GlowCurve.Picture);
            DrawPicture("Bright", StagePicture, ArrayGlow[0]);
            for (int G = 1; G < GlowCount; G++)
            {
                DrawPicture("Copy", ArrayGlow[G - 1], ArrayGlow[G]);
            }

            float BlurScale = Convert.ToSingle(ScenePicture.Height) / BlurredHeight;
            for (int G = 0; G < GlowCount; G++)
            {
                float Light = ArrayGlowLight[GlowKind][G];
                if (Light == 0)
                {
                    Device.SetRenderTarget(ArrayGlow[G]);
                    Device.Clear(Color.Transparent);
                    continue;
                }

                FinishEffect.SetValue("BlurStep", new Vector4(BlurScale / ArrayGlow[G].Width, 0, Light, 0));
                DrawPicture("Blur", ArrayGlow[G], ArrayHalfBlurredGlow[G]);
                FinishEffect.SetValue("BlurStep", new Vector4(0, BlurScale / ArrayGlow[G].Height, Light, 0));
                DrawPicture("Blur", ArrayHalfBlurredGlow[G], ArrayGlow[G]);
            }
        }

        private void DrawFinished()
        {
            for (int G = 0; G < GlowCount; G++)
            {
                FinishEffect.SetPicture("Glow" + G + "Picture", ArrayGlow[G]);
            }

            Texture2D AirPicture = null;
            if (AirEnd > 0 && AirAmount != null && !IsAirUnderEffects)
            {
                AirPicture = AirAmount.Picture;
            }

            FinishEffect.SetPicture("AirPicture", AirPicture);
            Texture2D SeenRays = null;
            Vector4 RayStrength = Vector4.Zero;
            if (SunRays != null && SunRays.IsSeen)
            {
                SeenRays = RayPicture;
                RayStrength = SunRays.Strength;
            }

            FinishEffect.SetPicture("RaysPicture", SeenRays);
            FinishEffect.SetValue("SunStrength", RayStrength);
            string TechniqueName = "Finish";
            if (HasFocus)
            {
                TechniqueName = "FinishFocus";
            }

            if (HasColorCube)
            {
                TechniqueName += "Cube";
            }

            DrawCorners(TechniqueName, ScenePicture);
            for (int S = 0; S < PictureSlotCount; S++)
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

            if (FinishedPicture != null)
            {
                FinishedPicture.Dispose();
                FinishedPicture = null;
            }

            if (FocusAmount != null)
            {
                FocusAmount.Dispose();
                FocusAmount = null;
                FocusPicture.Dispose();
                HalfBlurredFocusPicture.Dispose();
            }

            if (AirAmount != null)
            {
                AirAmount.Dispose();
                AirAmount = null;
            }

            if (AiredPicture != null)
            {
                AiredPicture.Dispose();
                AiredPicture = null;
            }

            if (RayPicture != null)
            {
                RayPicture.Dispose();
                OtherRayPicture.Dispose();
                RayPicture = null;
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
