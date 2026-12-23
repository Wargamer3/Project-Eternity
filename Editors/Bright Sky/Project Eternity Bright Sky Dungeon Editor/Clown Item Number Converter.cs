using System;
using System.Globalization;
using System.ComponentModel;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// Shows a Happy Clown item number with its item's name, and lists the dungeon's script items in the drop-down.
    /// </summary>
    public class ClownItemNumberConverter : Int32Converter
    {
        public const char NameSeparator = ':';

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
            // The property grid hands the edited number as a plain object.
            ClownItemNumber EditedNumber = Context.Instance as ClownItemNumber;
            if (EditedNumber == null)
            {
                return new StandardValuesCollection(Array.Empty<int>());
            }

            return new StandardValuesCollection(EditedNumber.GetListScriptItemNumber());
        }

        public override object ConvertTo(ITypeDescriptorContext Context, CultureInfo Culture, object Value, Type DestinationType)
        {
            if (Context != null && Value != null && DestinationType == typeof(string))
            {
                ClownItemNumber EditedNumber = Context.Instance as ClownItemNumber;
                if (EditedNumber != null)
                {
                    return EditedNumber.GetText(Convert.ToInt32(Value));
                }
            }

            return base.ConvertTo(Context, Culture, Value, DestinationType);
        }

        public override object ConvertFrom(ITypeDescriptorContext Context, CultureInfo Culture, object Value)
        {
            string EnteredText = Value.ToString();
            int SeparatorIndex = EnteredText.IndexOf(NameSeparator);
            if (SeparatorIndex >= 0)
            {
                EnteredText = EnteredText.Substring(0, SeparatorIndex);
            }

            return base.ConvertFrom(Context, Culture, EnteredText);
        }
    }
}
