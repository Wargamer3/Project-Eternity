using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Pictures of one size as the layers of a single texture. A shader then takes the picture it wants without another sampler, of which it has few.
    public sealed class PictureArray : IDisposable
    {
        // The array grows by this many layers, so picking a few pictures in the editor seldom makes it again.
        private const int LayerStep = 4;

        private readonly int Side;
        // The picture in each layer.
        private readonly List<string> ListAsset;
        // Those that are not in the texture yet, by layer.
        private readonly Dictionary<int, PicturePixels> DicWaitingByLayer;
        private Texture2D Layers;
        private int LayerCapacity;

        // The pictures are squares of Side texels or of a larger power of two.
        public PictureArray(int Side)
        {
            this.Side = Side;
            ListAsset = new List<string>();
            DicWaitingByLayer = new Dictionary<int, PicturePixels>();
        }

        // The layer of a picture, or -1.
        public int GetLayer(string Asset)
        {
            return ListAsset.IndexOf(Asset);
        }

        public int AddPicture(PicturePixels Picture)
        {
            DicWaitingByLayer.Add(ListAsset.Count, Picture);
            ListAsset.Add(Picture.Asset);
            return ListAsset.Count - 1;
        }

        // The texture with the pictures added so far.
        public Texture2D GetTexture(GraphicsDevice Device)
        {
            if (Layers == null || Layers.IsDisposed || Layers.GraphicsDevice != Device || LayerCapacity < ListAsset.Count)
            {
                MakeRoom(Device);
            }

            foreach (KeyValuePair<int, PicturePixels> WaitingEntry in DicWaitingByLayer)
            {
                int FirstLevel = WaitingEntry.Value.GetLevel(Side);
                for (int L = 0; L < Layers.LevelCount; L++)
                {
                    byte[] ArrayTexel = WaitingEntry.Value.ListLevel[FirstLevel + L];
                    Layers.SetData(L, WaitingEntry.Key, null, ArrayTexel, 0, ArrayTexel.Length);
                }
            }

            DicWaitingByLayer.Clear();
            return Layers;
        }

        // The pictures of the texture it replaces are read again.
        private void MakeRoom(GraphicsDevice Device)
        {
            if (Layers != null)
            {
                Layers.Dispose();
            }

            LayerCapacity = (ListAsset.Count + LayerStep - 1) / LayerStep * LayerStep;
            Layers = new Texture2D(Device, Side, Side, true, SurfaceFormat.Color, LayerCapacity);
            for (int A = 0; A < ListAsset.Count; A++)
            {
                if (!DicWaitingByLayer.ContainsKey(A))
                {
                    DicWaitingByLayer.Add(A, new PicturePixels(ListAsset[A]));
                }
            }
        }

        public void Dispose()
        {
            if (Layers != null)
            {
                Layers.Dispose();
                Layers = null;
            }

            ListAsset.Clear();
            DicWaitingByLayer.Clear();
        }
    }
}
