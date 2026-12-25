using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lists everything a chest can hold.
    public sealed class DungeonGearConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
        {
            return true;
        }

        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context)
        {
            return true;
        }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            List<string> ListRow = new List<string>();
            ListRow.Add(string.Empty);
            List<string> ListGearPath = new List<string>();
            foreach (GearCatalog.GearKinds GearKind in Enum.GetValues<GearCatalog.GearKinds>())
            {
                GearCatalog.CopyPaths(GearKind, ListGearPath);
                foreach (string GearPath in ListGearPath)
                {
                    ListRow.Add(GearCatalog.GetRowPrefix(GearKind) + GearPath);
                }
            }

            ListRow.Sort(StringComparer.Ordinal);
            return new StandardValuesCollection(ListRow);
        }
    }
}
