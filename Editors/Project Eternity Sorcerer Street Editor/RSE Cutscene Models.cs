using System;
using System.Globalization;
using System.IO;

namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    /// <summary>
    /// One model file per cutscene model, shared by every scene that shows it: characters by native id, like the dialogue portraits,
    /// maps and objects by their native file name, and effects by their path in the native files, since a scene's own effect
    /// and the global data/EFFECT one can share a name.
    /// </summary>
    public static class RseCutsceneModels
    {
        public const string CharacterPrefix = "DUMMY_CHARA_";

        public static string GetDefaultDirectory()
        {
            return Path.GetFullPath(Path.Combine("Content", "Sorcerer Street", "Models", "Cutscenes"));
        }

        public static string GetCharacterModelPath(string CutsceneModelDirectory, int CharacterId)
        {
            return Path.Combine(CutsceneModelDirectory, "Characters", CharacterId.ToString(CultureInfo.InvariantCulture) + ".glb");
        }

        public static string GetCharacterAccessoryPath(string CutsceneModelDirectory, int CharacterId)
        {
            return Path.Combine(CutsceneModelDirectory, "Characters", CharacterId.ToString(CultureInfo.InvariantCulture) + " Accessory.glb");
        }

        public static int GetCharacterId(string SourceName)
        {
            return int.Parse(SourceName.Substring(CharacterPrefix.Length, 3), CultureInfo.InvariantCulture);
        }

        public static string GetObjectModelPath(string CutsceneModelDirectory, string SourceName)
        {
            if (SourceName.StartsWith(CharacterPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return GetCharacterModelPath(CutsceneModelDirectory, GetCharacterId(SourceName));
            }

            string FileName = Path.ChangeExtension(SourceName, ".glb");
            if (FileName.StartsWith("map_", StringComparison.OrdinalIgnoreCase))
            {
                return Path.Combine(CutsceneModelDirectory, "Maps", FileName);
            }

            return Path.Combine(CutsceneModelDirectory, "Objects", FileName);
        }

        public static string GetEffectModelPath(string CutsceneModelDirectory, string EffectFileName)
        {
            return Path.Combine(CutsceneModelDirectory, "Effects", Path.ChangeExtension(EffectFileName, ".glb"));
        }
    }
}
