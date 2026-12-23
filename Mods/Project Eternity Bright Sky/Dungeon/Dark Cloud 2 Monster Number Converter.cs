using System.Globalization;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Shows a monster's number with its name and lists those of the game in the editor's drop-down. A number can be typed alone.
    /// </summary>
    public class DarkCloud2MonsterNumberConverter : Int32Converter
    {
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
            return new StandardValuesCollection(DarkCloud2Names.GetMonsterNumbers());
        }

        public override object ConvertTo(ITypeDescriptorContext Context, CultureInfo Culture, object Value, System.Type DestinationType)
        {
            if (DestinationType == typeof(string) && Value is int)
            {
                return DarkCloud2Names.GetMonsterText((int)Value);
            }

            return base.ConvertTo(Context, Culture, Value, DestinationType);
        }

        public override object ConvertFrom(ITypeDescriptorContext Context, CultureInfo Culture, object Value)
        {
            string EnteredText = Value as string;
            if (EnteredText != null)
            {
                return base.ConvertFrom(Context, Culture, EnteredText.Trim().Split(' ')[0]);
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
                return base.IsValid(Context, EnteredText.Trim().Split(' ')[0]);
            }

            return base.IsValid(Context, Value);
        }
    }
}
