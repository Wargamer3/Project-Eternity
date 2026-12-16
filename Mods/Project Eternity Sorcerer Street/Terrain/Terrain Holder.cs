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
        private readonly Dictionary<string, List<string>> DicTileModelPathByTerrainType;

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
            DicTileModelPathByTerrainType = new Dictionary<string, List<string>>();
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
            DicTileModelPathByTerrainType.Clear();

            int TerrainTypeCount = BR.ReadInt32();
            for (int T = 0; T < TerrainTypeCount; T++)
            {
                string TerrainType = BR.ReadString();
                string AnimationPath = BR.ReadString();
                string SoundPath = BR.ReadString();
                ListTerrainType.Add(TerrainType);
                SetTerrainChangeCue(TerrainType, AnimationPath, SoundPath);

                int TileModelCount = BR.ReadInt32();
                List<string> ListTileModelPath = new List<string>(TileModelCount);
                for (int M = 0; M < TileModelCount; M++)
                {
                    ListTileModelPath.Add(BR.ReadString());
                }

                DicTileModelPathByTerrainType.Add(TerrainType, ListTileModelPath);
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

                List<string> ListTileModelPath = GetTileModelPaths(TerrainType);
                BW.Write(ListTileModelPath.Count);
                foreach (string TileModelPath in ListTileModelPath)
                {
                    BW.Write(TileModelPath);
                }
            }
        }

        public TerrainChangeCue GetTerrainChangeCue(string TerrainType)
        {
            DicTerrainChangeCue.TryGetValue(TerrainType, out TerrainChangeCue Cue);
            return Cue;
        }

        /// <summary>The models drawn on every square of this terrain type, as paths inside the Content folder.</summary>
        public List<string> GetTileModelPaths(string TerrainType)
        {
            List<string> ListTileModelPath;
            if (!DicTileModelPathByTerrainType.TryGetValue(TerrainType, out ListTileModelPath))
            {
                ListTileModelPath = new List<string>();
                DicTileModelPathByTerrainType.Add(TerrainType, ListTileModelPath);
            }

            return ListTileModelPath;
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

            if (DicTileModelPathByTerrainType.TryGetValue(PreviousTerrainType, out List<string> ListTileModelPath))
            {
                DicTileModelPathByTerrainType.Remove(PreviousTerrainType);
                DicTileModelPathByTerrainType.Add(NewTerrainType, ListTileModelPath);
            }
        }

        public void RemoveTerrainType(int TerrainTypeIndex)
        {
            DicTerrainChangeCue.Remove(ListTerrainType[TerrainTypeIndex]);
            DicTileModelPathByTerrainType.Remove(ListTerrainType[TerrainTypeIndex]);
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
