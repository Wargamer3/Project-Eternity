using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Shows what is in a list, in place of the word Collection.
    public sealed class DungeonListConverter : CollectionConverter
    {
        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType != typeof(string) || context == null)
            {
                return base.ConvertTo(context, culture, value, destinationType);
            }

            List<string> ListText = new List<string>();
            foreach (object ListedItem in (IEnumerable)value)
            {
                ListText.Add(ListedItem.ToString());
            }

            if (ListText.Count == 0)
            {
                return "None";
            }

            return string.Join(", ", ListText);
        }
    }
}
