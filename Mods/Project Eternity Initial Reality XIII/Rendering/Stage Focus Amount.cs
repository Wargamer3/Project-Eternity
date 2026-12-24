using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// Measures how blurred each point of the picture is, from its distance to the camera: less than zero in front of the focus, more than zero behind it.
    /// </summary>
    public sealed class StageFocusAmount
    {
        private const int SettingCount = 8;
        // Side of the squares of pixels the shader works on.
        private const int GroupSize = 8;

        private readonly GraphicsDevice Device;
        private readonly ComputeShader MeasureShader;
        private readonly ComputeShader MeasureSamplesShader;
        private readonly ComputeBuffer SettingBuffer;
        private readonly float[] ArraySetting;
        public readonly RenderTarget2D Picture;

        public StageFocusAmount(GraphicsDevice Device, int Width, int Height)
        {
            this.Device = Device;
            MeasureShader = LoadShader("Stage Focus Amount.cso");
            MeasureSamplesShader = LoadShader("Stage Focus Amount Samples.cso");
            SettingBuffer = new ComputeBuffer(Device, ComputeBufferKind.Constant, SettingCount / 4, 16);
            ArraySetting = new float[SettingCount];
            Picture = RenderTarget2D.CreateUnordered(Device, Width, Height, SurfaceFormat.HalfSingle);
        }

        private ComputeShader LoadShader(string ShaderName)
        {
            using Stream ShaderFile = typeof(StageFocusAmount).Assembly.GetManifestResourceStream(ShaderName);
            using BinaryReader BR = new BinaryReader(ShaderFile);
            return new ComputeShader(Device, BR.ReadBytes(Convert.ToInt32(ShaderFile.Length)));
        }

        /// <summary>
        /// Reads the depth of the picture the stage was drawn in, which must not be a target of the device anymore. See StageFocus for the range and the strength.
        /// </summary>
        public void Measure(RenderTarget2D StagePicture, Matrix Projection, Vector4 Range, Vector2 Strength)
        {
            ArraySetting[0] = Projection.M43;
            ArraySetting[1] = Projection.M33;
            ArraySetting[2] = Range.X;
            ArraySetting[3] = Range.Y;
            ArraySetting[4] = Range.Z;
            ArraySetting[5] = Range.W;
            ArraySetting[6] = Strength.X;
            ArraySetting[7] = Strength.Y;
            SettingBuffer.SetData(ArraySetting);
            if (StagePicture.MultiSampleCount > 1)
            {
                Device.SetComputeShader(MeasureSamplesShader);
                Device.SetComputeDepthTexture(1, StagePicture);
            }
            else
            {
                Device.SetComputeShader(MeasureShader);
                Device.SetComputeDepthTexture(0, StagePicture);
            }

            Device.SetComputeConstantBuffer(0, SettingBuffer);
            Device.SetComputeUnorderedTexture(0, Picture);
            Device.DispatchCompute((Picture.Width + GroupSize - 1) / GroupSize, (Picture.Height + GroupSize - 1) / GroupSize, 1);
            Device.UnbindCompute();
        }

        public void Dispose()
        {
            Picture.Dispose();
            SettingBuffer.Dispose();
            MeasureShader.Dispose();
            MeasureSamplesShader.Dispose();
        }
    }
}
