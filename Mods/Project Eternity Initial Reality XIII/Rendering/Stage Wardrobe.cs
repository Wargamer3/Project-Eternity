using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The outfit that each character wears in every scene, chosen once by the player. Somebody without one wears what the scene gives them.
    /// </summary>
    public sealed class StageWardrobe
    {
        private const string SaveFolder = "User data/Saves/Initial Reality XIII";
        private const string SaveName = "Outfits.bin";
        // From the content folder: a folder for each character, with a model for each outfit.
        private const string OutfitFolder = "Initial Reality XIII/Characters/Outfits";
        private const string OutfitExtension = ".glb";

        private readonly string OutfitPath;
        private readonly string SavePath;
        private readonly Dictionary<string, string> DicOutfitByCharacter;

        public StageWardrobe(string ContentFolder)
        {
            OutfitPath = Path.Combine(ContentFolder, OutfitFolder);
            SavePath = Path.Combine(ContentPaths.GetUserPath(SaveFolder), SaveName);
            DicOutfitByCharacter = new Dictionary<string, string>();
            if (File.Exists(SavePath))
            {
                Read();
            }
        }

        private void Read()
        {
            using (BinaryReader Reader = new BinaryReader(File.OpenRead(SavePath)))
            {
                int OutfitCount = Reader.ReadInt32();
                for (int O = 0; O < OutfitCount; O++)
                {
                    string CharacterName = Reader.ReadString();
                    DicOutfitByCharacter[CharacterName] = Reader.ReadString();
                }
            }
        }

        private void Write()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
            using (BinaryWriter Writer = new BinaryWriter(File.Create(SavePath)))
            {
                Writer.Write(DicOutfitByCharacter.Count);
                foreach (KeyValuePair<string, string> Outfit in DicOutfitByCharacter)
                {
                    Writer.Write(Outfit.Key);
                    Writer.Write(Outfit.Value);
                }
            }
        }

        /// <summary>
        /// The characters who have other outfits than those of the scenes.
        /// </summary>
        public List<string> GetCharacterNames()
        {
            List<string> ListCharacterName = new List<string>();
            if (Directory.Exists(OutfitPath))
            {
                foreach (string CharacterFolder in Directory.GetDirectories(OutfitPath))
                {
                    ListCharacterName.Add(Path.GetFileName(CharacterFolder));
                }
            }

            ListCharacterName.Sort(StringComparer.OrdinalIgnoreCase);
            return ListCharacterName;
        }

        public List<string> GetOutfitNames(string CharacterName)
        {
            List<string> ListOutfitName = new List<string>();
            foreach (string ModelPath in Directory.GetFiles(Path.Combine(OutfitPath, CharacterName), "*" + OutfitExtension))
            {
                ListOutfitName.Add(Path.GetFileNameWithoutExtension(ModelPath));
            }

            ListOutfitName.Sort(StringComparer.OrdinalIgnoreCase);
            return ListOutfitName;
        }

        /// <summary>
        /// What a character wears; empty for the outfit of the scene.
        /// </summary>
        public string GetWornOutfit(string CharacterName)
        {
            if (DicOutfitByCharacter.TryGetValue(CharacterName, out string OutfitName))
            {
                return OutfitName;
            }

            return string.Empty;
        }

        /// <summary>
        /// The model of what a character wears; empty for the outfit of the scene, or for one whose file is gone.
        /// </summary>
        public string GetWornPath(string CharacterName)
        {
            string OutfitName = GetWornOutfit(CharacterName);
            if (OutfitName.Length == 0)
            {
                return string.Empty;
            }

            string ModelPath = Path.Combine(OutfitPath, CharacterName, OutfitName + OutfitExtension);
            if (!File.Exists(ModelPath))
            {
                return string.Empty;
            }

            return ModelPath;
        }

        /// <param name="OutfitName">Empty for the outfit of the scenes.</param>
        public void Wear(string CharacterName, string OutfitName)
        {
            DicOutfitByCharacter[CharacterName] = OutfitName;
            Write();
        }
    }
}
