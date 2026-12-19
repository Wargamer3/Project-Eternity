using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The lamps of the compute bakes, as LightVolume.hlsl, LightTrace.hlsl, and LightmapTrace.hlsl read them: two float4 per lamp in one
    // structured buffer, the bulb with its reach in w, then the lamp's color times its intensity.
    public static class BakedLampBuffer
    {
        public const int ElementsPerLamp = 2;

        public static ComputeBuffer Create(GraphicsDevice Device, int MaxLamps)
        {
            return new ComputeBuffer(Device, ComputeBufferKind.Structured, Math.Max(1, MaxLamps) * ElementsPerLamp, 16);
        }

        // ArrayLamp holds each lamp's bulb and reach, ArrayLampColor its color times its intensity.
        public static void Upload(ComputeBuffer Lamps, Vector4[] ArrayLamp, Vector3[] ArrayLampColor, int LampCount)
        {
            if (LampCount == 0)
            {
                return;
            }

            Vector4[] ArrayPacked = new Vector4[LampCount * ElementsPerLamp];
            for (int L = 0; L < LampCount; L++)
            {
                ArrayPacked[L * ElementsPerLamp] = ArrayLamp[L];
                ArrayPacked[L * ElementsPerLamp + 1] = new Vector4(ArrayLampColor[L], 0f);
            }

            Lamps.SetData(0, ArrayPacked, 0, ArrayPacked.Length);
        }
    }
}
