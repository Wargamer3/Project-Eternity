using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Fills the list of a scene's scenery from the rows of the game's own tables (MAPOBJ_INFO): the models are files of a folder or of a pack.
    /// </summary>
    public class OpeningScenery
    {
        private const string ModelExtension = ".mds";
        private const float PlaceScale = 10f;

        public readonly List<OpeningModelPlace> ListPlace;
        private readonly string Folder;
        private readonly string PackPath;
        private string LastModelPath;

        /// <summary>
        /// The models are Folder's files, or PackPath's when there is one.
        /// </summary>
        public OpeningScenery(string Folder, string PackPath)
        {
            this.Folder = Folder;
            this.PackPath = PackPath;
            ListPlace = new List<OpeningModelPlace>();
            LastModelPath = string.Empty;
        }

        /// <summary>
        /// A row: an empty model name is another copy of the last model named, an empty shadow name casts none.
        /// </summary>
        public void Add(string ModelName, string ShadowName, float X, float Y, float Z, float TurnX, float TurnY, float TurnZ)
        {
            if (ModelName.Length > 0)
            {
                LastModelPath = GetPath(ModelName);
            }

            string ShadowPath = string.Empty;
            if (ShadowName.Length > 0)
            {
                ShadowPath = GetPath(ShadowName);
            }

            ListPlace.Add(new OpeningModelPlace(LastModelPath, ShadowPath, new Vector3(X, Y, Z) * PlaceScale,
                new Vector3(TurnX, TurnY, TurnZ) * (MathHelper.Pi / 180f)));
        }

        private string GetPath(string ModelName)
        {
            if (PackPath.Length > 0)
            {
                return BrightSkyContent.GetPackedModelPath(PackPath, ModelName + ModelExtension);
            }

            if (ModelName.Contains("/"))
            {
                return OpeningConfig.GetModelPath(ModelName + ModelExtension);
            }

            return OpeningConfig.GetModelPath(Folder + ModelName + ModelExtension);
        }
    }
}
