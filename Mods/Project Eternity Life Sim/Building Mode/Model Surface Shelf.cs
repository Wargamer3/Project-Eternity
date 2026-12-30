using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The surfaces of the models already read, for buildings made of the same pieces.
    public class ModelSurfaceShelf
    {
        private readonly Dictionary<string, ModelSurface> DicSurfaceByModel;

        public ModelSurfaceShelf()
        {
            DicSurfaceByModel = new Dictionary<string, ModelSurface>(StringComparer.OrdinalIgnoreCase);
        }

        // Null for a model that is missing.
        public ModelSurface GetSurface(string Model)
        {
            ModelSurface Surface;
            if (!DicSurfaceByModel.TryGetValue(Model, out Surface))
            {
                string PathToModel = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Model);
                if (File.Exists(PathToModel))
                {
                    Surface = new ModelSurface(ModelShapeReader.ReadWithMaterials(PathToModel));
                }
                DicSurfaceByModel.Add(Model, Surface);
            }

            return Surface;
        }
    }
}
