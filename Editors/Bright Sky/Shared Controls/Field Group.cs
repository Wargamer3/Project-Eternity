using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A titled group of fields, one per line. The type of each property gives its field: a number, a text, a check box or a drop-down.
    /// </summary>
    public class FieldGroup : GroupBox
    {
        private const int FirstRowTop = 20;
        private const int BottomMargin = 8;
        private const int RightMargin = 10;

        private readonly Type EditedType;
        private readonly int LabelWidth;
        private readonly List<FieldRow> ListRow;
        private int NextRowTop;

        /// <summary>
        /// The user changed a field: the sender is its row.
        /// </summary>
        public event EventHandler FieldChanged;

        /// <summary>
        /// The user came to a field: the sender is its row.
        /// </summary>
        public event EventHandler FieldEntered;

        public FieldGroup(string Title, Type EditedType, int GroupWidth, int LabelWidth)
        {
            this.EditedType = EditedType;
            this.LabelWidth = LabelWidth;
            ListRow = new List<FieldRow>();
            NextRowTop = FirstRowTop;
            Text = Title;
            Width = GroupWidth;
        }

        public void AddField(string Title, string PropertyPath)
        {
            PropertyDescriptor AddedProperty = GetProperty(PropertyPath);
            if (AddedProperty.PropertyType == typeof(bool))
            {
                AddRow(new CheckRow(Title, PropertyPath));
            }
            else if (AddedProperty.Converter.GetStandardValuesSupported())
            {
                AddRow(new ChoiceRow(Title, PropertyPath, AddedProperty.Converter));
            }
            else if (AddedProperty.PropertyType == typeof(string))
            {
                AddRow(new TextRow(Title, PropertyPath, 0, null));
            }
            else
            {
                AddRow(new NumberRow(Title, PropertyPath, AddedProperty.PropertyType));
            }
        }

        /// <summary>
        /// A number whose meanings a converter lists: the property itself has none.
        /// </summary>
        public void AddChoice(string Title, string PropertyPath, TypeConverter ValueConverter)
        {
            AddRow(new ChoiceRow(Title, PropertyPath, ValueConverter));
        }

        public void AddLongText(string Title, string PropertyPath)
        {
            AddLongText(Title, PropertyPath, TextRow.UsualTextHeight);
        }

        public void AddLongText(string Title, string PropertyPath, int TextHeight)
        {
            AddRow(new TextRow(Title, PropertyPath, TextHeight, null));
        }

        /// <summary>
        /// The property holds the path of a sound file, or an empty text.
        /// </summary>
        public void AddSound(string Title, string PropertyPath)
        {
            AddRow(new SoundRow(Title, PropertyPath));
        }

        public void AddFile(string Title, string PropertyPath, ContentFile NamedFile)
        {
            AddRow(new TextRow(Title, PropertyPath, 0, NamedFile));
        }

        public void AddNumberArray(string Title, string PropertyPath, int NumberCount)
        {
            AddRow(new NumberArrayRow(Title, PropertyPath, GetProperty(PropertyPath).PropertyType.GetElementType(), NumberCount));
        }

        public void AddFlagList(string PropertyPath)
        {
            AddFlagList(PropertyPath, GetProperty(PropertyPath).PropertyType);
        }

        /// <summary>
        /// The property can hold the flags as a plain number.
        /// </summary>
        public void AddFlagList(string PropertyPath, Type FlagType)
        {
            AddRow(new FlagListRow(Text, PropertyPath, FlagType));
        }

        public void AddNumberList(string PropertyPath)
        {
            AddRow(new NumberListRow(Text, PropertyPath));
        }

        public void AddFileList(string PropertyPath, ContentFile NamedFile)
        {
            AddRow(new FileListRow(Text, PropertyPath, NamedFile));
        }

        /// <summary>
        /// Shows another object's values, or nothing for null.
        /// </summary>
        public void SetObject(object EditedObject)
        {
            foreach (FieldRow ActiveRow in ListRow)
            {
                ActiveRow.SetObject(EditedObject);
            }

            Enabled = EditedObject != null;
        }

        public void RefreshFields()
        {
            foreach (FieldRow ActiveRow in ListRow)
            {
                ActiveRow.RefreshValue();
            }
        }

        /// <summary>
        /// Adds the edited object's properties that have a field here.
        /// </summary>
        public void FillPropertyNames(List<string> ListPropertyName)
        {
            foreach (FieldRow ActiveRow in ListRow)
            {
                ListPropertyName.Add(ActiveRow.PropertyPath.Split('.')[0]);
            }
        }

        private PropertyDescriptor GetProperty(string PropertyPath)
        {
            PropertyDescriptor FoundProperty = null;
            Type OwnerType = EditedType;
            foreach (string ActiveName in PropertyPath.Split('.'))
            {
                if (OwnerType.IsArray)
                {
                    FoundProperty = new ArrayElementProperty(ActiveName, OwnerType.GetElementType());
                }
                else
                {
                    FoundProperty = TypeDescriptor.GetProperties(OwnerType)[ActiveName];
                }

                OwnerType = FoundProperty.PropertyType;
            }

            return FoundProperty;
        }

        private void AddRow(FieldRow NewRow)
        {
            ListRow.Add(NewRow);
            NextRowTop += NewRow.AddControls(this, NextRowTop, LabelWidth, Width - LabelWidth - RightMargin);
            Height = NextRowTop + BottomMargin;
            NewRow.Changed += FieldRow_Changed;
            NewRow.Entered += FieldRow_Entered;
        }

        private void FieldRow_Changed(object sender, EventArgs e)
        {
            if (FieldChanged != null)
            {
                FieldChanged(sender, e);
            }
        }

        private void FieldRow_Entered(object sender, EventArgs e)
        {
            if (FieldEntered != null)
            {
                FieldEntered(sender, e);
            }
        }
    }
}
