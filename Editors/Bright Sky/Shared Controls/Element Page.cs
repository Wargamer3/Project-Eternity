using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A tab for a list of the edited file: the list, the lists its selected element holds when the page has a second one, and the values of the
    /// elements selected in both.
    /// </summary>
    public class ElementPage : TabPage
    {
        private const int PageMargin = 6;
        private const int DescriptionHeight = 34;

        private readonly string Title;
        private readonly ElementList MainList;
        private readonly ElementSection MainSection;
        private readonly List<string> ListChildProperty;
        private readonly ElementList ChildList;
        private readonly ElementSection ChildSection;
        private readonly Panel pnlSections;

        /// <summary>
        /// The user changed a value of a selected element.
        /// </summary>
        public event EventHandler<ElementChangedEventArgs> ElementChanged;

        /// <summary>
        /// A page whose elements hold no list of their own.
        /// </summary>
        public ElementPage(string Title, string Description, ElementList MainList, List<ElementSource> ListSource, ElementSection MainSection)
            : this(Title, Description, MainList, ListSource, MainSection, new List<string>(), null, null)
        {
        }

        public ElementPage(string Title, string Description, ElementList MainList, List<ElementSource> ListSource, ElementSection MainSection,
            List<string> ListChildProperty, ElementList ChildList, ElementSection ChildSection)
        {
            this.Title = Title;
            this.MainList = MainList;
            this.MainSection = MainSection;
            this.ListChildProperty = ListChildProperty;
            this.ChildList = ChildList;
            this.ChildSection = ChildSection;
            Padding = new Padding(PageMargin);
            UseVisualStyleBackColor = true;

            HelpLabel lblHelp = new HelpLabel();
            pnlSections = new Panel();
            pnlSections.Dock = DockStyle.Fill;
            pnlSections.AutoScroll = true;
            GroupBox gbElement = new GroupBox();
            gbElement.Text = "Selected element";
            gbElement.Dock = DockStyle.Fill;
            gbElement.Padding = new Padding(PageMargin, 4, PageMargin, PageMargin);
            gbElement.Controls.Add(pnlSections);
            gbElement.Controls.Add(lblHelp);
            Controls.Add(gbElement);

            // The control added last is docked first.
            if (ChildList != null)
            {
                gbElement.Text = "Selected elements";
                AddSection(ChildSection, lblHelp);
                AddList(ChildList);
            }

            MainSection.HideProperties(ListChildProperty);
            AddSection(MainSection, lblHelp);
            AddList(MainList);

            if (Description.Length > 0)
            {
                Label lblDescription = new Label();
                lblDescription.Text = Description;
                lblDescription.Dock = DockStyle.Top;
                lblDescription.Height = DescriptionHeight;
                Controls.Add(lblDescription);
            }

            MainList.SetSources(ListSource);
            ShowMainElement();
            UpdateTitle();
        }

        private void AddList(ElementList AddedList)
        {
            Splitter ListSplitter = new Splitter();
            ListSplitter.Dock = DockStyle.Left;
            ListSplitter.Width = PageMargin;
            Controls.Add(ListSplitter);
            Controls.Add(AddedList);
            AddedList.ElementChosen += ElementList_ElementChosen;
            AddedList.ListChanged += ElementList_ListChanged;
        }

        private void AddSection(ElementSection AddedSection, HelpLabel lblHelp)
        {
            AddedSection.Help = lblHelp;
            AddedSection.ElementChanged += ElementSection_ElementChanged;
            pnlSections.Controls.Add(AddedSection);
        }

        /// <summary>
        /// Writes the lines and the fields again, after a change on another page.
        /// </summary>
        public void RefreshElements()
        {
            MainList.RefreshRows();
            MainSection.RefreshFields();
            if (ChildList != null)
            {
                ChildList.RefreshRows();
                ChildSection.RefreshFields();
            }
        }

        private void ShowMainElement()
        {
            ElementRow MainRow = MainList.SelectedRow;
            ShowElement(MainSection, MainRow);
            if (ChildList != null)
            {
                List<ElementSource> ListChildSource = new List<ElementSource>();
                if (MainRow != null)
                {
                    foreach (string ActiveProperty in ListChildProperty)
                    {
                        ListChildSource.Add(MainRow.Source.CreateChildSource(MainRow.ShownObject, ActiveProperty));
                    }
                }

                ChildList.SetSources(ListChildSource);
                ShowElement(ChildSection, ChildList.SelectedRow);
            }

            ArrangeSections();
        }

        private static void ShowElement(ElementSection ChangedSection, ElementRow ShownRow)
        {
            if (ShownRow == null)
            {
                ChangedSection.SetObject(null);
                return;
            }

            ChangedSection.SetObject(ShownRow.ShownObject);
        }

        /// <summary>
        /// Fields take their own height, a property grid what is left. The first control of the panel is docked last.
        /// </summary>
        private void ArrangeSections()
        {
            pnlSections.SuspendLayout();
            if (MainSection.IsGridShown)
            {
                MainSection.Dock = DockStyle.Fill;
                pnlSections.Controls.SetChildIndex(MainSection, 0);
            }
            else
            {
                MainSection.Dock = DockStyle.Top;
                pnlSections.Controls.SetChildIndex(MainSection, pnlSections.Controls.Count - 1);
            }

            if (ChildSection != null)
            {
                if (MainSection.IsGridShown)
                {
                    ChildSection.Dock = DockStyle.Bottom;
                }
                else if (ChildSection.IsGridShown)
                {
                    ChildSection.Dock = DockStyle.Fill;
                }
                else
                {
                    ChildSection.Dock = DockStyle.Top;
                }
            }

            pnlSections.ResumeLayout();
        }

        private void UpdateTitle()
        {
            Text = Title + " (" + MainList.GetElementCount() + ")";
        }

        private void ElementList_ElementChosen(object sender, EventArgs e)
        {
            if (sender == MainList)
            {
                ShowMainElement();
                return;
            }

            ShowElement(ChildSection, ChildList.SelectedRow);
            ArrangeSections();
        }

        private void ElementList_ListChanged(object sender, EventArgs e)
        {
            MainList.RefreshRows();
            UpdateTitle();
        }

        private void ElementSection_ElementChanged(object sender, ElementChangedEventArgs e)
        {
            if (ElementChanged != null)
            {
                ElementChanged(this, e);
            }

            RefreshElements();
        }
    }
}
