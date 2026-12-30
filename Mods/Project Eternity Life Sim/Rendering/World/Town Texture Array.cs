using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Every town texture as one slice of a texture array, so a structure merged into one mesh draws all its textures at once. Slice 0 is
    // white, for the surfaces without a texture.
    public sealed class TownTextureArray
    {
        // The array grows by this many slices, so the models published one after another while a town loads seldom rebuild it.
        private const int SliceStep = 16;
        private Texture2D AlbedoArray;
        private int SliceCapacity;
        private int SliceSize;
        // The texture copied into each slice of the array so far, null for white.
        private readonly List<TownTexture> ListUploadedTexture;

        public TownTextureArray()
        {
            ListUploadedTexture = new List<TownTexture>();
        }

        // The array holding ListSliceTexture. The textures added since the last upload are copied into their slices, and the array is
        // rebuilt when it has no room for them. The slices without a texture stay white.
        public Texture2D Upload(GraphicsDevice Device, List<TownTexture> ListSliceTexture)
        {
            int NeededSlices = Math.Max(1, ListSliceTexture.Count);
            if (AlbedoArray == null || AlbedoArray.IsDisposed || AlbedoArray.GraphicsDevice != Device || SliceCapacity < NeededSlices)
            {
                Dispose();
                SliceCapacity = (NeededSlices + SliceStep - 1) / SliceStep * SliceStep;
                SliceSize = TownTexture.Size;
                AlbedoArray = new Texture2D(Device, SliceSize, SliceSize, true, SurfaceFormat.Color, SliceCapacity);
                UploadWhite();
                for (int S = 0; S < SliceCapacity; S++)
                {
                    ListUploadedTexture.Add(null);
                }
            }

            for (int S = 0; S < ListSliceTexture.Count; S++)
            {
                TownTexture SliceTexture = ListSliceTexture[S];
                if (SliceTexture != null && ListUploadedTexture[S] != SliceTexture)
                {
                    SliceTexture.UploadSlice(AlbedoArray);
                    ListUploadedTexture[S] = SliceTexture;
                }
            }

            return AlbedoArray;
        }

        // Every slice, each level from the same white pixels.
        void UploadWhite()
        {
            int LevelSize = SliceSize;
            for (int L = 0; L < AlbedoArray.LevelCount; L++)
            {
                byte[] ArrayPixels = new byte[LevelSize * LevelSize * 4];
                Array.Fill(ArrayPixels, byte.MaxValue);
                for (int S = 0; S < SliceCapacity; S++)
                {
                    AlbedoArray.SetData(L, S, null, ArrayPixels, 0, ArrayPixels.Length);
                }

                if (LevelSize > 1)
                {
                    LevelSize /= 2;
                }
            }
        }

        public void Dispose()
        {
            if (AlbedoArray != null)
            {
                AlbedoArray.Dispose();
                AlbedoArray = null;
            }

            ListUploadedTexture.Clear();
        }
    }
}
