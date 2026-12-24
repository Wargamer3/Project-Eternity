using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// Draws the characters and the scenery of a scene with the game's own materials and lights, in place of the ones the engine gives to every model.
    /// The scene file stays an ordinary one: its models that carry these materials are lent to the scene when it is loaded, and the others stay with the engine.
    /// </summary>
    public sealed class StageWorld : ICinematicWorld
    {
        private const int PictureSlotCount = 16;
        // Hair is there from this alpha: half of the first of the four samples of a pixel, or half of a pixel that has only one.
        private const float LowestHairAlpha = 0.125f;
        private const float LowestPlainHairAlpha = 0.5f;
        private const float HighestAlpha = 2;

        private static readonly BlendState AlphaOverPicture = new BlendState()
        {
            ColorSourceBlend = Blend.SourceAlpha,
            ColorDestinationBlend = Blend.InverseSourceAlpha,
            AlphaSourceBlend = Blend.One,
            AlphaDestinationBlend = Blend.InverseSourceAlpha,
        };

        private static readonly BlendState DistanceOnly = new BlendState()
        {
            ColorWriteChannels = ColorWriteChannels.None,
        };

        private readonly GraphicsDevice Device;
        private readonly ContentManager Content;
        private readonly StageEffect[] ArrayEffect;
        private readonly StageShadowMap ShadowMap;
        private readonly StageFinish Finish;
        private readonly StagePictures Pictures;
        private readonly List<StageModel> ListModel;
        private readonly List<StageModel> ListVisibleModel;
        private readonly List<StageModelPart> ListVisiblePart;
        private CinematicPlayback Playback;
        private readonly StageFog Fog;
        // Null when nothing of the scene says anything of its place.
        private StagePlace Place;
        private bool HasSmoothEdges;
        private int ScreenSampleCount;

        public Matrix View => Matrix.Identity;
        public Matrix Projection => Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Device.Viewport.AspectRatio, NearPlane, FarPlane);
        public float NearPlane => 0.05f;
        public float FarPlane => 2000;

        public StageWorld(GraphicsDevice Device, ContentManager Content)
        {
            this.Device = Device;
            this.Content = Content;
            ArrayEffect = new StageEffect[]
            {
                new StageEffect(Device, Content, "StageCharacter"),
                new StageEffect(Device, Content, "StageScenery"),
                new StageEffect(Device, Content, "StageLayers"),
            };
            ShadowMap = new StageShadowMap(Device, Content);
            Finish = new StageFinish(Device, Content);
            Pictures = new StagePictures(Device);
            Fog = new StageFog();
            ListModel = new List<StageModel>();
            ListVisibleModel = new List<StageModel>();
            ListVisiblePart = new List<StageModelPart>();
        }

        /// <summary>
        /// Takes the models the stage draws out of a scene that was just read, and leaves their places to the characters it lends.
        /// The models it drew for an earlier version of the scene are used again, so only the new ones are loaded.
        /// </summary>
        private void TakeModels(CinematicScene Scene)
        {
            List<StageModel> ListFormerModel = new List<StageModel>(ListModel);
            ListModel.Clear();
            Pictures.ClearSurroundings();
            Finish.ClearPlace();
            Place = null;
            foreach (SceneModel Placement in new List<SceneModel>(Scene.ListModel))
            {
                string ModelPath = Path.Combine(Content.RootDirectory, Placement.ModelPath);
                if (string.IsNullOrEmpty(Placement.ParentModelName) && File.Exists(ModelPath))
                {
                    StageModel LentModel = GetStageModel(ModelPath, ListFormerModel);
                    if (LentModel != null)
                    {
                        LendModel(Scene, Placement, LentModel);
                    }
                }
            }

            foreach (StageModel UnusedModel in ListFormerModel)
            {
                UnusedModel.Dispose();
            }
        }

        // Null for a model the engine draws.
        private StageModel GetStageModel(string ModelPath, List<StageModel> ListFormerModel)
        {
            foreach (StageModel FormerModel in ListFormerModel)
            {
                if (FormerModel.IsMadeFrom(ModelPath))
                {
                    ListFormerModel.Remove(FormerModel);
                    return FormerModel;
                }
            }

            ModelRoot ModelFile = ModelRoot.Load(ModelPath);
            if (!StageModel.IsStageFile(ModelFile))
            {
                return null;
            }

            return new StageModel(Device, Content, ModelPath, ModelFile, Pictures, ArrayEffect);
        }

        private void LendModel(CinematicScene Scene, SceneModel Placement, StageModel LentModel)
        {
            LentModel.PlaceInScene(Placement);
            ListModel.Add(LentModel);
            if (LentModel.Place != null)
            {
                Place = LentModel.Place;
                Place.ApplyTo(Pictures, Finish);
            }

            Scene.ListModel.Remove(Placement);
            SceneWorldModel WorldModel = new SceneWorldModel();
            WorldModel.Name = Placement.Name;
            WorldModel.WorldName = Placement.Name;
            WorldModel.IdleClip = Placement.IdleClip;
            Scene.ListWorldModel.Add(WorldModel);
        }

        /// <summary>
        /// Plays a scene that was just read with the models of the stage in it. The playback before it must be over. Library: holds the files of the models the engine draws.
        /// </summary>
        public CinematicPlayback CreatePlayback(CinematicScene Scene, ModelLibrary Library)
        {
            TakeModels(Scene);
            ICinematicWorld World = null;
            // The engine shows the scene alone when it has nothing for the stage to draw.
            if (ListModel.Count > 0)
            {
                World = this;
            }

            AskSmoothEdges();
            try
            {
                Playback = new CinematicPlayback(Scene, Device, Content, string.Empty, string.Empty, string.Empty, World, Library);
            }
            finally
            {
                RestoreEdges();
            }

            return Playback;
        }

        /// <summary>
        /// The playback draws in a picture of its own when the scene blurs what is far. It makes it, when it is created or when the screen changes, with the samples the device asks for.
        /// </summary>
        private void AskSmoothEdges()
        {
            ScreenSampleCount = Device.PresentationParameters.MultiSampleCount;
            Device.PresentationParameters.MultiSampleCount = Finish.SampleCount;
        }

        private void RestoreEdges()
        {
            Device.PresentationParameters.MultiSampleCount = ScreenSampleCount;
        }

        /// <summary>
        /// Draws the scene with the glow and the colours of its place. Its texts and fades, which the playback leaves in the batch, are drawn over it by the end of the batch.
        /// </summary>
        public void DrawScene(CustomSpriteBatch g, Rectangle Canvas)
        {
            // A video already has its own colours.
            bool IsFinished = Finish.HasColors && !Playback.IsPlayingVideo;
            if (IsFinished)
            {
                Place.ApplyFrame(Playback.Frame, Finish);
                Finish.Begin();
            }

            AskSmoothEdges();
            try
            {
                Playback.Draw(g, Canvas);
            }
            finally
            {
                RestoreEdges();
            }

            if (IsFinished)
            {
                Finish.End();
            }
        }

        public CinematicWorldCharacter GetCharacter(string CharacterName)
        {
            foreach (StageModel LentModel in ListModel)
            {
                if (LentModel.LentCharacter.Name == CharacterName)
                {
                    return LentModel.LentCharacter;
                }
            }

            return null;
        }

        public void Draw(CustomSpriteBatch g, Matrix View, Matrix Projection, List<CinematicWorldCharacter> ListLentCharacter)
        {
            CinematicScene Route = Playback.PlayingRoute;
            int Frame = Playback.Frame;
            Vector3 CameraPosition = Matrix.Invert(View).Translation;
            ListVisibleModel.Clear();
            foreach (StageModel LentModel in ListModel)
            {
                if (LentModel.LentCharacter.Opacity > 0)
                {
                    LentModel.ReadPose();
                    ListVisibleModel.Add(LentModel);
                }
            }

            RenderTargetBinding[] ArrayPreviousTarget = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            HasSmoothEdges = ArrayPreviousTarget.Length > 0 && ((RenderTarget2D)ArrayPreviousTarget[0].RenderTarget).MultiSampleCount > 1;
            ShadowMap.Draw(Route, Frame, CameraPosition, ListVisibleModel);
            if (ShadowMap.HasShadows)
            {
                Device.SetRenderTargets(ArrayPreviousTarget);
                Device.Viewport = PreviousViewport;
            }

            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Black, 1, 0);
            Matrix ViewProjection = View * Projection;
            Fog.Read(Route, Frame, View, Place);
            foreach (StageEffect DrawEffect in ArrayEffect)
            {
                ApplyFrame(DrawEffect, ViewProjection, CameraPosition);
            }

            float LampFade = 1;
            if (Place != null)
            {
                LampFade = Place.GetLampFade(Frame);
            }

            foreach (StageModel LitModel in ListVisibleModel)
            {
                BoundingBox Bounds = LitModel.GetPosedBounds();
                LitModel.Lighting.Read(Route, Frame, LitModel.LightingGroup, (Bounds.Min + Bounds.Max) / 2, ListModel, LampFade);
            }

            BoundingFrustum ViewedSpace = new BoundingFrustum(ViewProjection);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            DrawParts(ViewedSpace, Route, StageMaterial.Coverages.Solid, false);
            DrawParts(ViewedSpace, Route, StageMaterial.Coverages.Cut, false);
            DrawParts(ViewedSpace, Route, StageMaterial.Coverages.SoftEdged, false);
            // A pixel that hair only fills in part is as near as the hair: the blur of what is far would take it away.
            Device.BlendState = DistanceOnly;
            DrawParts(ViewedSpace, Route, StageMaterial.Coverages.SoftEdged, true);
            // What comes next leaves no distance. A mist needs those of what is behind it.
            if (Finish.HasBegun)
            {
                Place.ApplyView(View, Finish);
                Finish.MeasureGlow(Projection);
                Vector4 ScreenPixel = new Vector4(1f / Device.Viewport.Width, 1f / Device.Viewport.Height, 0, 0);
                foreach (StageEffect DrawEffect in ArrayEffect)
                {
                    DrawEffect.SetValue("ScreenPixel", ScreenPixel);
                    DrawEffect.SetPicture("DistancePicture", Finish.Distances);
                }
            }

            Device.BlendState = AlphaOverPicture;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            DrawParts(ViewedSpace, Route, StageMaterial.Coverages.Blended, true);
            Device.BlendState = BlendState.AlphaBlend;
            DrawParts(ViewedSpace, Route, StageMaterial.Coverages.Glowing, true);

            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullCounterClockwise;
            for (int S = 0; S < PictureSlotCount; S++)
            {
                Device.Textures[S] = null;
            }
        }

        private void ApplyFrame(StageEffect DrawEffect, Matrix ViewProjection, Vector3 CameraPosition)
        {
            DrawEffect.SetValue("ViewProjection", ViewProjection);
            DrawEffect.SetValue("CameraPosition", new Vector4(CameraPosition, 1));
            DrawEffect.SetValue("FogColor", Fog.Color);
            ShadowMap.ApplyTo(DrawEffect);
        }

        /// <summary>
        /// Draws the parts of a kind. IsBlendingSet: with the blending the device already has.
        /// </summary>
        private void DrawParts(BoundingFrustum ViewedSpace, CinematicScene Route, StageMaterial.Coverages Coverage, bool IsBlendingSet)
        {
            foreach (StageModel DrawnModel in ListVisibleModel)
            {
                ListVisiblePart.Clear();
                foreach (StageModelPart ModelPart in DrawnModel.ListPart)
                {
                    if (ModelPart.DrawMaterial.Coverage == Coverage && (DrawnModel.IsSkinned || ViewedSpace.Intersects(DrawnModel.GetPlacedBounds(ModelPart))))
                    {
                        ListVisiblePart.Add(ModelPart);
                    }
                }

                if (ListVisiblePart.Count > 0)
                {
                    foreach (StageEffect DrawEffect in DrawnModel.ListEffect)
                    {
                        ApplyModel(DrawEffect, Route, DrawnModel);
                    }

                    foreach (StageModelPart DrawnPart in ListVisiblePart)
                    {
                        DrawPart(DrawnModel, DrawnPart, IsBlendingSet);
                    }
                }
            }
        }

        private void ApplyModel(StageEffect DrawEffect, CinematicScene Route, StageModel DrawnModel)
        {
            DrawnModel.ApplyPose(DrawEffect);
            DrawEffect.SetValue("AmbientColor", DrawnModel.Lighting.Ambient);
            DrawEffect.SetValues("LightDirections", DrawnModel.Lighting.ArrayDirection);
            DrawEffect.SetValues("LightColors", DrawnModel.Lighting.ArrayColor);
            DrawEffect.SetValue("LampPlace", DrawnModel.Lighting.LampPlace);
            DrawEffect.SetValue("LampColor", DrawnModel.Lighting.LampColor);
            Vector4 FogRange = Fog.Range;
            if (!IsInFog(Route, DrawnModel.LentCharacter.Name))
            {
                FogRange.Z = 0;
            }

            DrawEffect.SetValue("FogRange", FogRange);
        }

        private bool IsInFog(CinematicScene Route, string ModelName)
        {
            SceneObjectFog ActiveFog = null;
            foreach (SceneObjectFog ObjectFogCue in Route.ListObjectFog)
            {
                if (ObjectFogCue.ModelName == ModelName && ObjectFogCue.Frame <= Playback.Frame && (ActiveFog == null || ObjectFogCue.Frame >= ActiveFog.Frame))
                {
                    ActiveFog = ObjectFogCue;
                }
            }

            return ActiveFog == null || ActiveFog.Enabled;
        }

        private void DrawPart(StageModel DrawnModel, StageModelPart DrawnPart, bool IsBlendingSet)
        {
            StageMaterial DrawMaterial = DrawnPart.DrawMaterial;
            StageEffect DrawEffect = DrawMaterial.DrawEffect;
            float Opacity = DrawnModel.GetOpacity(DrawMaterial);
            if (Opacity <= 0)
            {
                return;
            }

            if (!IsBlendingSet)
            {
                Device.BlendState = BlendState.Opaque;
                if (Opacity < 1)
                {
                    Device.BlendState = AlphaOverPicture;
                }
            }

            Device.RasterizerState = RasterizerState.CullClockwise;
            if (DrawMaterial.IsTwoSided)
            {
                Device.RasterizerState = RasterizerState.CullNone;
            }

            DrawEffect.SetValue("Opacity", new Vector4(Opacity, 0, 0, 0));
            DrawEffect.SetValue("UvOffset", new Vector4(DrawnModel.GetTextureOffset(DrawMaterial), 0, 0));
            DrawEffect.SetValue("AlphaRange", GetAlphaRange(DrawMaterial, IsBlendingSet));
            DrawEffect.SetPicture("AlphaPicture", DrawMaterial.AlphaPicture);
            DrawEffect.SetValue("AlphaChannel", DrawMaterial.AlphaChannel);
            DrawMaterial.Apply(DrawnModel.GetReplacedTexture(DrawMaterial));
            DrawnPart.Draw();
        }

        private Vector4 GetAlphaRange(StageMaterial DrawMaterial, bool IsBlendingSet)
        {
            switch (DrawMaterial.Coverage)
            {
                case StageMaterial.Coverages.SoftEdged:
                    float LowestAlpha = LowestPlainHairAlpha;
                    if (HasSmoothEdges)
                    {
                        LowestAlpha = LowestHairAlpha;
                    }

                    return new Vector4(LowestAlpha, HighestAlpha, Convert.ToSingle(IsBlendingSet), 0);

                case StageMaterial.Coverages.Cut:
                    return new Vector4(DrawMaterial.AlphaCutoff, HighestAlpha, 0, 0);

                default:
                    return new Vector4(-1, HighestAlpha, 0, 0);
            }
        }

        public void Dispose()
        {
            foreach (StageModel LentModel in ListModel)
            {
                LentModel.Dispose();
            }

            Finish.Dispose();
            Pictures.Dispose();
            ShadowMap.Dispose();
            foreach (StageEffect DrawEffect in ArrayEffect)
            {
                DrawEffect.Dispose();
            }
        }
    }
}
