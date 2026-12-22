using System;
using System.IO;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// One of the compute shaders the scene library embeds, run on every pixel of the target it writes.
    /// </summary>
    public sealed class SceneComputePass : IDisposable
    {
        // Every shader works on squares of this many pixels.
        private const int GroupSize = 8;

        private readonly GraphicsDevice Device;
        private readonly ComputeShader Shader;

        public SceneComputePass(GraphicsDevice Device, string ShaderName)
        {
            this.Device = Device;
            using Stream ShaderFile = typeof(SceneComputePass).Assembly.GetManifestResourceStream(ShaderName + ".cso");
            using BinaryReader BR = new BinaryReader(ShaderFile);
            Shader = new ComputeShader(Device, BR.ReadBytes(Convert.ToInt32(ShaderFile.Length)));
        }

        /// <summary>
        /// Runs the shader with the textures the caller has given the device, then frees them for the next pass.
        /// </summary>
        public void Run(ComputeBuffer SettingBuffer, RenderTarget2D WrittenTarget)
        {
            Device.SetComputeShader(Shader);
            Device.SetComputeConstantBuffer(0, SettingBuffer);
            Device.SetComputeUnorderedTexture(0, WrittenTarget);
            Device.DispatchCompute(GetGroupCount(WrittenTarget.Width, GroupSize), GetGroupCount(WrittenTarget.Height, GroupSize), 1);
            Device.UnbindCompute();
        }

        /// <summary>
        /// How many squares of that many pixels it takes to cover a length.
        /// </summary>
        public static int GetGroupCount(int Length, int SquareSize)
        {
            return (Length + SquareSize - 1) / SquareSize;
        }

        public void Dispose()
        {
            Shader.Dispose();
        }
    }
}
