using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The linear albedo and the cover of each triangle of a model, for the blockers of a ground map or lightmap bake. Each triangle's color map is
    // read at a few points inside it. A leaf card's cover is the share of those points its cut-out keeps, so the leaves let through
    // the light their gaps do. CutsOut reads the cut-out of every part, as a tree's leaves need. Without it, a blended part such as glass
    // gets a cover of 0 and lets every path through, and an opaque part stops them all.
    public class GroundMapMeshColors
    {
        // Where the triangle is read, as weights of its second and third corners.
        static readonly Vector2[] ArraySamplePoint;

        public readonly List<Vector3> ListAlbedo;
        public readonly List<float> ListCover;

        static GroundMapMeshColors()
        {
            ArraySamplePoint = new Vector2[]
            {
                new Vector2(1f / 3f, 1f / 3f), new Vector2(2f / 3f, 1f / 6f), new Vector2(1f / 6f, 2f / 3f), new Vector2(1f / 6f, 1f / 6f),
                new Vector2(0.45f, 0.1f), new Vector2(0.1f, 0.45f), new Vector2(0.45f, 0.45f), new Vector2(0.25f, 0.5f),
            };
        }

        public GroundMapMeshColors(LightmapMesh Mesh, bool CutsOut, Dictionary<Texture2D, Color[]> DicPixelsByMap)
        {
            ListAlbedo = new List<Vector3>();
            ListCover = new List<float>();
            int TriangleCount = Mesh.ListIndex.Count / 3;
            for (int T = 0; T < TriangleCount; T++)
            {
                int Part = Mesh.ListTrianglePart[T];
                bool Opaque = Mesh.ListPartOpaque[Part];
                int A = Mesh.ListIndex[T * 3];
                int B = Mesh.ListIndex[T * 3 + 1];
                int C = Mesh.ListIndex[T * 3 + 2];
                Vector3 Tint = (Mesh.ListColor[A].ToVector3() + Mesh.ListColor[B].ToVector3() + Mesh.ListColor[C].ToVector3()) / 3f;
                if (!Opaque && !CutsOut)
                {
                    ListAlbedo.Add(Vector3.Zero);
                    ListCover.Add(0f);
                    continue;
                }

                Texture2D Map = Mesh.ListPartMap[Part];
                Color[] ArrayPixel = PixelsOf(Map, DicPixelsByMap);
                if (ArrayPixel == null)
                {
                    ListAlbedo.Add(Linear(Tint));
                    ListCover.Add(1f);
                    continue;
                }

                Vector3 Sum = Vector3.Zero;
                int Kept = 0;
                foreach (Vector2 Weight in ArraySamplePoint)
                {
                    Vector2 Uv = Mesh.ListTextureUv[A] * (1f - Weight.X - Weight.Y) + Mesh.ListTextureUv[B] * Weight.X + Mesh.ListTextureUv[C] * Weight.Y;
                    Color Pixel = PixelAt(ArrayPixel, Map.Width, Map.Height, Uv);
                    if (!CutsOut || Pixel.A >= 128)
                    {
                        Sum += Pixel.ToVector3();
                        Kept++;
                    }
                }

                if (Kept == 0)
                {
                    ListAlbedo.Add(Vector3.Zero);
                    ListCover.Add(0f);
                    continue;
                }

                ListAlbedo.Add(Linear(Sum / Kept * Tint));
                ListCover.Add(Convert.ToSingle(Kept) / ArraySamplePoint.Length);
            }
        }

        // Null for a part without a color map, or a map the CPU cannot read texel by texel.
        static Color[] PixelsOf(Texture2D Map, Dictionary<Texture2D, Color[]> DicPixelsByMap)
        {
            if (Map == null || Map.Format != SurfaceFormat.Color)
            {
                return null;
            }

            Color[] ArrayPixel;
            if (!DicPixelsByMap.TryGetValue(Map, out ArrayPixel))
            {
                ArrayPixel = new Color[Map.Width * Map.Height];
                Map.GetData(ArrayPixel);
                DicPixelsByMap.Add(Map, ArrayPixel);
            }

            return ArrayPixel;
        }

        static Color PixelAt(Color[] ArrayPixel, int Width, int Height, Vector2 Uv)
        {
            int X = Math.Clamp(Convert.ToInt32(MathF.Floor((Uv.X - MathF.Floor(Uv.X)) * Width)), 0, Width - 1);
            int Y = Math.Clamp(Convert.ToInt32(MathF.Floor((Uv.Y - MathF.Floor(Uv.Y)) * Height)), 0, Height - 1);
            return ArrayPixel[Y * Width + X];
        }

        static Vector3 Linear(Vector3 Color)
        {
            return new Vector3(MathF.Pow(Math.Clamp(Color.X, 0f, 1f), 2.2f), MathF.Pow(Math.Clamp(Color.Y, 0f, 1f), 2.2f), MathF.Pow(Math.Clamp(Color.Z, 0f, 1f), 2.2f));
        }
    }
}
