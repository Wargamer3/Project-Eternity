using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class LandmarkDraw
    {
        public static void Draw(GraphicsDevice Device, MapInfo Info, Matrix View, Matrix Projection)
        {
            if (Device == null || Info == null || Info.Landmarks == null)
            {
                return;
            }

            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            Vector3 Shift = ChunkOrigin.Near(Info);
            for (int L = 0; L < Info.Landmarks.Count; L++)
            {
                LandmarkHeader Landmark = Info.Landmarks[L];
                if (Landmark == null || !Landmark.MeshOpen || string.IsNullOrEmpty(Landmark.Mesh))
                {
                    continue;
                }

                if (Resources.UnreadableLandmarkModels.Contains(Landmark.Mesh))
                {
                    continue;
                }
                FbxModel Model;
                if (!Resources.DicLandmarkModel.TryGetValue(Landmark.Mesh, out Model))
                {
                    if (!File.Exists(Landmark.Mesh))
                    {
                        continue;
                    }

                    try
                    {
                        Model = new FbxModel(Device, LifeSimRenderResources.Get(Device).Content, Landmark.Mesh);
                        Resources.DicLandmarkModel.Add(Landmark.Mesh, Model);
                    }
                    catch (Exception)
                    {
                        Resources.UnreadableLandmarkModels.Add(Landmark.Mesh);
                        continue;
                    }
                }

                Vector3 Feet = new Vector3(Landmark.Min.X + Shift.X, Landmark.Min.Y + Shift.Y, Landmark.Min.Z + Shift.Z);
                Matrix World = Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateScale(16f) * Matrix.CreateTranslation(Feet);
                Model.Light = LifeSimModelLighting.FbxWorld;
                Model.Draw(View, Projection, World);
            }
        }
    }

}
