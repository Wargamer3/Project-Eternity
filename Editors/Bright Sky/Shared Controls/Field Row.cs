using System;
using System.Collections;
using System.ComponentModel;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A line of a field group: it shows a property of the edited object and changes it when the user does. The property's name can lead through
    /// another object, such as Attributes.Fire, or to an element of an array, such as ArrayElement.3.
    /// </summary>
    public abstract class FieldRow
    {
        protected const int RowHeight = 26;
        protected const int LabelLeft = 8;
        private const int LabelDrop = 3;

        public readonly string Title;
        public readonly string PropertyPath;
        protected bool IsFilling;
        private object EditedObject;

        /// <summary>
        /// The user changed the value.
        /// </summary>
        public event EventHandler Changed;

        /// <summary>
        /// The user came to the field.
        /// </summary>
        public event EventHandler Entered;

        protected FieldRow(string Title, string PropertyPath)
        {
            this.Title = Title;
            this.PropertyPath = PropertyPath;
        }

        /// <summary>
        /// Puts the line's controls in the group and returns the line's height.
        /// </summary>
        public abstract int AddControls(GroupBox gbOwner, int RowTop, int FieldLeft, int FieldWidth);

        /// <summary>
        /// Shows a value, or nothing for null.
        /// </summary>
        protected abstract void ShowValue(object ShownValue);

        /// <summary>
        /// Shows the property of another object, or nothing for null.
        /// </summary>
        public void SetObject(object NewObject)
        {
            EditedObject = NewObject;
            RefreshValue();
        }

        public void RefreshValue()
        {
            IsFilling = true;
            ShowValue(GetValue());
            IsFilling = false;
        }

        /// <summary>
        /// The property's value, or null without an edited object.
        /// </summary>
        protected object GetValue()
        {
            if (EditedObject == null)
            {
                return null;
            }

            return GetProperty().GetValue(GetPropertyOwner());
        }

        /// <summary>
        /// The object holding the property: the edited one, or the one the property's name leads to.
        /// </summary>
        protected object GetPropertyOwner()
        {
            object PropertyOwner = EditedObject;
            string[] ArrayName = PropertyPath.Split('.');
            for (int N = 0; N < ArrayName.Length - 1; ++N)
            {
                PropertyOwner = GetProperty(PropertyOwner, ArrayName[N]).GetValue(PropertyOwner);
            }

            return PropertyOwner;
        }

        protected PropertyDescriptor GetProperty()
        {
            return GetProperty(GetPropertyOwner(), PropertyPath.Substring(PropertyPath.LastIndexOf('.') + 1));
        }

        private static PropertyDescriptor GetProperty(object PropertyOwner, string PropertyName)
        {
            if (PropertyOwner is Array)
            {
                return new ArrayElementProperty(PropertyName, PropertyOwner.GetType().GetElementType());
            }

            return TypeDescriptor.GetProperties(PropertyOwner)[PropertyName];
        }

        protected IList GetList()
        {
            return (IList)GetValue();
        }

        public string GetDescription()
        {
            if (EditedObject == null)
            {
                return string.Empty;
            }

            if (GetPropertyOwner() is Array)
            {
                // The property holding the array describes its elements.
                return GetProperty(EditedObject, PropertyPath.Split('.')[0]).Description;
            }

            return GetProperty().Description;
        }

        protected void ChangeValue(object NewValue)
        {
            if (IsFilling || EditedObject == null || Equals(GetValue(), NewValue))
            {
                return;
            }

            GetProperty().SetValue(GetPropertyOwner(), NewValue);
            TellChanged();
        }

        protected void TellChanged()
        {
            if (Changed != null)
            {
                Changed(this, EventArgs.Empty);
            }
        }

        protected void AddLabel(GroupBox gbOwner, int RowTop)
        {
            Label lblTitle = new Label();
            lblTitle.Text = Title + ":";
            lblTitle.AutoSize = true;
            lblTitle.Location = new System.Drawing.Point(LabelLeft, RowTop + LabelDrop);
            gbOwner.Controls.Add(lblTitle);
        }

        protected void AddField(GroupBox gbOwner, Control FieldControl, int Left, int Top, int Width)
        {
            FieldControl.Location = new System.Drawing.Point(Left, Top);
            FieldControl.Width = Width;
            FieldControl.Enter += Field_Enter;
            gbOwner.Controls.Add(FieldControl);
        }

        private void Field_Enter(object sender, EventArgs e)
        {
            if (Entered != null)
            {
                Entered(this, EventArgs.Empty);
            }
        }
    }
}
