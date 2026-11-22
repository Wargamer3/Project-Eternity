using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class CreatureSounds
    {
        private static readonly Lazy<Dictionary<string, string>> DicDeathSound;

        static CreatureSounds()
        {
            DicDeathSound = new Lazy<Dictionary<string, string>>(LoadDeathSounds);
        }


        private static Dictionary<string, string> LoadDeathSounds()
        {
            string Path = System.IO.Path.Combine(ProjectEternity.Core.ContentPaths.GetReadPath("Content"), "Sorcerer Street", "Creature Death Sounds.json");
            Dictionary<string, string> DicSound = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path));
            if (DicSound == null)
            {
                throw new InvalidDataException("The creature death sound catalog is empty.");
            }
            return new Dictionary<string, string>(DicSound, StringComparer.OrdinalIgnoreCase);
        }

        public static string DeathSoundPath(string CreatureName)
        {
            if (CreatureName == null || !DicDeathSound.Value.TryGetValue(CreatureName, out string Sound))
            {
                throw new InvalidDataException("No death sound is configured for creature '" + CreatureName + "'.");
            }
            string Path = System.IO.Path.Combine(ProjectEternity.Core.ContentPaths.GetReadPath("Content"), Sound.Replace('/', System.IO.Path.DirectorySeparatorChar));
            if (!File.Exists(Path))
            {
                throw new FileNotFoundException("The creature death sound is missing.", Path);
            }
            return Path;
        }
    }
}
