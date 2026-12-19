using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Max bake of a chunk's ground map. The chunk's ground is the one mapped surface, charted from above. The ground around it, the
    // models and plain boxes of the pieces, and the trees stop the paths as blockers, each triangle with the albedo its color map gives
    // it; a leaf card stops the share of paths its cut-out covers. LightmapTexelBaker then traces the texels.
    // Each step is small enough to run in a frame.
    public sealed class GroundMapBaker : IDisposable
    {
        enum Stages { Models, Place, Trace, Done, }

        // How long a step of the preparation runs in a frame.
        const double MillisecondsPerAdvance = 30d;
        // The terrain color atlas holds this many materials.
        const int MaterialCount = 8;

        readonly GraphicsDevice Device;
        readonly LightmapMeshLoader Loader;
        readonly LightmapTexelBaker TexelBaker;
        readonly GroundMapScene Scene;
        readonly LightmapTriangles Triangles;
        readonly List<string> ListModelPath;
        readonly List<Matrix> ListPieceWorld;
        readonly List<bool> ListPieceFixture;
        readonly List<LifeSimForestModel> ListTreeModel;
        readonly List<Matrix> ListTreeWorld;
        readonly List<Vector4> ListLamp;
        readonly List<Vector3> ListLampColor;
        readonly Dictionary<LightmapMesh, GroundMapMeshColors> DicColorsByMesh;
        readonly Dictionary<Texture2D, Color[]> DicPixelsByMap;
        readonly Color[] ArrayMaterials;

        ulong Fingerprint;
        int NextPiece;
        int NextTree;
        Stages Stage;

        public GroundMapBaker(GraphicsDevice Device)
        {
            this.Device = Device;
            Loader = new LightmapMeshLoader(Device);
            TexelBaker = new LightmapTexelBaker(Device);
            Scene = new GroundMapScene();
            Triangles = new LightmapTriangles();
            ListModelPath = new List<string>();
            ListPieceWorld = new List<Matrix>();
            ListPieceFixture = new List<bool>();
            ListTreeModel = new List<LifeSimForestModel>();
            ListTreeWorld = new List<Matrix>();
            ListLamp = new List<Vector4>();
            ListLampColor = new List<Vector3>();
            DicColorsByMesh = new Dictionary<LightmapMesh, GroundMapMeshColors>();
            DicPixelsByMap = new Dictionary<Texture2D, Color[]>();
            ArrayMaterials = new Color[MaterialCount];
            Stage = Stages.Done;
        }

        public bool IsBaking()
        {
            return Stage != Stages.Done;
        }

        // Starts the chunk's bake. False when the chunk cannot be baked now, as GroundMapScene.Gather tells.
        public bool Start(MapInfo Chunk)
        {
            ReleaseJob();
            if (!Scene.Gather(Chunk))
            {
                return false;
            }

            Fingerprint = LightingFile.Fingerprint(Scene);
            Scene.CopyPieceModels(ListModelPath, ListPieceWorld, ListPieceFixture);
            Scene.CopyTrees(Device, ListTreeModel, ListTreeWorld);
            Scene.CopyLamps(ListLamp, ListLampColor);
            TerrainMaterials.ReadMaterialColors(Device, ArrayMaterials);
            Scene.AddGround(Triangles, ArrayMaterials);
            Scene.AddPieceBoxes(Triangles);
            Loader.Start(ListModelPath);
            NextPiece = 0;
            NextTree = 0;
            Stage = Stages.Models;
            return true;
        }

        // Runs the next step. Returns the ground map once it is done, null before that.
        public GroundMap Advance()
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
                    PlaceBlockers();
                    break;

                case Stages.Trace:
                    if (TexelBaker.Advance())
                    {
                        GroundMap Result = CopyResult();
                        ReleaseJob();
                        return Result;
                    }
                    break;
            }

            return null;
        }

        // The share of the bake done, from 0 to 1.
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

        // Moves the pieces' and the trees' triangles into the chunk's frame as blockers, then starts the tracing.
        void PlaceBlockers()
        {
            Stopwatch PlaceTime = Stopwatch.StartNew();
            while (NextPiece < ListModelPath.Count && PlaceTime.Elapsed.TotalMilliseconds < MillisecondsPerAdvance)
            {
                AddModelBlockers(Loader.MeshOf(ListModelPath[NextPiece]), ListPieceWorld[NextPiece], false, ListPieceFixture[NextPiece]);
                NextPiece++;
            }

            while (NextPiece >= ListModelPath.Count && NextTree < ListTreeModel.Count && PlaceTime.Elapsed.TotalMilliseconds < MillisecondsPerAdvance)
            {
                AddModelBlockers(ListTreeModel[NextTree].BakeMesh, ListTreeWorld[NextTree], true, false);
                NextTree++;
            }

            if (NextPiece < ListModelPath.Count || NextTree < ListTreeModel.Count)
            {
                return;
            }

            Loader.Release();
            DicColorsByMesh.Clear();
            DicPixelsByMap.Clear();
            Vector4[] ArrayLamp = ListLamp.ToArray();
            TexelBaker.Start(Triangles, Scene.Resolution, Scene.TexelUnits, ArrayLamp, ListLampColor.ToArray(), ArrayLamp.Length, false, LightTraceSettings.Max.LightmapPaths);
            Stage = Stages.Trace;
        }

        void AddModelBlockers(LightmapMesh Mesh, Matrix World, bool CutsOut, bool Fixture)
        {
            if (Mesh == null)
            {
                return;
            }

            GroundMapMeshColors Colors;
            if (!DicColorsByMesh.TryGetValue(Mesh, out Colors))
            {
                Colors = new GroundMapMeshColors(Mesh, CutsOut, DicPixelsByMap);
                DicColorsByMesh.Add(Mesh, Colors);
            }

            Triangles.AddMeshBlockers(Mesh, World, Colors.ListAlbedo, Colors.ListCover, Fixture);
        }

        GroundMap CopyResult()
        {
            int TexelCount = Scene.Resolution * Scene.Resolution;
            Vector4[] ArrayLight = new Vector4[TexelCount];
            Vector4[] ArraySun = new Vector4[TexelCount];
            Vector4[] ArrayTint = new Vector4[TexelCount];
            TexelBaker.Read(ArrayLight, ArraySun, ArrayTint);
            GroundMap Map = new GroundMap(Scene.Resolution, Scene.TexelUnits, Fingerprint);
            for (int T = 0; T < TexelCount; T++)
            {
                Map.ArrayLight[T] = new HalfVector4(ArrayLight[T]);
                Map.ArraySun[T] = new HalfVector4(ArraySun[T]);
                Map.ArrayTint[T] = new HalfVector4(ArrayTint[T]);
            }

            return Map;
        }

        void ReleaseJob()
        {
            Loader.Release();
            ListModelPath.Clear();
            ListPieceWorld.Clear();
            ListPieceFixture.Clear();
            ListTreeModel.Clear();
            ListTreeWorld.Clear();
            ListLamp.Clear();
            ListLampColor.Clear();
            DicColorsByMesh.Clear();
            DicPixelsByMap.Clear();
            Triangles.Clear();
            Stage = Stages.Done;
        }

        public void Dispose()
        {
            ReleaseJob();
            TexelBaker.Dispose();
        }
    }
}
