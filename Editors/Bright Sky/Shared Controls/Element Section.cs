using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// Edits the selected element of a list: with the fields of its type, or with a property grid for a type that has none.
    /// </summary>
    public class ElementSection : Panel
    {
        private readonly List<FieldPanel> ListFieldPanel;
        private readonly PropertyGrid pgElement;
        private List<string> ListHiddenProperty;
        private FieldPanel ActivePanel;
        private object EditedObject;

        /// <summary>
        /// The user changed a value of the element.
        /// </summary>
        public event EventHandler<ElementChangedEventArgs> ElementChanged;

        /// <summary>
        /// The help box describes the field the user is on.
        /// </summary>
        public HelpLabel Help { get; set; }

        /// <summary>
        /// Whether the element is in the property grid, which takes the room it gets, and not in fields, which have their own height.
        /// </summary>
        public bool IsGridShown
        {
            get
            {
                return ActivePanel == null;
            }
        }

        public ElementSection(List<FieldPanel> ListFieldPanel)
        {
            this.ListFieldPanel = ListFieldPanel;
            ListHiddenProperty = new List<string>();

            pgElement = new PropertyGrid();
            pgElement.Dock = DockStyle.Fill;
            pgElement.ToolbarVisible = false;
            pgElement.HelpVisible = false;
            pgElement.PropertyValueChanged += pgElement_PropertyValueChanged;
            pgElement.SelectedGridItemChanged += pgElement_SelectedGridItemChanged;
            Controls.Add(pgElement);

            foreach (FieldPanel ActiveFields in ListFieldPanel)
            {
                ActiveFields.AutoScroll = false;
                ActiveFields.FieldChanged += FieldPanel_FieldChanged;
                ActiveFields.FieldEntered += FieldPanel_FieldEntered;
                Controls.Add(ActiveFields);
            }

            if (ListFieldPanel.Count > 0)
            {
                ActivePanel = ListFieldPanel[0];
            }

            ShowActivePanel();
        }

        /// <summary>
        /// Leaves properties out of the property grid: the lists shown beside it.
        /// </summary>
        public void HideProperties(List<string> ListHiddenProperty)
        {
            this.ListHiddenProperty = ListHiddenProperty;
        }

        /// <summary>
        /// Shows another element, or empty fields for null.
        /// </summary>
        public void SetObject(object NewObject)
        {
            EditedObject = NewObject;
            if (NewObject == null)
            {
                pgElement.SelectedObject = null;
                if (ActivePanel != null)
                {
                    ActivePanel.SetObject(null);
                }

                return;
            }

            ActivePanel = GetPanel(NewObject);
            if (ActivePanel != null)
            {
                ActivePanel.SetObject(NewObject);
            }
            else
            {
                pgElement.SelectedObject = new PropertyView(NewObject, new List<string>(), ListHiddenProperty);
            }

            ShowActivePanel();
        }

        /// <summary>
        /// Null for an object that no panel is for.
        /// </summary>
        private FieldPanel GetPanel(object ShownObject)
        {
            foreach (FieldPanel ActiveFields in ListFieldPanel)
            {
                if (ActiveFields.IsFor(ShownObject))
                {
                    return ActiveFields;
                }
            }

            return null;
        }

        public void RefreshFields()
        {
            if (EditedObject != null && GetPanel(EditedObject) != ActivePanel)
            {
                // The change made it another kind of object.
                SetObject(EditedObject);
                return;
            }

            if (ActivePanel != null)
            {
                ActivePanel.RefreshFields();
            }
            else
            {
                pgElement.Refresh();
            }
        }

        private void ShowActivePanel()
        {
            pgElement.Visible = ActivePanel == null;
            foreach (FieldPanel ActiveFields in ListFieldPanel)
            {
                ActiveFields.Visible = ActiveFields == ActivePanel;
            }

            if (ActivePanel != null)
            {
                Height = ActivePanel.GetFullHeight();
            }
        }

        private void TellElementChanged(string PropertyName)
        {
            if (ElementChanged != null)
            {
                ElementChanged(this, new ElementChangedEventArgs(EditedObject, PropertyName));
            }
        }

        private void FieldPanel_FieldChanged(object sender, EventArgs e)
        {
            string PropertyPath = ((FieldRow)sender).PropertyPath;
            TellElementChanged(PropertyPath.Substring(PropertyPath.LastIndexOf('.') + 1));
        }

        private void FieldPanel_FieldEntered(object sender, EventArgs e)
        {
            FieldRow EnteredRow = (FieldRow)sender;
            Help.Describe(EnteredRow.Title, EnteredRow.GetDescription());
        }

        private void pgElement_PropertyValueChanged(object sender, PropertyValueChangedEventArgs e)
        {
            TellElementChanged(e.ChangedItem.PropertyDescriptor.Name);
        }

        private void pgElement_SelectedGridItemChanged(object sender, SelectedGridItemChangedEventArgs e)
        {
            // A grid selects its first line by itself: only the one the user is in tells what it describes.
            if (pgElement.ContainsFocus && e.NewSelection != null && e.NewSelection.PropertyDescriptor != null)
            {
                PropertyDescriptor EnteredProperty = e.NewSelection.PropertyDescriptor;
                Help.Describe(EnteredProperty.DisplayName, EnteredProperty.Description);
            }
        }
    }
}
