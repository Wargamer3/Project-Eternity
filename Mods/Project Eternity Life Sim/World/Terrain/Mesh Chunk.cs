using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class MeshChunk
    {
        public static void Ensure(MapInfo Info, float CameraY)
        {
            if (Info == null || Info.Kind != GroundKind.Mesh || Info.Bands == null || Info.Bands.Count == 0)
            {
                return;
            }

            int BandIndex = 0;
            float Best = float.MaxValue;
            for (int B = 0; B < Info.Bands.Count; B++)
            {
                MeshBand Band = Info.Bands[B];
                float Mid = (Band.MinY + Band.MaxY) * 0.5f;
                if (float.IsInfinity(Mid))
                {
                    BandIndex = B;
                    break;
                }

                float Distance = Math.Abs(CameraY - Mid);
                if (Distance < Best)
                {
                    Best = Distance;
                    BandIndex = B;
                }
            }

            MeshBand Chosen = Info.Bands[BandIndex];
            string PathName = GetModelPath(Info, Chosen);
            if (string.IsNullOrEmpty(PathName) || !File.Exists(PathName) || GameScreen.GraphicsDevice == null)
            {
                return;
            }
            FbxModel Model = LoadTerrainModel(LifeSimRenderResources.Get(GameScreen.GraphicsDevice), PathName);
            Info.MeshModel = Model;
            if (Model == null || Info.ActiveBand == BandIndex && Info.MeshVertices != null)
            {
                return;
            }
            Info.ActiveBand = BandIndex;
            if (Chosen.Scale <= 0.01f)
            {
                Info.MeshScale = 16f;
            }
            else
            {
                Info.MeshScale = Chosen.Scale;
            }
            List<Vector3> ListSource = new List<Vector3>();
            List<int> ListSourceIndices = new List<int>();
            Model.CollectTriangles(ListSource, ListSourceIndices);
            Matrix Spin = Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateScale(Info.MeshScale);
            List<Vector3> ListKept = new List<Vector3>();
            List<int> ListKeptIndices = new List<int>();
            for (int S = 0; S + 2 < ListSourceIndices.Count; S += 3)
            {
                Vector3 A = Vector3.Transform(ListSource[ListSourceIndices[S]], Spin);
                Vector3 B = Vector3.Transform(ListSource[ListSourceIndices[S + 1]], Spin);
                Vector3 C = Vector3.Transform(ListSource[ListSourceIndices[S + 2]], Spin);
                float MidY = (A.Y + B.Y + C.Y) / 3f;
                if (MidY < Chosen.MinY || MidY > Chosen.MaxY)
                {
                    continue;
                }

                int Base = ListKept.Count;
                ListKept.Add(A);
                ListKept.Add(B);
                ListKept.Add(C);
                ListKeptIndices.Add(Base);
                ListKeptIndices.Add(Base + 1);
                ListKeptIndices.Add(Base + 2);
            }

            Info.MeshVertices = ListKept.ToArray();
            Info.MeshIndices = ListKeptIndices.ToArray();
            WorldStream.Submit(Info);
        }

        private static string GetModelPath(MapInfo Info, MeshBand Band)
        {
            if (string.IsNullOrEmpty(Band.Model))
            {
                return Info.MeshPath;
            }
            return Band.Model;
        }

        private static FbxModel LoadTerrainModel(LifeSimRenderResources Resources, string ModelPath)
        {
            if (Resources.UnreadableMeshTerrainModels.Contains(ModelPath))
            {
                return null;
            }
            FbxModel Model;
            if (!Resources.DicMeshTerrainModel.TryGetValue(ModelPath, out Model))
            {
                try
                {
                    Model = new FbxModel(Resources.Device, Resources.Content, ModelPath);
                }
                catch (Exception)
                {
                    Resources.UnreadableMeshTerrainModels.Add(ModelPath);
                    return null;
                }
                Resources.DicMeshTerrainModel.Add(ModelPath, Model);
            }
            return Model;
        }

        public static void Draw(GraphicsDevice Device, MapInfo Info, Matrix View, Matrix Projection)
        {
            if (Info == null || Info.MeshModel == null)
            {
                return;
            }

            string ModelPath = GetModelPath(Info, Info.Bands[Info.ActiveBand]);
            FbxModel Model = LoadTerrainModel(LifeSimRenderResources.Get(Device), ModelPath);
            if (Model == null)
            {
                return;
            }
            Info.MeshModel = Model;
            Vector3 Shift = ChunkOrigin.Near(Info);
            Matrix World = Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateScale(Info.MeshScale) * Matrix.CreateTranslation(Shift);
            Model.Light = LifeSimModelLighting.FbxWorld;
            Model.Draw(View, Projection, World);
        }
    }
}
