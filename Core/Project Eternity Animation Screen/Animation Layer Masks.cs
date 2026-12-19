using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using AnimationLayer = ProjectEternity.GameScreens.AnimationScreen.AnimationClass.AnimationLayer;
using LayerBlendStates = ProjectEternity.GameScreens.AnimationScreen.AnimationClass.AnimationLayer.LayerBlendStates;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    internal sealed class AnimationLayerMasks : IDisposable
    {
        private readonly BlendState AddMaskValues;
        private readonly List<AnimationLayer> ListAccumulatingMask;
        private RenderTarget2D LayerArtwork;
        private RenderTarget2D AccumulatedMask;
        private RenderTarget2D FrameMask;
        private RenderTargetBinding[] ArrayOutputTarget;
        private Viewport OutputViewport;
        private Effect MaskEffect;
        private Matrix AccumulatedTransform;
        private int AccumulatedFrame = -1;
#if !WINDOWS_UAP
        private readonly MemoryStream MaskSettings;
        private readonly BinaryWriter MaskSettingsWriter;
        private byte[] ArraySavedMaskSettings;
#endif

        public AnimationLayerMasks()
        {
            ListAccumulatingMask = new List<AnimationLayer>();
            AddMaskValues = new BlendState
            {
                ColorSourceBlend = Blend.One,
                ColorDestinationBlend = Blend.One,
                AlphaSourceBlend = Blend.One,
                AlphaDestinationBlend = Blend.One
            };
#if !WINDOWS_UAP
            MaskSettings = new MemoryStream();
            MaskSettingsWriter = new BinaryWriter(MaskSettings);
#endif
        }

        public void BeginCapture(GraphicsDevice Device)
        {
            ArrayOutputTarget = Device.GetRenderTargets();
            OutputViewport = Device.Viewport;
            if (LayerArtwork == null || LayerArtwork.Width != OutputViewport.Width || LayerArtwork.Height != OutputViewport.Height)
            {
                ReleaseTargets();
                int Width = OutputViewport.Width;
                int Height = OutputViewport.Height;
                LayerArtwork = new RenderTarget2D(Device, Width, Height, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8, 0, RenderTargetUsage.PreserveContents);
                AccumulatedMask = new RenderTarget2D(Device, Width, Height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
                FrameMask = new RenderTarget2D(Device, Width, Height, false, SurfaceFormat.Color, DepthFormat.None);
                AccumulatedFrame = -1;
            }

            Device.SetRenderTarget(LayerArtwork);
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer | ClearOptions.Stencil, Color.Transparent, 1, 0);
        }

        public void RestoreOutput(GraphicsDevice Device)
        {
            Device.SetRenderTargets(ArrayOutputTarget);
            Device.Viewport = OutputViewport;
        }

        public void Draw(CustomSpriteBatch Graphics, ContentManager Content, AnimationLayer Layer, Matrix Transform, int Frame, bool Editor)
        {
            if (MaskEffect == null)
            {
                MaskEffect = Content.Load<Effect>("Shaders/Layer Mask").Clone();
            }
            GraphicsDevice Device = Graphics.GraphicsDevice;
            Texture2D MaskTexture = AccumulatedMask;
            try
            {
                bool Rebuild = AccumulatedFrame < 0 || Frame < AccumulatedFrame || Transform != AccumulatedTransform;
#if !WINDOWS_UAP
                if (Editor && MaskSettingsChanged(Layer))
                {
                    Rebuild = true;
                }
#endif
                if (Rebuild)
                {
                    ResetAccumulation(Device, Layer, Transform);
                }

                if (Frame > AccumulatedFrame)
                {
                    Device.SetRenderTarget(AccumulatedMask);
                    foreach (AnimationLayer Mask in ListAccumulatingMask)
                    {
                        DrawMaskFrames(Graphics, Mask, Transform, AccumulatedFrame + 1, Frame);
                    }
                    AccumulatedFrame = Frame;
                }

                foreach (AnimationLayer Child in Layer.ListChildren)
                {
                    if (Child.IsMaskLayer && Child.IsVisible && !Child.Accumulate)
                    {
                        if (MaskTexture == AccumulatedMask)
                        {
                            Device.SetRenderTarget(FrameMask);
                            Graphics.BeginUnscaled(SpriteSortMode.Deferred, BlendState.Opaque);
                            Graphics.Draw(AccumulatedMask, Vector2.Zero, Color.White);
                            Graphics.End();
                            MaskTexture = FrameMask;
                        }
                        DrawMaskFrames(Graphics, Child, Transform, Frame, Frame, false);
                    }
                }
            }
            finally
            {
                RestoreOutput(Device);
            }

            MaskEffect.CurrentTechnique = MaskEffect.Techniques["Composite"];
            MaskEffect.Parameters["MatrixTransform"].SetValue(GetProjection(Device));
            MaskEffect.Parameters["LayerMaskTexture"].SetValue(MaskTexture);
            Device.SamplerStates[1] = SamplerState.PointClamp;
            Graphics.BeginUnscaled(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, MaskEffect);
            Graphics.Draw(LayerArtwork, Vector2.Zero, Color.White);
            Graphics.End();
            Device.Textures[1] = null;
        }

        private void ResetAccumulation(GraphicsDevice Device, AnimationLayer Layer, Matrix Transform)
        {
            ListAccumulatingMask.Clear();
            foreach (AnimationLayer Child in Layer.ListChildren)
            {
                if (Child.IsMaskLayer && Child.IsVisible && Child.Accumulate)
                {
                    AnimationLayer Playback = Child.Copy();
                    Playback.ResetAnimationLayer();
                    ListAccumulatingMask.Add(Playback);
                }
            }

            Device.SetRenderTarget(AccumulatedMask);
            Device.Clear(Color.Transparent);
            AccumulatedTransform = Transform;
            AccumulatedFrame = -1;
        }

        private void DrawMaskFrames(CustomSpriteBatch Graphics, AnimationLayer Mask, Matrix Transform, int FirstFrame, int LastFrame, bool Advance = true)
        {
            MaskEffect.CurrentTechnique = MaskEffect.Techniques["WriteMask"];
            Vector2 Channels = Vector2.UnitX;
            if (Mask.LayerBlendState == LayerBlendStates.BrightnessMask)
            {
                Channels = Vector2.UnitY;
            }
            MaskEffect.Parameters["MaskChannels"].SetValue(Channels);
            MaskEffect.Parameters["MatrixTransform"].SetValue(Transform * GetProjection(Graphics.GraphicsDevice));
            Graphics.BeginUnscaled(SpriteSortMode.Deferred, AddMaskValues, Mask.SamplerState, DepthStencilState.None, RasterizerState.CullNone, MaskEffect);
            for (int F = FirstFrame; F <= LastFrame; F++)
            {
                if (Advance)
                {
                    Mask.UpdateKeyFrame(F);
                }
                foreach (VisibleTimeline Bitmap in Mask.ListVisibleObject)
                {
                    Bitmap.Draw(Graphics, false);
                }
            }
            Graphics.End();
        }

        private static Matrix GetProjection(GraphicsDevice Device)
        {
            Matrix Projection = Matrix.CreateOrthographicOffCenter(0, Device.Viewport.Width, Device.Viewport.Height, 0, 0, -1);
            if (Device.UseHalfPixelOffset)
            {
                Projection = Matrix.CreateTranslation(-0.5f, -0.5f, 0) * Projection;
            }
            return Projection;
        }

#if !WINDOWS_UAP
        private bool MaskSettingsChanged(AnimationLayer Layer)
        {
            MaskSettings.SetLength(0);
            foreach (AnimationLayer Child in Layer.ListChildren)
            {
                if (Child.IsMaskLayer)
                {
                    MaskSettingsWriter.Write(Child.IsVisible);
                    Child.SaveLayer(MaskSettingsWriter);
                }
            }

            int Length = Convert.ToInt32(MaskSettings.Length);
            if (ArraySavedMaskSettings != null && MaskSettings.GetBuffer().AsSpan(0, Length).SequenceEqual(ArraySavedMaskSettings))
            {
                return false;
            }

            ArraySavedMaskSettings = MaskSettings.ToArray();
            return true;
        }
#endif

        private void ReleaseTargets()
        {
            if (LayerArtwork != null)
            {
                LayerArtwork.Dispose();
                AccumulatedMask.Dispose();
                FrameMask.Dispose();
            }
        }

        public void Dispose()
        {
            ReleaseTargets();
            AddMaskValues.Dispose();
            if (MaskEffect != null)
            {
                MaskEffect.Dispose();
            }
#if !WINDOWS_UAP
            MaskSettingsWriter.Dispose();
#endif
        }
    }
}
