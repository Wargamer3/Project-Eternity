using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.Core.Rendering
{
    /// <summary>Plays and draws an effect while owning its playback resources.</summary>
    public sealed class EffectPlayer : IDisposable
    {
        private readonly Animated3DModel Playback;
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
            if (string.Equals(Path.GetExtension(ModelPath), ".pefx", StringComparison.OrdinalIgnoreCase))
            {
                Playback = new Animated3DModel(Device, Content, VisualEffectAnimation.FromFile(ModelPath), UseGpu);
            }
            else
            {
                Playback = new Animated3DModel(Device, Content, ModelPath, UseGpu, Metadata);
            }

            if (Lighting == null)
            {
                Playback.Lighting = SceneLighting.Unlit;
            }
            else
            {
                Playback.Lighting = Lighting;
            }
        }

        public EffectPlayer(GraphicsDevice Device, ContentManager Content, VisualEffectAnimation Document, SceneLighting Lighting = null)
        {
            Playback = new Animated3DModel(Device, Content, Document);
            if (Lighting == null)
            {
                Playback.Lighting = SceneLighting.Unlit;
            }
            else
            {
                Playback.Lighting = Lighting;
            }
        }

        public void BindMaterialTexture(string MaterialName, Texture2D Texture)
        {
            Playback.BindMaterialTexture(MaterialName, Texture);
        }
        public bool DrawsMaterial(int MaterialIndex)
        {
            return Playback.DrawsMaterial(MaterialIndex);
        }
        public string DrawnTextureName(int MaterialIndex)
        {
            return Playback.DrawnTextureName(MaterialIndex);
        }
        public Vector4 DrawnColor(int MaterialIndex)
        {
            return Playback.DrawnColor(MaterialIndex);
        }
        public Vector2 DrawnUv(int MaterialIndex)
        {
            return Playback.DrawnUv(MaterialIndex);
        }
        public float? DrawnRawOpacity(int MaterialIndex)
        {
            return Playback.DrawnRawOpacity(MaterialIndex);
        }
        public void Update(GameTime GameTime)
        {
            Playback.Update(GameTime);
        }
        public double AnimationDuration(string Name)
        {
            return Playback.AnimationDuration(Name);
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
