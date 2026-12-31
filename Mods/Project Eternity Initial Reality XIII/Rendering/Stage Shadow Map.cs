using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The shadow of the characters, seen from the light of the scene's shadow cues.
    /// </summary>
    public sealed class StageShadowMap
    {
        private const int MapSize = 2048;
        // Models further than this from the camera are out of the picture.
        private const float FarthestModel = 40;
        // How far below the characters their shadow falls.
        private const float ShadowLength = 12;
        // Clothes and hair go past the bones.
        private const float BoneMargin = 0.35f;
        private const float LargestOffset = 0.012f;
        // The smallest ones that keep a surface out of its own shadow, in dots of the map.
        private const float DepthOffsetDots = 4;
        private const float NormalOffsetDots = 2;
        // The size of a map that follows the view changes by this part of itself.
        private const int SizeStepCount = 8;
        private const float SmallestSize = 0.1f;
        // The scenery keeps a part of its light in the shadow of the characters.
        private const float SceneryDarkness = 0.6f;

        private readonly GraphicsDevice Device;
        private readonly StageEffect ShadowEffect;
        private readonly RenderTarget2D ShadowTarget;
        private readonly List<StageModel> ListShadowedModel;
        private readonly EffectParameter AlphaPictureSetting;

        private Matrix ShadowViewProjection;
        private Vector3 LightDirection;
        private float DepthRange;
        private float DepthOffset;
        private float NormalOffset;
        private float Darkness;

        public bool HasShadows => ListShadowedModel.Count > 0;

        public StageShadowMap(GraphicsDevice Device, ContentManager Content)
        {
            this.Device = Device;
            ShadowEffect = new StageEffect(Device, Content, "StageShadow");
            ShadowTarget = new RenderTarget2D(Device, MapSize, MapSize, false, SurfaceFormat.Single, DepthFormat.Depth24);
            ListShadowedModel = new List<StageModel>();
            AlphaPictureSetting = ShadowEffect.Shader.Parameters["AlphaPicture"];
            ShadowViewProjection = Matrix.Identity;
            LightDirection = Vector3.Up;
            DepthRange = 1;
        }

        /// <summary>
        /// Chooses the models that cast a shadow at the frame and draws them from the light. The render target is another one after this.
        /// </summary>
        /// <param name="Reach">How far from the camera the shadows are seen, 0 when the scene doesn't say it.</param>
        public void Draw(CinematicScene Route, int Frame, Matrix View, Matrix Projection, float Reach, List<StageModel> ListModel)
        {
            Vector3 CameraPosition = Matrix.Invert(View).Translation;
            ListShadowedModel.Clear();
            Vector3 Lowest = new Vector3(float.MaxValue);
            Vector3 Highest = new Vector3(float.MinValue);
            foreach (StageModel CastingModel in ListModel)
            {
                SceneShadow ShadowCue = GetShadowCue(Route, Frame, CastingModel);
                if (ShadowCue != null && CastingModel.IsDrawn && CastingModel.ListPart.Count > 0)
                {
                    BoundingBox Bounds = CastingModel.GetPosedBounds();
                    if (CastingModel.Place != null)
                    {
                        Bounds = CastingModel.GetSceneryBounds();
                    }

                    if (Vector3.Distance((Bounds.Min + Bounds.Max) / 2, CameraPosition) < FarthestModel)
                    {
                        ListShadowedModel.Add(CastingModel);
                        Lowest = Vector3.Min(Lowest, Bounds.Min);
                        Highest = Vector3.Max(Highest, Bounds.Max);
                        LightDirection = Vector3.Normalize(CinematicScene.ReadVector(ShadowCue.Direction, Vector3.Up));
                        Darkness = ShadowCue.Darkness;
                    }
                }
            }

            if (!HasShadows)
            {
                return;
            }

            if (Reach > 0)
            {
                PlaceLightInView(new BoundingBox(Lowest - new Vector3(BoneMargin), Highest + new Vector3(BoneMargin)), View, Projection, Reach);
            }
            else
            {
                PlaceLight((Lowest + Highest) / 2, Vector3.Distance(Lowest, Highest) / 2 + BoneMargin);
            }

            Device.SetRenderTarget(ShadowTarget);
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.White, 1, 0);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            ShadowEffect.SetValue("ShadowViewProjection", ShadowViewProjection);
            ShadowEffect.SetValue("AlphaRange", new Vector4(0.5f, 2, 0, 0));
            foreach (StageModel CastingModel in ListShadowedModel)
            {
                CastingModel.ApplyPose(ShadowEffect);
                foreach (StageModelPart CastingPart in CastingModel.ListPart)
                {
                    if (!CastingPart.IsOnlyInEffects)
                    {
                        AlphaPictureSetting.SetValue(CastingPart.DrawMaterial.AlphaPicture);
                        ShadowEffect.SetValue("AlphaChannel", CastingPart.DrawMaterial.AlphaChannel);
                        ShadowEffect.SetValue("AlphaPlace", CastingPart.DrawMaterial.AlphaPlace);
                        ShadowEffect.ApplyTechnique("Shadow");
                        CastingPart.Draw();
                    }
                }
            }
        }

        // The size grows by steps and the center follows the texels, so the edge of a shadow does not crawl while a character moves.
        private void PlaceLight(Vector3 Center, float Radius)
        {
            Radius = MathF.Ceiling(Radius * 4) / 4;
            Matrix LightTurn = GetLightTurn();
            DepthOffset = LargestOffset;
            NormalOffset = LargestOffset;
            SetLight(LightTurn, Vector3.Transform(Center, LightTurn), Radius * 2, -Radius, Radius + ShadowLength);
        }

        // The map only covers what the camera sees of the models until some distance: in a close shot, each lock of hair casts its own shadow on a face.
        private void PlaceLightInView(BoundingBox CastingBounds, Matrix View, Matrix Projection, float Reach)
        {
            Matrix LightTurn = GetLightTurn();
            BoundingBox LitBounds = GetTurnedBounds(CastingBounds.GetCorners(), LightTurn);
            Vector3[] ArrayViewCorner = new BoundingFrustum(View * Projection).GetCorners();
            // The four corners near the camera come first, then the four far ones in the same order.
            float NearDepth = -Vector3.Transform(ArrayViewCorner[0], View).Z;
            float FarDepth = -Vector3.Transform(ArrayViewCorner[4], View).Z;
            for (int C = 0; C < 4; C++)
            {
                ArrayViewCorner[C + 4] = Vector3.Lerp(ArrayViewCorner[C], ArrayViewCorner[C + 4], Math.Clamp((Reach - NearDepth) / (FarDepth - NearDepth), 0, 1));
            }

            BoundingBox SeenBounds = GetTurnedBounds(ArrayViewCorner, LightTurn);
            Vector3 Lowest = Vector3.Max(LitBounds.Min, SeenBounds.Min);
            Vector3 Highest = Vector3.Min(LitBounds.Max, SeenBounds.Max);
            float Size = Math.Max(SmallestSize, Math.Max(Highest.X - Lowest.X, Highest.Y - Lowest.Y));
            float SizeStep = MathF.Pow(2, MathF.Floor(MathF.Log2(Size))) / SizeStepCount;
            Size = (MathF.Ceiling(Size / SizeStep) + 1) * SizeStep;
            DepthOffset = Math.Min(LargestOffset, Size / MapSize * DepthOffsetDots);
            NormalOffset = Math.Min(LargestOffset, Size / MapSize * NormalOffsetDots);
            Vector3 LightCenter = new Vector3((Lowest.X + Highest.X) / 2, (Lowest.Y + Highest.Y) / 2, 0);
            SetLight(LightTurn, LightCenter, Size, -LitBounds.Max.Z, ShadowLength - LitBounds.Min.Z);
        }

        private Matrix GetLightTurn()
        {
            Vector3 LightUp = Vector3.Up;
            if (Math.Abs(Vector3.Dot(LightDirection, LightUp)) > 0.99f)
            {
                LightUp = Vector3.Backward;
            }

            return Matrix.CreateLookAt(Vector3.Zero, -LightDirection, LightUp);
        }

        private static BoundingBox GetTurnedBounds(Vector3[] ArrayCorner, Matrix LightTurn)
        {
            Vector3[] ArrayTurnedCorner = new Vector3[ArrayCorner.Length];
            Vector3.Transform(ArrayCorner, ref LightTurn, ArrayTurnedCorner);
            return BoundingBox.CreateFromPoints(ArrayTurnedCorner);
        }

        private void SetLight(Matrix LightTurn, Vector3 LightCenter, float Size, float NearDepth, float FarDepth)
        {
            float TexelSize = Size / MapSize;
            LightCenter.X = MathF.Round(LightCenter.X / TexelSize) * TexelSize;
            LightCenter.Y = MathF.Round(LightCenter.Y / TexelSize) * TexelSize;
            DepthRange = FarDepth - NearDepth;
            ShadowViewProjection = LightTurn * Matrix.CreateTranslation(-LightCenter) * Matrix.CreateOrthographic(Size, Size, NearDepth, FarDepth);
        }

        public void ApplyTo(StageEffect DrawEffect)
        {
            float IsShadowed = 0;
            if (HasShadows)
            {
                IsShadowed = 1;
            }

            DrawEffect.SetValue("ShadowViewProjection", ShadowViewProjection);
            DrawEffect.SetValue("ShadowSettings", new Vector4(1f / MapSize, NormalOffset, DepthOffset / DepthRange, IsShadowed));
            DrawEffect.SetValue("ShadowLight", new Vector4(LightDirection, 0));
            DrawEffect.SetValue("ShadowDarkness", new Vector4(Darkness, Darkness * SceneryDarkness, 0, 0));
            DrawEffect.SetPicture("ShadowPicture", ShadowTarget);
        }

        // What is held casts the shadow of the one who holds it, unless it has its own.
        private static SceneShadow GetShadowCue(CinematicScene Route, int Frame, StageModel CastingModel)
        {
            SceneShadow ShadowCue = GetShadowCue(Route, Frame, CastingModel.LentCharacter.Name);
            if (ShadowCue == null && CastingModel.Holder != null)
            {
                return GetShadowCue(Route, Frame, CastingModel.Holder);
            }

            return ShadowCue;
        }

        private static SceneShadow GetShadowCue(CinematicScene Route, int Frame, string ModelName)
        {
            SceneShadow ActiveShadow = null;
            foreach (SceneShadow ShadowCue in Route.ListShadow)
            {
                if (ShadowCue.ModelName == ModelName && ShadowCue.IsPlaying(Frame) && ShadowCue.TakesOver(ActiveShadow))
                {
                    ActiveShadow = ShadowCue;
                }
            }

            if (ActiveShadow != null && !ActiveShadow.Enabled)
            {
                return null;
            }

            return ActiveShadow;
        }

        public void Dispose()
        {
            ShadowEffect.Dispose();
            ShadowTarget.Dispose();
        }
    }
}
