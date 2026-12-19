using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A structure's Max lightmaps on the GPU, with the first triangle of each of its lightmapped pieces.
    // The pieces follow PlacedBoxDraw.CopyLightmapPieces, the order the bake was given them.
    public sealed class StructureLightmapTextures : IDisposable
    {
        public readonly LightmapTextures Textures;
        public readonly Dictionary<PlacedPiece, int> DicTriangleStartByPiece;

        public StructureLightmapTextures(GraphicsDevice Device, Structure House, BakedLightmap Lightmap)
        {
            Textures = new LightmapTextures(Device, Lightmap);
            DicTriangleStartByPiece = new Dictionary<PlacedPiece, int>();
            List<PlacedPiece> ListPiece = new List<PlacedPiece>();
            List<Matrix> ListWorld = new List<Matrix>();
            PlacedBoxDraw.CopyLightmapPieces(House.Buildings, House.Furniture, ListPiece, ListWorld, new List<bool>());
            for (int P = 0; P < ListPiece.Count && P < Lightmap.ListTriangleStart.Count; P++)
            {
                DicTriangleStartByPiece.Add(ListPiece[P], Lightmap.ListTriangleStart[P]);
            }
        }

        public void Dispose()
        {
            Textures.Dispose();
        }
    }
}
