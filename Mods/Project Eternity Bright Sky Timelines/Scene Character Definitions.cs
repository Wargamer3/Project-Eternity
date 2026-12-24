using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the dungeons' files say of the characters a scene's World Names ask for, for the previews of the scene editor.
    /// </summary>
    public static class SceneCharacterDefinitions
    {
        /// <summary>
        /// The characters of all the dungeons' files, read once for all the previews.
        /// </summary>
        private static Dictionary<string, DungeonEventModel> DicLoadedDefinition;

        /// <summary>
        /// The characters of the cfgs a World Name lists, in its order. Empty when it is not a character of the game or one of them is not known.
        /// </summary>
        public static List<DungeonEventModel> GetSets(string WorldName)
        {
            List<DungeonEventModel> ListSet = new List<DungeonEventModel>();
            int CopyIndex = WorldName.IndexOf(EditedSceneCharacter.CopySeparator);
            if (CopyIndex >= 0)
            {
                WorldName = WorldName.Substring(0, CopyIndex);
            }

            EditedSceneCharacter.TakeLight(ref WorldName);
            if (WorldName.IndexOf(EditedSceneCharacter.ConfigSeparator) < 0)
            {
                return ListSet;
            }

            foreach (string SetName in WorldName.Split(new string[] { EditedSceneCharacter.SetSeparator }, StringSplitOptions.None))
            {
                DungeonEventModel Definition;
                if (!GetDefinitions().TryGetValue(SetName, out Definition))
                {
                    ListSet.Clear();
                    return ListSet;
                }

                ListSet.Add(Definition);
            }

            return ListSet;
        }

        /// <summary>
        /// The model of the shadow the character of a World Name casts, the first its cfgs name, or an empty text for one that casts none.
        /// </summary>
        public static string GetShadowPath(string WorldName)
        {
            foreach (DungeonEventModel ActiveSet in GetSets(WorldName))
            {
                if (ActiveSet.ShadowModelName.Length == 0)
                {
                    continue;
                }

                string ShadowPath = BrightSkyContent.GetPackedModelPath(ActiveSet.PackPath, ActiveSet.ShadowModelName);
                if (File.Exists(ShadowPath))
                {
                    return ShadowPath;
                }

                return string.Empty;
            }

            return string.Empty;
        }

        private static Dictionary<string, DungeonEventModel> GetDefinitions()
        {
            if (DicLoadedDefinition != null)
            {
                return DicLoadedDefinition;
            }

            DicLoadedDefinition = new Dictionary<string, DungeonEventModel>(StringComparer.OrdinalIgnoreCase);
            if (!Directory.Exists(DungeonDefinition.ContentPath))
            {
                return DicLoadedDefinition;
            }

            foreach (string DungeonPath in Directory.GetFiles(DungeonDefinition.ContentPath, "*" + DungeonDefinition.FileExtension))
            {
                FileStream DungeonStream = new FileStream(DungeonPath, FileMode.Open, FileAccess.Read);
                BinaryReader BR = new BinaryReader(DungeonStream);
                DungeonDefinition LoadedDungeon = new DungeonDefinition(BR);
                BR.Close();
                foreach (DungeonEventModel ActiveModel in LoadedDungeon.ListEventModel)
                {
                    string SetName = ActiveModel.PackPath + EditedSceneCharacter.ConfigSeparator + ActiveModel.ConfigName;
                    if (!DicLoadedDefinition.ContainsKey(SetName))
                    {
                        DicLoadedDefinition.Add(SetName, ActiveModel);
                    }
                }
            }

            return DicLoadedDefinition;
        }
    }
}
