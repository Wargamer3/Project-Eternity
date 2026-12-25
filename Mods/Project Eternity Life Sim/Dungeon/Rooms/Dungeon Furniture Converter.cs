using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lists what can stand on the ground of a room.
    public sealed class DungeonFurnitureConverter : StringConverter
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
            List<string> ListName = new List<string>();
            foreach (CatalogPage Page in Enum.GetValues<CatalogPage>())
            {
                foreach (CatalogItem Card in BuildCatalog.In(Page))
                {
                    if (Card.Rule == PlaceRule.Floor)
                    {
                        ListName.Add(Card.Name);
                    }
                }
            }

            ListName.Sort(StringComparer.Ordinal);
            return new StandardValuesCollection(ListName);
        }
    }
}
