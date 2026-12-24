using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The models placed on the squares painted with one tileset.
    /// </summary>
    public class TilesetModels
    {
        private readonly Dictionary<string, List<string>> DicModelPathByTerrainType;

        public TilesetModels()
        {
            DicModelPathByTerrainType = new Dictionary<string, List<string>>();
        }

        public TilesetModels(BinaryReader BR, List<string> ListTerrainType)
            : this()
        {
            foreach (string TerrainType in ListTerrainType)
            {
                int ModelCount = BR.ReadInt32();
                List<string> ListModelPath = new List<string>(ModelCount);
                for (int M = 0; M < ModelCount; M++)
                {
                    ListModelPath.Add(BR.ReadString());
                }

                DicModelPathByTerrainType.Add(TerrainType, ListModelPath);
            }
        }

        public void Write(BinaryWriter BW, List<string> ListTerrainType)
        {
            foreach (string TerrainType in ListTerrainType)
            {
                List<string> ListModelPath = GetModelPaths(TerrainType);
                BW.Write(ListModelPath.Count);
                foreach (string ModelPath in ListModelPath)
                {
                    BW.Write(ModelPath);
                }
            }
        }

        public List<string> GetModelPaths(string TerrainType)
        {
            List<string> ListModelPath;
            if (!DicModelPathByTerrainType.TryGetValue(TerrainType, out ListModelPath))
            {
                ListModelPath = new List<string>();
                DicModelPathByTerrainType.Add(TerrainType, ListModelPath);
            }

            return ListModelPath;
        }

        public void RenameTerrainType(string PreviousTerrainType, string NewTerrainType)
        {
            DicModelPathByTerrainType.Add(NewTerrainType, GetModelPaths(PreviousTerrainType));
            DicModelPathByTerrainType.Remove(PreviousTerrainType);
        }

        public void RemoveTerrainType(string TerrainType)
        {
            DicModelPathByTerrainType.Remove(TerrainType);
        }
    }
}
