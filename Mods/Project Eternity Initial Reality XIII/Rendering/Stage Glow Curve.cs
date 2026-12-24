using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// Measures how suddenly each point of the picture starts to glow, from its distance to the camera.
    /// It reads the depth the stage was just drawn with, which is lost once the engine has blurred what is out of focus.
    /// </summary>
    public sealed class StageGlowCurve
    {
        private const int SettingCount = 8;
        // Side of the squares of pixels the shader works on.
        private const int GroupSize = 8;

        private readonly GraphicsDevice Device;
        private readonly ComputeShader MeasureShader;
        private readonly ComputeShader MeasureSamplesShader;
        private readonly ComputeBuffer SettingBuffer;
        private readonly float[] ArraySetting;
        // The curve of each point of the first glow.
        public RenderTarget2D Picture;
        // How far each point of the first glow is.
        public RenderTarget2D Distances;

        public StageGlowCurve(GraphicsDevice Device)
        {
            this.Device = Device;
            MeasureShader = LoadShader("Stage Glow Curve.cso");
            MeasureSamplesShader = LoadShader("Stage Glow Curve Samples.cso");
            SettingBuffer = new ComputeBuffer(Device, ComputeBufferKind.Constant, SettingCount / 4, 16);
            ArraySetting = new float[SettingCount];
        }

        private ComputeShader LoadShader(string ShaderName)
        {
            using Stream ShaderFile = typeof(StageGlowCurve).Assembly.GetManifestResourceStream(ShaderName);
            using BinaryReader BR = new BinaryReader(ShaderFile);
            return new ComputeShader(Device, BR.ReadBytes(Convert.ToInt32(ShaderFile.Length)));
        }

        public void SetSize(int Width, int Height)
        {
            DisposePicture();
            Picture = RenderTarget2D.CreateUnordered(Device, Width, Height, SurfaceFormat.HalfSingle);
            Distances = RenderTarget2D.CreateUnordered(Device, Width, Height, SurfaceFormat.HalfSingle);
        }

        /// <summary>
        /// Curves: the one of what is near, the one of what is far, the distance where it is reached and how fast it is. The projection is the one the stage was drawn with.
        /// </summary>
        public void SetPlace(Vector4 Curves)
        {
            ArraySetting[2] = Curves.X;
            ArraySetting[3] = Curves.Y;
            ArraySetting[4] = Curves.Z;
            ArraySetting[5] = Curves.W;
        }

        /// <summary>
        /// Reads the target the stage was just drawn in, then gives it back to the device.
        /// </summary>
        public void Measure(Matrix Projection)
        {
            RenderTargetBinding[] ArrayStageTarget = Device.GetRenderTargets();
            Viewport StageViewport = Device.Viewport;
            RenderTarget2D StageTarget = ArrayStageTarget[0].RenderTarget as RenderTarget2D;
            // A depth buffer can't be read while the device draws in it.
            Device.SetRenderTarget(null);
            ArraySetting[0] = Projection.M43;
            ArraySetting[1] = Projection.M33;
            SettingBuffer.SetData(ArraySetting);
            if (StageTarget.MultiSampleCount > 1)
            {
                Device.SetComputeShader(MeasureSamplesShader);
                Device.SetComputeDepthTexture(1, StageTarget);
            }
            else
            {
                Device.SetComputeShader(MeasureShader);
                Device.SetComputeDepthTexture(0, StageTarget);
            }

            Device.SetComputeConstantBuffer(0, SettingBuffer);
            Device.SetComputeUnorderedTexture(0, Picture);
            Device.SetComputeUnorderedTexture(1, Distances);
            Device.DispatchCompute((Picture.Width + GroupSize - 1) / GroupSize, (Picture.Height + GroupSize - 1) / GroupSize, 1);
            Device.UnbindCompute();
            Device.SetRenderTargets(ArrayStageTarget);
            Device.Viewport = StageViewport;
        }

        private void DisposePicture()
        {
            if (Picture != null)
            {
                Picture.Dispose();
                Distances.Dispose();
            }
        }

        public void Dispose()
        {
            DisposePicture();
            SettingBuffer.Dispose();
            MeasureShader.Dispose();
            MeasureSamplesShader.Dispose();
        }
    }
}
