using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lists the models of the weapons an editor can choose from.
    public sealed class WeaponModelConverter : StringConverter
    {
        private const string FolderPath = "Content/Life Sim/Assets/Models/Weapons";

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
        {
            return true;
        }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            List<string> ListName = new List<string>();
            ListName.Add(string.Empty);
            foreach (string ModelPath in Directory.GetFiles(FolderPath, "*.glb", SearchOption.AllDirectories))
            {
                ListName.Add(Path.GetRelativePath(FolderPath, ModelPath).Replace('\\', '/'));
            }

            ListName.Sort(StringComparer.OrdinalIgnoreCase);
            return new StandardValuesCollection(ListName);
        }
    }
}
