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
        // The first shaders draw who is there, the others the place.
        private const int FirstPlaceEffect = 2;
        private readonly StageShadowMap ShadowMap;
        private readonly StageFinish Finish;
        private readonly StageVfxPainter VfxPainter;
        // Made for the first scene where it rains.
        private StageDownpour Downpour;
        private readonly StagePictures Pictures;
        private readonly StageWardrobe Wardrobe;
        private readonly List<StageModel> ListModel;
        private readonly List<StageModel> ListVisibleModel;
        // Among them: those drawn before the effects, those who appear or go away, then the ones of these that count for the distances of the scene.
        private readonly List<StageModel> ListWholeModel;
        private readonly List<StageModel> ListFadedModel;
        private readonly List<StageModel> ListMeasuredModel;
        // Whether only the distances of these are drawn: where their hair is thin, what is behind it still has to be.
        private bool IsMeasuring;
        private readonly List<StageModelPart> ListVisiblePart;
        private CinematicPlayback Playback;
        private readonly StageFog Fog;
        private readonly StageFocus Focus;
        // Null when nothing of the scene says anything of its place.
        private StagePlace Place;
        // Whether the scene has models that the engine draws itself.
        private bool HasEngineModel;
        private bool HasSmoothEdges;
        private int ScreenSampleCount;
        private float DrawnLight;

        public Matrix View => Matrix.Identity;
        public Matrix Projection => Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Device.Viewport.AspectRatio, NearPlane, FarPlane);
        public float NearPlane => 0.05f;
        public float FarPlane => 8000;

        public StageWorld(GraphicsDevice Device, ContentManager Content)
        {
            this.Device = Device;
            this.Content = Content;
            ArrayEffect = new StageEffect[]
            {
                new StageEffect(Device, Content, "StageCharacter"),
                new StageEffect(Device, Content, "StageCreature"),
                new StageEffect(Device, Content, "StageScenery"),
                new StageEffect(Device, Content, "StageLayers"),
                new StageEffect(Device, Content, "StageRain"),
            };
            ShadowMap = new StageShadowMap(Device, Content);
            Finish = new StageFinish(Device, Content);
            VfxPainter = new StageVfxPainter(Device, Content);
            Pictures = new StagePictures(Device);
            Wardrobe = new StageWardrobe(Content.RootDirectory);
            Fog = new StageFog();
            Focus = new StageFocus();
            ListModel = new List<StageModel>();
            ListVisibleModel = new List<StageModel>();
            ListWholeModel = new List<StageModel>();
            ListFadedModel = new List<StageModel>();
            ListMeasuredModel = new List<StageModel>();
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
                // The engine draws what is held by a model it draws.
                StageModel Holder = GetLentModel(Placement.ParentModelName);
                if ((string.IsNullOrEmpty(Placement.ParentModelName) || Holder != null) && File.Exists(ModelPath))
                {
                    StageModel LentModel = GetStageModel(ModelPath, ListFormerModel);
                    if (LentModel != null)
                    {
                        LendModel(Scene, Placement, LentModel);
                    }
                }
            }

            HasEngineModel = Scene.ListModel.Count > 0;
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
                if (FormerModel.IsMadeFrom(ModelPath, Wardrobe))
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

            string WornPath = Wardrobe.GetWornPath(StageModel.GetWardrobeName(ModelFile));
            return new StageModel(Device, Content, ModelPath, ModelFile, WornPath, Pictures, ArrayEffect);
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
            WorldModel.SetHolder(Placement.ParentModelName, Placement.ParentNodeIndex);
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
                // The engine draws its own models after the stage, too late for the stage to know how far they are.
                Focus.TakeCues(Scene, Finish.HasColors && !HasEngineModel);
                Finish.SetScene(Focus.IsUsed);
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

            // The game keeps its subtitles on a black screen.
            Playback.KeepTextsOverFades();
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
        /// Draws the scene with the glow and the colours of its place, and its texts and fades over them.
        /// </summary>
        public void DrawScene(CustomSpriteBatch g, Rectangle Canvas)
        {
            g.End();
            // A camera that fades out keeps the glow and the colours it had: its picture is laid over the finished stage.
            float LeavingOpacity = Playback.GetLeavingOpacity();
            if (LeavingOpacity > 0 && !Playback.HasLeavingPicture())
            {
                Playback.BeginLeavingPicture();
                DrawFinishedShot(g, Canvas);
                Playback.KeepLeavingPicture();
            }

            DrawFinishedShot(g, Canvas);
            if (LeavingOpacity > 0)
            {
                Playback.LayLeavingPicture(g, LeavingOpacity);
            }

            Playback.DrawOverShot(g, Canvas);
        }

        private void DrawFinishedShot(CustomSpriteBatch g, Rectangle Canvas)
        {
            // A video already has its own colours.
            bool IsFinished = Finish.HasColors && !Playback.IsPlayingVideo;
            if (IsFinished)
            {
                Place.ApplyFrame(GetWrittenFrame(), Finish);
                Finish.Begin();
            }

            VfxPainter.ClearBlur();

            AskSmoothEdges();
            try
            {
                Playback.DrawShot(g, Canvas);
            }
            finally
            {
                RestoreEdges();
            }

            if (IsFinished && VfxPainter.HasBlur)
            {
                VfxPainter.DrawBlurred(Finish.EndApart());
            }
            else if (IsFinished)
            {
                Finish.End();
            }
        }

        /// <summary>
        /// The shown frame, counted in the scene as it was written: the changes of the place are told by its frames. An answer adds some of its own: it keeps the one it was given on.
        /// </summary>
        private int GetWrittenFrame()
        {
            List<SceneRoutePart> ListPart = Playback.PlayingRoute.GetRouteParts();
            int WrittenFrame = 0;
            for (int P = 0; P < ListPart.Count && ListPart[P].Frame <= Playback.Frame; P++)
            {
                int LastFrame = Playback.Frame;
                if (P + 1 < ListPart.Count)
                {
                    LastFrame = Math.Min(LastFrame, ListPart[P + 1].Frame - 1);
                }

                int BoxStart = GetBoxStart(ListPart[P].Timeline);
                if (BoxStart >= 0)
                {
                    WrittenFrame = BoxStart + ListPart[P].GetTimelineFrame(LastFrame);
                }
            }

            return WrittenFrame;
        }

        // The frame of the scene on which one of its boxes starts; -1 for the timeline of an answer.
        private int GetBoxStart(CinematicScene Timeline)
        {
            if (Timeline == Playback.PlayingScene)
            {
                return 0;
            }

            int BoxStart = 0;
            foreach (SceneBox PlayedBox in Playback.PlayingScene.ListBox)
            {
                if (PlayedBox.Timeline == Timeline)
                {
                    return BoxStart;
                }

                BoxStart += PlayedBox.Timeline.FrameCount;
            }

            return -1;
        }

        public CinematicWorldCharacter GetCharacter(string CharacterName)
        {
            StageModel LentModel = GetLentModel(CharacterName);
            if (LentModel == null)
            {
                return null;
            }

            return LentModel.LentCharacter;
        }

        private StageModel GetLentModel(string ModelName)
        {
            foreach (StageModel LentModel in ListModel)
            {
                if (LentModel.LentCharacter.Name == ModelName)
                {
                    return LentModel;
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
            ListWholeModel.Clear();
            ListFadedModel.Clear();
            ListMeasuredModel.Clear();
            foreach (StageModel LentModel in ListModel)
            {
                if (LentModel.LentCharacter.Opacity > 0)
                {
                    StageModel Holder = null;
                    if (LentModel.LentCharacter.Holder != null)
                    {
                        Holder = GetLentModel(LentModel.LentCharacter.Holder.Name);
                    }

                    LentModel.ReadPose(Holder);
                    ListVisibleModel.Add(LentModel);
                    if (!LentModel.IsFaded)
                    {
                        ListWholeModel.Add(LentModel);
                    }
                    else
                    {
                        ListFadedModel.Add(LentModel);
                        if (LentModel.IsNearlyWhole)
                        {
                            ListMeasuredModel.Add(LentModel);
                        }
                    }
                }
            }

            RenderTargetBinding[] ArrayPreviousTarget = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            HasSmoothEdges = ArrayPreviousTarget.Length > 0 && ((RenderTarget2D)ArrayPreviousTarget[0].RenderTarget).MultiSampleCount > 1;
            float ShadowReach = 0;
            if (Place != null)
            {
                ShadowReach = Place.GetShadowReach(GetWrittenFrame());
            }

            ShadowMap.Draw(Route, Frame, View, Projection, ShadowReach, ListVisibleModel);
            if (ShadowMap.HasShadows)
            {
                Device.SetRenderTargets(ArrayPreviousTarget);
                Device.Viewport = PreviousViewport;
            }

            // As in the game, the stage is drawn in a picture that holds nothing brighter than white, its own or the one of the engine that blurs what is far. Everything
            // is drawn darker there and the finish gives the light back, so what is brighter than white still glows.
            bool IsDrawnDarker = IsWhiteLimited(Route, ArrayPreviousTarget);
            ApplyDrawnLight(IsDrawnDarker);
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Black, 1, 0);
            Matrix ViewProjection = View * Projection;
            int WrittenFrame = GetWrittenFrame();
            Fog.Read(Route, WrittenFrame, View, Place);
            foreach (StageEffect DrawEffect in ArrayEffect)
            {
                ApplyFrame(DrawEffect, ViewProjection, CameraPosition);
            }

            float LampFade = 1;
            bool HasLampShadow = false;
            if (Place != null)
            {
                LampFade = Place.GetLampFade(WrittenFrame);
                HasLampShadow = Place.HasLampShadow(WrittenFrame);
                ReadWeather(WrittenFrame);
                ReadViews(CameraPosition);
            }

            VfxPainter.Read(Route, Frame, View, Projection, ListVisibleModel);
            for (int E = 0; E < ArrayEffect.Length; E++)
            {
                VfxPainter.ApplyLights(ArrayEffect[E], E >= FirstPlaceEffect);
            }

            foreach (StageModel LitModel in ListVisibleModel)
            {
                if (LitModel.ListPart.Count > 0)
                {
                    BoundingBox Bounds = LitModel.GetPosedBounds();
                    Vector3 ModelCenter = (Bounds.Min + Bounds.Max) / 2;
                    float ModelRadius = Vector3.Distance(Bounds.Min, Bounds.Max) / 2;
                    LitModel.Lighting.Read(Route, Frame, LitModel.LightingGroup, ModelCenter, ModelRadius, ListModel, LampFade, HasLampShadow);
                    if (Place != null && LitModel.HasRoot)
                    {
                        LitModel.Lighting.ReadMeasuredLight(Place, WrittenFrame, LitModel.GetRootPosition());
                    }
                }
            }

            BoundingFrustum ViewedSpace = new BoundingFrustum(ViewProjection);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            DrawSolidParts(ViewedSpace, Route, ListWholeModel);
            IsMeasuring = true;
            DrawParts(ViewedSpace, Route, ListMeasuredModel, StageMaterial.Coverages.Solid, true);
            DrawParts(ViewedSpace, Route, ListMeasuredModel, StageMaterial.Coverages.Cut, true);
            DrawParts(ViewedSpace, Route, ListMeasuredModel, StageMaterial.Coverages.SoftEdged, true);
            IsMeasuring = false;
            // What comes next leaves no distance. A mist needs those of what is behind it.
            if (Finish.HasBegun)
            {
                Place.ApplyView(View, Finish);
                Finish.MeasureGlow(Projection);
                Focus.Read(Playback, View, Place.ArrayFocusCue);
                Finish.MeasureFocus(Focus, Projection);
                Finish.MeasureAir(Projection);
                Finish.AimSun(View, Projection, WrittenFrame);
                Vector4 ScreenPixel = new Vector4(1f / Device.Viewport.Width, 1f / Device.Viewport.Height, 0, 0);
                foreach (StageEffect DrawEffect in ArrayEffect)
                {
                    DrawEffect.SetValue("ScreenPixel", ScreenPixel);
                    DrawEffect.SetPicture("DistancePicture", Finish.Distances);
                }
            }

            DrawClearParts(ViewedSpace, Route, ListWholeModel);
            if (Finish.HasBegun)
            {
                Finish.PutAirUnderEffects();
            }

            if (VfxPainter.HasEffects)
            {
                Texture2D Distances = null;
                if (Finish.HasBegun)
                {
                    Distances = Finish.Distances;
                }

                VfxPainter.Draw(Fog, Distances);
                VfxPainter.ApplyFilter(Finish);
            }

            if (ListFadedModel.Count > 0)
            {
                Device.DepthStencilState = DepthStencilState.Default;
                DrawSolidParts(ViewedSpace, Route, ListFadedModel);
                DrawClearParts(ViewedSpace, Route, ListFadedModel);
                VfxPainter.DrawOverFaded();
            }

            if (Place != null && Place.Weather != null)
            {
                DrawRain(WrittenFrame, View, Projection);
            }

            if (IsDrawnDarker)
            {
                Finish.MakeGlow();
            }

            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullCounterClockwise;
            for (int S = 0; S < PictureSlotCount; S++)
            {
                Device.Textures[S] = null;
            }
        }

        private void ReadWeather(int WrittenFrame)
        {
            if (Place.Weather != null)
            {
                Place.Weather.Read(WrittenFrame);
                foreach (StageEffect DrawEffect in ArrayEffect)
                {
                    DrawEffect.SetValue("WeatherMove", Place.Weather.Move);
                }
            }
        }

        private void ReadViews(Vector3 CameraPosition)
        {
            if (Place.Views != null)
            {
                Place.Views.Read(CameraPosition);
                foreach (StageEffect DrawEffect in ArrayEffect)
                {
                    DrawEffect.SetValue("ViewMix", Place.Views.Mix);
                }
            }
        }

        private void DrawRain(int WrittenFrame, Matrix SceneView, Matrix SceneProjection)
        {
            if (Downpour == null)
            {
                Downpour = new StageDownpour(Device, Content);
            }

            Downpour.Draw(Place.Weather, WrittenFrame, SceneView, SceneProjection, DrawnLight);
        }

        /// <summary>
        /// Whether the stage is drawn in a picture that stops at white and that only the stage uses. The models the engine draws there and the colours it changes need the light as it is.
        /// </summary>
        private bool IsWhiteLimited(CinematicScene Route, RenderTargetBinding[] ArrayTarget)
        {
            if (!Finish.HasBegun || ArrayTarget.Length == 0 || HasEngineModel || Route.ListColorGrade.Count > 0)
            {
                return false;
            }

            return ((RenderTarget2D)ArrayTarget[0].RenderTarget).Format == SurfaceFormat.Color;
        }

        private void ApplyDrawnLight(bool IsDrawnDarker)
        {
            DrawnLight = 1;
            if (IsDrawnDarker)
            {
                DrawnLight = 1 / Finish.BrightestColor;
            }

            Vector4 LightValue = new Vector4(DrawnLight, 0, 0, 0);
            foreach (StageEffect DrawEffect in ArrayEffect)
            {
                DrawEffect.SetValue("DrawnLight", LightValue);
            }

            VfxPainter.SetDrawnLight(LightValue);
            Finish.SetDrawnLight(DrawnLight);
        }

        private void ApplyFrame(StageEffect DrawEffect, Matrix ViewProjection, Vector3 CameraPosition)
        {
            DrawEffect.SetValue("ViewProjection", ViewProjection);
            DrawEffect.SetValue("CameraPosition", new Vector4(CameraPosition, 1));
            DrawEffect.SetValue("FogColor", Fog.Color);
            if (Place != null)
            {
                DrawEffect.SetValue("LightRoot", Place.LightRoot);
            }

            ShadowMap.ApplyTo(DrawEffect);
        }

        // The parts that hide what is behind them. The device only keeps distances after this.
        private void DrawSolidParts(BoundingFrustum ViewedSpace, CinematicScene Route, List<StageModel> ListDrawnModel)
        {
            DrawParts(ViewedSpace, Route, ListDrawnModel, StageMaterial.Coverages.Solid, false);
            DrawParts(ViewedSpace, Route, ListDrawnModel, StageMaterial.Coverages.Cut, false);
            DrawParts(ViewedSpace, Route, ListDrawnModel, StageMaterial.Coverages.SoftEdged, false);
            // A pixel that hair only fills in part is as near as the hair: the blur of what is far would take it away.
            Device.BlendState = DistanceOnly;
            DrawParts(ViewedSpace, Route, ListDrawnModel, StageMaterial.Coverages.SoftEdged, true);
        }

        private void DrawClearParts(BoundingFrustum ViewedSpace, CinematicScene Route, List<StageModel> ListDrawnModel)
        {
            Device.BlendState = AlphaOverPicture;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            DrawParts(ViewedSpace, Route, ListDrawnModel, StageMaterial.Coverages.Blended, true);
            Device.BlendState = BlendState.AlphaBlend;
            DrawParts(ViewedSpace, Route, ListDrawnModel, StageMaterial.Coverages.Glowing, true);
        }

        /// <summary>
        /// Draws the parts of a kind. IsBlendingSet: with the blending the device already has.
        /// </summary>
        private void DrawParts(BoundingFrustum ViewedSpace, CinematicScene Route, List<StageModel> ListDrawnModel, StageMaterial.Coverages Coverage, bool IsBlendingSet)
        {
            foreach (StageModel DrawnModel in ListDrawnModel)
            {
                ListVisiblePart.Clear();
                foreach (StageModelPart ModelPart in DrawnModel.ListPart)
                {
                    if (ModelPart.DrawMaterial.Coverage == Coverage && DrawnModel.IsDrawn && !ModelPart.IsOnlyInEffects
                        && (DrawnModel.IsSkinned || ViewedSpace.Intersects(DrawnModel.GetPlacedBounds(ModelPart))))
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
            DrawEffect.SetValues("MeasuredLight", DrawnModel.Lighting.ArrayMeasuredLight);
            DrawEffect.SetValue("MeasuredLightRoot", DrawnModel.Lighting.MeasuredLightRoot);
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
                if (ObjectFogCue.ModelName == ModelName && ObjectFogCue.IsPlaying(Playback.Frame) && ObjectFogCue.TakesOver(ActiveFog))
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
            DrawEffect.SetValue("AlphaRange", GetAlphaRange(DrawMaterial, IsBlendingSet && !IsMeasuring));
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
            VfxPainter.Dispose();
            Pictures.Dispose();
            ShadowMap.Dispose();
            if (Downpour != null)
            {
                Downpour.Dispose();
            }

            foreach (StageEffect DrawEffect in ArrayEffect)
            {
                DrawEffect.Dispose();
            }
        }
    }
}
