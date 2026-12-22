namespace ProjectEternity.Editors.RacingMapEditor
{
    partial class ProjectEternityRacingMapEditor
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.tabToolBox = new System.Windows.Forms.TabControl();
            this.tabCollisionBoxes = new System.Windows.Forms.TabPage();
            this.tabTrack = new System.Windows.Forms.TabPage();
            this.pgTrackLayout = new System.Windows.Forms.PropertyGrid();
            this.pgTrackInfo = new System.Windows.Forms.PropertyGrid();
            this.tabTrackLayout = new System.Windows.Forms.TabPage();
            this.pgTrackObject = new System.Windows.Forms.PropertyGrid();
            this.pnlTrackLinks = new System.Windows.Forms.Panel();
            this.lsTrackLinks = new System.Windows.Forms.ListBox();
            this.btnLinkTrackObject = new System.Windows.Forms.Button();
            this.btnRemoveTrackLink = new System.Windows.Forms.Button();
            this.pnlTrackChoices = new System.Windows.Forms.Panel();
            this.lsTrackChoices = new System.Windows.Forms.ListBox();
            this.btnAddTrackChoice = new System.Windows.Forms.Button();
            this.btnRedirectTrackChoice = new System.Windows.Forms.Button();
            this.btnRemoveTrackChoice = new System.Windows.Forms.Button();
            this.pnlTrackObjects = new System.Windows.Forms.Panel();
            this.cboTrackObjectType = new System.Windows.Forms.ComboBox();
            this.btnAddTrackObject = new System.Windows.Forms.Button();
            this.btnRemoveTrackObject = new System.Windows.Forms.Button();
            this.cbLinkFromSelected = new System.Windows.Forms.CheckBox();
            this.lvTrackObjects = new System.Windows.Forms.ListView();
            this.btnSelectScenery = new System.Windows.Forms.Button();
            this.tsmSave = new System.Windows.Forms.ToolStripMenuItem();
            this.splitContainer1 = new System.Windows.Forms.SplitContainer();
            this.RacingMapViewer = new ProjectEternity.Editors.RacingMapEditor.RacingMapViewerControl();
            this.mnuToolBar = new System.Windows.Forms.MenuStrip();
            this.tslInformation = new System.Windows.Forms.ToolStripStatusLabel();
            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.gbCollisionBoxProperties = new System.Windows.Forms.GroupBox();
            this.pgCollisionBox = new System.Windows.Forms.PropertyGrid();
            this.gbCollisionBoxes = new System.Windows.Forms.GroupBox();
            this.lvCollisionsBoxes = new System.Windows.Forms.ListView();
            this.btnRemoveCollisionBox = new System.Windows.Forms.Button();
            this.btnAddCollisionBox = new System.Windows.Forms.Button();
            this.tabTrackMines = new System.Windows.Forms.TabPage();
            this.gbTrackMineProperties = new System.Windows.Forms.GroupBox();
            this.pgTrackMine = new System.Windows.Forms.PropertyGrid();
            this.gbTrackMines = new System.Windows.Forms.GroupBox();
            this.lvTrackMines = new System.Windows.Forms.ListView();
            this.btnRemoveTrackMine = new System.Windows.Forms.Button();
            this.btnAddTrackMine = new System.Windows.Forms.Button();
            this.tabToolBox.SuspendLayout();
            this.tabCollisionBoxes.SuspendLayout();
            this.tabTrack.SuspendLayout();
            this.tabTrackLayout.SuspendLayout();
            this.pnlTrackLinks.SuspendLayout();
            this.pnlTrackChoices.SuspendLayout();
            this.pnlTrackObjects.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).BeginInit();
            this.splitContainer1.Panel1.SuspendLayout();
            this.splitContainer1.Panel2.SuspendLayout();
            this.splitContainer1.SuspendLayout();
            this.mnuToolBar.SuspendLayout();
            this.statusStrip1.SuspendLayout();
            this.gbCollisionBoxProperties.SuspendLayout();
            this.gbCollisionBoxes.SuspendLayout();
            this.tabTrackMines.SuspendLayout();
            this.gbTrackMineProperties.SuspendLayout();
            this.gbTrackMines.SuspendLayout();
            this.SuspendLayout();
            // 
            // tabToolBox
            // 
            this.tabToolBox.Controls.Add(this.tabCollisionBoxes);
            this.tabToolBox.Controls.Add(this.tabTrack);
            this.tabToolBox.Controls.Add(this.tabTrackLayout);
            this.tabToolBox.Controls.Add(this.tabTrackMines);
            this.tabToolBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabToolBox.Location = new System.Drawing.Point(0, 0);
            this.tabToolBox.Name = "tabToolBox";
            this.tabToolBox.SelectedIndex = 0;
            this.tabToolBox.Size = new System.Drawing.Size(248, 523);
            this.tabToolBox.TabIndex = 1;
            // 
            // tabCollisionBoxes
            // 
            this.tabCollisionBoxes.Controls.Add(this.gbCollisionBoxProperties);
            this.tabCollisionBoxes.Controls.Add(this.gbCollisionBoxes);
            this.tabCollisionBoxes.Cursor = System.Windows.Forms.Cursors.Default;
            this.tabCollisionBoxes.Location = new System.Drawing.Point(4, 22);
            this.tabCollisionBoxes.Name = "tabCollisionBoxes";
            this.tabCollisionBoxes.Size = new System.Drawing.Size(240, 497);
            this.tabCollisionBoxes.TabIndex = 3;
            this.tabCollisionBoxes.Text = "Collision Boxes";
            this.tabCollisionBoxes.UseVisualStyleBackColor = true;
            // 
            // tabTrack
            // 
            this.tabTrack.Controls.Add(this.pgTrackLayout);
            this.tabTrack.Controls.Add(this.pgTrackInfo);
            this.tabTrack.Controls.Add(this.btnSelectScenery);
            this.tabTrack.Location = new System.Drawing.Point(4, 22);
            this.tabTrack.Name = "tabTrack";
            this.tabTrack.Size = new System.Drawing.Size(240, 497);
            this.tabTrack.TabIndex = 4;
            this.tabTrack.Text = "Track";
            this.tabTrack.UseVisualStyleBackColor = true;
            // 
            // pgTrackInfo
            // 
            this.pgTrackInfo.Dock = System.Windows.Forms.DockStyle.Top;
            this.pgTrackInfo.LineColor = System.Drawing.SystemColors.ControlDark;
            this.pgTrackInfo.Location = new System.Drawing.Point(0, 23);
            this.pgTrackInfo.Name = "pgTrackInfo";
            this.pgTrackInfo.Size = new System.Drawing.Size(240, 200);
            this.pgTrackInfo.TabIndex = 1;
            this.pgTrackInfo.PropertyValueChanged += new System.Windows.Forms.PropertyValueChangedEventHandler(this.pgTrackInfo_PropertyValueChanged);
            // 
            // pgTrackLayout
            // 
            this.pgTrackLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pgTrackLayout.LineColor = System.Drawing.SystemColors.ControlDark;
            this.pgTrackLayout.Location = new System.Drawing.Point(0, 223);
            this.pgTrackLayout.Name = "pgTrackLayout";
            this.pgTrackLayout.Size = new System.Drawing.Size(240, 274);
            this.pgTrackLayout.TabIndex = 2;
            this.pgTrackLayout.PropertyValueChanged += new System.Windows.Forms.PropertyValueChangedEventHandler(this.pgMapObject_PropertyValueChanged);
            // 
            // tabTrackLayout
            // 
            this.tabTrackLayout.Controls.Add(this.pgTrackObject);
            this.tabTrackLayout.Controls.Add(this.pnlTrackChoices);
            this.tabTrackLayout.Controls.Add(this.pnlTrackLinks);
            this.tabTrackLayout.Controls.Add(this.pnlTrackObjects);
            this.tabTrackLayout.Location = new System.Drawing.Point(4, 22);
            this.tabTrackLayout.Name = "tabTrackLayout";
            this.tabTrackLayout.Size = new System.Drawing.Size(240, 497);
            this.tabTrackLayout.TabIndex = 5;
            this.tabTrackLayout.Text = "Track Layout";
            this.tabTrackLayout.UseVisualStyleBackColor = true;
            // 
            // pnlTrackObjects
            // 
            this.pnlTrackObjects.Controls.Add(this.cboTrackObjectType);
            this.pnlTrackObjects.Controls.Add(this.btnAddTrackObject);
            this.pnlTrackObjects.Controls.Add(this.btnRemoveTrackObject);
            this.pnlTrackObjects.Controls.Add(this.cbLinkFromSelected);
            this.pnlTrackObjects.Controls.Add(this.lvTrackObjects);
            this.pnlTrackObjects.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTrackObjects.Location = new System.Drawing.Point(0, 0);
            this.pnlTrackObjects.Name = "pnlTrackObjects";
            this.pnlTrackObjects.Size = new System.Drawing.Size(240, 200);
            this.pnlTrackObjects.TabIndex = 0;
            // 
            // cboTrackObjectType
            // 
            this.cboTrackObjectType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboTrackObjectType.Location = new System.Drawing.Point(3, 4);
            this.cboTrackObjectType.Name = "cboTrackObjectType";
            this.cboTrackObjectType.Size = new System.Drawing.Size(100, 21);
            this.cboTrackObjectType.TabIndex = 0;
            // 
            // btnAddTrackObject
            // 
            this.btnAddTrackObject.Location = new System.Drawing.Point(106, 3);
            this.btnAddTrackObject.Name = "btnAddTrackObject";
            this.btnAddTrackObject.Size = new System.Drawing.Size(60, 23);
            this.btnAddTrackObject.TabIndex = 1;
            this.btnAddTrackObject.Text = "Add";
            this.btnAddTrackObject.UseVisualStyleBackColor = true;
            this.btnAddTrackObject.Click += new System.EventHandler(this.btnAddTrackObject_Click);
            // 
            // btnRemoveTrackObject
            // 
            this.btnRemoveTrackObject.Location = new System.Drawing.Point(170, 3);
            this.btnRemoveTrackObject.Name = "btnRemoveTrackObject";
            this.btnRemoveTrackObject.Size = new System.Drawing.Size(67, 23);
            this.btnRemoveTrackObject.TabIndex = 2;
            this.btnRemoveTrackObject.Text = "Remove";
            this.btnRemoveTrackObject.UseVisualStyleBackColor = true;
            this.btnRemoveTrackObject.Click += new System.EventHandler(this.btnRemoveTrackObject_Click);
            // 
            // cbLinkFromSelected
            // 
            this.cbLinkFromSelected.Checked = true;
            this.cbLinkFromSelected.CheckState = System.Windows.Forms.CheckState.Checked;
            this.cbLinkFromSelected.Location = new System.Drawing.Point(6, 29);
            this.cbLinkFromSelected.Name = "cbLinkFromSelected";
            this.cbLinkFromSelected.Size = new System.Drawing.Size(228, 17);
            this.cbLinkFromSelected.TabIndex = 3;
            this.cbLinkFromSelected.Text = "Link From Selected";
            this.cbLinkFromSelected.UseVisualStyleBackColor = true;
            // 
            // lvTrackObjects
            // 
            this.lvTrackObjects.HideSelection = false;
            this.lvTrackObjects.Location = new System.Drawing.Point(3, 50);
            this.lvTrackObjects.MultiSelect = false;
            this.lvTrackObjects.Name = "lvTrackObjects";
            this.lvTrackObjects.Size = new System.Drawing.Size(234, 146);
            this.lvTrackObjects.TabIndex = 4;
            this.lvTrackObjects.UseCompatibleStateImageBehavior = false;
            this.lvTrackObjects.View = System.Windows.Forms.View.List;
            this.lvTrackObjects.SelectedIndexChanged += new System.EventHandler(this.lvTrackObjects_SelectedIndexChanged);
            // 
            // pnlTrackLinks
            // 
            this.pnlTrackLinks.Controls.Add(this.lsTrackLinks);
            this.pnlTrackLinks.Controls.Add(this.btnLinkTrackObject);
            this.pnlTrackLinks.Controls.Add(this.btnRemoveTrackLink);
            this.pnlTrackLinks.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTrackLinks.Location = new System.Drawing.Point(0, 200);
            this.pnlTrackLinks.Name = "pnlTrackLinks";
            this.pnlTrackLinks.Size = new System.Drawing.Size(240, 110);
            this.pnlTrackLinks.TabIndex = 1;
            // 
            // lsTrackLinks
            // 
            this.lsTrackLinks.Location = new System.Drawing.Point(3, 3);
            this.lsTrackLinks.Name = "lsTrackLinks";
            this.lsTrackLinks.Size = new System.Drawing.Size(234, 69);
            this.lsTrackLinks.TabIndex = 0;
            this.lsTrackLinks.SelectedIndexChanged += new System.EventHandler(this.lsTrackLinks_SelectedIndexChanged);
            // 
            // btnLinkTrackObject
            // 
            this.btnLinkTrackObject.Location = new System.Drawing.Point(3, 82);
            this.btnLinkTrackObject.Name = "btnLinkTrackObject";
            this.btnLinkTrackObject.Size = new System.Drawing.Size(114, 23);
            this.btnLinkTrackObject.TabIndex = 1;
            this.btnLinkTrackObject.Text = "Link To...";
            this.btnLinkTrackObject.UseVisualStyleBackColor = true;
            this.btnLinkTrackObject.Click += new System.EventHandler(this.btnLinkTrackObject_Click);
            // 
            // btnRemoveTrackLink
            // 
            this.btnRemoveTrackLink.Location = new System.Drawing.Point(123, 82);
            this.btnRemoveTrackLink.Name = "btnRemoveTrackLink";
            this.btnRemoveTrackLink.Size = new System.Drawing.Size(114, 23);
            this.btnRemoveTrackLink.TabIndex = 2;
            this.btnRemoveTrackLink.Text = "Remove Link";
            this.btnRemoveTrackLink.UseVisualStyleBackColor = true;
            this.btnRemoveTrackLink.Click += new System.EventHandler(this.btnRemoveTrackLink_Click);
            // 
            // pnlTrackChoices
            // 
            this.pnlTrackChoices.Controls.Add(this.lsTrackChoices);
            this.pnlTrackChoices.Controls.Add(this.btnAddTrackChoice);
            this.pnlTrackChoices.Controls.Add(this.btnRedirectTrackChoice);
            this.pnlTrackChoices.Controls.Add(this.btnRemoveTrackChoice);
            this.pnlTrackChoices.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTrackChoices.Location = new System.Drawing.Point(0, 310);
            this.pnlTrackChoices.Name = "pnlTrackChoices";
            this.pnlTrackChoices.Size = new System.Drawing.Size(240, 97);
            this.pnlTrackChoices.TabIndex = 2;
            // 
            // lsTrackChoices
            // 
            this.lsTrackChoices.Location = new System.Drawing.Point(3, 3);
            this.lsTrackChoices.Name = "lsTrackChoices";
            this.lsTrackChoices.Size = new System.Drawing.Size(234, 56);
            this.lsTrackChoices.TabIndex = 0;
            this.lsTrackChoices.SelectedIndexChanged += new System.EventHandler(this.lsTrackChoices_SelectedIndexChanged);
            // 
            // btnAddTrackChoice
            // 
            this.btnAddTrackChoice.Location = new System.Drawing.Point(3, 69);
            this.btnAddTrackChoice.Name = "btnAddTrackChoice";
            this.btnAddTrackChoice.Size = new System.Drawing.Size(76, 23);
            this.btnAddTrackChoice.TabIndex = 1;
            this.btnAddTrackChoice.Text = "Add Choice";
            this.btnAddTrackChoice.UseVisualStyleBackColor = true;
            this.btnAddTrackChoice.Click += new System.EventHandler(this.btnAddTrackChoice_Click);
            // 
            // btnRedirectTrackChoice
            // 
            this.btnRedirectTrackChoice.Location = new System.Drawing.Point(82, 69);
            this.btnRedirectTrackChoice.Name = "btnRedirectTrackChoice";
            this.btnRedirectTrackChoice.Size = new System.Drawing.Size(76, 23);
            this.btnRedirectTrackChoice.TabIndex = 2;
            this.btnRedirectTrackChoice.Text = "To Link";
            this.btnRedirectTrackChoice.UseVisualStyleBackColor = true;
            this.btnRedirectTrackChoice.Click += new System.EventHandler(this.btnRedirectTrackChoice_Click);
            // 
            // btnRemoveTrackChoice
            // 
            this.btnRemoveTrackChoice.Location = new System.Drawing.Point(161, 69);
            this.btnRemoveTrackChoice.Name = "btnRemoveTrackChoice";
            this.btnRemoveTrackChoice.Size = new System.Drawing.Size(76, 23);
            this.btnRemoveTrackChoice.TabIndex = 3;
            this.btnRemoveTrackChoice.Text = "Remove";
            this.btnRemoveTrackChoice.UseVisualStyleBackColor = true;
            this.btnRemoveTrackChoice.Click += new System.EventHandler(this.btnRemoveTrackChoice_Click);
            // 
            // pgTrackObject
            // 
            this.pgTrackObject.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pgTrackObject.LineColor = System.Drawing.SystemColors.ControlDark;
            this.pgTrackObject.Location = new System.Drawing.Point(0, 407);
            this.pgTrackObject.Name = "pgTrackObject";
            this.pgTrackObject.Size = new System.Drawing.Size(240, 217);
            this.pgTrackObject.TabIndex = 3;
            this.pgTrackObject.PropertyValueChanged += new System.Windows.Forms.PropertyValueChangedEventHandler(this.pgTrackObject_PropertyValueChanged);
            // 
            // btnSelectScenery
            // 
            this.btnSelectScenery.Dock = System.Windows.Forms.DockStyle.Top;
            this.btnSelectScenery.Location = new System.Drawing.Point(0, 0);
            this.btnSelectScenery.Name = "btnSelectScenery";
            this.btnSelectScenery.Size = new System.Drawing.Size(240, 23);
            this.btnSelectScenery.TabIndex = 0;
            this.btnSelectScenery.Text = "Scenery...";
            this.btnSelectScenery.UseVisualStyleBackColor = true;
            this.btnSelectScenery.Click += new System.EventHandler(this.btnSelectScenery_Click);
            // 
            // tsmSave
            // 
            this.tsmSave.Name = "tsmSave";
            this.tsmSave.Size = new System.Drawing.Size(43, 20);
            this.tsmSave.Text = "Save";
            this.tsmSave.Click += new System.EventHandler(this.tsmSave_Click);
            // 
            // splitContainer1
            // 
            this.splitContainer1.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.splitContainer1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitContainer1.FixedPanel = System.Windows.Forms.FixedPanel.Panel2;
            this.splitContainer1.Location = new System.Drawing.Point(0, 24);
            this.splitContainer1.Name = "splitContainer1";
            // 
            // splitContainer1.Panel1
            // 
            this.splitContainer1.Panel1.Controls.Add(this.RacingMapViewer);
            this.splitContainer1.Panel1MinSize = 622;
            // 
            // splitContainer1.Panel2
            // 
            this.splitContainer1.Panel2.Controls.Add(this.tabToolBox);
            this.splitContainer1.Panel2MinSize = 294;
            this.splitContainer1.Size = new System.Drawing.Size(928, 527);
            this.splitContainer1.SplitterDistance = 630;
            this.splitContainer1.TabIndex = 10;
            // 
            // RacingMapViewer
            // 
            this.RacingMapViewer.Dock = System.Windows.Forms.DockStyle.Fill;
            this.RacingMapViewer.Location = new System.Drawing.Point(0, 0);
            this.RacingMapViewer.Name = "RacingMapViewer";
            this.RacingMapViewer.Size = new System.Drawing.Size(668, 523);
            this.RacingMapViewer.TabIndex = 0;
            // 
            // mnuToolBar
            // 
            this.mnuToolBar.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.mnuToolBar.Location = new System.Drawing.Point(0, 0);
            this.mnuToolBar.Name = "mnuToolBar";
            this.mnuToolBar.Size = new System.Drawing.Size(928, 24);
            this.mnuToolBar.TabIndex = 9;
            this.mnuToolBar.Text = "menuStrip1";
            // 
            // tslInformation
            // 
            this.tslInformation.Name = "tslInformation";
            this.tslInformation.Size = new System.Drawing.Size(0, 17);
            // 
            // statusStrip1
            // 
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tslInformation});
            this.statusStrip1.Location = new System.Drawing.Point(0, 551);
            this.statusStrip1.Name = "statusStrip1";
            this.statusStrip1.Size = new System.Drawing.Size(928, 22);
            this.statusStrip1.TabIndex = 8;
            this.statusStrip1.Text = "statusStrip1";
            // 
            // gbCollisionBoxProperties
            // 
            this.gbCollisionBoxProperties.Controls.Add(this.pgCollisionBox);
            this.gbCollisionBoxProperties.Location = new System.Drawing.Point(0, 262);
            this.gbCollisionBoxProperties.Name = "gbCollisionBoxProperties";
            this.gbCollisionBoxProperties.Size = new System.Drawing.Size(237, 235);
            this.gbCollisionBoxProperties.TabIndex = 7;
            this.gbCollisionBoxProperties.TabStop = false;
            this.gbCollisionBoxProperties.Text = "Collision Box Properties";
            // 
            // pgCollisionBox
            // 
            this.pgCollisionBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pgCollisionBox.LineColor = System.Drawing.SystemColors.ControlDark;
            this.pgCollisionBox.Location = new System.Drawing.Point(3, 16);
            this.pgCollisionBox.Name = "pgCollisionBox";
            this.pgCollisionBox.Size = new System.Drawing.Size(231, 216);
            this.pgCollisionBox.TabIndex = 1;
            this.pgCollisionBox.PropertyValueChanged += new System.Windows.Forms.PropertyValueChangedEventHandler(this.pgMapObject_PropertyValueChanged);
            // 
            // gbCollisionBoxes
            // 
            this.gbCollisionBoxes.Controls.Add(this.lvCollisionsBoxes);
            this.gbCollisionBoxes.Controls.Add(this.btnRemoveCollisionBox);
            this.gbCollisionBoxes.Controls.Add(this.btnAddCollisionBox);
            this.gbCollisionBoxes.Location = new System.Drawing.Point(0, 0);
            this.gbCollisionBoxes.Name = "gbCollisionBoxes";
            this.gbCollisionBoxes.Size = new System.Drawing.Size(240, 256);
            this.gbCollisionBoxes.TabIndex = 6;
            this.gbCollisionBoxes.TabStop = false;
            this.gbCollisionBoxes.Text = "Collision Boxes";
            // 
            // lvCollisionsBoxes
            // 
            this.lvCollisionsBoxes.Location = new System.Drawing.Point(6, 19);
            this.lvCollisionsBoxes.Name = "lvCollisionsBoxes";
            this.lvCollisionsBoxes.Size = new System.Drawing.Size(228, 202);
            this.lvCollisionsBoxes.TabIndex = 4;
            this.lvCollisionsBoxes.UseCompatibleStateImageBehavior = false;
            this.lvCollisionsBoxes.View = System.Windows.Forms.View.List;
            this.lvCollisionsBoxes.SelectedIndexChanged += new System.EventHandler(this.lvCollisionsBoxes_SelectedIndexChanged);
            // 
            // btnRemoveCollisionBox
            // 
            this.btnRemoveCollisionBox.Location = new System.Drawing.Point(128, 227);
            this.btnRemoveCollisionBox.Name = "btnRemoveCollisionBox";
            this.btnRemoveCollisionBox.Size = new System.Drawing.Size(106, 23);
            this.btnRemoveCollisionBox.TabIndex = 3;
            this.btnRemoveCollisionBox.Text = "Remove Box";
            this.btnRemoveCollisionBox.UseVisualStyleBackColor = true;
            this.btnRemoveCollisionBox.Click += new System.EventHandler(this.btnRemoveCollisionBox_Click);
            // 
            // btnAddCollisionBox
            // 
            this.btnAddCollisionBox.Location = new System.Drawing.Point(6, 227);
            this.btnAddCollisionBox.Name = "btnAddCollisionBox";
            this.btnAddCollisionBox.Size = new System.Drawing.Size(106, 23);
            this.btnAddCollisionBox.TabIndex = 2;
            this.btnAddCollisionBox.Text = "Add Collision Box";
            this.btnAddCollisionBox.UseVisualStyleBackColor = true;
            this.btnAddCollisionBox.Click += new System.EventHandler(this.btnAddCollisionBox_Click);
            // 
            // tabTrackMines
            // 
            this.tabTrackMines.Controls.Add(this.gbTrackMineProperties);
            this.tabTrackMines.Controls.Add(this.gbTrackMines);
            this.tabTrackMines.Location = new System.Drawing.Point(4, 22);
            this.tabTrackMines.Name = "tabTrackMines";
            this.tabTrackMines.Size = new System.Drawing.Size(240, 497);
            this.tabTrackMines.TabIndex = 7;
            this.tabTrackMines.Text = "Mines";
            this.tabTrackMines.UseVisualStyleBackColor = true;
            // 
            // gbTrackMineProperties
            // 
            this.gbTrackMineProperties.Controls.Add(this.pgTrackMine);
            this.gbTrackMineProperties.Location = new System.Drawing.Point(0, 262);
            this.gbTrackMineProperties.Name = "gbTrackMineProperties";
            this.gbTrackMineProperties.Size = new System.Drawing.Size(237, 235);
            this.gbTrackMineProperties.TabIndex = 7;
            this.gbTrackMineProperties.TabStop = false;
            this.gbTrackMineProperties.Text = "Mine Properties";
            // 
            // pgTrackMine
            // 
            this.pgTrackMine.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pgTrackMine.LineColor = System.Drawing.SystemColors.ControlDark;
            this.pgTrackMine.Location = new System.Drawing.Point(3, 16);
            this.pgTrackMine.Name = "pgTrackMine";
            this.pgTrackMine.Size = new System.Drawing.Size(231, 216);
            this.pgTrackMine.TabIndex = 1;
            this.pgTrackMine.PropertyValueChanged += new System.Windows.Forms.PropertyValueChangedEventHandler(this.pgMapObject_PropertyValueChanged);
            // 
            // gbTrackMines
            // 
            this.gbTrackMines.Controls.Add(this.lvTrackMines);
            this.gbTrackMines.Controls.Add(this.btnRemoveTrackMine);
            this.gbTrackMines.Controls.Add(this.btnAddTrackMine);
            this.gbTrackMines.Location = new System.Drawing.Point(0, 0);
            this.gbTrackMines.Name = "gbTrackMines";
            this.gbTrackMines.Size = new System.Drawing.Size(240, 256);
            this.gbTrackMines.TabIndex = 6;
            this.gbTrackMines.TabStop = false;
            this.gbTrackMines.Text = "Mines";
            // 
            // lvTrackMines
            // 
            this.lvTrackMines.HideSelection = false;
            this.lvTrackMines.Location = new System.Drawing.Point(6, 19);
            this.lvTrackMines.Name = "lvTrackMines";
            this.lvTrackMines.Size = new System.Drawing.Size(228, 202);
            this.lvTrackMines.TabIndex = 4;
            this.lvTrackMines.UseCompatibleStateImageBehavior = false;
            this.lvTrackMines.View = System.Windows.Forms.View.List;
            this.lvTrackMines.SelectedIndexChanged += new System.EventHandler(this.lvTrackMines_SelectedIndexChanged);
            // 
            // btnRemoveTrackMine
            // 
            this.btnRemoveTrackMine.Location = new System.Drawing.Point(128, 227);
            this.btnRemoveTrackMine.Name = "btnRemoveTrackMine";
            this.btnRemoveTrackMine.Size = new System.Drawing.Size(106, 23);
            this.btnRemoveTrackMine.TabIndex = 3;
            this.btnRemoveTrackMine.Text = "Remove Mine";
            this.btnRemoveTrackMine.UseVisualStyleBackColor = true;
            this.btnRemoveTrackMine.Click += new System.EventHandler(this.btnRemoveTrackMine_Click);
            // 
            // btnAddTrackMine
            // 
            this.btnAddTrackMine.Location = new System.Drawing.Point(6, 227);
            this.btnAddTrackMine.Name = "btnAddTrackMine";
            this.btnAddTrackMine.Size = new System.Drawing.Size(106, 23);
            this.btnAddTrackMine.TabIndex = 2;
            this.btnAddTrackMine.Text = "Add Mine";
            this.btnAddTrackMine.UseVisualStyleBackColor = true;
            this.btnAddTrackMine.Click += new System.EventHandler(this.btnAddTrackMine_Click);
            // 
            // ProjectEternityRacingMapEditor
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(928, 700);
            this.Controls.Add(this.splitContainer1);
            this.Controls.Add(this.statusStrip1);
            this.Controls.Add(this.mnuToolBar);
            this.Name = "ProjectEternityRacingMapEditor";
            this.Shown += new System.EventHandler(this.ProjectEternityRacingEditor_Shown);
            this.tabToolBox.ResumeLayout(false);
            this.tabCollisionBoxes.ResumeLayout(false);
            this.tabTrack.ResumeLayout(false);
            this.tabTrackLayout.ResumeLayout(false);
            this.pnlTrackLinks.ResumeLayout(false);
            this.pnlTrackChoices.ResumeLayout(false);
            this.pnlTrackObjects.ResumeLayout(false);
            this.splitContainer1.Panel1.ResumeLayout(false);
            this.splitContainer1.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).EndInit();
            this.splitContainer1.ResumeLayout(false);
            this.mnuToolBar.ResumeLayout(false);
            this.mnuToolBar.PerformLayout();
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            this.gbCollisionBoxProperties.ResumeLayout(false);
            this.gbCollisionBoxes.ResumeLayout(false);
            this.tabTrackMines.ResumeLayout(false);
            this.gbTrackMineProperties.ResumeLayout(false);
            this.gbTrackMines.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.TabControl tabToolBox;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.SplitContainer splitContainer1;
        private System.Windows.Forms.MenuStrip mnuToolBar;
        private RacingMapViewerControl RacingMapViewer;
        private System.Windows.Forms.ToolStripStatusLabel tslInformation;
        private System.Windows.Forms.StatusStrip statusStrip1;
        private System.Windows.Forms.TabPage tabCollisionBoxes;
        private System.Windows.Forms.TabPage tabTrack;
        private System.Windows.Forms.PropertyGrid pgTrackInfo;
        private System.Windows.Forms.PropertyGrid pgTrackLayout;
        private System.Windows.Forms.TabPage tabTrackLayout;
        private System.Windows.Forms.Panel pnlTrackObjects;
        private System.Windows.Forms.ComboBox cboTrackObjectType;
        private System.Windows.Forms.Button btnAddTrackObject;
        private System.Windows.Forms.Button btnRemoveTrackObject;
        private System.Windows.Forms.CheckBox cbLinkFromSelected;
        private System.Windows.Forms.ListView lvTrackObjects;
        private System.Windows.Forms.Panel pnlTrackLinks;
        private System.Windows.Forms.ListBox lsTrackLinks;
        private System.Windows.Forms.Button btnLinkTrackObject;
        private System.Windows.Forms.Button btnRemoveTrackLink;
        private System.Windows.Forms.Panel pnlTrackChoices;
        private System.Windows.Forms.ListBox lsTrackChoices;
        private System.Windows.Forms.Button btnAddTrackChoice;
        private System.Windows.Forms.Button btnRedirectTrackChoice;
        private System.Windows.Forms.Button btnRemoveTrackChoice;
        private System.Windows.Forms.PropertyGrid pgTrackObject;
        private System.Windows.Forms.Button btnSelectScenery;
        private System.Windows.Forms.GroupBox gbCollisionBoxProperties;
        private System.Windows.Forms.PropertyGrid pgCollisionBox;
        private System.Windows.Forms.GroupBox gbCollisionBoxes;
        private System.Windows.Forms.ListView lvCollisionsBoxes;
        private System.Windows.Forms.Button btnRemoveCollisionBox;
        private System.Windows.Forms.Button btnAddCollisionBox;
        private System.Windows.Forms.TabPage tabTrackMines;
        private System.Windows.Forms.GroupBox gbTrackMineProperties;
        private System.Windows.Forms.PropertyGrid pgTrackMine;
        private System.Windows.Forms.GroupBox gbTrackMines;
        private System.Windows.Forms.ListView lvTrackMines;
        private System.Windows.Forms.Button btnRemoveTrackMine;
        private System.Windows.Forms.Button btnAddTrackMine;
    }
}