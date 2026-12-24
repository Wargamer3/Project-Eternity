using System;
using System.IO;
using System.Collections;
using System.Windows.Forms;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// Edits the villages of Dark Cloud 2: the parts the party places, what their future needs and brings back, who lives in them, and what stands there
    /// from the start.
    /// </summary>
    public partial class DarkCloud2VillageEditor : BaseEditor
    {
        private const string GUIRootPath = "Bright Sky 2/Villages";
        private const string ListedName = "Villages";
        private const string TableExtension = ".cfg";
        private const int NumberWidth = 40;
        private const int ValueWidth = 60;
        private const int KindWidth = 100;
        private const int NameWidth = 190;

        private DarkCloud2VillageFiles ActiveFiles;

        public DarkCloud2VillageEditor()
        {
            InitializeComponent();
        }

        public DarkCloud2VillageEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            LoadVillages();
        }

        /// <summary>
        /// One entry: the villages share their parts and their residents.
        /// </summary>
        public override EditorInfo[] LoadEditors()
        {
            string TableFolder = "Bright Sky 2/Data/";
            Directory.CreateDirectory("Content/" + TableFolder);

            EditorInfo VillageInfo = new EditorInfo(new string[] { GUIRootPath }, TableFolder, new string[] { TableExtension }, typeof(DarkCloud2VillageEditor), false);
            Dictionary<string, string> DicPathByName = new Dictionary<string, string>();
            DicPathByName.Add(ListedName, "Content/" + TableFolder);
            VillageInfo.ItemContainer = new ItemContainer(GUIRootPath + "/", "Content/" + TableFolder, DicPathByName);
            return new EditorInfo[] { VillageInfo };
        }

        private void LoadVillages()
        {
            List<string> ListLoadError = new List<string>();
            ActiveFiles = new DarkCloud2VillageFiles(ListLoadError);
            Text = "Villages - Dark Cloud 2 Village Editor";

            // Saving files read in part would lose the rest of them.
            tsmSave.Enabled = ListLoadError.Count == 0;
            if (ListLoadError.Count > 0)
            {
                MessageBox.Show(string.Join("\n", ListLoadError));
            }

            tcVillage.TabPages.Clear();
            tcVillage.TabPages.Add(CreatePartPage());
            tcVillage.TabPages.Add(CreateConditionPage());
            tcVillage.TabPages.Add(CreateFuturePage());
            tcVillage.TabPages.Add(CreateResidentPage());
            tcVillage.TabPages.Add(CreateStartPage());
        }

        private ElementPage CreatePartPage()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("No.", ElementColumn.ColumnKinds.Property, nameof(VillagePartEntry.Number), NumberWidth));
            ListColumn.Add(new ElementColumn("Name", ElementColumn.ColumnKinds.Property, nameof(VillagePartEntry.Name), NameWidth));

            List<ElementSource> ListSource = new List<ElementSource>();
            ListSource.Add(CreateSource(DarkCloud2VillageSource.EveryVillage, "Every village", ActiveFiles.ListSharedPart, true));
            for (int V = 0; V < VillageNames.ArrayVillageName.Length; ++V)
            {
                ListSource.Add(CreateSource(V, VillageNames.ArrayVillageName[V] + " only", ActiveFiles.ListOwnPart[V], true));
            }

            List<ElementColumn> ListMaterialColumn = new List<ElementColumn>();
            ListMaterialColumn.Add(new ElementColumn("Count", ElementColumn.ColumnKinds.Property, nameof(VillageMaterial.Count), ValueWidth));
            ListMaterialColumn.Add(new ElementColumn("Item", ElementColumn.ColumnKinds.Text, string.Empty, NameWidth));
            return new ElementPage("Parts", "The houses, trees, fences and everything else the party makes and places.", new ElementList("Parts", ListColumn, false, true),
                ListSource, new ElementSection(new List<FieldPanel> { DarkCloud2VillageFields.CreatePartPanel() }), new List<string> { nameof(VillagePartEntry.ListMaterial) },
                new ElementList("Made from", ListMaterialColumn, true, false), new ElementSection(new List<FieldPanel> { DarkCloud2VillageFields.CreateMaterialPanel() }));
        }

        private ElementPage CreateConditionPage()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("No.", ElementColumn.ColumnKinds.Index, string.Empty, NumberWidth));
            ListColumn.Add(new ElementColumn("Name", ElementColumn.ColumnKinds.Property, nameof(VillageConditionEntry.Name), NameWidth));
            ListColumn.Add(new ElementColumn("True when", ElementColumn.ColumnKinds.Property, nameof(VillageConditionEntry.Kind), KindWidth));

            List<ElementSource> ListSource = new List<ElementSource>();
            foreach (VillageFuture ActiveFuture in ActiveFiles.Conditions.ListFuture)
            {
                ListSource.Add(CreateSource(ActiveFuture.VillageNumber, VillageNames.ArrayVillageName[ActiveFuture.VillageNumber], ActiveFuture.ListCondition, true));
            }

            return new ElementPage("Conditions", "What the party has to do in each village. The Future tab tells what they bring back.",
                new ElementList("Conditions", ListColumn, false, true), ListSource, new ElementSection(DarkCloud2VillageFields.CreateConditionPanels(ActiveFiles.Names)));
        }

        private ElementPage CreateFuturePage()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("No.", ElementColumn.ColumnKinds.Index, string.Empty, NumberWidth));
            ListColumn.Add(new ElementColumn("Name", ElementColumn.ColumnKinds.Property, nameof(VillageRequest.Name), NameWidth));
            ListColumn.Add(new ElementColumn("Percent", ElementColumn.ColumnKinds.Property, nameof(VillageRequest.Percent), ValueWidth));
            ListColumn.Add(new ElementColumn("Conditions", ElementColumn.ColumnKinds.Elements, nameof(VillageRequest.ListCondition), KindWidth));

            List<ElementSource> ListSource = new List<ElementSource>();
            foreach (VillageFuture ActiveFuture in ActiveFiles.Conditions.ListFuture)
            {
                ListSource.Add(CreateSource(ActiveFuture.VillageNumber, VillageNames.ArrayVillageName[ActiveFuture.VillageNumber], ActiveFuture.ListRequest, true));
            }

            return new ElementPage("Future", "What each village brings back a hundred years later once all its conditions are met.",
                new ElementList("Brought back", ListColumn, false, true), ListSource, new ElementSection(new List<FieldPanel> { DarkCloud2VillageFields.CreateRequestPanel() }));
        }

        private ElementPage CreateResidentPage()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("No.", ElementColumn.ColumnKinds.Property, nameof(VillageResidentEntry.Number), NumberWidth));
            ListColumn.Add(new ElementColumn("Name", ElementColumn.ColumnKinds.Property, nameof(VillageResidentEntry.Name), KindWidth));
            ListColumn.Add(new ElementColumn("Wishes", ElementColumn.ColumnKinds.Count, nameof(VillageResidentEntry.ListWish), ValueWidth));

            List<ElementColumn> ListWishColumn = new List<ElementColumn>();
            ListWishColumn.Add(new ElementColumn("Wants", ElementColumn.ColumnKinds.Property, nameof(VillageWishEntry.Kind), KindWidth));
            return new ElementPage("Residents", "Who can live in the villages, and what they want of a house: all of their wishes, none for someone who takes any.",
                new ElementList("Residents", ListColumn, false, false),
                new List<ElementSource> { CreateSource(DarkCloud2VillageSource.EveryVillage, "Residents", ActiveFiles.ListResident, true) },
                new ElementSection(new List<FieldPanel> { DarkCloud2VillageFields.CreateResidentPanel() }), new List<string> { nameof(VillageResidentEntry.ListWish) },
                new ElementList("Wishes", ListWishColumn, false, false), new ElementSection(DarkCloud2VillageFields.CreateWishPanels(ActiveFiles.Names)));
        }

        private ElementPage CreateStartPage()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("X", ElementColumn.ColumnKinds.Property, nameof(VillageStartEntry.X), ValueWidth));
            ListColumn.Add(new ElementColumn("Z", ElementColumn.ColumnKinds.Property, nameof(VillageStartEntry.Z), ValueWidth));
            ListColumn.Add(new ElementColumn("Part", ElementColumn.ColumnKinds.Text, string.Empty, NameWidth));

            List<ElementSource> ListSource = new List<ElementSource>();
            for (int V = 0; V < VillageNames.ArrayVillageName.Length; ++V)
            {
                ListSource.Add(CreateSource(V, VillageNames.ArrayVillageName[V], ActiveFiles.ListStartFile[V].ListPart, false));
            }

            return new ElementPage("Start", "What stands in each village at its first visit. A part that does not fit where it is put is left out.",
                new ElementList("There from the start", ListColumn, true, false), ListSource,
                new ElementSection(new List<FieldPanel> { DarkCloud2VillageFields.CreateStartPanel(ActiveFiles.Names) }));
        }

        private DarkCloud2VillageSource CreateSource(int VillageNumber, string GroupName, IList ListElement, bool IsFixed)
        {
            return new DarkCloud2VillageSource(ActiveFiles, VillageNumber, GroupName, ListElement, IsFixed);
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            // Clicking the menu does not leave the field being typed in.
            Validate();
            ActiveFiles.Save();
        }
    }
}
