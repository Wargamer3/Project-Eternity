using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Text;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The settings an editor shows for an object, its public properties with a Category, as the Remote Control reads and writes them: Name=value pairs
    // joined by &. What a report lists can be sent back in a command.
    public static class RemoteSettings
    {
        // The settings of the object that differ from their defaults.
        public static string GetText(object SettingOwner)
        {
            StringBuilder SettingText = new StringBuilder();
            foreach (PropertyDescriptor Setting in LogicGraph.GetProperties(SettingOwner))
            {
                if (!Setting.ShouldSerializeValue(SettingOwner))
                {
                    continue;
                }

                if (SettingText.Length > 0)
                {
                    SettingText.Append('&');
                }

                SettingText.Append(Setting.Name + "=" + EscapeText(GetValueText(SettingOwner, Setting)));
            }

            return SettingText.ToString();
        }

        public static string GetValueText(object SettingOwner, PropertyDescriptor Setting)
        {
            return Setting.Converter.ConvertToInvariantString(Setting.GetValue(SettingOwner));
        }

        private static string EscapeText(string Text)
        {
            return Text.Replace("%", "%25").Replace("&", "%26").Replace("+", "%2B").Replace("\r", string.Empty).Replace("\n", "%0A");
        }

        // Null when the object has no setting of that name.
        public static PropertyDescriptor GetSetting(object SettingOwner, string SettingName)
        {
            return LogicGraph.GetProperties(SettingOwner).Find(SettingName, true);
        }

        // Gives the object the settings of a line, except those the command reads itself. False when one of them is unknown or can't take its value.
        public static bool SetValues(object SettingOwner, NameValueCollection LineSettings, List<string> ListCommandName, out string Refusal)
        {
            Refusal = string.Empty;
            foreach (string SettingName in LineSettings.AllKeys)
            {
                if (ListCommandName.Contains(SettingName))
                {
                    continue;
                }

                if (!SetValue(SettingOwner, SettingName, LineSettings[SettingName], out Refusal))
                {
                    return false;
                }
            }

            return true;
        }

        public static bool SetValue(object SettingOwner, string SettingName, string ValueText, out string Refusal)
        {
            Refusal = string.Empty;
            PropertyDescriptor Setting = GetSetting(SettingOwner, SettingName);
            if (Setting == null)
            {
                Refusal = "There is no setting " + SettingName + ". The settings are " + GetNames(SettingOwner) + ".";
                return false;
            }

            if (!Setting.Converter.IsValid(ValueText))
            {
                Refusal = SettingName + " can't be " + ValueText + ". It is " + GetValueKind(Setting) + ".";
                return false;
            }

            Setting.SetValue(SettingOwner, Setting.Converter.ConvertFromInvariantString(ValueText));
            return true;
        }

        private static string GetNames(object SettingOwner)
        {
            List<string> ListSettingName = new List<string>();
            foreach (PropertyDescriptor Setting in LogicGraph.GetProperties(SettingOwner))
            {
                ListSettingName.Add(Setting.Name);
            }

            return string.Join(", ", ListSettingName);
        }

        private static string GetValueKind(PropertyDescriptor Setting)
        {
            if (Setting.PropertyType.IsEnum)
            {
                return "one of " + string.Join(", ", Enum.GetNames(Setting.PropertyType));
            }
            if (Setting.PropertyType == typeof(bool))
            {
                return "True or False";
            }
            if (Setting.PropertyType == typeof(int))
            {
                return "a whole number";
            }
            if (Setting.PropertyType == typeof(float))
            {
                return "a number";
            }

            return "a text";
        }

        // One line for each setting: what it takes, its value on a new object and what it controls.
        public static void WriteDescriptions(StringBuilder Report, object NewSettingOwner)
        {
            foreach (PropertyDescriptor Setting in LogicGraph.GetProperties(NewSettingOwner))
            {
                Report.AppendLine("    " + Setting.Name + ", " + GetValueKind(Setting) + " (" + GetValueText(NewSettingOwner, Setting) + "): " + Setting.Description);
            }
        }
    }
}
