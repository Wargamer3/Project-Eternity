using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Windows.Forms;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.RacingScreen;

namespace ProjectEternity.Editors.RacingMapEditor
{
    /// <summary>
    /// Edits a vehicle type file. The ship model list picks the type's look: Shapes draws its shape layout, and a ship type from Content/Racing/Ships
    /// gives its part folder, whose model parts are listed by category. A checked part is one the type offers: a style part, or wings with their own scales,
    /// both named after their file until renamed in the property grid, where the engines, hulls and brakes are edited too.
    /// The viewer shows a craft of the type with its first part of each category; clicking an offered part puts it on that craft.
    /// </summary>
    public partial class RacingVehicleEditor : BaseEditor
    {
        private const string ShipsFolder = "Racing/Ships";
        private const string ShapesChoice = "Shapes";
        private const string WingsCategory = "Wings";

        /// <summary>
        /// The original's part categories, in the order the list shows them. A category folder not named here comes after them.
        /// </summary>
        private static readonly string[] ArrayCategoryOrder = new string[] { "Body", WingsCategory, "Front", "Sides", "Cockpit", "Spoiler", "Tail" };

        private RacingVehicle ActiveVehicle;
        private string ActiveVehiclePath;
        /// <summary>
        /// The craft the viewer shows, which only lives in the editor.
        /// </summary>
        private RacingCraft PreviewCraft;
        /// <summary>
        /// Set while the lists are filled or their checks are set, so that their events do not change the vehicle.
        /// </summary>
        private bool IsFillingShipModel;

        public RacingVehicleEditor()
        {
            InitializeComponent();
        }

        public RacingVehicleEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                ActiveVehicle = new RacingVehicle();
                SaveItem(FilePath, FilePath);
            }

            LoadVehicle(FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathRacingVehicles }, "Racing/Vehicles/", new string[] { ".perv" }, typeof(RacingVehicleEditor))
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveVehicle.Save(BW);

            BW.Close();
            FS.Close();
        }

        private void LoadVehicle(string VehicleFilePath)
        {
            ActiveVehiclePath = VehicleFilePath.Substring(0, VehicleFilePath.Length - 5).Substring(24);

            ActiveVehicle = new RacingVehicle(ActiveVehiclePath);
            pgVehicle.SelectedObject = ActiveVehicle;
            VehicleViewer.Preload();
            ShowVehicleChange();
            Text = ActiveVehiclePath + " - Racing Vehicle Editor";
        }

        /// <summary>
        /// The ship model lists are filled once their handles exist: a list view made later checks its items again, which would choose them.
        /// </summary>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            FillShipTypes();
            FillShipParts();
        }

        /// <summary>
        /// Lists Shapes and every ship type folder, and selects the vehicle's. The Thrusters folder beside them holds the thrusters, not a ship type.
        /// </summary>
        private void FillShipTypes()
        {
            IsFillingShipModel = true;
            cboShipType.Items.Clear();
            cboShipType.Items.Add(ShapesChoice);
            cboShipType.SelectedIndex = 0;
            if (Directory.Exists("Content/" + ShipsFolder))
            {
                foreach (string ShipTypeFolder in Directory.GetDirectories("Content/" + ShipsFolder))
                {
                    string ShipType = Path.GetFileName(ShipTypeFolder);
                    if (ShipType == ShipModelParts.ThrusterFolder || ShipType == ShipModelParts.EnvironmentFolder || ShipType == ShipPartWear.WearFolder)
                    {
                        continue;
                    }

                    cboShipType.Items.Add(ShipType);
                    if (ActiveVehicle.Model.PartFolder == ShipsFolder + "/" + ShipType)
                    {
                        cboShipType.SelectedIndex = cboShipType.Items.Count - 1;
                    }
                }
            }

            IsFillingShipModel = false;
        }

        /// <summary>
        /// Lists the parts of the vehicle's part folder in a group per category, those the vehicle offers checked and shown with their name.
        /// </summary>
        private void FillShipParts()
        {
            IsFillingShipModel = true;
            lvShipParts.BeginUpdate();
            lvShipParts.Items.Clear();
            lvShipParts.Groups.Clear();

            string PartFolderPath = "Content/" + ActiveVehicle.Model.PartFolder;
            if (ActiveVehicle.Model.PartFolder.Length > 0 && Directory.Exists(PartFolderPath))
            {
                foreach (string Category in GetCategories(PartFolderPath))
                {
                    ListViewGroup CategoryGroup = new ListViewGroup(Category, Category);
                    lvShipParts.Groups.Add(CategoryGroup);
                    foreach (string PartFilePath in GetPartFiles(PartFolderPath, Category))
                    {
                        string ModelPart = Category + "/" + Path.GetFileNameWithoutExtension(PartFilePath);
                        ListViewItem PartItem = new ListViewItem("", CategoryGroup);
                        PartItem.Name = ModelPart;
                        PartItem.Checked = GetOfferedPartName(ModelPart).Length > 0;
                        ShowPartItemName(PartItem);
                        lvShipParts.Items.Add(PartItem);
                    }
                }
            }

            lvShipParts.EndUpdate();
            IsFillingShipModel = false;
        }

        /// <summary>
        /// Shows the part's file name, after the name the vehicle offers it under when that name differs.
        /// </summary>
        private void ShowPartItemName(ListViewItem PartItem)
        {
            string FileName = PartItem.Name.Substring(PartItem.Name.IndexOf('/') + 1);
            string OfferedPartName = GetOfferedPartName(PartItem.Name);
            if (OfferedPartName.Length == 0 || OfferedPartName == FileName)
            {
                PartItem.Text = FileName;
            }
            else
            {
                PartItem.Text = OfferedPartName + " (" + FileName + ")";
            }
        }

        /// <summary>
        /// The part folder's category folders, the original's categories first.
        /// </summary>
        private static List<string> GetCategories(string PartFolderPath)
        {
            List<string> ListFolderCategory = new List<string>();
            foreach (string CategoryFolder in Directory.GetDirectories(PartFolderPath))
            {
                ListFolderCategory.Add(Path.GetFileName(CategoryFolder));
            }

            List<string> ListCategory = new List<string>();
            foreach (string Category in ArrayCategoryOrder)
            {
                if (ListFolderCategory.Contains(Category))
                {
                    ListCategory.Add(Category);
                }
            }

            foreach (string Category in ListFolderCategory)
            {
                if (!ListCategory.Contains(Category))
                {
                    ListCategory.Add(Category);
                }
            }

            return ListCategory;
        }

        private static string[] GetPartFiles(string PartFolderPath, string Category)
        {
            string[] ArrayPartFilePath = Directory.GetFiles(Path.Combine(PartFolderPath, Category), "*.glb");
            Array.Sort(ArrayPartFilePath, StringComparer.OrdinalIgnoreCase);
            return ArrayPartFilePath;
        }

        /// <summary>
        /// The name of the style part or wings the vehicle offers with that model part, or an empty string when it offers none.
        /// </summary>
        private string GetOfferedPartName(string ModelPart)
        {
            foreach (ShipStylePart OfferedStylePart in ActiveVehicle.ListStylePart)
            {
                if (OfferedStylePart.ModelPart == ModelPart)
                {
                    return OfferedStylePart.Name;
                }
            }

            foreach (WingPerformance OfferedWing in ActiveVehicle.ListWing)
            {
                if (OfferedWing.ModelPart == ModelPart)
                {
                    return OfferedWing.Name;
                }
            }

            return "";
        }

        /// <summary>
        /// Offers the model part: as wings with neutral scales in the wings category, as a style part elsewhere, named after its file.
        /// </summary>
        private void OfferPart(string ModelPart)
        {
            string PartName = ModelPart.Substring(ModelPart.IndexOf('/') + 1);
            if (ShipModelLayout.GetPartCategory(ModelPart) == WingsCategory)
            {
                WingPerformance NewWing = new WingPerformance();
                NewWing.Name = PartName;
                NewWing.ModelPart = ModelPart;
                ActiveVehicle.ListWing.Add(NewWing);
            }
            else
            {
                ActiveVehicle.ListStylePart.Add(new ShipStylePart(PartName, ModelPart));
            }
        }

        /// <summary>
        /// Stops offering the style part or wings drawn with that model part.
        /// </summary>
        private void WithdrawPart(string ModelPart)
        {
            for (int S = ActiveVehicle.ListStylePart.Count - 1; S >= 0; --S)
            {
                if (ActiveVehicle.ListStylePart[S].ModelPart == ModelPart)
                {
                    ActiveVehicle.ListStylePart.RemoveAt(S);
                }
            }

            for (int W = ActiveVehicle.ListWing.Count - 1; W >= 0; --W)
            {
                if (ActiveVehicle.ListWing[W].ModelPart == ModelPart)
                {
                    ActiveVehicle.ListWing.RemoveAt(W);
                }
            }
        }

        /// <summary>
        /// Puts the offered part on the preview craft.
        /// </summary>
        private void PreviewPart(string ModelPart)
        {
            foreach (ShipStylePart OfferedStylePart in ActiveVehicle.ListStylePart)
            {
                if (OfferedStylePart.ModelPart == ModelPart)
                {
                    PreviewCraft.SetStylePart(ActiveVehicle, OfferedStylePart);
                }
            }

            foreach (WingPerformance OfferedWing in ActiveVehicle.ListWing)
            {
                if (OfferedWing.ModelPart == ModelPart)
                {
                    PreviewCraft.WingName = OfferedWing.Name;
                }
            }

            VehicleViewer.ShowCraft(ActiveVehicle, PreviewCraft);
        }

        /// <summary>
        /// Shows the vehicle's change. The preview craft keeps its parts while the vehicle still offers them all, otherwise it takes the first of each.
        /// Without wings, engines, hulls or brakes to pick, no craft can be shown.
        /// </summary>
        private void ShowVehicleChange()
        {
            pgVehicle.Refresh();
            if (ActiveVehicle.ListWing.Count == 0 || ActiveVehicle.ListEngine.Count == 0 || ActiveVehicle.ListHull.Count == 0 || ActiveVehicle.ListBrake.Count == 0)
            {
                return;
            }

            if (PreviewCraft == null || !IsPreviewCraftOffered())
            {
                PreviewCraft = new RacingCraft(ActiveVehiclePath, ActiveVehicle);
            }

            VehicleViewer.ShowCraft(ActiveVehicle, PreviewCraft);
        }

        private bool IsPreviewCraftOffered()
        {
            if (ActiveVehicle.GetWing(PreviewCraft.WingName) == null || ActiveVehicle.GetEngine(PreviewCraft.EngineName) == null)
            {
                return false;
            }

            if (ActiveVehicle.GetHull(PreviewCraft.HullName) == null || ActiveVehicle.GetBrake(PreviewCraft.BrakeName) == null)
            {
                return false;
            }

            List<string> ListPreviewCategory = new List<string>();
            foreach (string StylePartName in PreviewCraft.ListStylePartName)
            {
                ShipStylePart PreviewStylePart = ActiveVehicle.GetStylePart(StylePartName);
                if (PreviewStylePart == null)
                {
                    return false;
                }

                ListPreviewCategory.Add(PreviewStylePart.GetCategory());
            }

            foreach (string Category in ActiveVehicle.GetListStyleCategory())
            {
                if (!ListPreviewCategory.Contains(Category))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Shapes withdraws the style parts and the wings' models. A ship type offers every part of its folder, its wings with neutral scales.
        /// </summary>
        private void cboShipType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (IsFillingShipModel)
            {
                return;
            }

            ActiveVehicle.ListStylePart.Clear();
            if (cboShipType.SelectedIndex <= 0)
            {
                ActiveVehicle.Model.PartFolder = "";
                foreach (WingPerformance OfferedWing in ActiveVehicle.ListWing)
                {
                    OfferedWing.ModelPart = "";
                }
            }
            else
            {
                ActiveVehicle.ListWing.Clear();
                ActiveVehicle.Model.PartFolder = ShipsFolder + "/" + cboShipType.Items[cboShipType.SelectedIndex];
                string PartFolderPath = "Content/" + ActiveVehicle.Model.PartFolder;
                foreach (string Category in GetCategories(PartFolderPath))
                {
                    foreach (string PartFilePath in GetPartFiles(PartFolderPath, Category))
                    {
                        OfferPart(Category + "/" + Path.GetFileNameWithoutExtension(PartFilePath));
                    }
                }
            }

            FillShipParts();
            ShowVehicleChange();
        }

        private void lvShipParts_ItemSelectionChanged(object sender, ListViewItemSelectionChangedEventArgs e)
        {
            if (IsFillingShipModel || !e.IsSelected || !e.Item.Checked)
            {
                return;
            }

            PreviewPart(e.Item.Name);
        }

        /// <summary>
        /// Checking a part offers it, unchecking it stops offering it.
        /// </summary>
        private void lvShipParts_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (IsFillingShipModel)
            {
                return;
            }

            ListViewItem PartItem = lvShipParts.Items[e.Index];
            if (e.NewValue == CheckState.Checked)
            {
                OfferPart(PartItem.Name);
            }
            else
            {
                WithdrawPart(PartItem.Name);
            }

            ShowPartItemName(PartItem);
            ShowVehicleChange();
        }

        private void pgVehicle_PropertyValueChanged(object s, PropertyValueChangedEventArgs e)
        {
            if (e.ChangedItem.Label == "PartFolder")
            {
                FillShipTypes();
            }

            FillShipParts();
            ShowVehicleChange();
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, null);
        }
    }
}
