using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The triangles of a lightmap bake, in the frame the bake traces in. Each triangle has three corners with their smooth normals,
    // color map coordinates, and colors, its color map, and its chart. A mapped triangle gets texels and stops the paths; the others,
    // such as glass, let them through. Blockers get no texels: they stop and reflect the paths with one albedo each, and stop only
    // their cover's share of them, 1 for a solid and less for a leaf card. A fixture's triangles, those of a candle or a lamp, let the rays
    // toward the lamps through, so the fixture never hides its own flame.
    public class LightmapTriangles
    {
        public readonly List<Vector3> ListCorner;
        public readonly List<Vector3> ListCornerNormal;
        public readonly List<Vector2> ListCornerUv;
        public readonly List<Color> ListCornerColor;
        public readonly List<Texture2D> ListTriangleMap;
        public readonly List<bool> ListTriangleMapped;
        public readonly List<bool> ListTriangleFixture;
        // Each triangle's chart, as LightmapCharts gives it. A triangle that is not mapped has an axis of -1.
        public readonly List<Vector4> ListChart;
        // Three corners per blocker.
        public readonly List<Vector3> ListBlockerCorner;
        public readonly List<Vector3> ListBlockerAlbedo;
        public readonly List<float> ListBlockerCover;
        public readonly List<bool> ListBlockerFixture;

        public LightmapTriangles()
        {
            ListCorner = new List<Vector3>();
            ListCornerNormal = new List<Vector3>();
            ListCornerUv = new List<Vector2>();
            ListCornerColor = new List<Color>();
            ListTriangleMap = new List<Texture2D>();
            ListTriangleMapped = new List<bool>();
            ListTriangleFixture = new List<bool>();
            ListChart = new List<Vector4>();
            ListBlockerCorner = new List<Vector3>();
            ListBlockerAlbedo = new List<Vector3>();
            ListBlockerCover = new List<float>();
            ListBlockerFixture = new List<bool>();
        }

        public void Clear()
        {
            ListCorner.Clear();
            ListCornerNormal.Clear();
            ListCornerUv.Clear();
            ListCornerColor.Clear();
            ListTriangleMap.Clear();
            ListTriangleMapped.Clear();
            ListTriangleFixture.Clear();
            ListChart.Clear();
            ListBlockerCorner.Clear();
            ListBlockerAlbedo.Clear();
            ListBlockerCover.Clear();
            ListBlockerFixture.Clear();
        }

        // Adds a model's triangles in the frame of its pose, with no chart yet. Each triangle is wound so its face normal follows its smooth
        // normals, whatever mirroring the model and its pose apply. Opaque parts are mapped; blended parts, such as glass, are not.
        public void AddMesh(LightmapMesh Mesh, Matrix World, bool Fixture)
        {
            Matrix NormalWorld = Matrix.Transpose(Matrix.Invert(World));
            int TriangleCount = Mesh.ListIndex.Count / 3;
            int[] ArrayCorner = new int[3];
            for (int T = 0; T < TriangleCount; T++)
            {
                ArrayCorner[0] = Mesh.ListIndex[T * 3];
                ArrayCorner[1] = Mesh.ListIndex[T * 3 + 1];
                ArrayCorner[2] = Mesh.ListIndex[T * 3 + 2];
                Vector3 A = Vector3.Transform(Mesh.ListPosition[ArrayCorner[0]], World);
                Vector3 B = Vector3.Transform(Mesh.ListPosition[ArrayCorner[1]], World);
                Vector3 C = Vector3.Transform(Mesh.ListPosition[ArrayCorner[2]], World);
                Vector3 Smooth = Vector3.TransformNormal(Mesh.ListNormal[ArrayCorner[0]] + Mesh.ListNormal[ArrayCorner[1]] + Mesh.ListNormal[ArrayCorner[2]], NormalWorld);
                if (Vector3.Dot(Vector3.Cross(B - A, C - A), Smooth) < 0f)
                {
                    int Swapped = ArrayCorner[1];
                    ArrayCorner[1] = ArrayCorner[2];
                    ArrayCorner[2] = Swapped;
                }

                foreach (int Corner in ArrayCorner)
                {
                    ListCorner.Add(Vector3.Transform(Mesh.ListPosition[Corner], World));
                    ListCornerNormal.Add(Vector3.Normalize(Vector3.TransformNormal(Mesh.ListNormal[Corner], NormalWorld)));
                    ListCornerUv.Add(Mesh.ListTextureUv[Corner]);
                    ListCornerColor.Add(Mesh.ListColor[Corner]);
                }

                int Part = Mesh.ListTrianglePart[T];
                ListTriangleMap.Add(Mesh.ListPartMap[Part]);
                ListTriangleMapped.Add(Mesh.ListPartOpaque[Part]);
                ListTriangleFixture.Add(Fixture);
                ListChart.Add(new Vector4(-1f, 0f, 0f, 0f));
            }
        }

        // Adds a model's triangles as blockers in the frame of its pose, wound as AddMesh winds them, each with its own albedo and cover.
        // A triangle with no cover is left out.
        public void AddMeshBlockers(LightmapMesh Mesh, Matrix World, List<Vector3> ListAlbedo, List<float> ListCover, bool Fixture)
        {
            Matrix NormalWorld = Matrix.Transpose(Matrix.Invert(World));
            int TriangleCount = Mesh.ListIndex.Count / 3;
            for (int T = 0; T < TriangleCount; T++)
            {
                if (ListCover[T] <= 0f)
                {
                    continue;
                }

                int CornerA = Mesh.ListIndex[T * 3];
                int CornerB = Mesh.ListIndex[T * 3 + 1];
                int CornerC = Mesh.ListIndex[T * 3 + 2];
                Vector3 A = Vector3.Transform(Mesh.ListPosition[CornerA], World);
                Vector3 B = Vector3.Transform(Mesh.ListPosition[CornerB], World);
                Vector3 C = Vector3.Transform(Mesh.ListPosition[CornerC], World);
                Vector3 Smooth = Vector3.TransformNormal(Mesh.ListNormal[CornerA] + Mesh.ListNormal[CornerB] + Mesh.ListNormal[CornerC], NormalWorld);
                if (Vector3.Dot(Vector3.Cross(B - A, C - A), Smooth) < 0f)
                {
                    AddBlocker(A, C, B, ListAlbedo[T], ListCover[T], Fixture);
                }
                else
                {
                    AddBlocker(A, B, C, ListAlbedo[T], ListCover[T], Fixture);
                }
            }
        }

        // Adds a blocker triangle with its albedo and the share of rays it stops.
        public void AddBlocker(Vector3 A, Vector3 B, Vector3 C, Vector3 Albedo, float Cover, bool Fixture)
        {
            ListBlockerCorner.Add(A);
            ListBlockerCorner.Add(B);
            ListBlockerCorner.Add(C);
            ListBlockerAlbedo.Add(Albedo);
            ListBlockerCover.Add(Cover);
            ListBlockerFixture.Add(Fixture);
        }
    }
}
