using System;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// The fields of one type of object, in groups stacked in columns.
    /// </summary>
    public class FieldPanel : Panel
    {
        private const int GroupSpacing = 8;

        public readonly Type EditedType;

        /// <summary>
        /// The kind of object the panel is for, empty when the type tells enough.
        /// </summary>
        private readonly string KindName;
        private readonly List<FieldGroup> ListGroup;
        private int ColumnLeft;
        private int ColumnWidth;
        private int NextGroupTop;

        /// <summary>
        /// The user changed a field: the sender is its row.
        /// </summary>
        public event EventHandler FieldChanged;

        /// <summary>
        /// The user came to a field: the sender is its row.
        /// </summary>
        public event EventHandler FieldEntered;

        public FieldPanel(Type EditedType)
            : this(EditedType, string.Empty)
        {
        }

        public FieldPanel(Type EditedType, string KindName)
        {
            this.EditedType = EditedType;
            this.KindName = KindName;
            ListGroup = new List<FieldGroup>();
            Dock = DockStyle.Fill;
            AutoScroll = true;
        }

        /// <summary>
        /// Whether the panel has the fields of an object.
        /// </summary>
        public bool IsFor(object ShownObject)
        {
            if (ShownObject.GetType() != EditedType)
            {
                return false;
            }

            IKindObject ShownKind = ShownObject as IKindObject;
            return ShownKind == null || ShownKind.KindName == KindName;
        }

        /// <summary>
        /// The next groups go in a new column, to the right of those there are.
        /// </summary>
        public void StartColumn(int Width)
        {
            if (ColumnWidth > 0)
            {
                ColumnLeft += ColumnWidth + GroupSpacing;
            }

            ColumnWidth = Width;
            NextGroupTop = 0;
        }

        /// <summary>
        /// Adds a group under the last one, which has all its fields by then.
        /// </summary>
        public FieldGroup AddGroup(string Title, int LabelWidth)
        {
            if (NextGroupTop > 0)
            {
                NextGroupTop = ListGroup[ListGroup.Count - 1].Bottom + GroupSpacing;
            }

            FieldGroup NewGroup = new FieldGroup(Title, EditedType, ColumnWidth, LabelWidth);
            NewGroup.Location = new Point(ColumnLeft, NextGroupTop);
            NextGroupTop = NewGroup.Bottom;
            ListGroup.Add(NewGroup);
            Controls.Add(NewGroup);
            NewGroup.FieldChanged += FieldGroup_FieldChanged;
            NewGroup.FieldEntered += FieldGroup_FieldEntered;
            return NewGroup;
        }

        public void SetObject(object EditedObject)
        {
            foreach (FieldGroup ActiveGroup in ListGroup)
            {
                ActiveGroup.SetObject(EditedObject);
            }
        }

        public void RefreshFields()
        {
            foreach (FieldGroup ActiveGroup in ListGroup)
            {
                ActiveGroup.RefreshFields();
            }
        }

        /// <summary>
        /// The edited object's properties that have a field here.
        /// </summary>
        public List<string> GetPropertyNames()
        {
            List<string> ListPropertyName = new List<string>();
            foreach (FieldGroup ActiveGroup in ListGroup)
            {
                ActiveGroup.FillPropertyNames(ListPropertyName);
            }

            return ListPropertyName;
        }

        /// <summary>
        /// The height that shows every group.
        /// </summary>
        public int GetFullHeight()
        {
            int FullHeight = 0;
            foreach (FieldGroup ActiveGroup in ListGroup)
            {
                FullHeight = Math.Max(FullHeight, ActiveGroup.Bottom + GroupSpacing);
            }

            return FullHeight;
        }

        private void FieldGroup_FieldChanged(object sender, EventArgs e)
        {
            if (FieldChanged != null)
            {
                FieldChanged(sender, e);
            }
        }

        private void FieldGroup_FieldEntered(object sender, EventArgs e)
        {
            if (FieldEntered != null)
            {
                FieldEntered(sender, e);
            }
        }
    }
}
