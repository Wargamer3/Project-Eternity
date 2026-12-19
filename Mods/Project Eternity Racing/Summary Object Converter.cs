using System;
using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Text;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Expands an object in a property grid as ExpandableObjectConverter does, but shows its values on its collapsed line instead of its class name:
    /// "ForwardDragCoefficient: 0.00085 | RightDragCoefficient: 0.00483 | ...". Numbers keep three decimals, or three significant digits below 0.01,
    /// a list shows its count,
    /// and an object that expands in turn is left out, so the line stays short; an object with only such values shows how many it has.
    /// </summary>
    public class SummaryObjectConverter : ExpandableObjectConverter
    {
        private const string Separator = " | ";

        public override object ConvertTo(ITypeDescriptorContext Context, CultureInfo Culture, object Value, Type DestinationType)
        {
            if (DestinationType != typeof(string) || Value == null)
            {
                return base.ConvertTo(Context, Culture, Value, DestinationType);
            }

            StringBuilder Summary = new StringBuilder();
            int NestedCount = 0;
            foreach (PropertyDescriptor ActiveProperty in TypeDescriptor.GetProperties(Value, new Attribute[] { BrowsableAttribute.Yes }))
            {
                object PropertyValue = ActiveProperty.GetValue(Value);
                if (PropertyValue != null && ActiveProperty.Converter is ExpandableObjectConverter)
                {
                    NestedCount++;
                    continue;
                }

                if (Summary.Length > 0)
                {
                    Summary.Append(Separator);
                }

                Summary.Append(ActiveProperty.DisplayName);
                Summary.Append(": ");
                Summary.Append(GetValueText(PropertyValue, ActiveProperty.Converter, Culture));
            }

            if (Summary.Length == 0)
            {
                return "(" + NestedCount + " groups)";
            }

            return Summary.ToString();
        }

        private static string GetValueText(object PropertyValue, TypeConverter Converter, CultureInfo Culture)
        {
            if (PropertyValue == null)
            {
                return "none";
            }

            if (PropertyValue is float)
            {
                return GetNumberText((float)PropertyValue, Culture);
            }

            if (PropertyValue is double)
            {
                return GetNumberText((double)PropertyValue, Culture);
            }

            if (PropertyValue is string)
            {
                if ((string)PropertyValue == "")
                {
                    return "none";
                }

                return (string)PropertyValue;
            }

            if (PropertyValue is ICollection)
            {
                return ((ICollection)PropertyValue).Count + " items";
            }

            return Converter.ConvertToString(null, Culture, PropertyValue);
        }

        private static string GetNumberText(double Number, CultureInfo Culture)
        {
            if (Number != 0 && Math.Abs(Number) < 0.01)
            {
                return Number.ToString("G3", Culture);
            }

            return Number.ToString("0.###", Culture);
        }
    }
}
