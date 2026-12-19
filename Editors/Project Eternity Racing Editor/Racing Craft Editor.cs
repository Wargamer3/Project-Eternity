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
    /// Edits a craft file: the vehicle type it is, one part of each kind among those the vehicle offers, and its paint in the property grid.
    /// The part list has a group per kind, the wings, engines, hulls and brakes, then the style categories, the craft's part of each checked.
    /// Checking a part puts it in place of its group's part and shows the craft with it at once.
    /// </summary>
    public partial class RacingCraftEditor : BaseEditor
    {
        private const string WingsGroup = "Wings";
        private const string EngineGroup = "Engine";
        private const string HullGroup = "Hull";
        private const string BrakesGroup = "Brakes";

        private RacingCraft ActiveCraft;
        private RacingVehicle ActiveVehicle;
        /// <summary>
        /// Set while the lists are filled or their checks are set, so that their events do not change the craft.
        /// </summary>
        private bool IsFillingCraft;

        public RacingCraftEditor()
        {
            InitializeComponent();
        }

        public RacingCraftEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                string VehiclePath = GetVehiclePaths()[0];
                ActiveCraft = new RacingCraft(VehiclePath, new RacingVehicle(VehiclePath));
                SaveItem(FilePath, FilePath);
            }

            ActiveCraft = new RacingCraft(FilePath);
            ActiveVehicle = new RacingVehicle(ActiveCraft.VehiclePath);
            pgCraft.SelectedObject = ActiveCraft;
            CraftViewer.Preload();
            CraftViewer.ShowCraft(ActiveVehicle, ActiveCraft);
            Text = Path.GetFileNameWithoutExtension(FilePath) + " - Racing Craft Editor";
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathRacingCrafts }, "Racing/Crafts/", new string[] { RacingCraft.CraftExtension }, typeof(RacingCraftEditor))
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            ActiveCraft.SaveFile(ItemPath);
        }

        /// <summary>
        /// The vehicle types, relative to their folder and without their extension, in name order.
        /// </summary>
        private static List<string> GetVehiclePaths()
        {
            List<string> ListVehiclePath = new List<string>();
            string VehiclesFolder = RacingVehicle.VehiclesFolder;
            foreach (string VehicleFilePath in Directory.GetFiles(VehiclesFolder, "*" + RacingVehicle.VehicleExtension, SearchOption.AllDirectories))
            {
                string VehiclePath = VehicleFilePath.Substring(VehiclesFolder.Length, VehicleFilePath.Length - VehiclesFolder.Length - RacingVehicle.VehicleExtension.Length);
                ListVehiclePath.Add(VehiclePath.Replace('\\', '/'));
            }

            ListVehiclePath.Sort();
            return ListVehiclePath;
        }

        /// <summary>
        /// The lists are filled once their handles exist: a list view made later checks its items again, which would choose them.
        /// </summary>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            FillVehicles();
            FillCraftParts();
        }

        private void FillVehicles()
        {
            IsFillingCraft = true;
            cboVehicle.Items.Clear();
            foreach (string VehiclePath in GetVehiclePaths())
            {
                cboVehicle.Items.Add(VehiclePath);
                if (VehiclePath == ActiveCraft.VehiclePath)
                {
                    cboVehicle.SelectedIndex = cboVehicle.Items.Count - 1;
                }
            }

            IsFillingCraft = false;
        }

        /// <summary>
        /// Lists the parts the vehicle offers in a group per kind, the craft's part of each kind checked.
        /// </summary>
        private void FillCraftParts()
        {
            IsFillingCraft = true;
            lvCraftParts.BeginUpdate();
            lvCraftParts.Items.Clear();
            lvCraftParts.Groups.Clear();

            List<string> ListWingName = new List<string>();
            foreach (WingPerformance OfferedWing in ActiveVehicle.ListWing)
            {
                ListWingName.Add(OfferedWing.Name);
            }

            AddPartGroup(WingsGroup, ListWingName, ActiveCraft.WingName);

            List<string> ListEngineName = new List<string>();
            foreach (EnginePerformance OfferedEngine in ActiveVehicle.ListEngine)
            {
                ListEngineName.Add(OfferedEngine.Name);
            }

            AddPartGroup(EngineGroup, ListEngineName, ActiveCraft.EngineName);

            List<string> ListHullName = new List<string>();
            foreach (HullPerformance OfferedHull in ActiveVehicle.ListHull)
            {
                ListHullName.Add(OfferedHull.Name);
            }

            AddPartGroup(HullGroup, ListHullName, ActiveCraft.HullName);

            List<string> ListBrakeName = new List<string>();
            foreach (BrakePerformance OfferedBrake in ActiveVehicle.ListBrake)
            {
                ListBrakeName.Add(OfferedBrake.Name);
            }

            AddPartGroup(BrakesGroup, ListBrakeName, ActiveCraft.BrakeName);

            foreach (string Category in ActiveVehicle.GetListStyleCategory())
            {
                List<string> ListStylePartName = new List<string>();
                foreach (ShipStylePart OfferedStylePart in ActiveVehicle.GetListStylePart(Category))
                {
                    ListStylePartName.Add(OfferedStylePart.Name);
                }

                AddPartGroup(Category, ListStylePartName, ActiveCraft.GetStylePartName(ActiveVehicle, Category));
            }

            lvCraftParts.EndUpdate();
            IsFillingCraft = false;
        }

        private void AddPartGroup(string GroupName, List<string> ListPartName, string ChosenPartName)
        {
            ListViewGroup PartGroup = new ListViewGroup(GroupName, GroupName);
            lvCraftParts.Groups.Add(PartGroup);
            foreach (string PartName in ListPartName)
            {
                ListViewItem PartItem = new ListViewItem(PartName, PartGroup);
                PartItem.Name = PartName;
                PartItem.Checked = PartName == ChosenPartName;
                lvCraftParts.Items.Add(PartItem);
            }
        }

        /// <summary>
        /// Puts the part in place of its group's part, checks it alone in its group and shows the craft with it.
        /// </summary>
        private void ChooseCraftPart(ListViewItem ChosenPartItem)
        {
            string GroupName = ChosenPartItem.Group.Name;
            switch (GroupName)
            {
                case WingsGroup:
                    ActiveCraft.WingName = ChosenPartItem.Name;
                    break;

                case EngineGroup:
                    ActiveCraft.EngineName = ChosenPartItem.Name;
                    break;

                case HullGroup:
                    ActiveCraft.HullName = ChosenPartItem.Name;
                    break;

                case BrakesGroup:
                    ActiveCraft.BrakeName = ChosenPartItem.Name;
                    break;

                default:
                    ActiveCraft.SetStylePart(ActiveVehicle, ActiveVehicle.GetStylePart(ChosenPartItem.Name));
                    break;
            }

            IsFillingCraft = true;
            foreach (ListViewItem PartItem in ChosenPartItem.Group.Items)
            {
                PartItem.Checked = PartItem == ChosenPartItem;
            }

            IsFillingCraft = false;
            ShowCraftChange();
        }

        private void ShowCraftChange()
        {
            pgCraft.Refresh();
            CraftViewer.ShowCraft(ActiveVehicle, ActiveCraft);
        }

        /// <summary>
        /// Another vehicle gives the craft the first part it offers of each kind. The paint stays.
        /// </summary>
        private void cboVehicle_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (IsFillingCraft)
            {
                return;
            }

            string VehiclePath = cboVehicle.Items[cboVehicle.SelectedIndex].ToString();
            ShipPaint CraftPaint = ActiveCraft.Paint;
            ActiveVehicle = new RacingVehicle(VehiclePath);
            ActiveCraft = new RacingCraft(VehiclePath, ActiveVehicle);
            ActiveCraft.Paint = CraftPaint;
            pgCraft.SelectedObject = ActiveCraft;
            FillCraftParts();
            ShowCraftChange();
        }

        /// <summary>
        /// Checking a part chooses it. Each kind keeps one part, so the chosen part cannot be unchecked.
        /// </summary>
        private void lvCraftParts_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (IsFillingCraft)
            {
                return;
            }

            if (e.NewValue == CheckState.Unchecked)
            {
                e.NewValue = CheckState.Checked;
                return;
            }

            ChooseCraftPart(lvCraftParts.Items[e.Index]);
        }

        private void pgCraft_PropertyValueChanged(object s, PropertyValueChangedEventArgs e)
        {
            CraftViewer.ShowCraft(ActiveVehicle, ActiveCraft);
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, null);
        }
    }
}
