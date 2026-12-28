using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics.Importing;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The triangles of the models a climber is close to, as they are drawn, in the coordinates of each model. A model is read in the background.
    public static class ModelFaces
    {
        // Many more than what stands around a climber.
        private const int MostModels = 96;

        private static readonly Dictionary<string, Task<ReadFaces>> DicReadingByModel = new Dictionary<string, Task<ReadFaces>>(StringComparer.OrdinalIgnoreCase);
        // In the order they were read: the first ones are forgotten once there are too many.
        private static readonly List<string> ListKeptModel = new List<string>();

        // Starts reading the model. True once it has been read.
        public static bool HasRead(string Model)
        {
            return GetReading(Model).IsCompleted;
        }

        // Waits for the model when it hasn't been read yet.
        internal static PieceTriangle[] GetFaces(string Model)
        {
            return GetReading(Model).Result.ArrayFace;
        }

        // Where a ray in the coordinates of the model first meets it. Waits for the model when it hasn't been read yet.
        public static bool GetHit(string Model, Ray Local, ref float Distance, out Vector3 Normal)
        {
            return GetReading(Model).Result.GetHit(Local, ref Distance, out Normal);
        }

        // Starts it the first time.
        private static Task<ReadFaces> GetReading(string Model)
        {
            lock (DicReadingByModel)
            {
                Task<ReadFaces> Reading;
                if (!DicReadingByModel.TryGetValue(Model, out Reading))
                {
                    string PathToModel = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Model);
                    Reading = Task.Run(delegate { return new ReadFaces(Read(PathToModel)); });
                    DicReadingByModel.Add(Model, Reading);
                    ListKeptModel.Add(Model);
                    if (ListKeptModel.Count > MostModels)
                    {
                        DicReadingByModel.Remove(ListKeptModel[0]);
                        ListKeptModel.RemoveAt(0);
                    }
                }

                return Reading;
            }
        }

        private static PieceTriangle[] Read(string PathToModel)
        {
            if (!File.Exists(PathToModel))
            {
                return Array.Empty<PieceTriangle>();
            }

            return WallCatalog.ReadDefaultWallFaces(ModelShapeReader.Read(PathToModel));
        }
    }
}
