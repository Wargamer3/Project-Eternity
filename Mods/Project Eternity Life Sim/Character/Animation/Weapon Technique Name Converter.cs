using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lists the weapon techniques an editor can choose from.
    public sealed class WeaponTechniqueNameConverter : StringConverter
    {
        public static List<string> GetNames()
        {
            List<string> ListName = new List<string>();
            foreach (string TechniquePath in Directory.GetFiles(WeaponTechnique.ContentFolder, "*" + WeaponTechnique.FileExtension, SearchOption.AllDirectories))
            {
                ListName.Add(Path.ChangeExtension(Path.GetRelativePath(WeaponTechnique.ContentFolder, TechniquePath), null).Replace('\\', '/'));
            }

            ListName.Sort(StringComparer.OrdinalIgnoreCase);
            return ListName;
        }

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
        {
            return true;
        }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            List<string> ListName = GetNames();
            ListName.Insert(0, string.Empty);
            return new StandardValuesCollection(ListName);
        }
    }
}
