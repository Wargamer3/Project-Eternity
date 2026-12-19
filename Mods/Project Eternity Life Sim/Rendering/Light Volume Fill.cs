using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Runs LightVolume.hlsl: fills a light volume from sky maps and lamp cube faces drawn into tiles of TileSize texels.
    // The houses and the dungeon draw their own maps, then hand them here. Results stay on the GPU until Read.
    public sealed class LightVolumeFill : IDisposable
    {
        // The cbuffer of LightVolume.hlsl. Its counts are uint there, with the same bytes as these ints.
        [StructLayout(LayoutKind.Sequential)]
        struct FillFrame
        {
            public Vector3 Origin;
            public float Step;
            public int SizeX;
            public int SizeY;
            public int SizeZ;
            public int SkyCount;
            public int LampCount;
            public int SkyColumns;
            public int LampColumns;
            public int TileSize;
            public float SkyBias;
            public float LampDepthA;
            public float LampDepthB;
            public float LampBias;
            public int Accumulate;
            public Vector3 Pad0;
        }

        public const int TileSize = 128;

        readonly GraphicsDevice Device;
        readonly ComputeShader FillShader;
        readonly ComputeBuffer Constants;
        readonly ComputeBuffer Views;
        readonly ComputeBuffer Lamps;
        readonly FillFrame[] ArrayFrame;
        ComputeBuffer Light;
        ComputeBuffer Aim;

        public LightVolumeFill(GraphicsDevice Device, int MaxViews, int MaxLamps)
        {
            this.Device = Device;
            FillShader = new ComputeShader(Device, ShaderBytes("LightVolume.cso"));
            Constants = new ComputeBuffer(Device, ComputeBufferKind.Constant, 1, Marshal.SizeOf(typeof(FillFrame)));
            Views = new ComputeBuffer(Device, ComputeBufferKind.Structured, MaxViews, 64);
            Lamps = BakedLampBuffer.Create(Device, MaxLamps);
            ArrayFrame = new FillFrame[1];
        }

        // ArrayView holds the sky maps' view-projections, then six per lamp. ArrayLamp holds each lamp's position and reach, ArrayLampColor
        // its color times its intensity.
        // LampProjection is the projection of every lamp face; its depth turns back into distance on the GPU. LampBias is how far past
        // the surface a lamp sees a voxel still counts as lit: kept under half a wall, or a room's lamp lights the far side of its walls.
        public void Fill(Vector3 Origin, float Step, int SizeX, int SizeY, int SizeZ, RenderTarget2D SkyMaps, int SkyCount, int SkyColumns, float SkyBias, RenderTarget2D LampMaps, int LampCount, int LampColumns, float LampBias,
            Matrix[] ArrayView, Vector4[] ArrayLamp, Vector3[] ArrayLampColor, Matrix LampProjection, bool Accumulate)
        {
            int VoxelCount = SizeX * SizeY * SizeZ;
            if (Light == null || Light.ElementCount < VoxelCount)
            {
                ReleaseVolume();
                Light = new ComputeBuffer(Device, ComputeBufferKind.Structured, VoxelCount, 16);
                Aim = new ComputeBuffer(Device, ComputeBufferKind.Structured, VoxelCount, 16);
            }

            FillFrame Frame = new FillFrame();
            Frame.Origin = Origin;
            Frame.Step = Step;
            Frame.SizeX = SizeX;
            Frame.SizeY = SizeY;
            Frame.SizeZ = SizeZ;
            Frame.SkyCount = SkyCount;
            Frame.LampCount = LampCount;
            Frame.SkyColumns = SkyColumns;
            Frame.LampColumns = LampColumns;
            Frame.TileSize = TileSize;
            Frame.SkyBias = SkyBias;
            // The stored depth is M33 + M43 / distance for this projection.
            Frame.LampDepthA = LampProjection.M33;
            Frame.LampDepthB = LampProjection.M43;
            Frame.LampBias = LampBias;
            Frame.Accumulate = Convert.ToInt32(Accumulate);
            ArrayFrame[0] = Frame;
            Constants.SetData(ArrayFrame);
            int ViewCount = SkyCount + LampCount * 6;
            if (ViewCount > 0)
            {
                Views.SetData(0, ArrayView, 0, ViewCount);
            }

            BakedLampBuffer.Upload(Lamps, ArrayLamp, ArrayLampColor, LampCount);
            Device.SetComputeShader(FillShader);
            Device.SetComputeConstantBuffer(0, Constants);
            Device.SetComputeResource(0, Views);
            Device.SetComputeResource(1, Lamps);
            Device.SetComputeTexture(2, SkyMaps);
            Device.SetComputeTexture(3, LampMaps);
            Device.SetComputeUnorderedAccess(0, Light);
            Device.SetComputeUnorderedAccess(1, Aim);
            Device.DispatchCompute((VoxelCount + 63) / 64, 1, 1);
            Device.UnbindCompute();
        }

        public void Read(int VoxelCount, Vector4[] ArrayLight, Vector4[] ArrayAim)
        {
            Light.GetData(0, ArrayLight, 0, VoxelCount);
            Aim.GetData(0, ArrayAim, 0, VoxelCount);
        }

        static byte[] ShaderBytes(string Name)
        {
            using (Stream Source = typeof(LightVolumeFill).Assembly.GetManifestResourceStream(Name))
            {
                byte[] ArrayData = new byte[Source.Length];
                int Read = 0;
                while (Read < ArrayData.Length)
                {
                    Read += Source.Read(ArrayData, Read, ArrayData.Length - Read);
                }

                return ArrayData;
            }
        }

        void ReleaseVolume()
        {
            if (Light != null)
            {
                Light.Dispose();
                Aim.Dispose();
            }
        }

        public void Dispose()
        {
            ReleaseVolume();
            FillShader.Dispose();
            Constants.Dispose();
            Views.Dispose();
            Lamps.Dispose();
        }
    }
}
