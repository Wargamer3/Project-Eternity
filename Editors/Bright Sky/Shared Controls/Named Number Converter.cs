using System;
using System.ComponentModel;
using System.Globalization;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// Shows the meaning of a number the game's data only holds as a number, such as 20 Monster, and lists the known ones in a drop-down. Any
    /// other number can be typed.
    /// </summary>
    public class NamedNumberConverter : Int32Converter
    {
        private readonly int[] ArrayNumber;
        private readonly string[] ArrayName;

        /// <summary>
        /// The names are in the order of their numbers.
        /// </summary>
        public NamedNumberConverter(int[] ArrayNumber, string[] ArrayName)
        {
            this.ArrayNumber = ArrayNumber;
            this.ArrayName = ArrayName;
        }

        public override bool GetStandardValuesSupported(ITypeDescriptorContext Context)
        {
            return true;
        }

        public override bool GetStandardValuesExclusive(ITypeDescriptorContext Context)
        {
            return false;
        }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext Context)
        {
            return new StandardValuesCollection(ArrayNumber);
        }

        public override object ConvertTo(ITypeDescriptorContext Context, CultureInfo Culture, object Value, Type DestinationType)
        {
            if (DestinationType == typeof(string) && Value is int)
            {
                int NumberIndex = Array.IndexOf(ArrayNumber, (int)Value);
                if (NumberIndex >= 0)
                {
                    return Value + " " + ArrayName[NumberIndex];
                }
            }

            return base.ConvertTo(Context, Culture, Value, DestinationType);
        }

        public override object ConvertFrom(ITypeDescriptorContext Context, CultureInfo Culture, object Value)
        {
            string EnteredText = Value as string;
            if (EnteredText != null)
            {
                return base.ConvertFrom(Context, Culture, GetNumberText(EnteredText));
            }

            return base.ConvertFrom(Context, Culture, Value);
        }

        /// <summary>
        /// The base only refuses types: a text that does not start with a number means nothing.
        /// </summary>
        public override bool IsValid(ITypeDescriptorContext Context, object Value)
        {
            string EnteredText = Value as string;
            if (EnteredText != null)
            {
                return base.IsValid(Context, GetNumberText(EnteredText));
            }

            return base.IsValid(Context, Value);
        }

        private static string GetNumberText(string EnteredText)
        {
            return EnteredText.Trim().Split(' ')[0];
        }
    }
}
