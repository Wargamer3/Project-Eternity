using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// Draws the effects of a scene over it: light, magic circles, sparks, blurs. An effect is a model of the scene made of layers; it starts when the scene makes it appear.
    /// </summary>
    public sealed class StageVfxPainter
    {
        private const int ColorSlot = 0;
        private const int PushSlot = 1;
        private const int SeenSlot = 2;
        // The game keeps its colours divided by this, and a glass writes those of its picture without dividing them.
        private const float GlassBrightness = 1.375f;
        private const int DistanceSlot = 3;
        private const int PrismSlot = 4;
        private const int SlotCount = 5;
        // As many as the shaders of the models take.
        private const int LightCount = 4;
        private const int PlaceLampCount = 2;

        public static readonly BlendState Added = new BlendState()
        {
            ColorSourceBlend = Blend.SourceAlpha,
            ColorDestinationBlend = Blend.One,
            AlphaSourceBlend = Blend.Zero,
            AlphaDestinationBlend = Blend.One,
        };

        public static readonly BlendState Over = new BlendState()
        {
            ColorSourceBlend = Blend.SourceAlpha,
            ColorDestinationBlend = Blend.InverseSourceAlpha,
            AlphaSourceBlend = Blend.One,
            AlphaDestinationBlend = Blend.InverseSourceAlpha,
        };

        // They take their colour away from what is behind them; the second kind hides it too.
        public static readonly BlendState Subtracted = new BlendState()
        {
            ColorBlendFunction = BlendFunction.ReverseSubtract,
            ColorSourceBlend = Blend.SourceAlpha,
            ColorDestinationBlend = Blend.One,
            AlphaSourceBlend = Blend.Zero,
            AlphaDestinationBlend = Blend.One,
        };

        public static readonly BlendState SubtractedOver = new BlendState()
        {
            ColorBlendFunction = BlendFunction.ReverseSubtract,
            ColorSourceBlend = Blend.SourceAlpha,
            ColorDestinationBlend = Blend.InverseSourceAlpha,
            AlphaSourceBlend = Blend.Zero,
            AlphaDestinationBlend = Blend.One,
        };

        // Where the layers of the screen stand.
        private static readonly Matrix ScreenProjection = Matrix.CreateOrthographic(1280, 720, -10000, 10000);

        public static readonly SamplerState ClampedAcross = new SamplerState()
        {
            Filter = TextureFilter.Linear,
            AddressU = TextureAddressMode.Clamp,
            AddressV = TextureAddressMode.Wrap,
        };

        public static readonly SamplerState ClampedDown = new SamplerState()
        {
            Filter = TextureFilter.Linear,
            AddressU = TextureAddressMode.Wrap,
            AddressV = TextureAddressMode.Clamp,
        };

        private static readonly VertexPositionTexture[] ArrayCorner = new VertexPositionTexture[]
        {
            new VertexPositionTexture(new Vector3(-1, 1, 0), new Vector2(0, 0)),
            new VertexPositionTexture(new Vector3(1, 1, 0), new Vector2(1, 0)),
            new VertexPositionTexture(new Vector3(-1, -1, 0), new Vector2(0, 1)),
            new VertexPositionTexture(new Vector3(1, -1, 0), new Vector2(1, 1)),
        };

        private readonly GraphicsDevice Device;
        private readonly StageEffect VfxEffect;
        private readonly StageEffect AuraEffect;
        private readonly StageVfxView View;
        private readonly List<StageModel> ListEffectModel;
        // How long each of them has been there.
        private readonly List<int> ListEffectTime;
        // Whether somebody of the frame appears or goes away.
        private bool HasFaded;
        // The scene as it is before a layer that shows it bent or blurred; made the first time one does.
        private RenderTarget2D SceneCopy;
        // The same with its smaller sizes, for the glass that shows it many times on a model.
        private RenderTarget2D SizedSceneCopy;

        // The first lights of the effects: where they are, then how fast they fade; their colour, then how far they reach.
        private readonly Vector4[] ArrayLightPlace;
        private readonly Vector4[] ArrayLightColor;
        private int LightNumber;
        // The first ones light the place too.
        private int PlaceLightNumber;
        // The lamps that light the place and nobody else: the same numbers, then where they come from and the edges of their beams.
        private readonly Vector4[] ArrayLampPlace;
        private readonly Vector4[] ArrayLampColor;
        private readonly Vector4[] ArrayLampWay;
        private readonly Vector4[] ArrayLampEdge;
        private int LampNumber;

        // The blur of the frame, done over the finished picture. It is there when its opacity is over 0.
        private Vector4 FogRange;
        private bool HasDistances;
        private Vector4 BlurColor;
        // The middle of the blur on the screen, then how far it goes.
        private Vector3 BlurCenter;
        private Vector4 BlurRing;
        // What the filter of the frame does to the finished picture: how much of its colours goes away, then the light and the contrast it adds. Nothing at 0.
        private Vector3 PictureFilter;

        public bool HasEffects => ListEffectModel.Count > 0;
        public bool HasBlur => BlurColor.W > 0;

        public StageVfxPainter(GraphicsDevice Device, ContentManager Content)
        {
            this.Device = Device;
            VfxEffect = new StageEffect(Device, Content, "StageVfx");
            AuraEffect = new StageEffect(Device, Content, "StageAura");
            View = new StageVfxView();
            ListEffectModel = new List<StageModel>();
            ListEffectTime = new List<int>();
            ArrayLightPlace = new Vector4[LightCount];
            ArrayLightColor = new Vector4[LightCount];
            ArrayLampPlace = new Vector4[PlaceLampCount];
            ArrayLampColor = new Vector4[PlaceLampCount];
            ArrayLampWay = new Vector4[PlaceLampCount];
            ArrayLampEdge = new Vector4[PlaceLampCount];
        }

        /// <summary>
        /// Finds the effects that are there at the frame.
        /// </summary>
        public void Read(CinematicScene Route, int Frame, Matrix ViewMatrix, Matrix Projection, List<StageModel> ListVisibleModel)
        {
            ListEffectModel.Clear();
            ListEffectTime.Clear();
            HasFaded = false;
            foreach (StageModel VisibleModel in ListVisibleModel)
            {
                HasFaded = HasFaded || VisibleModel.IsFaded;
                if (VisibleModel.ListLayer.Count > 0)
                {
                    ListEffectModel.Add(VisibleModel);
                    ListEffectTime.Add(Frame - GetFirstFrame(Route, Frame, VisibleModel.LentCharacter.Name));
                }
            }

            Array.Clear(ArrayLightPlace, 0, LightCount);
            Array.Clear(ArrayLightColor, 0, LightCount);
            LightNumber = 0;
            PlaceLightNumber = 0;
            Array.Clear(ArrayLampColor, 0, PlaceLampCount);
            LampNumber = 0;
            ClearBlur();
            PictureFilter = Vector3.Zero;
            if (HasEffects)
            {
                View.Read(ViewMatrix, Projection);
                ReadLights();
                ReadPlaceLamps();
                ReadBlur();
                ReadFilter();
            }
        }

        /// <summary>
        /// How much of its light the stage is drawn with until the finish of the picture, see StageFinish.
        /// </summary>
        public void SetDrawnLight(Vector4 DrawnLight)
        {
            VfxEffect.SetValue("DrawnLight", DrawnLight);
            AuraEffect.SetValue("DrawnLight", DrawnLight);
        }

        public void ClearBlur()
        {
            BlurColor = Vector4.Zero;
        }

        // The first frame an effect is seen after the last one where it was not. An effect the scene never hides starts with the scene.
        private static int GetFirstFrame(CinematicScene Route, int Frame, string EffectName)
        {
            int HiddenFrame = -1;
            foreach (SceneOpacity OpacityCue in Route.ListOpacity)
            {
                if (OpacityCue.ObjectName == EffectName && OpacityCue.Percent <= 0 && OpacityCue.IsPlaying(Frame) && OpacityCue.Frame > HiddenFrame)
                {
                    HiddenFrame = OpacityCue.Frame;
                }
            }

            if (HiddenFrame < 0)
            {
                return 0;
            }

            int FirstFrame = Frame;
            foreach (SceneOpacity OpacityCue in Route.ListOpacity)
            {
                if (OpacityCue.ObjectName == EffectName && OpacityCue.Percent > 0 && OpacityCue.IsPlaying(Frame) && OpacityCue.Frame > HiddenFrame && OpacityCue.Frame < FirstFrame)
                {
                    FirstFrame = OpacityCue.Frame;
                }
            }

            return FirstFrame;
        }

        private void ReadLights()
        {
            ReadLights(true);
            PlaceLightNumber = LightNumber;
            ReadLights(false);
        }

        private void ReadLights(bool AreOnPlace)
        {
            for (int E = 0; E < ListEffectModel.Count; E++)
            {
                StageModel EffectModel = ListEffectModel[E];
                foreach (StageVfxLayer Layer in EffectModel.ListLayer)
                {
                    if (Layer.Kind == StageVfxLayer.Kinds.Lamp && Layer.IsOnPlace == AreOnPlace && LightNumber < LightCount && Layer.TryGetTime(ListEffectTime[E], out float LayerTime))
                    {
                        Matrix World = Layer.GetWorld(View, LayerTime, EffectModel.GetLayerWorld());
                        Vector4 LightColor = Layer.GetColor(ListEffectTime[E], LayerTime);
                        ArrayLightPlace[LightNumber] = new Vector4(World.Translation, Layer.GetFade(LayerTime));
                        ArrayLightColor[LightNumber] = new Vector4(new Vector3(LightColor.X, LightColor.Y, LightColor.Z) * LightColor.W, Layer.GetReach(LayerTime));
                        LightNumber++;
                    }
                }
            }
        }

        private void ReadPlaceLamps()
        {
            for (int E = 0; E < ListEffectModel.Count; E++)
            {
                StageModel EffectModel = ListEffectModel[E];
                foreach (StageVfxLayer Layer in EffectModel.ListLayer)
                {
                    if (Layer.Kind == StageVfxLayer.Kinds.PlaceLamp && LampNumber < PlaceLampCount && Layer.TryGetTime(ListEffectTime[E], out float LayerTime))
                    {
                        Matrix World = Layer.GetWorld(View, LayerTime, EffectModel.GetLayerWorld());
                        Vector4 LampColor = Layer.GetColor(ListEffectTime[E], LayerTime);
                        ArrayLampPlace[LampNumber] = new Vector4(World.Translation, Layer.GetFade(LayerTime));
                        ArrayLampColor[LampNumber] = new Vector4(new Vector3(LampColor.X, LampColor.Y, LampColor.Z) * LampColor.W, Layer.GetReach(LayerTime));
                        ArrayLampWay[LampNumber] = new Vector4(Vector3.Normalize(World.Backward), 0);
                        ArrayLampEdge[LampNumber] = Layer.BeamEdge;
                        LampNumber++;
                    }
                }
            }
        }

        private void ReadBlur()
        {
            for (int E = 0; E < ListEffectModel.Count; E++)
            {
                StageModel EffectModel = ListEffectModel[E];
                foreach (StageVfxLayer Layer in EffectModel.ListLayer)
                {
                    if (Layer.Kind == StageVfxLayer.Kinds.Blur && Layer.TryGetTime(ListEffectTime[E], out float LayerTime))
                    {
                        ReadBlur(EffectModel, Layer, ListEffectTime[E], LayerTime);
                    }
                }
            }
        }

        private void ReadBlur(StageModel EffectModel, StageVfxLayer Layer, int EffectTime, float LayerTime)
        {
            Vector2 Center = Layer.GetCenter(LayerTime);
            if (Layer.IsBlurFromPlace)
            {
                if (!View.TryGetScreenPlace(Layer.GetWorld(View, LayerTime, EffectModel.GetLayerWorld()).Translation, out Vector2 ScreenPlace))
                {
                    return;
                }

                Center = ScreenPlace * new Vector2(0.5f, -0.5f) + new Vector2(0.5f);
            }

            BlurColor = Layer.GetColor(EffectTime, LayerTime);
            BlurColor.W *= EffectModel.GetEffectOpacity();
            BlurCenter = new Vector3(Center, Layer.GetStrength(LayerTime));
            BlurRing = Layer.Ring;
        }

        private void ReadFilter()
        {
            for (int E = 0; E < ListEffectModel.Count; E++)
            {
                StageModel EffectModel = ListEffectModel[E];
                foreach (StageVfxLayer Layer in EffectModel.ListLayer)
                {
                    if (Layer.Kind == StageVfxLayer.Kinds.Filter && Layer.TryGetTime(ListEffectTime[E], out float LayerTime))
                    {
                        PictureFilter = Layer.GetFilter(LayerTime) * EffectModel.GetEffectOpacity();
                    }
                }
            }
        }

        /// <summary>
        /// Adds the filter of the frame to what the place does to the finished picture. The glow is made after it: it sends the whole to the graphics card.
        /// </summary>
        public void ApplyFilter(StageFinish Finish)
        {
            Finish.AddFilter(PictureFilter.X, PictureFilter.Y, PictureFilter.Z);
        }

        /// <summary>
        /// Gives the lights of the effects to a shader that draws the models.
        /// </summary>
        public void ApplyLights(StageEffect DrawEffect, bool IsPlace)
        {
            int UsedNumber = LightNumber;
            if (IsPlace)
            {
                UsedNumber = PlaceLightNumber;
            }

            DrawEffect.SetValues("EffectLightPlaces", ArrayLightPlace);
            DrawEffect.SetValues("EffectLightColors", ArrayLightColor);
            DrawEffect.SetValue("EffectLightNumber", new Vector4(UsedNumber, 0, 0, 0));
            if (IsPlace)
            {
                DrawEffect.SetValues("PlaceLampPlaces", ArrayLampPlace);
                DrawEffect.SetValues("PlaceLampColors", ArrayLampColor);
                DrawEffect.SetValues("PlaceLampWays", ArrayLampWay);
                DrawEffect.SetValues("PlaceLampEdges", ArrayLampEdge);
                DrawEffect.SetValue("PlaceLampNumber", new Vector4(LampNumber, 0, 0, 0));
            }
        }

        /// <summary>
        /// Draws the effects over the scene that was just drawn. The states of the device are other ones after this.
        /// Distances: how far each pixel of the scene is, for what thins out near it; null when nothing measured them.
        /// </summary>
        public void Draw(StageFog Fog, Texture2D Distances)
        {
            SamplerState[] ArrayPreviousSampler = new SamplerState[SlotCount];
            for (int S = 0; S < SlotCount; S++)
            {
                ArrayPreviousSampler[S] = Device.SamplerStates[S];
            }

            VfxEffect.SetValue("ViewProjection", View.ViewProjection);
            VfxEffect.SetValue("CameraPosition", new Vector4(View.CameraPosition, 1));
            VfxEffect.SetValue("FogColor", Fog.Color);
            FogRange = Fog.Range;
            HasDistances = Distances != null;
            if (HasDistances)
            {
                VfxEffect.SetValue("PixelSize", new Vector4(1f / Device.Viewport.Width, 1f / Device.Viewport.Height, 0, 0));
                VfxEffect.SetPicture("DistancePicture", Distances);
                Device.SamplerStates[DistanceSlot] = SamplerState.LinearClamp;
            }

            DrawLayers(false);
            for (int S = 0; S < SlotCount; S++)
            {
                Device.SamplerStates[S] = ArrayPreviousSampler[S];
            }
        }

        /// <summary>
        /// Draws what stays over those who appear or go away, once they are drawn over the other effects.
        /// </summary>
        public void DrawOverFaded()
        {
            SamplerState[] ArrayPreviousSampler = new SamplerState[SlotCount];
            for (int S = 0; S < SlotCount; S++)
            {
                ArrayPreviousSampler[S] = Device.SamplerStates[S];
            }

            DrawLayers(true);
            for (int S = 0; S < SlotCount; S++)
            {
                Device.SamplerStates[S] = ArrayPreviousSampler[S];
            }
        }

        private void DrawLayers(bool AreOverFaded)
        {
            for (int E = 0; E < ListEffectModel.Count; E++)
            {
                foreach (StageVfxLayer Layer in ListEffectModel[E].ListLayer)
                {
                    if (IsOverFaded(ListEffectModel[E], Layer) == AreOverFaded && Layer.TryGetTime(ListEffectTime[E], out float LayerTime))
                    {
                        DrawLayer(ListEffectModel[E], Layer, ListEffectTime[E], LayerTime);
                    }
                }
            }
        }

        // What is drawn on somebody who appears or goes away, and what nothing of the scene hides when there is somebody like that.
        private bool IsOverFaded(StageModel EffectModel, StageVfxLayer Layer)
        {
            if (!HasFaded)
            {
                return false;
            }

            if (Layer.Kind == StageVfxLayer.Kinds.Aura)
            {
                return EffectModel.Holder != null && EffectModel.Holder.IsFaded;
            }

            return Layer.Kind == StageVfxLayer.Kinds.Screen || !Layer.IsHiddenByScene;
        }

        private void DrawLayer(StageModel EffectModel, StageVfxLayer Layer, int EffectTime, float LayerTime)
        {
            float Opacity = EffectModel.GetEffectOpacity();
            switch (Layer.Kind)
            {
                case StageVfxLayer.Kinds.Lamp:
                case StageVfxLayer.Kinds.PlaceLamp:
                case StageVfxLayer.Kinds.Blur:
                case StageVfxLayer.Kinds.Filter:
                    break;

                case StageVfxLayer.Kinds.Aura:
                    DrawAura(EffectModel, Layer, EffectTime, LayerTime, Opacity);
                    break;

                case StageVfxLayer.Kinds.Screen:
                    Layer.Fill(View, EffectTime, LayerTime, Matrix.Identity, Opacity);
                    DrawTriangles(Layer, LayerTime);
                    break;

                default:
                    DrawPlaced(EffectModel, Layer, EffectTime, LayerTime, Opacity);
                    break;
            }
        }

        private void DrawPlaced(StageModel EffectModel, StageVfxLayer Layer, int EffectTime, float LayerTime, float Opacity)
        {
            Matrix EffectWorld = EffectModel.GetLayerWorld();
            if (Layer.IsOnScreen)
            {
                EffectWorld = Matrix.Identity;
                VfxEffect.SetValue("ViewProjection", ScreenProjection);
            }

            Layer.Fill(View, EffectTime, LayerTime, EffectWorld, Opacity);
            if (Layer.Kind != StageVfxLayer.Kinds.Glass || PrepareGlass(EffectModel, Layer, LayerTime))
            {
                DrawTriangles(Layer, LayerTime);
            }

            if (Layer.IsOnScreen)
            {
                VfxEffect.SetValue("ViewProjection", View.ViewProjection);
            }
        }

        private void DrawTriangles(StageVfxLayer Layer, float LayerTime)
        {
            if (Layer.Kind == StageVfxLayer.Kinds.Warp || Layer.Kind == StageVfxLayer.Kinds.WarpByAlpha)
            {
                VfxEffect.SetValue("Push", Layer.GetPush(LayerTime));
                VfxEffect.SetValue("PushSize", Layer.GetPushSize(LayerTime));
                VfxEffect.SetValue("PushMove", Layer.GetPushMove(LayerTime));
                VfxEffect.SetPicture("PushPicture", Layer.PushPicture);
                Device.SamplerStates[PushSlot] = Layer.PushWrap;
            }

            if (Layer.Kind == StageVfxLayer.Kinds.Masked)
            {
                VfxEffect.SetValue("Push", Layer.GetPush(LayerTime));
                VfxEffect.SetPicture("PushPicture", Layer.PushPicture);
                Device.SamplerStates[PushSlot] = Layer.PushWrap;
            }

            if (Layer.Kind == StageVfxLayer.Kinds.Ice)
            {
                VfxEffect.SetValue("IceShape", Layer.IceShape);
                VfxEffect.SetValue("IceContrast", Layer.IceContrast);
                VfxEffect.SetValue("IceMix", Layer.IceMix);
                VfxEffect.SetPicture("PushPicture", Layer.PushPicture);
                VfxEffect.SetPicture("SeenPicture", Layer.SeenPicture);
                VfxEffect.SetPicture("PrismPicture", Layer.PrismPicture);
                Device.SamplerStates[PushSlot] = SamplerState.LinearWrap;
                Device.SamplerStates[SeenSlot] = SamplerState.LinearWrap;
                Device.SamplerStates[PrismSlot] = SamplerState.LinearWrap;
            }

            VfxEffect.SetPicture("ColorPicture", Layer.ColorPicture);
            Device.SamplerStates[ColorSlot] = Layer.ColorWrap;
            DrawTriangles(Layer);
        }

        private void DrawTriangles(StageVfxLayer Layer)
        {
            if (Layer.IsEmpty)
            {
                return;
            }

            Device.BlendState = Layer.Blending;
            Device.RasterizerState = Layer.Side;
            Device.DepthStencilState = DepthStencilState.None;
            if (Layer.IsHiddenByScene)
            {
                Device.DepthStencilState = DepthStencilState.DepthRead;
            }

            Vector4 LayerFogRange = Vector4.Zero;
            if (Layer.IsInFog)
            {
                LayerFogRange = FogRange;
            }

            VfxEffect.SetValue("FogRange", LayerFogRange);
            Vector4 LayerSoftEdge = Vector4.Zero;
            if (HasDistances)
            {
                LayerSoftEdge = Layer.SoftEdge;
            }

            VfxEffect.SetValue("SoftEdge", LayerSoftEdge);
            VfxEffect.SetValue("Turned", Layer.Turned);
            VfxEffect.SetValue("TurnedInnerColor", Layer.TurnedInnerColor);
            VfxEffect.SetValue("TurnedOuterColor", Layer.TurnedOuterColor);
            VfxEffect.SetValue("Nearer", new Vector4(Layer.Nearer, 0, 0, 0));
            VfxEffect.ApplyTechnique(GetTechniqueName(Layer.Kind));
            if (Layer.Flock != null)
            {
                Layer.Flock.Draw(Device);
                return;
            }

            Device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, Layer.ArrayVertex, 0, Layer.VertexCount, Layer.ArrayIndex, 0, Layer.TriangleCount);
        }

        private static string GetTechniqueName(StageVfxLayer.Kinds Kind)
        {
            // They only have their own shape.
            if (Kind == StageVfxLayer.Kinds.Streak || Kind == StageVfxLayer.Kinds.Trail)
            {
                return "Plain";
            }

            return Kind.ToString();
        }

        /// <summary>
        /// Gives the shader what a glass shows. False when it can't be seen.
        /// </summary>
        private bool PrepareGlass(StageModel EffectModel, StageVfxLayer Layer, float LayerTime)
        {
            if (!View.TryGetScreenPlace(Layer.GetWorld(View, LayerTime, EffectModel.GetLayerWorld()).Translation, out Vector2 Center))
            {
                return false;
            }

            float Brightness = GlassBrightness;
            if (Layer.SeenPicture == null)
            {
                Brightness = 1;
                if (!CopyScene())
                {
                    return false;
                }

                Device.SamplerStates[SeenSlot] = SamplerState.LinearClamp;
            }
            else
            {
                VfxEffect.SetPicture("SeenPicture", Layer.SeenPicture);
                Device.SamplerStates[SeenSlot] = Layer.SeenWrap;
            }

            VfxEffect.SetValue("SeenBrightness", new Vector4(Brightness, 0, 0, 0));
            Vector2 Bend = Layer.GetBend(LayerTime);
            VfxEffect.SetValue("Bend", new Vector4(Center, Bend.X, Bend.Y));
            return true;
        }

        /// <summary>
        /// Draws the finished picture on the screen with the blur of the frame.
        /// </summary>
        public void DrawBlurred(Texture2D FinishedPicture)
        {
            SamplerState PreviousSampler = Device.SamplerStates[SeenSlot];
            Device.RasterizerState = RasterizerState.CullNone;
            Device.DepthStencilState = DepthStencilState.None;
            Device.SamplerStates[SeenSlot] = SamplerState.LinearClamp;
            // The finished picture has all its light.
            VfxEffect.SetValue("DrawnLight", Vector4.One);
            VfxEffect.SetPicture("SeenPicture", FinishedPicture);
            Device.BlendState = BlendState.Opaque;
            DrawCorners("SceneCopy");
            Device.BlendState = Over;
            VfxEffect.SetValue("BlurColor", BlurColor);
            VfxEffect.SetValue("BlurCenter", new Vector4(BlurCenter, Device.Viewport.AspectRatio));
            VfxEffect.SetValue("BlurRing", BlurRing);
            DrawCorners("Blur");
            VfxEffect.SetPicture("SeenPicture", null);
            Device.Textures[SeenSlot] = null;
            Device.SamplerStates[SeenSlot] = PreviousSampler;
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullCounterClockwise;
        }

        private void DrawAura(StageModel EffectModel, StageVfxLayer Layer, int EffectTime, float LayerTime, float Opacity)
        {
            StageModel Carrier = EffectModel.Holder;
            if (Carrier == null || Carrier.LentCharacter.Opacity <= 0)
            {
                return;
            }

            if (Layer.Coat.ShowsScene && !CopySizedScene())
            {
                return;
            }

            Vector4 AuraColor = Layer.GetColor(EffectTime, LayerTime);
            AuraColor.W *= Opacity;
            Vector2 UvStart = Layer.MoveUv(LayerTime, Vector2.Zero);
            Vector2 UvAcross = Layer.MoveUv(LayerTime, Vector2.UnitX) - UvStart;
            Vector2 UvDown = Layer.MoveUv(LayerTime, Vector2.UnitY) - UvStart;
            Carrier.ApplyPose(AuraEffect);
            AuraEffect.SetValue("ViewProjection", View.ViewProjection);
            AuraEffect.SetValue("CameraPosition", new Vector4(View.CameraPosition, 1));
            AuraEffect.SetValue("AuraColor", AuraColor);
            AuraEffect.SetValue("AuraRim", Layer.AuraRim);
            AuraEffect.SetValue("AuraInnerColor", Layer.AuraInnerColor);
            AuraEffect.SetValue("AuraOuterColor", Layer.AuraOuterColor);
            AuraEffect.SetValue("AuraShape", new Vector4(Layer.AuraSwell, Layer.Nearer, UvStart.X, UvStart.Y));
            AuraEffect.SetValue("AuraUv", new Vector4(UvAcross, UvDown.X, UvDown.Y));
            AuraEffect.SetPicture("ColorPicture", Layer.ColorPicture);
            if (Layer.Coat.IsPushed)
            {
                Vector2 PushStart = Layer.MovePushUv(LayerTime, Vector2.Zero);
                Vector2 PushAcross = Layer.MovePushUv(LayerTime, Vector2.UnitX) - PushStart;
                Vector2 PushDown = Layer.MovePushUv(LayerTime, Vector2.UnitY) - PushStart;
                AuraEffect.SetValue("PushStart", new Vector4(PushStart, 0, 0));
                AuraEffect.SetValue("PushUv", new Vector4(PushAcross, PushDown.X, PushDown.Y));
            }

            Layer.Coat.Apply(AuraEffect, Layer, LayerTime);
            Device.BlendState = Layer.Blending;
            Device.RasterizerState = Layer.Side;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            foreach (StageModelPart CarrierPart in Carrier.ListPart)
            {
                if (Layer.Coat.Covers(Carrier, CarrierPart) && Carrier.GetOpacity(CarrierPart.DrawMaterial) > 0)
                {
                    AuraEffect.ApplyTechnique(Layer.Coat.TechniqueName);
                    CarrierPart.Draw();
                }
            }
        }

        /// <summary>
        /// Gives the shader the scene as it is now. False when the scene is drawn straight on the screen, which can't be read.
        /// </summary>
        private bool CopyScene()
        {
            if (!CopyScene(ref SceneCopy, false))
            {
                return false;
            }

            VfxEffect.SetPicture("SeenPicture", SceneCopy);
            return true;
        }

        private bool CopySizedScene()
        {
            AuraEffect.SetPicture("ScenePicture", null);
            if (!CopyScene(ref SizedSceneCopy, true))
            {
                return false;
            }

            AuraEffect.SetPicture("ScenePicture", SizedSceneCopy);
            return true;
        }

        private bool CopyScene(ref RenderTarget2D Copy, bool HasSizes)
        {
            RenderTargetBinding[] ArrayStageTarget = Device.GetRenderTargets();
            if (ArrayStageTarget.Length == 0)
            {
                return false;
            }

            Viewport StageViewport = Device.Viewport;
            RenderTarget2D StageTarget = (RenderTarget2D)ArrayStageTarget[0].RenderTarget;
            if (Copy == null || Copy.Width != StageTarget.Width || Copy.Height != StageTarget.Height)
            {
                if (Copy != null)
                {
                    Copy.Dispose();
                }

                Copy = new RenderTarget2D(Device, StageTarget.Width, StageTarget.Height, HasSizes, SurfaceFormat.HalfVector4, DepthFormat.None);
            }

            VfxEffect.SetPicture("SeenPicture", null);
            for (int S = 0; S < SlotCount; S++)
            {
                Device.Textures[S] = null;
            }

            Device.SetRenderTarget(Copy);
            Device.BlendState = BlendState.Opaque;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.DepthStencilState = DepthStencilState.None;
            Device.SamplerStates[SeenSlot] = SamplerState.PointClamp;
            VfxEffect.SetPicture("SeenPicture", StageTarget);
            DrawCorners("SceneCopy");
            Device.Textures[SeenSlot] = null;
            Device.SetRenderTargets(ArrayStageTarget);
            Device.Viewport = StageViewport;
            return true;
        }

        private void DrawCorners(string TechniqueName)
        {
            VfxEffect.ApplyTechnique(TechniqueName);
            Device.DrawUserPrimitives(PrimitiveType.TriangleStrip, ArrayCorner, 0, 2);
        }

        private void DisposeSceneCopies()
        {
            if (SceneCopy != null)
            {
                SceneCopy.Dispose();
            }

            if (SizedSceneCopy != null)
            {
                SizedSceneCopy.Dispose();
            }
        }

        public void Dispose()
        {
            DisposeSceneCopies();
            VfxEffect.Dispose();
            AuraEffect.Dispose();
        }
    }
}
