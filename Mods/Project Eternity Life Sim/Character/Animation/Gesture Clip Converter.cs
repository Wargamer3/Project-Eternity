using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lists the animations an editor can choose from.
    public sealed class GestureClipConverter : StringConverter
    {
        private const string FolderPath = "Content/Life Sim/Characters/Animations";

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
        {
            return true;
        }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            List<string> ListName = new List<string>();
            ListName.Add(string.Empty);
            foreach (string ClipPath in Directory.GetFiles(FolderPath, "*.fbx", SearchOption.AllDirectories))
            {
                ListName.Add(Path.GetFileNameWithoutExtension(ClipPath));
            }

            ListName.Sort(StringComparer.OrdinalIgnoreCase);
            return new StandardValuesCollection(ListName);
        }
    }
}
