using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Draws a scenery placed in a world with the Scenery Material shader, which runs each primitive's material graph, in two parts so that the game
    /// draws its own scene between them. DrawOpaque draws the planar reflections the materials read, then the opaque and masked primitives into the
    /// game's colour target and, in the scene depth target, their view depth. DrawBlended then draws the translucent, additive and modulated ones over
    /// them without writing depth, sorted as the original sorts them, reading the scene depth. An instance outside the view is skipped.
    /// A material reading DestColor reads a copy of the scene taken before the blended primitives, as the original resolves its scene colour then.
    /// The blended primitives with a distortion are then drawn again, showing a copy of the scene taken after the blended ones, shifted by their distortion,
    /// as the original's distortion accumulation and apply passes do after its translucency.
    /// Every pixel is seen through the scenery's height fog.
    /// glTF's front faces turn counter-clockwise, and a placement that mirrors turns them the other way.
    /// The graph works in the scenery's axes and units, so the camera is taken there and the view's depth is scaled to them.
    /// An instance is lit by its light map, a vertex light map drawn as a second vertex stream, else by the scenery's lights, else by white light.
    /// The material graph's light vector points toward the brightest of the scenery's lights, or up without one.
    /// A terrain layer is drawn with its weights as a second vertex stream; the layers after its terrain's first add themselves over it, on its depth.
    /// The colours are drawn linear, into a target the game raises to its display gamma once its scene is whole.
    /// The SpeedTrees are drawn after the opaque instances of each view, as the original draws them, their wind moved once a frame by the material clock.
    /// The particle systems' sprites, trails and meshes are drawn with the blended primitives, each system placed among those of the sorted pass by its depth.
    /// The instances a game places are drawn with the scenery's, each with the colour its materials' VertexColor reads and the values it gives
    /// their parameters, which take the place of the steps that hold them.
    /// </summary>
    public sealed class SceneryDrawer
    {
        /// <summary>
        /// The part of the scene a primitive is drawn in, which sets how it blends: opaque, blended as its material says, or its distortion, which replaces the scene.
        /// </summary>
        private enum DrawnParts { Opaque, Blended, Distortion }

        private const int MaterialSlotCount = 8;
        private const int EnvironmentSlot = 8;
        private const int FirstLightMapSlot = 9;
        private const int LightMapCoefficientCount = 3;
        private const int MapLightCount = 2;
        private const float NoLightMap = 0f;
        private const float VertexLightMap = 1f;
        private const float TextureLightMap = 2f;
        private const int SceneDepthSlot = 12;
        private const int ReflectionSlot = 13;
        private const int SceneColorSlot = 14;

        /// <summary>
        /// The scene depth where nothing opaque was drawn, past any view.
        /// </summary>
        private const float NoSceneDepth = 10000000f;

        /// <summary>
        /// Takes a point or direction of Unreal's Z-up space to the scenery's axes, which swap Y and Z, as a row times the matrix.
        /// </summary>
        private static readonly Matrix UnrealToScenery = new Matrix(1f, 0f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 0f, 1f);

        /// <summary>
        /// Blends by the source's alpha.
        /// </summary>
        private static readonly BlendState Translucent;

        /// <summary>
        /// Adds the source's colour, which the shader has multiplied by its opacity.
        /// </summary>
        private static readonly BlendState Additive;

        /// <summary>
        /// Multiplies the target's colour by the source's.
        /// </summary>
        private static readonly BlendState Modulate;

        /// <summary>
        /// Adds a terrain layer's colour, which the shader has multiplied by its weight, and keeps the target's alpha and the scene depth.
        /// </summary>
        private static readonly BlendState AddLayer;

        private readonly GraphicsDevice GraphicsDevice;
        private readonly Effect MaterialEffect;
        private readonly EffectTechnique MaterialTechnique;
        private readonly EffectTechnique VertexLightMapTechnique;
        private readonly EffectTechnique TerrainLayerTechnique;
        private readonly EffectTechnique ParticleSpriteTechnique;
        private readonly EffectParameter MeshToSceneryParameter;
        private readonly EffectParameter MeshNormalToSceneryParameter;
        private readonly EffectParameter MeshVertexColorParameter;
        private readonly EffectParameter SceneryToClipParameter;
        private readonly EffectParameter SceneryCameraPositionParameter;
        private readonly EffectParameter SceneryLightDirectionParameter;
        private readonly EffectParameter SceneryDepthScaleParameter;
        private readonly EffectParameter MaterialTimeParameter;
        private readonly EffectParameter StepCodesParameter;
        private readonly EffectParameter StepValuesParameter;
        private readonly EffectParameter StepCountParameter;
        private readonly EffectParameter OutputRegistersParameter;
        private readonly EffectParameter BlendKindParameter;
        private readonly EffectParameter IsUnlitParameter;
        private readonly EffectParameter OpacityMaskClipValueParameter;
        private readonly EffectParameter EnvironmentTextureParameter;
        private readonly EffectParameter[] ArrayMaterialTextureParameter;
        private readonly EffectParameter SpecularRegistersParameter;
        private readonly EffectParameter TwoSidedLightingRegistersParameter;
        private readonly EffectParameter NormalRegisterParameter;
        private readonly EffectParameter LightMapKindParameter;
        private readonly EffectParameter LightMapScalesParameter;
        private readonly EffectParameter LightMapCoordinateSetParameter;
        private readonly EffectParameter LightMapCoordinateTransformParameter;
        private readonly EffectParameter[] ArrayLightMapTextureParameter;
        private readonly EffectParameter HasMapLightsParameter;
        private readonly EffectParameter MapLightDirectionsParameter;
        private readonly EffectParameter MapLightColorsParameter;
        private readonly EffectParameter SkyUpperColorParameter;
        private readonly EffectParameter SkyLowerColorParameter;
        private readonly EffectParameter HasSceneDepthParameter;
        private readonly EffectParameter SceneDepthTextureParameter;
        private readonly EffectParameter ReflectionTextureParameter;
        private readonly EffectParameter SceneColorTextureParameter;
        private readonly EffectParameter DistortionRegisterParameter;
        private readonly EffectParameter IsDistortionPassParameter;
        private readonly SceneryFogParameters FogParameters;
        private readonly VertexBufferBinding[] ArraySecondStreamBinding;
        private readonly RenderTargetBinding[] ArraySceneTargetBinding;
        private readonly List<SceneryBlendedPrimitive> ListBlendedPrimitive;
        private readonly ScenerySpeedTreeParameters SpeedTreeParameters;
        private readonly DynamicVertexBuffer BillboardVertices;
        private readonly ScenerySpeedTreeVertex[] ArrayBillboardVertex;
        private readonly SceneryParticleSprites ParticleSprites;

        /// <summary>
        /// Copies the game's colour target into the scene colour the materials read.
        /// </summary>
        private readonly SpriteBatch SceneColorCopier;

        /// <summary>
        /// The steps' values of a material whose parameters an instance sets.
        /// </summary>
        private readonly Vector4[] ArraySetStepValue;
        private float MaterialTime;
        private SceneryMaterial AppliedMaterial;
        private SceneryInstance AppliedInstance;

        static SceneryDrawer()
        {
            Translucent = new BlendState();
            Translucent.ColorSourceBlend = Blend.SourceAlpha;
            Translucent.AlphaSourceBlend = Blend.One;
            Translucent.ColorDestinationBlend = Blend.InverseSourceAlpha;
            Translucent.AlphaDestinationBlend = Blend.InverseSourceAlpha;
            Additive = new BlendState();
            Additive.ColorSourceBlend = Blend.One;
            Additive.AlphaSourceBlend = Blend.Zero;
            Additive.ColorDestinationBlend = Blend.One;
            Additive.AlphaDestinationBlend = Blend.One;
            Modulate = new BlendState();
            Modulate.ColorSourceBlend = Blend.DestinationColor;
            Modulate.AlphaSourceBlend = Blend.Zero;
            Modulate.ColorDestinationBlend = Blend.Zero;
            Modulate.AlphaDestinationBlend = Blend.One;
            AddLayer = new BlendState();
            AddLayer.ColorSourceBlend = Blend.One;
            AddLayer.AlphaSourceBlend = Blend.Zero;
            AddLayer.ColorDestinationBlend = Blend.One;
            AddLayer.AlphaDestinationBlend = Blend.One;
            AddLayer.IndependentBlendEnable = true;
            AddLayer[1].ColorWriteChannels = ColorWriteChannels.None;
        }

        public SceneryDrawer(GraphicsDevice GraphicsDevice, Effect MaterialEffect)
        {
            this.GraphicsDevice = GraphicsDevice;
            this.MaterialEffect = MaterialEffect;
            MaterialTechnique = MaterialEffect.Techniques["Material"];
            VertexLightMapTechnique = MaterialEffect.Techniques["VertexLightMap"];
            TerrainLayerTechnique = MaterialEffect.Techniques["TerrainLayer"];
            ParticleSpriteTechnique = MaterialEffect.Techniques["ParticleSprite"];
            MeshToSceneryParameter = MaterialEffect.Parameters["MeshToScenery"];
            MeshNormalToSceneryParameter = MaterialEffect.Parameters["MeshNormalToScenery"];
            MeshVertexColorParameter = MaterialEffect.Parameters["MeshVertexColor"];
            SceneryToClipParameter = MaterialEffect.Parameters["SceneryToClip"];
            SceneryCameraPositionParameter = MaterialEffect.Parameters["SceneryCameraPosition"];
            SceneryLightDirectionParameter = MaterialEffect.Parameters["SceneryLightDirection"];
            SceneryDepthScaleParameter = MaterialEffect.Parameters["SceneryDepthScale"];
            MaterialTimeParameter = MaterialEffect.Parameters["MaterialTime"];
            StepCodesParameter = MaterialEffect.Parameters["StepCodes"];
            StepValuesParameter = MaterialEffect.Parameters["StepValues"];
            StepCountParameter = MaterialEffect.Parameters["StepCount"];
            OutputRegistersParameter = MaterialEffect.Parameters["OutputRegisters"];
            BlendKindParameter = MaterialEffect.Parameters["BlendKind"];
            IsUnlitParameter = MaterialEffect.Parameters["IsUnlit"];
            OpacityMaskClipValueParameter = MaterialEffect.Parameters["OpacityMaskClipValue"];
            EnvironmentTextureParameter = MaterialEffect.Parameters["EnvironmentTexture"];
            ArrayMaterialTextureParameter = new EffectParameter[MaterialSlotCount];
            for (int S = 0; S < MaterialSlotCount; S++)
            {
                ArrayMaterialTextureParameter[S] = MaterialEffect.Parameters["Material" + S + "Texture"];
            }

            SpecularRegistersParameter = MaterialEffect.Parameters["SpecularRegisters"];
            TwoSidedLightingRegistersParameter = MaterialEffect.Parameters["TwoSidedLightingRegisters"];
            NormalRegisterParameter = MaterialEffect.Parameters["NormalRegister"];
            LightMapKindParameter = MaterialEffect.Parameters["LightMapKind"];
            LightMapScalesParameter = MaterialEffect.Parameters["LightMapScales"];
            LightMapCoordinateSetParameter = MaterialEffect.Parameters["LightMapCoordinateSet"];
            LightMapCoordinateTransformParameter = MaterialEffect.Parameters["LightMapCoordinateTransform"];
            ArrayLightMapTextureParameter = new EffectParameter[LightMapCoefficientCount];
            for (int C = 0; C < LightMapCoefficientCount; C++)
            {
                ArrayLightMapTextureParameter[C] = MaterialEffect.Parameters["LightMap" + C + "Texture"];
            }

            HasMapLightsParameter = MaterialEffect.Parameters["HasMapLights"];
            MapLightDirectionsParameter = MaterialEffect.Parameters["MapLightDirections"];
            MapLightColorsParameter = MaterialEffect.Parameters["MapLightColors"];
            SkyUpperColorParameter = MaterialEffect.Parameters["SkyUpperColor"];
            SkyLowerColorParameter = MaterialEffect.Parameters["SkyLowerColor"];
            HasSceneDepthParameter = MaterialEffect.Parameters["HasSceneDepth"];
            SceneDepthTextureParameter = MaterialEffect.Parameters["SceneDepthTexture"];
            ReflectionTextureParameter = MaterialEffect.Parameters["ReflectionTexture"];
            SceneColorTextureParameter = MaterialEffect.Parameters["SceneColorTexture"];
            DistortionRegisterParameter = MaterialEffect.Parameters["DistortionRegister"];
            IsDistortionPassParameter = MaterialEffect.Parameters["IsDistortionPass"];
            FogParameters = new SceneryFogParameters(MaterialEffect);
            ArraySecondStreamBinding = new VertexBufferBinding[2];
            ArraySceneTargetBinding = new RenderTargetBinding[2];
            ListBlendedPrimitive = new List<SceneryBlendedPrimitive>();
            SpeedTreeParameters = new ScenerySpeedTreeParameters(MaterialEffect);
            ArrayBillboardVertex = new ScenerySpeedTreeVertex[ScenerySpeedTreeModel.BillboardVertexCount];
            BillboardVertices = new DynamicVertexBuffer(GraphicsDevice, ScenerySpeedTreeVertex.Declaration, ArrayBillboardVertex.Length, BufferUsage.WriteOnly);
            ParticleSprites = new SceneryParticleSprites(GraphicsDevice);
            SceneColorCopier = new SpriteBatch(GraphicsDevice);
            ArraySetStepValue = new Vector4[SceneryMaterialGraph.MaxStepCount];
        }

        /// <summary>
        /// Moves the clock the materials pan, rotate and pulse by.
        /// </summary>
        public void AdvanceTime(float ElapsedSeconds)
        {
            MaterialTime += ElapsedSeconds;
        }

        /// <summary>
        /// Draws the reflections the materials read, then the opaque primitives into ColorTarget, which keeps what was drawn in it and its depth,
        /// and their view depth in the scenery's units into DepthTarget, a single-channel target of the same size that keeps its contents.
        /// It leaves ColorTarget alone bound.
        /// </summary>
        public void DrawOpaque(SceneryModel DrawnScenery, Matrix View, Matrix Projection, Matrix SceneryToWorld, RenderTarget2D ColorTarget, RenderTarget2D DepthTarget)
        {
            ApplyScene(DrawnScenery, SceneryToWorld);
            foreach (ScenerySpeedTreeModel ActiveModel in DrawnScenery.ListSpeedTreeModel)
            {
                ActiveModel.UpdateWind(MaterialTime);
            }

            Vector3 SceneryCameraPosition = GetSceneryCameraPosition(View, SceneryToWorld);
            foreach (SceneryReflection ActiveReflection in DrawnScenery.ListReflection)
            {
                if (ActiveReflection.IsRead)
                {
                    DrawReflection(DrawnScenery, ActiveReflection, View, Projection, SceneryToWorld, SceneryCameraPosition);
                }
            }

            ReleaseSceneTextures();
            GraphicsDevice.SetRenderTarget(DepthTarget);
            GraphicsDevice.Clear(ClearOptions.Target, new Vector4(NoSceneDepth), 1f, 0);
            ArraySceneTargetBinding[0] = new RenderTargetBinding(ColorTarget);
            ArraySceneTargetBinding[1] = new RenderTargetBinding(DepthTarget);
            GraphicsDevice.SetRenderTargets(ArraySceneTargetBinding);
            ApplyView(DrawnScenery.ListFogLayer, SceneryToWorld * View * Projection, SceneryCameraPosition);
            DrawOpaqueInstances(DrawnScenery, new BoundingFrustum(View * Projection), SceneryToWorld, View, null);
            GraphicsDevice.SetRenderTarget(ColorTarget);
            GraphicsDevice.BlendState = BlendState.Opaque;
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
        }

        /// <summary>
        /// Draws the blended primitives over ColorTarget, bound, reading the scene depth DrawOpaque wrote, then their distortion. SceneColorTarget,
        /// of ColorTarget's size and format, receives the copies of the scene they read. It leaves ColorTarget bound.
        /// </summary>
        public void DrawBlended(SceneryModel DrawnScenery, Matrix View, Matrix Projection, Matrix SceneryToWorld, RenderTarget2D ColorTarget, Texture2D SceneDepth,
            RenderTarget2D SceneColorTarget)
        {
            ApplyScene(DrawnScenery, SceneryToWorld);
            ApplyView(DrawnScenery.ListFogLayer, SceneryToWorld * View * Projection, GetSceneryCameraPosition(View, SceneryToWorld));
            SortBlendedPrimitives(DrawnScenery, new BoundingFrustum(View * Projection), SceneryToWorld, View, null);
            List<SceneryParticleSpriteBatch> ListSpriteBatch = GetSpriteBatches(DrawnScenery, SceneryToWorld * View, null);
            if (ReadsSceneColor(ListSpriteBatch))
            {
                CopySceneColor(ColorTarget, SceneColorTarget);
            }

            HasSceneDepthParameter.SetValue(1f);
            SceneDepthTextureParameter.SetValue(SceneDepth);
            SceneColorTextureParameter.SetValue(SceneColorTarget);
            DrawSortedPrimitives(ListSpriteBatch, SceneryToWorld);
            if (HasDistortion(ListSpriteBatch))
            {
                ReleaseSceneTextures();
                CopySceneColor(ColorTarget, SceneColorTarget);
                SceneColorTextureParameter.SetValue(SceneColorTarget);
                DrawDistortion(ListSpriteBatch, SceneryToWorld);
            }

            ReleaseSceneTextures();
            GraphicsDevice.BlendState = BlendState.Opaque;
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
        }

        /// <summary>
        /// Copies what ColorTarget holds into SceneColorTarget and binds ColorTarget again, in the same viewport. The sprite batch changes the first
        /// texture slot's sampler, so the next material is applied again.
        /// </summary>
        private void CopySceneColor(RenderTarget2D ColorTarget, RenderTarget2D SceneColorTarget)
        {
            Viewport SceneViewport = GraphicsDevice.Viewport;
            GraphicsDevice.SetRenderTarget(SceneColorTarget);
            SceneColorCopier.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
            SceneColorCopier.Draw(ColorTarget, Vector2.Zero, Color.White);
            SceneColorCopier.End();
            GraphicsDevice.SetRenderTarget(ColorTarget);
            GraphicsDevice.Viewport = SceneViewport;
            GraphicsDevice.SamplerStates[SceneColorSlot] = SamplerState.PointClamp;
            AppliedMaterial = null;
        }

        /// <summary>
        /// Whether a blended primitive in view or a sprite emitter reads the scene's colour behind it.
        /// </summary>
        private bool ReadsSceneColor(List<SceneryParticleSpriteBatch> ListSpriteBatch)
        {
            foreach (SceneryBlendedPrimitive SortedPrimitive in ListBlendedPrimitive)
            {
                if (GetPrimitiveMaterial(SortedPrimitive).Graph.ReadsSceneColor)
                {
                    return true;
                }
            }

            foreach (SceneryParticleSpriteBatch ActiveBatch in ListSpriteBatch)
            {
                if (ActiveBatch.Emitter.Kind != SceneryParticleEmitterTemplate.EmitterKinds.Mesh && ActiveBatch.Emitter.Material.Graph.ReadsSceneColor)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether a blended primitive in view or a sprite emitter has a distortion.
        /// </summary>
        private bool HasDistortion(List<SceneryParticleSpriteBatch> ListSpriteBatch)
        {
            foreach (SceneryBlendedPrimitive SortedPrimitive in ListBlendedPrimitive)
            {
                if (GetPrimitiveMaterial(SortedPrimitive).Graph.DistortionRegister != SceneryMaterialGraph.NotConnected)
                {
                    return true;
                }
            }

            foreach (SceneryParticleSpriteBatch ActiveBatch in ListSpriteBatch)
            {
                if (HasSpriteDistortion(ActiveBatch))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasSpriteDistortion(SceneryParticleSpriteBatch ActiveBatch)
        {
            return ActiveBatch.Emitter.Kind != SceneryParticleEmitterTemplate.EmitterKinds.Mesh && ActiveBatch.Emitter.Material.Graph.DistortionRegister != SceneryMaterialGraph.NotConnected;
        }

        private static SceneryMaterial GetPrimitiveMaterial(SceneryBlendedPrimitive SortedPrimitive)
        {
            return SortedPrimitive.Instance.Mesh.ListPrimitive[SortedPrimitive.PrimitiveIndex].Material;
        }

        /// <summary>
        /// Draws the blended primitives and sprite emitters with a distortion again, each showing the scene copied behind it, shifted by its distortion.
        /// </summary>
        private void DrawDistortion(List<SceneryParticleSpriteBatch> ListSpriteBatch, Matrix SceneryPlacement)
        {
            IsDistortionPassParameter.SetValue(1f);
            GraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
            foreach (SceneryBlendedPrimitive SortedPrimitive in ListBlendedPrimitive)
            {
                if (GetPrimitiveMaterial(SortedPrimitive).Graph.DistortionRegister != SceneryMaterialGraph.NotConnected)
                {
                    bool IsMirrored = (SortedPrimitive.Instance.MeshToScenery * SceneryPlacement).Determinant() < 0f;
                    DrawPrimitive(SortedPrimitive.Instance, SortedPrimitive.PrimitiveIndex, IsMirrored, DrawnParts.Distortion);
                }
            }

            foreach (SceneryParticleSpriteBatch ActiveBatch in ListSpriteBatch)
            {
                if (HasSpriteDistortion(ActiveBatch))
                {
                    DrawSpriteBatch(ActiveBatch, SceneryPlacement, DrawnParts.Distortion);
                }
            }

            IsDistortionPassParameter.SetValue(0f);
            AppliedMaterial = null;
        }

        private static Vector3 GetSceneryCameraPosition(Matrix View, Matrix SceneryToWorld)
        {
            return Vector3.Transform(Matrix.Invert(View).Translation, Matrix.Invert(SceneryToWorld));
        }

        /// <summary>
        /// Sets what holds for every view of the frame: the lights, the depth unit, the clock and the samplers the drawer owns.
        /// </summary>
        private void ApplyScene(SceneryModel DrawnScenery, Matrix SceneryToWorld)
        {
            ApplyLighting(DrawnScenery.Lighting);
            SceneryDepthScaleParameter.SetValue(1f / SceneryToWorld.Right.Length());
            MaterialTimeParameter.SetValue(MaterialTime);
            HasSceneDepthParameter.SetValue(0f);
            SpeedTreeParameters.ApplyVertexColorAlpha(1f);
            MeshVertexColorParameter.SetValue(Vector4.One);
            AppliedMaterial = null;
            AppliedInstance = null;
            for (int C = 0; C < LightMapCoefficientCount; C++)
            {
                GraphicsDevice.SamplerStates[FirstLightMapSlot + C] = SamplerState.LinearClamp;
            }

            GraphicsDevice.SamplerStates[SceneDepthSlot] = SamplerState.PointClamp;
            GraphicsDevice.SamplerStates[ReflectionSlot] = SamplerState.LinearClamp;
        }

        /// <summary>
        /// Sets the camera a view draws from, in the scenery's space, and the fog as seen from its height.
        /// </summary>
        private void ApplyView(List<SceneryFogLayer> ListFogLayer, Matrix SceneryToClip, Vector3 SceneryCameraPosition)
        {
            SceneryToClipParameter.SetValue(SceneryToClip);
            SceneryCameraPositionParameter.SetValue(SceneryCameraPosition);
            FogParameters.Apply(ListFogLayer, SceneryCameraPosition.Y);
        }

        /// <summary>
        /// Takes the scene depth, the reflections and the scene colour off the material shader, so that a target it read can be drawn into: the device would otherwise
        /// keep a texture it can no longer read in its slot.
        /// </summary>
        private void ReleaseSceneTextures()
        {
            Texture2D NoTexture = null;
            SceneDepthTextureParameter.SetValue(NoTexture);
            ReflectionTextureParameter.SetValue(NoTexture);
            SceneColorTextureParameter.SetValue(NoTexture);
            GraphicsDevice.Textures[SceneDepthSlot] = null;
            GraphicsDevice.Textures[ReflectionSlot] = null;
            GraphicsDevice.Textures[SceneColorSlot] = null;
            AppliedMaterial = null;
        }

        /// <summary>
        /// Draws a reflection into its target as the original's reflection capture does: the view mirrored in the plane, through the same projection,
        /// so that a material finds at its own screen position what it reflects. The projection's near plane is moved onto the mirror's plane, which cuts
        /// away what lies under it. A reflection seen from under its plane or out of its range keeps what it last drew, or its clear colour.
        /// </summary>
        private void DrawReflection(SceneryModel DrawnScenery, SceneryReflection DrawnReflection, Matrix View, Matrix Projection, Matrix SceneryToWorld,
            Vector3 SceneryCameraPosition)
        {
            float CameraHeight = Vector3.Dot(DrawnReflection.PlaneNormal, SceneryCameraPosition) - DrawnReflection.PlaneDistance;
            bool IsInRange = DrawnReflection.MaxUpdateDistance <= 0f || Vector3.Distance(SceneryCameraPosition, DrawnReflection.Location) <= DrawnReflection.MaxUpdateDistance;
            bool IsUpdated = CameraHeight > 0f && IsInRange;
            if (!IsUpdated && DrawnReflection.HasContents)
            {
                return;
            }

            ReleaseSceneTextures();
            GraphicsDevice.SetRenderTarget(DrawnReflection.Target);
            GraphicsDevice.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, new Vector4(DrawnReflection.ClearColor, 1f), 1f, 0);
            DrawnReflection.HasContents = true;
            if (!IsUpdated)
            {
                return;
            }

            Vector4 MirrorPlane = new Vector4(DrawnReflection.PlaneNormal, -DrawnReflection.PlaneDistance);
            Matrix Mirror = Matrix.CreateReflection(new Plane(MirrorPlane));
            Matrix MirroredSceneryToWorld = Mirror * SceneryToWorld;
            Matrix ClippedProjection = SceneryMirrorProjection.CreateClippedProjection(Projection, MirroredSceneryToWorld * View, MirrorPlane);
            ApplyView(DrawnScenery.ListFogLayer, MirroredSceneryToWorld * View * ClippedProjection, Vector3.Transform(SceneryCameraPosition, Mirror));
            BoundingFrustum ViewFrustum = new BoundingFrustum(View * Projection);
            DrawOpaqueInstances(DrawnScenery, ViewFrustum, MirroredSceneryToWorld, View, DrawnReflection);
            DrawBlendedInstances(DrawnScenery, ViewFrustum, MirroredSceneryToWorld, View, DrawnReflection);
        }

        /// <summary>
        /// Sets the scenery's first directional lights and its sky, which reach what has no light map. A light left out gives no light.
        /// </summary>
        private void ApplyLighting(SceneryLighting Lighting)
        {
            Vector3 LightDirection = Vector3.Up;
            if (Lighting == null)
            {
                HasMapLightsParameter.SetValue(0f);
                SceneryLightDirectionParameter.SetValue(LightDirection);
                return;
            }

            Vector3[] ArrayDirection = new Vector3[MapLightCount];
            Vector3[] ArrayColor = new Vector3[MapLightCount];
            float BrightestLight = 0f;
            for (int L = 0; L < MapLightCount && L < Lighting.ListDirectionalLight.Count; L++)
            {
                SceneryDirectionalLight ActiveLight = Lighting.ListDirectionalLight[L];
                ArrayDirection[L] = ActiveLight.Direction;
                ArrayColor[L] = ActiveLight.Color;
                float LightBrightness = ActiveLight.Color.X + ActiveLight.Color.Y + ActiveLight.Color.Z;
                if (LightBrightness > BrightestLight)
                {
                    BrightestLight = LightBrightness;
                    LightDirection = ActiveLight.Direction;
                }
            }

            HasMapLightsParameter.SetValue(1f);
            MapLightDirectionsParameter.SetValue(ArrayDirection);
            MapLightColorsParameter.SetValue(ArrayColor);
            SkyUpperColorParameter.SetValue(Lighting.SkyUpperColor);
            SkyLowerColorParameter.SetValue(Lighting.SkyLowerColor);
            SceneryLightDirectionParameter.SetValue(LightDirection);
        }

        /// <summary>
        /// Draws the opaque primitives of the instances in view, then the trees, in a view of the scenery placed by SceneryPlacement, the reflection drawn or null.
        /// </summary>
        private void DrawOpaqueInstances(SceneryModel DrawnScenery, BoundingFrustum ViewFrustum, Matrix SceneryPlacement, Matrix View, SceneryReflection DrawnReflection)
        {
            Vector3 SceneryCameraPosition = Matrix.Invert(SceneryPlacement * View).Translation;
            foreach (SceneryInstance ActiveInstance in DrawnScenery.ListInstance)
            {
                DrawOpaqueInstance(ActiveInstance, ViewFrustum, SceneryPlacement, SceneryCameraPosition, DrawnReflection);
            }

            foreach (SceneryInstance ActiveInstance in DrawnScenery.ListPlacedInstance)
            {
                DrawOpaqueInstance(ActiveInstance, ViewFrustum, SceneryPlacement, SceneryCameraPosition, DrawnReflection);
            }

            if (DrawnScenery.ListSpeedTree.Count > 0)
            {
                DrawSpeedTrees(DrawnScenery, SceneryPlacement, View, DrawnReflection != null);
            }
        }

        private void DrawOpaqueInstance(SceneryInstance ActiveInstance, BoundingFrustum ViewFrustum, Matrix SceneryPlacement, Vector3 SceneryCameraPosition,
            SceneryReflection DrawnReflection)
        {
            Matrix InstanceToWorld = ActiveInstance.MeshToScenery * SceneryPlacement;
            if (ActiveInstance.IsCulledFrom(SceneryCameraPosition) || !ViewFrustum.Intersects(ActiveInstance.Mesh.Bounds.Transform(InstanceToWorld)))
            {
                return;
            }

            bool IsMirrored = InstanceToWorld.Determinant() < 0f;
            List<SceneryPrimitive> ListPrimitive = ActiveInstance.Mesh.ListPrimitive;
            for (int P = 0; P < ListPrimitive.Count; P++)
            {
                if (!IsBlended(ListPrimitive[P].Material) && IsShownIn(ListPrimitive[P], DrawnReflection))
                {
                    DrawPrimitive(ActiveInstance, P, IsMirrored, DrawnParts.Opaque);
                }
            }
        }

        /// <summary>
        /// Draws each tree as the original does: its leaf cards and leaf meshes at the first leaf level and, while it fades into the next, at the second,
        /// then its fronds and its branches, each at the level and alpha test the camera's distance gives, then its billboards while the level fades them in.
        /// The camera is taken into the scenery's space, mirrored there for a reflection, then into Unreal's, where the original turns the trees.
        /// Its right is taken from its up and forward, whatever the handedness of the scenery's placement: up cross forward, as the original's right is
        /// in Unreal's axes, and for a reflection the real camera's right mirrored, which the mirror turns into forward cross up.
        /// </summary>
        private void DrawSpeedTrees(SceneryModel DrawnScenery, Matrix SceneryPlacement, Matrix View, bool IsReflection)
        {
            Matrix CameraToScenery = Matrix.Invert(SceneryPlacement * View);
            Vector3 CameraUp = ToUnreal(Vector3.Normalize(CameraToScenery.Up));
            Vector3 CameraForward = ToUnreal(Vector3.Normalize(CameraToScenery.Forward));
            Vector3 CameraRight = Vector3.Cross(CameraUp, CameraForward);
            if (IsReflection)
            {
                CameraRight = -CameraRight;
            }

            Vector3 CameraPosition = ToUnreal(CameraToScenery.Translation);
            SpeedTreeParameters.ApplyCamera(CameraRight, CameraUp, CameraForward);
            GraphicsDevice.BlendState = BlendState.Opaque;
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            foreach (ScenerySpeedTree ActiveTree in DrawnScenery.ListSpeedTree)
            {
                if (ActiveTree.IsCulledFrom(CameraToScenery.Translation))
                {
                    continue;
                }

                SpeedTreeLodValues LodValues = ActiveTree.GetLodValues(CameraPosition);
                bool IsMirrored = (ActiveTree.TreeToScenery * SceneryPlacement).Determinant() < 0f;
                SpeedTreeParameters.ApplyTree(ActiveTree);
                if (LodValues.FirstLeafLevel != SpeedTreeLodValues.NoLevel)
                {
                    DrawSpeedTreePart(DrawnScenery, ActiveTree, ActiveTree.LeafCards, LodValues.FirstLeafLevel, LodValues.FirstLeafAlphaTest, IsMirrored);
                    DrawSpeedTreePart(DrawnScenery, ActiveTree, ActiveTree.LeafCards, LodValues.SecondLeafLevel, LodValues.SecondLeafAlphaTest, IsMirrored);
                    DrawSpeedTreePart(DrawnScenery, ActiveTree, ActiveTree.MeshLeaves, LodValues.FirstLeafLevel, LodValues.FirstLeafAlphaTest, IsMirrored);
                    DrawSpeedTreePart(DrawnScenery, ActiveTree, ActiveTree.MeshLeaves, LodValues.SecondLeafLevel, LodValues.SecondLeafAlphaTest, IsMirrored);
                }

                DrawSpeedTreePart(DrawnScenery, ActiveTree, ActiveTree.Fronds, LodValues.FrondLevel, LodValues.FrondAlphaTest, IsMirrored);
                DrawSpeedTreePart(DrawnScenery, ActiveTree, ActiveTree.Branches, LodValues.BranchLevel, LodValues.BranchAlphaTest, IsMirrored);
                if (ActiveTree.Billboards != null && LodValues.BillboardFade > 0f)
                {
                    DrawSpeedTreeBillboards(DrawnScenery, ActiveTree, CameraForward, IsMirrored);
                }
            }

            SpeedTreeParameters.ApplyVertexColorAlpha(1f);
            AppliedInstance = null;
        }

        /// <summary>
        /// Draws a tree's billboards: the images picked for the camera's direction are written into the billboard vertices, the first drawn
        /// at its alpha test, the second only while it is not hidden. No tree of the original has the horizontal billboard the third range would draw.
        /// </summary>
        private void DrawSpeedTreeBillboards(SceneryModel DrawnScenery, ScenerySpeedTree ActiveTree, Vector3 CameraForward, bool IsMirrored)
        {
            List<SpeedTreeBillboardImage> ListImage = ActiveTree.GetBillboardImages(CameraForward);
            if (ListImage.Count == 0)
            {
                return;
            }

            for (int I = 0; I < ListImage.Count; I++)
            {
                SpeedTreeVertex[] ArrayImageVertex = ListImage[I].ArrayVertex;
                for (int C = 0; C < ArrayImageVertex.Length; C++)
                {
                    ArrayBillboardVertex[I * ArrayImageVertex.Length + C] = ScenerySpeedTreeVertex.Create(ArrayImageVertex[C]);
                }
            }

            BillboardVertices.SetData(ArrayBillboardVertex, 0, ArrayBillboardVertex.Length, SetDataOptions.Discard);
            DrawSpeedTreePart(DrawnScenery, ActiveTree, ActiveTree.Billboards, 0, ListImage[0].AlphaTest, IsMirrored);
            if (ListImage.Count > 1 && ListImage[1].AlphaTest < ScenerySpeedTreeModel.HiddenAlphaTest)
            {
                DrawSpeedTreePart(DrawnScenery, ActiveTree, ActiveTree.Billboards, 1, ListImage[1].AlphaTest, IsMirrored);
            }
        }

        /// <summary>
        /// Draws a tree part's range at a level of detail, with its light map or, without one, the scenery's lights; the vertex colour's alpha
        /// carries the level's alpha adjustment to the material. A part the tree does not draw, or a level it has none for, draws nothing.
        /// </summary>
        private void DrawSpeedTreePart(SceneryModel DrawnScenery, ScenerySpeedTree ActiveTree, ScenerySpeedTreePart ActivePart, int Level, float AlphaTest, bool IsMirrored)
        {
            if (ActivePart == null || Level == SpeedTreeLodValues.NoLevel || Level >= ActivePart.ListRange.Count || ActivePart.ListRange[Level].TriangleCount <= 0)
            {
                return;
            }

            if (ActivePart.Material != AppliedMaterial)
            {
                ApplyMaterial(ActivePart.Material, DrawnParts.Opaque, null);
            }

            ApplyLightMap(ActivePart.LightMap);
            VertexBuffer PartLightMap = DrawnScenery.NoSpeedTreeLightMap;
            if (ActivePart.LightMap != null)
            {
                PartLightMap = ActivePart.LightMap.ListPrimitiveSamples[0];
            }

            VertexBuffer PartVertices = ActivePart.Vertices;
            if (ActivePart.Shape == ScenerySpeedTreePart.Shapes.Billboard)
            {
                PartVertices = BillboardVertices;
            }

            GraphicsDevice.RasterizerState = GetRasterizerState(ActivePart.Material, IsMirrored);
            SetVertexStreams(PartVertices, PartLightMap);
            GraphicsDevice.Indices = ActiveTree.Model.Indices;
            MaterialEffect.CurrentTechnique = SpeedTreeParameters.GetTechnique(ActivePart.Shape);
            SpeedTreeParameters.ApplyVertexColorAlpha(ScenerySpeedTreeModel.GetAlphaAdjustment(AlphaTest));
            SpeedTreeDrawRange LevelRange = ActivePart.ListRange[Level];
            foreach (EffectPass ActivePass in MaterialEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                GraphicsDevice.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, LevelRange.FirstIndex, LevelRange.TriangleCount);
            }
        }

        /// <summary>
        /// A vector of the scenery's axes in Unreal's, which swap Y and Z.
        /// </summary>
        private static Vector3 ToUnreal(Vector3 SceneryVector)
        {
            return new Vector3(SceneryVector.X, SceneryVector.Z, SceneryVector.Y);
        }

        /// <summary>
        /// Draws the blended primitives of the instances in view in the order of SceneryBlendedPrimitive, deepest first in the view.
        /// </summary>
        private void DrawBlendedInstances(SceneryModel DrawnScenery, BoundingFrustum ViewFrustum, Matrix SceneryPlacement, Matrix View, SceneryReflection DrawnReflection)
        {
            SortBlendedPrimitives(DrawnScenery, ViewFrustum, SceneryPlacement, View, DrawnReflection);
            DrawSortedPrimitives(GetSpriteBatches(DrawnScenery, SceneryPlacement * View, DrawnReflection), SceneryPlacement);
        }

        /// <summary>
        /// Keeps the blended primitives of the instances in view, sorted in the order of SceneryBlendedPrimitive, deepest first in the view.
        /// </summary>
        private void SortBlendedPrimitives(SceneryModel DrawnScenery, BoundingFrustum ViewFrustum, Matrix SceneryPlacement, Matrix View, SceneryReflection DrawnReflection)
        {
            ListBlendedPrimitive.Clear();
            Matrix PlacementToView = SceneryPlacement * View;
            Vector3 SceneryCameraPosition = Matrix.Invert(PlacementToView).Translation;
            for (int I = 0; I < DrawnScenery.ListInstance.Count; I++)
            {
                AddBlendedPrimitives(DrawnScenery.ListInstance[I], I, ViewFrustum, SceneryPlacement, PlacementToView, SceneryCameraPosition, DrawnReflection);
            }

            for (int I = 0; I < DrawnScenery.ListPlacedInstance.Count; I++)
            {
                AddBlendedPrimitives(DrawnScenery.ListPlacedInstance[I], DrawnScenery.ListInstance.Count + I, ViewFrustum, SceneryPlacement, PlacementToView, SceneryCameraPosition,
                    DrawnReflection);
            }

            ListBlendedPrimitive.Sort();
        }

        /// <summary>
        /// The particle systems' sprites, sorted by depth, or none in a reflection that shows no particles.
        /// </summary>
        private List<SceneryParticleSpriteBatch> GetSpriteBatches(SceneryModel DrawnScenery, Matrix PlacementToView, SceneryReflection DrawnReflection)
        {
            if (DrawnScenery.ListParticleSystem.Count > 0 && (DrawnReflection == null || DrawnReflection.HasParticles))
            {
                return ParticleSprites.BuildSprites(DrawnScenery.ListParticleSystem, PlacementToView);
            }

            return new List<SceneryParticleSpriteBatch>();
        }

        /// <summary>
        /// Draws the sorted blended primitives, each sprite batch among those of the sorted pass by its depth, the remaining batches last.
        /// </summary>
        private void DrawSortedPrimitives(List<SceneryParticleSpriteBatch> ListSpriteBatch, Matrix SceneryPlacement)
        {
            GraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
            int NextBatch = 0;
            foreach (SceneryBlendedPrimitive SortedPrimitive in ListBlendedPrimitive)
            {
                while (SortedPrimitive.Instance.TranslucentPass == SceneryInstance.SortedPass && NextBatch < ListSpriteBatch.Count && ListSpriteBatch[NextBatch].ViewDepth >= SortedPrimitive.ViewDepth)
                {
                    DrawSpriteBatch(ListSpriteBatch[NextBatch], SceneryPlacement, DrawnParts.Blended);
                    NextBatch++;
                }

                bool IsMirrored = (SortedPrimitive.Instance.MeshToScenery * SceneryPlacement).Determinant() < 0f;
                DrawPrimitive(SortedPrimitive.Instance, SortedPrimitive.PrimitiveIndex, IsMirrored, DrawnParts.Blended);
            }

            for (int B = NextBatch; B < ListSpriteBatch.Count; B++)
            {
                DrawSpriteBatch(ListSpriteBatch[B], SceneryPlacement, DrawnParts.Blended);
            }
        }

        /// <summary>
        /// Keeps the blended primitives of an instance in view, the InstanceIndex-th the scenery draws, to sort them with the others.
        /// </summary>
        private void AddBlendedPrimitives(SceneryInstance ActiveInstance, int InstanceIndex, BoundingFrustum ViewFrustum, Matrix SceneryPlacement, Matrix PlacementToView,
            Vector3 SceneryCameraPosition, SceneryReflection DrawnReflection)
        {
            if (ActiveInstance.IsCulledFrom(SceneryCameraPosition) || !ViewFrustum.Intersects(ActiveInstance.Mesh.Bounds.Transform(ActiveInstance.MeshToScenery * SceneryPlacement)))
            {
                return;
            }

            float ViewDepth = -Vector3.Transform(ActiveInstance.BoundsOrigin, PlacementToView).Z;
            List<SceneryPrimitive> ListPrimitive = ActiveInstance.Mesh.ListPrimitive;
            for (int P = 0; P < ListPrimitive.Count; P++)
            {
                if (IsBlended(ListPrimitive[P].Material) && IsShownIn(ListPrimitive[P], DrawnReflection))
                {
                    ListBlendedPrimitive.Add(new SceneryBlendedPrimitive(ActiveInstance, InstanceIndex, P, ViewDepth));
                }
            }
        }

        /// <summary>
        /// Draws one emitter's sprites or trail, both sides, with its material and its system's material parameters, unplaced and without a light map,
        /// or a mesh emitter's meshes; the next primitive applies its instance again.
        /// </summary>
        private void DrawSpriteBatch(SceneryParticleSpriteBatch ActiveBatch, Matrix SceneryPlacement, DrawnParts DrawnPart)
        {
            if (ActiveBatch.Emitter.Kind == SceneryParticleEmitterTemplate.EmitterKinds.Mesh)
            {
                DrawMeshParticles(ActiveBatch.EmitterInstance, SceneryPlacement);
                return;
            }

            SceneryMaterial EmitterMaterial = ActiveBatch.Emitter.Material;
            Dictionary<string, Vector4> DicMaterialParameterByName = ActiveBatch.EmitterInstance.ParentSystem.DicMaterialParameterByName;
            if (DicMaterialParameterByName.Count > 0)
            {
                ApplyMaterial(EmitterMaterial, DrawnPart, DicMaterialParameterByName);
            }
            else if (EmitterMaterial != AppliedMaterial)
            {
                ApplyMaterial(EmitterMaterial, DrawnPart, null);
            }

            AppliedInstance = null;
            ApplyLightMap(null);
            MeshToSceneryParameter.SetValue(Matrix.Identity);
            MeshNormalToSceneryParameter.SetValue(Matrix.Identity);
            GraphicsDevice.RasterizerState = RasterizerState.CullNone;
            MaterialEffect.CurrentTechnique = ParticleSpriteTechnique;
            GraphicsDevice.SetVertexBuffer(ParticleSprites.Vertices);
            GraphicsDevice.Indices = ParticleSprites.Indices;
            foreach (EffectPass ActivePass in MaterialEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                GraphicsDevice.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, SceneryParticleSprites.GetFirstIndex(ActiveBatch.FirstSprite), ActiveBatch.SpriteCount * 2);
            }
        }

        /// <summary>
        /// Draws a mesh emitter's mesh at each of its particles, as Unreal Engine 3's mesh emitter places them: scaled by the particle's size, turned by its
        /// mesh rotation, or by its sprite rotation on all three axes when no module gives it a mesh rotation, moved to the particle, then placed by
        /// its component when the emitter keeps its particles in its space. The particle's colour is what its materials' VertexColor reads.
        /// Its primitives draw with the mesh's materials, or the emitter's when it overrides them, without a light map; an opaque one writes its depth.
        /// </summary>
        private void DrawMeshParticles(SceneryParticleEmitterInstance ActiveEmitter, Matrix SceneryPlacement)
        {
            SceneryParticleEmitterTemplate Emitter = ActiveEmitter.Template;
            AppliedInstance = null;
            ApplyLightMap(null);
            MaterialEffect.CurrentTechnique = MaterialTechnique;
            foreach (SceneryParticle ActiveParticle in ActiveEmitter.ListParticle)
            {
                Matrix MeshToScenery = GetMeshParticlePlacement(ActiveEmitter, ActiveParticle);
                MeshToSceneryParameter.SetValue(MeshToScenery);
                MeshNormalToSceneryParameter.SetValue(Matrix.Transpose(Matrix.Invert(MeshToScenery)));
                MeshVertexColorParameter.SetValue(ActiveParticle.Color);
                bool IsMirrored = (MeshToScenery * SceneryPlacement).Determinant() < 0f;
                foreach (SceneryPrimitive ActivePrimitive in Emitter.Mesh.ListPrimitive)
                {
                    SceneryMaterial PrimitiveMaterial = ActivePrimitive.Material;
                    if (Emitter.OverrideMeshMaterial && Emitter.Material != null)
                    {
                        PrimitiveMaterial = Emitter.Material;
                    }

                    if (PrimitiveMaterial != AppliedMaterial)
                    {
                        ApplyMaterial(PrimitiveMaterial, DrawnParts.Blended, null);
                    }

                    if (IsBlended(PrimitiveMaterial))
                    {
                        GraphicsDevice.BlendState = GetBlendState(PrimitiveMaterial.BlendMode);
                        GraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
                    }
                    else
                    {
                        GraphicsDevice.BlendState = BlendState.Opaque;
                        GraphicsDevice.DepthStencilState = DepthStencilState.Default;
                    }

                    GraphicsDevice.RasterizerState = GetRasterizerState(PrimitiveMaterial, IsMirrored);
                    GraphicsDevice.SetVertexBuffer(ActivePrimitive.Vertices);
                    GraphicsDevice.Indices = ActivePrimitive.Indices;
                    foreach (EffectPass ActivePass in MaterialEffect.CurrentTechnique.Passes)
                    {
                        ActivePass.Apply();
                        GraphicsDevice.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, ActivePrimitive.TriangleCount);
                    }
                }
            }

            MeshVertexColorParameter.SetValue(Vector4.One);
            GraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
            AppliedMaterial = null;
        }

        /// <summary>
        /// A mesh particle's placement in the scenery's space. Its mesh lies in the scenery's axes, and Unreal's rotation matrix of a roll, pitch and yaw
        /// in degrees turns it in Unreal's.
        /// </summary>
        private static Matrix GetMeshParticlePlacement(SceneryParticleEmitterInstance ActiveEmitter, SceneryParticle ActiveParticle)
        {
            Vector3 Rotation = ActiveParticle.MeshRotation;
            if (!ActiveEmitter.Template.HasMeshRotation)
            {
                Rotation = new Vector3(MathHelper.ToDegrees(ActiveParticle.Rotation));
            }

            Matrix UnrealPlacement = Matrix.CreateScale(ActiveParticle.Size) * CreateUnrealRotation(Rotation) * Matrix.CreateTranslation(ActiveParticle.Location);
            if (ActiveEmitter.Template.UseLocalSpace)
            {
                UnrealPlacement *= ActiveEmitter.ParentSystem.ComponentToWorld;
            }

            return UnrealToScenery * UnrealPlacement * UnrealToScenery;
        }

        /// <summary>
        /// Unreal's FRotationMatrix of FRotator::MakeFromEuler: X is the roll, Y the pitch and Z the yaw, in degrees.
        /// </summary>
        private static Matrix CreateUnrealRotation(Vector3 EulerDegrees)
        {
            float SR = MathF.Sin(MathHelper.ToRadians(EulerDegrees.X));
            float CR = MathF.Cos(MathHelper.ToRadians(EulerDegrees.X));
            float SP = MathF.Sin(MathHelper.ToRadians(EulerDegrees.Y));
            float CP = MathF.Cos(MathHelper.ToRadians(EulerDegrees.Y));
            float SY = MathF.Sin(MathHelper.ToRadians(EulerDegrees.Z));
            float CY = MathF.Cos(MathHelper.ToRadians(EulerDegrees.Z));
            return new Matrix(CP * CY, CP * SY, SP, 0f, SR * SP * CY - CR * SY, SR * SP * SY + CR * CY, -SR * CP, 0f, -(CR * SP * CY + SR * SY), CY * SR - CR * SP * SY, CR * CP, 0f,
                0f, 0f, 0f, 1f);
        }

        /// <summary>
        /// A reflection leaves out the primitives that read it, and the terrain unless it shows the terrain. The main view, null, shows them all.
        /// </summary>
        private static bool IsShownIn(SceneryPrimitive ShownPrimitive, SceneryReflection DrawnReflection)
        {
            if (DrawnReflection == null)
            {
                return true;
            }

            if (ShownPrimitive.Material.Reflection == DrawnReflection)
            {
                return false;
            }

            return DrawnReflection.HasTerrain || ShownPrimitive.LayerWeights == null;
        }

        /// <summary>
        /// Sets an instance's placement and light map.
        /// </summary>
        private void ApplyInstance(SceneryInstance ActiveInstance)
        {
            AppliedInstance = ActiveInstance;
            ApplyLightMap(ActiveInstance.LightMap);
            MeshToSceneryParameter.SetValue(ActiveInstance.MeshToScenery);
            MeshNormalToSceneryParameter.SetValue(ActiveInstance.MeshNormalToScenery);
            MeshVertexColorParameter.SetValue(ActiveInstance.VertexColor);
        }

        /// <summary>
        /// Sets how an instance's light map is read: its kind, its coefficients' scales and, for a texture light map, its textures and UVs.
        /// </summary>
        private void ApplyLightMap(SceneryLightMap LightMap)
        {
            if (LightMap == null)
            {
                LightMapKindParameter.SetValue(NoLightMap);
                return;
            }

            LightMapScalesParameter.SetValue(LightMap.ArrayCoefficientScale);
            if (LightMap.Storage == SceneryLightMap.Storages.Vertices)
            {
                LightMapKindParameter.SetValue(VertexLightMap);
                return;
            }

            LightMapKindParameter.SetValue(TextureLightMap);
            LightMapCoordinateSetParameter.SetValue(Convert.ToSingle(LightMap.CoordinateSet));
            LightMapCoordinateTransformParameter.SetValue(new Vector4(LightMap.CoordinateScale, LightMap.CoordinateBias.X, LightMap.CoordinateBias.Y));
            for (int C = 0; C < LightMapCoefficientCount; C++)
            {
                ArrayLightMapTextureParameter[C].SetValue(LightMap.ArrayCoefficientTexture[C]);
            }
        }

        /// <summary>
        /// The samples of a primitive's vertex light map, or null when its instance has none.
        /// </summary>
        private static VertexBuffer GetLightMapSamples(SceneryLightMap LightMap, int PrimitiveIndex)
        {
            if (LightMap == null || LightMap.Storage != SceneryLightMap.Storages.Vertices)
            {
                return null;
            }

            return LightMap.ListPrimitiveSamples[PrimitiveIndex];
        }

        private static bool IsBlended(SceneryMaterial PrimitiveMaterial)
        {
            return PrimitiveMaterial.BlendMode != SceneryMaterial.BlendModes.Opaque && PrimitiveMaterial.BlendMode != SceneryMaterial.BlendModes.Masked;
        }

        private void DrawPrimitive(SceneryInstance ActiveInstance, int PrimitiveIndex, bool IsMirrored, DrawnParts DrawnPart)
        {
            if (ActiveInstance != AppliedInstance)
            {
                ApplyInstance(ActiveInstance);
            }

            SceneryPrimitive ActivePrimitive = ActiveInstance.Mesh.ListPrimitive[PrimitiveIndex];
            VertexBuffer LightMapSamples = GetLightMapSamples(ActiveInstance.LightMap, PrimitiveIndex);
            SceneryMaterial PrimitiveMaterial = ActivePrimitive.Material;
            if (ActiveInstance.DicMaterialParameterByName.Count > 0)
            {
                ApplyMaterial(PrimitiveMaterial, DrawnPart, ActiveInstance.DicMaterialParameterByName);
            }
            else if (PrimitiveMaterial != AppliedMaterial)
            {
                ApplyMaterial(PrimitiveMaterial, DrawnPart, null);
            }

            GraphicsDevice.RasterizerState = GetRasterizerState(PrimitiveMaterial, IsMirrored);
            if (DrawnPart == DrawnParts.Opaque)
            {
                ApplyLayerBlending(ActivePrimitive.IsAddedLayer);
            }

            if (ActivePrimitive.LayerWeights != null)
            {
                MaterialEffect.CurrentTechnique = TerrainLayerTechnique;
                SetVertexStreams(ActivePrimitive.Vertices, ActivePrimitive.LayerWeights);
            }
            else if (LightMapSamples != null)
            {
                MaterialEffect.CurrentTechnique = VertexLightMapTechnique;
                SetVertexStreams(ActivePrimitive.Vertices, LightMapSamples);
            }
            else
            {
                MaterialEffect.CurrentTechnique = MaterialTechnique;
                GraphicsDevice.SetVertexBuffer(ActivePrimitive.Vertices);
            }

            GraphicsDevice.Indices = ActivePrimitive.Indices;
            foreach (EffectPass ActivePass in MaterialEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                GraphicsDevice.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, ActivePrimitive.TriangleCount);
            }
        }

        private void SetVertexStreams(VertexBuffer Vertices, VertexBuffer SecondStream)
        {
            ArraySecondStreamBinding[0] = new VertexBufferBinding(Vertices);
            ArraySecondStreamBinding[1] = new VertexBufferBinding(SecondStream);
            GraphicsDevice.SetVertexBuffers(ArraySecondStreamBinding);
        }

        /// <summary>
        /// An opaque primitive writes its colour and depths; a terrain layer after its terrain's first adds its colour on the depth already written.
        /// </summary>
        private void ApplyLayerBlending(bool IsAddedLayer)
        {
            if (IsAddedLayer)
            {
                GraphicsDevice.BlendState = AddLayer;
                GraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
                return;
            }

            GraphicsDevice.BlendState = BlendState.Opaque;
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
        }

        /// <summary>
        /// Sets the material's graph, textures and blending. Each texture's sampler goes in its slot, which the shader's samplers leave to the device.
        /// The values DicParameterByName gives the material's parameters replace those of their steps, or null keeps the material's own;
        /// a material so set is applied again for the next primitive.
        /// </summary>
        private void ApplyMaterial(SceneryMaterial PrimitiveMaterial, DrawnParts DrawnPart, Dictionary<string, Vector4> DicParameterByName)
        {
            AppliedMaterial = PrimitiveMaterial;
            SceneryMaterialGraph Graph = PrimitiveMaterial.Graph;
            StepCodesParameter.SetValue(Graph.ArrayStepCode);
            StepValuesParameter.SetValue(GetStepValues(Graph, DicParameterByName));
            if (DicParameterByName != null)
            {
                AppliedMaterial = null;
            }

            StepCountParameter.SetValue(Convert.ToSingle(Graph.StepCount));
            OutputRegistersParameter.SetValue(Graph.OutputRegisters);
            SpecularRegistersParameter.SetValue(Graph.SpecularRegisters);
            TwoSidedLightingRegistersParameter.SetValue(Graph.TwoSidedLightingRegisters);
            NormalRegisterParameter.SetValue(Convert.ToSingle(Graph.NormalRegister));
            DistortionRegisterParameter.SetValue(Convert.ToSingle(Graph.DistortionRegister));
            BlendKindParameter.SetValue(Convert.ToSingle(PrimitiveMaterial.BlendMode));
            IsUnlitParameter.SetValue(GetFlag(PrimitiveMaterial.IsUnlit));
            OpacityMaskClipValueParameter.SetValue(PrimitiveMaterial.OpacityMaskClipValue);
            for (int S = 0; S < PrimitiveMaterial.ListTexture.Count; S++)
            {
                SceneryMaterialTexture SlotTexture = PrimitiveMaterial.ListTexture[S];
                ArrayMaterialTextureParameter[S].SetValue(SlotTexture.Texture);
                GraphicsDevice.SamplerStates[S] = SlotTexture.Sampler;
            }

            if (PrimitiveMaterial.Environment != null)
            {
                EnvironmentTextureParameter.SetValue(PrimitiveMaterial.Environment);
                GraphicsDevice.SamplerStates[EnvironmentSlot] = SamplerState.LinearClamp;
            }

            if (PrimitiveMaterial.Reflection != null)
            {
                ReflectionTextureParameter.SetValue(PrimitiveMaterial.Reflection.Target);
            }
            else
            {
                Texture2D NoTexture = null;
                ReflectionTextureParameter.SetValue(NoTexture);
            }

            if (DrawnPart == DrawnParts.Blended)
            {
                GraphicsDevice.BlendState = GetBlendState(PrimitiveMaterial.BlendMode);
            }
            else if (DrawnPart == DrawnParts.Distortion)
            {
                GraphicsDevice.BlendState = BlendState.Opaque;
            }
        }

        private Vector4[] GetStepValues(SceneryMaterialGraph Graph, Dictionary<string, Vector4> DicParameterByName)
        {
            if (DicParameterByName == null)
            {
                return Graph.ArrayStepValue;
            }

            Array.Copy(Graph.ArrayStepValue, ArraySetStepValue, ArraySetStepValue.Length);
            foreach (SceneryMaterialParameterStep ActiveParameter in Graph.ListParameterStep)
            {
                Vector4 ParameterValue;
                if (DicParameterByName.TryGetValue(ActiveParameter.Name, out ParameterValue))
                {
                    ArraySetStepValue[ActiveParameter.Step] = ParameterValue;
                }
            }

            return ArraySetStepValue;
        }

        private static BlendState GetBlendState(SceneryMaterial.BlendModes BlendMode)
        {
            switch (BlendMode)
            {
                case SceneryMaterial.BlendModes.Additive:
                    return Additive;

                case SceneryMaterial.BlendModes.Modulate:
                    return Modulate;

                default:
                    return Translucent;
            }
        }

        private static float GetFlag(bool Value)
        {
            if (Value)
            {
                return 1f;
            }

            return 0f;
        }

        private static RasterizerState GetRasterizerState(SceneryMaterial PrimitiveMaterial, bool IsMirrored)
        {
            if (PrimitiveMaterial.IsTwoSided)
            {
                return RasterizerState.CullNone;
            }

            if (IsMirrored)
            {
                return RasterizerState.CullCounterClockwise;
            }

            return RasterizerState.CullClockwise;
        }
    }
}
