using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.Core.Rendering
{
    public enum ModelBillboardModes : byte { None, Camera, ProjectedVertical }

    public sealed class ModelNodePose
    {
        public readonly bool UseTransform;
        public readonly ModelBillboardModes BillboardMode;
        public readonly System.Numerics.Matrix4x4 LocalTransform;
        public readonly float[] ArrayMorphWeight;

        public ModelNodePose(bool UseTransform, System.Numerics.Matrix4x4 LocalTransform, float[] ArrayMorphWeight, ModelBillboardModes BillboardMode)
        {
            this.UseTransform = UseTransform;
            this.BillboardMode = BillboardMode;
            this.LocalTransform = LocalTransform;
            this.ArrayMorphWeight = ArrayMorphWeight;
        }
    }

    public readonly struct ModelMaterialSample
    {
        public readonly Texture2D Texture;
        public readonly Vector2 TextureOffset;
        public readonly float Opacity;
        public readonly bool Additive;
        public readonly bool WriteOpaqueDepth;
        public readonly bool ReplaceOpacity;

        /// <summary>
        /// Multiplies the material's colour (white keeps it), unlit parts included: the light does not reach those, this does.
        /// </summary>
        public readonly Vector3 Color;

        public ModelMaterialSample(float Opacity)
            : this(Vector2.Zero, Opacity, true)
        {
        }

        /// <summary>
        /// Only tints the material: its texture, offset and opacity stay its own.
        /// </summary>
        public ModelMaterialSample(Vector3 Color)
            : this(Vector2.Zero, 1f, false)
        {
            this.Color = Color;
        }

        public ModelMaterialSample(Vector2 TextureOffset, float Opacity, bool ReplaceOpacity)
            : this(null, TextureOffset, Opacity, false, false)
        {
            this.ReplaceOpacity = ReplaceOpacity;
        }

        public ModelMaterialSample(Texture2D Texture, Vector2 TextureOffset, float Opacity, bool Additive, bool WriteOpaqueDepth = false)
        {
            this.Texture = Texture;
            this.TextureOffset = TextureOffset;
            this.Opacity = Opacity;
            this.Additive = Additive;
            this.WriteOpaqueDepth = WriteOpaqueDepth;
            ReplaceOpacity = false;
            Color = Vector3.One;
        }

        private ModelMaterialSample(ModelMaterialSample Source, Vector3 Color)
        {
            Texture = Source.Texture;
            TextureOffset = Source.TextureOffset;
            Opacity = Source.Opacity;
            Additive = Source.Additive;
            WriteOpaqueDepth = Source.WriteOpaqueDepth;
            ReplaceOpacity = Source.ReplaceOpacity;
            this.Color = Color;
        }

        /// <summary>
        /// The same sample with its colour multiplied by another.
        /// </summary>
        public ModelMaterialSample MultiplyColor(Vector3 Multiplier)
        {
            return new ModelMaterialSample(this, Color * Multiplier);
        }
    }

    /// <summary>Plays and draws an effect while owning its playback resources.</summary>
    public sealed class EffectPlayer : IDisposable
    {
        internal readonly Animated3DModel Playback;
        private bool Disposed;

        public VisualEffectAnimation Definition => Playback.Definition;
        public bool IsEffectModel => Playback.IsEffectModel;
        public bool IsPaused
        {
            get
            {
                return Playback.IsPaused;
            }

            set
            {
                Playback.IsPaused = value;
            }
        }
        public bool IsLooping
        {
            get
            {
                return Playback.IsLooping;
            }

            set
            {
                Playback.IsLooping = value;
            }
        }
        public SceneLighting Lighting
        {
            get
            {
                return Playback.Lighting;
            }

            set
            {
                Playback.Lighting = value;
            }
        }
        public int SelectedAnimationIndex => Playback.SelectedAnimationIndex;
        public IReadOnlyList<string> AnimationNames => Playback.AnimationNames;
        public double AnimationSeconds => Playback.AnimationSeconds;
        public string ActiveAnimationName => Playback.ActiveAnimationName;
        public ModelPreviewCamera Camera => Playback.Camera;
        public bool UsesGpuMesh => Playback.UsesGpuMesh;
        public string GpuFallbackReason => Playback.GpuFallbackReason;
        public IReadOnlyList<ModelTexture> Textures => Playback.Textures;
        public bool ReverseCullWinding
        {
            get
            {
                return Playback.ReverseCullWinding;
            }

            set
            {
                Playback.ReverseCullWinding = value;
            }
        }

        public EffectPlayer(GraphicsDevice Device, ContentManager Content, string ModelPath, IEffectGltfMetadata Metadata = null, SceneLighting Lighting = null)
            : this(Device, Content, ModelPath, true, Metadata, Lighting)
        {
        }

        public EffectPlayer(GraphicsDevice Device, ContentManager Content, string ModelPath, bool UseGpu, IEffectGltfMetadata Metadata = null, SceneLighting Lighting = null)
        {
            Playback = new Animated3DModel(Device, Content, ModelPath, UseGpu, Metadata);

            if (Lighting == null)
            {
                Playback.Lighting = SceneLighting.Unlit;
            }
            else
            {
                Playback.Lighting = Lighting;
            }
        }

        public EffectPlayer(GraphicsDevice Device, ContentManager Content, ModelFile File)
        {
            Playback = new Animated3DModel(Device, Content, File);
        }

        public bool HasDrawableMaterial(string MaterialName)
        {
            return Playback.HasDrawableMaterial(MaterialName);
        }

        public void BindMaterialTexture(string MaterialName, Texture2D Texture)
        {
            Playback.BindMaterialTexture(MaterialName, Texture);
        }
        public void Update(GameTime GameTime)
        {
            Playback.Update(GameTime);
        }
        public double AnimationDuration(string Name)
        {
            return Playback.AnimationDuration(Name);
        }
        public void SetMaterialSamples(IReadOnlyDictionary<int, ModelMaterialSample> DicSample)
        {
            Playback.SetMaterialSamples(DicSample);
        }

        public void SetNodePoses(IReadOnlyDictionary<int, ModelNodePose> DicPose)
        {
            Playback.SetNodePoses(DicPose);
        }

        public void SetAnimationSeconds(double Seconds, bool IncludeTextureClock = false)
        {
            Playback.SetAnimationSeconds(Seconds, IncludeTextureClock);
        }
        public void PlayAnimation(string Name)
        {
            Playback.PlayAnimation(Name);
        }
        public void PlayAnimation(int Index)
        {
            Playback.PlayAnimation(Index);
        }
        public void RestartAnimation()
        {
            Playback.RestartAnimation();
        }
        public void Draw(GraphicsDevice GraphicsDevice, GameTime GameTime, AlphaTestEffect ModelEffect)
        {
            Playback.Draw(GraphicsDevice, GameTime, ModelEffect);
        }
        public void Draw(GraphicsDevice GraphicsDevice, GameTime GameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Matrix World, float Opacity = 1)
        {
            Playback.Draw(GraphicsDevice, GameTime, ModelEffect, View, Projection, World, Opacity);
        }

        public void AddToDrawBatch(AnimatedModelDrawBatch ModelBatch, AlphaTestEffect ModelEffect, Matrix World, float Opacity)
        {
            ModelBatch.Add(Playback, ModelEffect, World, Opacity);
        }
        public void Dispose()
        {
            if (Disposed)
            {
                return;
            }

            Disposed = true;
            Playback.Dispose();
        }
    }
}
