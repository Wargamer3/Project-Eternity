using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetTerrainHolder
    {
        public const string DataPath = "Content/Sorcerer Street Terrains.bin";

        public readonly List<string> ListTerrainType;
        private readonly Dictionary<string, TerrainChangeCue> DicTerrainChangeCue;
        private readonly Dictionary<string, TilesetModels> DicModelsByTileset;

        public sealed class TerrainChangeCue
        {
            public readonly string AnimationPath;
            public readonly string SoundPath;

            public TerrainChangeCue(string AnimationPath, string SoundPath)
            {
                this.AnimationPath = AnimationPath;
                this.SoundPath = SoundPath;
            }
        }

        public SorcererStreetTerrainHolder()
        {
            ListTerrainType = new List<string>();
            DicTerrainChangeCue = new Dictionary<string, TerrainChangeCue>();
            DicModelsByTileset = new Dictionary<string, TilesetModels>();
        }

        public void LoadData()
        {
            using FileStream FS = File.OpenRead(ContentPaths.GetReadPath(DataPath));
            using BinaryReader BR = new BinaryReader(FS, Encoding.Unicode);
            Read(BR);
        }

        public void Read(BinaryReader BR)
        {
            ListTerrainType.Clear();
            DicTerrainChangeCue.Clear();
            DicModelsByTileset.Clear();

            int TerrainTypeCount = BR.ReadInt32();
            for (int T = 0; T < TerrainTypeCount; T++)
            {
                string TerrainType = BR.ReadString();
                string AnimationPath = BR.ReadString();
                string SoundPath = BR.ReadString();
                ListTerrainType.Add(TerrainType);
                SetTerrainChangeCue(TerrainType, AnimationPath, SoundPath);
            }

            int TilesetCount = BR.ReadInt32();
            for (int T = 0; T < TilesetCount; T++)
            {
                string TilesetName = BR.ReadString();
                DicModelsByTileset.Add(TilesetName, new TilesetModels(BR, ListTerrainType));
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(ListTerrainType.Count);
            foreach (string TerrainType in ListTerrainType)
            {
                BW.Write(TerrainType);
                TerrainChangeCue Cue = GetTerrainChangeCue(TerrainType);
                if (Cue == null)
                {
                    BW.Write(string.Empty);
                    BW.Write(string.Empty);
                }
                else
                {
                    BW.Write(Cue.AnimationPath);
                    BW.Write(Cue.SoundPath);
                }
            }

            BW.Write(DicModelsByTileset.Count);
            foreach (KeyValuePair<string, TilesetModels> ActiveTilesetModels in DicModelsByTileset)
            {
                BW.Write(ActiveTilesetModels.Key);
                ActiveTilesetModels.Value.Write(BW, ListTerrainType);
            }
        }

        public TerrainChangeCue GetTerrainChangeCue(string TerrainType)
        {
            DicTerrainChangeCue.TryGetValue(TerrainType, out TerrainChangeCue Cue);
            return Cue;
        }

        public List<string> GetTileModelPaths(string TilesetName, string TerrainType)
        {
            TilesetModels ActiveTilesetModels;
            if (!DicModelsByTileset.TryGetValue(TilesetName, out ActiveTilesetModels))
            {
                ActiveTilesetModels = new TilesetModels();
                DicModelsByTileset.Add(TilesetName, ActiveTilesetModels);
            }

            return ActiveTilesetModels.GetModelPaths(TerrainType);
        }

        public void SetTerrainChangeCue(string TerrainType, string AnimationPath, string SoundPath)
        {
            if (AnimationPath.Length == 0 && SoundPath.Length == 0)
            {
                DicTerrainChangeCue.Remove(TerrainType);
            }
            else
            {
                DicTerrainChangeCue[TerrainType] = new TerrainChangeCue(AnimationPath, SoundPath);
            }
        }

        public void RenameTerrainType(int TerrainTypeIndex, string NewTerrainType)
        {
            string PreviousTerrainType = ListTerrainType[TerrainTypeIndex];
            if (PreviousTerrainType == NewTerrainType)
            {
                return;
            }

            ListTerrainType[TerrainTypeIndex] = NewTerrainType;
            if (DicTerrainChangeCue.TryGetValue(PreviousTerrainType, out TerrainChangeCue Cue))
            {
                DicTerrainChangeCue.Remove(PreviousTerrainType);
                DicTerrainChangeCue.Add(NewTerrainType, Cue);
            }

            foreach (TilesetModels ActiveTilesetModels in DicModelsByTileset.Values)
            {
                ActiveTilesetModels.RenameTerrainType(PreviousTerrainType, NewTerrainType);
            }
        }

        public void RemoveTerrainType(int TerrainTypeIndex)
        {
            DicTerrainChangeCue.Remove(ListTerrainType[TerrainTypeIndex]);
            foreach (TilesetModels ActiveTilesetModels in DicModelsByTileset.Values)
            {
                ActiveTilesetModels.RemoveTerrainType(ListTerrainType[TerrainTypeIndex]);
            }

            ListTerrainType.RemoveAt(TerrainTypeIndex);
        }

        public SpellAnimationSettings GetTerrainChangeAnimationSettings(SpellAnimationSettings AnimationSettings, string TerrainType)
        {
            TerrainChangeCue Cue = GetTerrainChangeCue(TerrainType);
            if (Cue == null)
            {
                return AnimationSettings;
            }

            SpellAnimationSettings LandAnimationSettings = AnimationSettings.Copy();
            if (Cue.AnimationPath.Length != 0)
            {
                LandAnimationSettings.Visual = Cue.AnimationPath;
                LandAnimationSettings.Animation = string.Empty;
            }

            LandAnimationSettings.Sound = Cue.SoundPath;
            return LandAnimationSettings;
        }
    }
}
