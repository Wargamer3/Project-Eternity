using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lists the AI profiles an editor can choose from.
    public sealed class AIProfileNameConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
        {
            return true;
        }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            List<string> ListName = new List<string>();
            ListName.Add(string.Empty);
            foreach (string ProfilePath in Directory.GetFiles(CharacterAIProfile.FolderPath, "*" + CharacterAIProfile.Extension))
            {
                ListName.Add(Path.GetFileNameWithoutExtension(ProfilePath));
            }

            ListName.Sort(StringComparer.Ordinal);
            return new StandardValuesCollection(ListName);
        }
    }
}
