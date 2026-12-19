using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Max bake of a structure or a dungeon floor: lightmaps for the models of its pieces, filled by a GPU path tracer.
    // The models are read again with their vertices kept, their triangles are placed in the frame of the poses the bake is given, and
    // LightmapCharts lays them all out in one atlas, so pieces that touch share their charts. Blockers, such as pieces drawn as plain
    // boxes and the surroundings of a structure, stop the paths with their own albedo but get no lightmap; a tree's leaf cards stop
    // the share of paths their cut-out covers. LightmapTexelBaker then traces the texels.
    // Each step is small enough to run in a frame.
    public sealed class LightmapBaker : IDisposable
    {
        enum Stages { Models, Place, Charts, Layout, Trace, Done, }

        // Lightmap texels per world unit, 16 per meter. A bake whose atlas would pass MaxResolution gets fewer.
        const float TexelsPerUnit = 0.5f;
        const int MaxResolution = 2048;
        // How long a step of the preparation runs in a frame.
        const double MillisecondsPerAdvance = 30d;

        readonly LightmapMeshLoader Loader;
        readonly LightmapTexelBaker TexelBaker;
        readonly List<string> ListModelPath;
        readonly List<Matrix> ListWorld;
        // Whether each piece is a fixture, a candle or a lamp, which lets the rays toward the lamps through.
        readonly List<bool> ListFixture;
        readonly LightmapTriangles Triangles;
        // The first triangle of each piece, in the order of ListModelPath.
        readonly List<int> ListTriangleStart;
        readonly List<string> ListLoadedPath;
        readonly Dictionary<LightmapMesh, GroundMapMeshColors> DicColorsByMesh;
        readonly Dictionary<Texture2D, Color[]> DicPixelsByMap;

        Vector4[] ArrayLamp;
        Vector3[] ArrayLampColor;
        int LampCount;
        bool Underground;
        int PathCount;
        int NextPiece;
        int NextBlockerModel;
        int NextTree;
        LightmapSurroundings Surroundings;
        Stages Stage;
        LightmapCharts Charts;
        int Resolution;
        float Density;
        BakedLightmap Result;

        public LightmapBaker(GraphicsDevice Device)
        {
            Loader = new LightmapMeshLoader(Device);
            TexelBaker = new LightmapTexelBaker(Device);
            ListModelPath = new List<string>();
            ListWorld = new List<Matrix>();
            ListFixture = new List<bool>();
            Triangles = new LightmapTriangles();
            ListTriangleStart = new List<int>();
            ListLoadedPath = new List<string>();
            DicColorsByMesh = new Dictionary<LightmapMesh, GroundMapMeshColors>();
            DicPixelsByMap = new Dictionary<Texture2D, Color[]>();
            Stage = Stages.Done;
        }

        public bool IsBaking()
        {
            return Stage != Stages.Done;
        }

        // The texels an atlas gets for this much model surface, in square world units, before charting packs them.
        public static double EstimateTexels(double SurfaceArea)
        {
            return Math.Min(SurfaceArea * TexelsPerUnit * TexelsPerUnit, Convert.ToDouble(MaxResolution) * MaxResolution);
        }

        // Each piece is a glTF model, its pose, and whether it is a fixture. ArrayLamp holds the bulb and reach of each lamp the bake holds,
        // in the same frame, and ArrayLampColor its color times its intensity, as the light volume bakes use them. Underground, no sky or
        // sun reaches the pieces and the sky share stays 1, as in the light volumes. Every texel gets at least PathCount paths. Surroundings only stop and reflect the paths; the bake reads them until it is done.
        public void Start(List<string> ListModelPath, List<Matrix> ListWorld, List<bool> ListFixture, List<Vector3> ListBlockerCorner, List<Vector3> ListBlockerAlbedo,
            LightmapSurroundings Surroundings, Vector4[] ArrayLamp, Vector3[] ArrayLampColor, int LampCount, bool Underground, int PathCount)
        {
            ReleaseJob();
            this.ArrayLamp = ArrayLamp;
            this.ArrayLampColor = ArrayLampColor;
            this.LampCount = LampCount;
            this.Underground = Underground;
            this.PathCount = PathCount;
            this.Surroundings = Surroundings;
            this.ListModelPath.AddRange(ListModelPath);
            this.ListWorld.AddRange(ListWorld);
            this.ListFixture.AddRange(ListFixture);
            for (int B = 0; B < ListBlockerAlbedo.Count; B++)
            {
                Triangles.AddBlocker(ListBlockerCorner[B * 3], ListBlockerCorner[B * 3 + 1], ListBlockerCorner[B * 3 + 2], ListBlockerAlbedo[B], 1f, false);
            }

            for (int B = 0; B < Surroundings.ListBlockerAlbedo.Count; B++)
            {
                Triangles.AddBlocker(Surroundings.ListBlockerCorner[B * 3], Surroundings.ListBlockerCorner[B * 3 + 1], Surroundings.ListBlockerCorner[B * 3 + 2], Surroundings.ListBlockerAlbedo[B], 1f, false);
            }

            ListLoadedPath.AddRange(ListModelPath);
            ListLoadedPath.AddRange(Surroundings.ListModelPath);
            Loader.Start(ListLoadedPath);
            NextPiece = 0;
            NextBlockerModel = 0;
            NextTree = 0;
            Result = null;
            Stage = Stages.Models;
        }

        // Runs the next step. Returns the lightmap once it is done, null before that.
        public BakedLightmap Advance()
        {
            switch (Stage)
            {
                case Stages.Models:
                    if (Loader.Load(MillisecondsPerAdvance))
                    {
                        Stage = Stages.Place;
                    }
                    break;

                case Stages.Place:
                    PlaceTriangles();
                    break;

                case Stages.Charts:
                    if (Charts.Group(MillisecondsPerAdvance))
                    {
                        Stage = Stages.Layout;
                    }
                    break;

                case Stages.Layout:
                    LayOutCharts();
                    TexelBaker.Start(Triangles, Resolution, 1f / Density, ArrayLamp, ArrayLampColor, LampCount, Underground, PathCount);
                    Stage = Stages.Trace;
                    break;

                case Stages.Trace:
                    if (TexelBaker.Advance())
                    {
                        CopyResult();
                        ReleaseJob();
                        return Result;
                    }
                    break;
            }

            return null;
        }

        // The share of the bake done, from 0 to 1, for the admin menu.
        public float Progress()
        {
            if (Stage == Stages.Models)
            {
                return 0.1f * Loader.Progress();
            }

            if (Stage == Stages.Trace)
            {
                return 0.1f + 0.9f * TexelBaker.Progress();
            }

            return 0.1f;
        }

        // Moves every piece's triangles into the frame of its pose, then the models and trees of the surroundings as blockers.
        void PlaceTriangles()
        {
            Stopwatch PlaceTime = Stopwatch.StartNew();
            while (NextPiece < ListModelPath.Count && PlaceTime.Elapsed.TotalMilliseconds < MillisecondsPerAdvance)
            {
                ListTriangleStart.Add(Triangles.ListTriangleMapped.Count);
                Triangles.AddMesh(Loader.MeshOf(ListModelPath[NextPiece]), ListWorld[NextPiece], ListFixture[NextPiece]);
                NextPiece++;
            }

            while (NextPiece >= ListModelPath.Count && NextBlockerModel < Surroundings.ListModelPath.Count && PlaceTime.Elapsed.TotalMilliseconds < MillisecondsPerAdvance)
            {
                AddModelBlockers(Loader.MeshOf(Surroundings.ListModelPath[NextBlockerModel]), Surroundings.ListModelWorld[NextBlockerModel], false, Surroundings.ListModelFixture[NextBlockerModel]);
                NextBlockerModel++;
            }

            while (NextBlockerModel >= Surroundings.ListModelPath.Count && NextTree < Surroundings.ListTreeModel.Count && PlaceTime.Elapsed.TotalMilliseconds < MillisecondsPerAdvance)
            {
                AddModelBlockers(Surroundings.ListTreeModel[NextTree].BakeMesh, Surroundings.ListTreeWorld[NextTree], true, false);
                NextTree++;
            }

            if (NextPiece < ListModelPath.Count || NextBlockerModel < Surroundings.ListModelPath.Count || NextTree < Surroundings.ListTreeModel.Count)
            {
                return;
            }

            Loader.Release();
            DicColorsByMesh.Clear();
            DicPixelsByMap.Clear();
            StartCharts();
            Stage = Stages.Charts;
        }

        // CutsOut reads the cut-out of every part, as a tree's leaves need.
        void AddModelBlockers(LightmapMesh Mesh, Matrix World, bool CutsOut, bool Fixture)
        {
            GroundMapMeshColors Colors;
            if (!DicColorsByMesh.TryGetValue(Mesh, out Colors))
            {
                Colors = new GroundMapMeshColors(Mesh, CutsOut, DicPixelsByMap);
                DicColorsByMesh.Add(Mesh, Colors);
            }

            Triangles.AddMeshBlockers(Mesh, World, Colors.ListAlbedo, Colors.ListCover, Fixture);
        }

        // Charts only the mapped triangles. Charts.Group then finds them over the next frames.
        void StartCharts()
        {
            List<Vector3> ListMappedCorner = new List<Vector3>();
            for (int T = 0; T < Triangles.ListTriangleMapped.Count; T++)
            {
                if (Triangles.ListTriangleMapped[T])
                {
                    ListMappedCorner.Add(Triangles.ListCorner[T * 3]);
                    ListMappedCorner.Add(Triangles.ListCorner[T * 3 + 1]);
                    ListMappedCorner.Add(Triangles.ListCorner[T * 3 + 2]);
                }
            }

            Vector3[] ArrayMappedCorner = ListMappedCorner.ToArray();
            int[] ArrayIndex = new int[ArrayMappedCorner.Length];
            for (int C = 0; C < ArrayIndex.Length; C++)
            {
                ArrayIndex[C] = C;
            }

            Charts = new LightmapCharts(ArrayMappedCorner, ArrayIndex);
        }

        // Packs the charts. The atlas grows coarser until it fits in MaxResolution.
        void LayOutCharts()
        {
            Density = TexelsPerUnit;
            Charts.Place(Density);
            while (Charts.Resolution > MaxResolution)
            {
                Density *= (MaxResolution - 16f) / Charts.Resolution;
                Charts.Place(Density);
            }

            Resolution = Charts.Resolution;
            int MappedIndex = 0;
            for (int T = 0; T < Triangles.ListTriangleMapped.Count; T++)
            {
                if (Triangles.ListTriangleMapped[T])
                {
                    Triangles.ListChart[T] = Charts.ArrayTriangleChart[MappedIndex];
                    MappedIndex++;
                }
            }

            Charts = null;
        }

        void CopyResult()
        {
            Vector4[] ArrayLight = new Vector4[Resolution * Resolution];
            Vector4[] ArraySun = new Vector4[Resolution * Resolution];
            Vector4[] ArrayTint = new Vector4[Resolution * Resolution];
            TexelBaker.Read(ArrayLight, ArraySun, ArrayTint);
            Result = new BakedLightmap(Resolution, Triangles.ListChart.ToArray(), new List<int>(ListTriangleStart));
            for (int T = 0; T < ArrayLight.Length; T++)
            {
                Result.ArrayLight[T] = new HalfVector4(ArrayLight[T]);
                Result.ArraySun[T] = new HalfVector4(ArraySun[T]);
                Result.ArrayTint[T] = new HalfVector4(ArrayTint[T]);
            }
        }

        void ReleaseJob()
        {
            Loader.Release();
            Charts = null;
            ListModelPath.Clear();
            ListWorld.Clear();
            ListFixture.Clear();
            Triangles.Clear();
            ListTriangleStart.Clear();
            ListLoadedPath.Clear();
            DicColorsByMesh.Clear();
            DicPixelsByMap.Clear();
            Surroundings = null;
            Stage = Stages.Done;
        }

        public void Dispose()
        {
            ReleaseJob();
            TexelBaker.Dispose();
        }
    }
}
