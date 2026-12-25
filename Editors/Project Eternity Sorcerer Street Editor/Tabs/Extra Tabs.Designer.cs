
namespace ProjectEternity.Editors.ConquestMapEditor
{
    partial class ExtraTabsUserControl
    {
        /// <summary> 
        /// Variable nécessaire au concepteur.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Nettoyage des ressources utilisées.
        /// </summary>
        /// <param name="disposing">true si les ressources managées doivent être supprimées ; sinon, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Code généré par le Concepteur de composants

        /// <summary> 
        /// Méthode requise pour la prise en charge du concepteur - ne modifiez pas 
        /// le contenu de cette méthode avec l'éditeur de code.
        /// </summary>
        private void InitializeComponent()
        {
            this.tabControl1 = new System.Windows.Forms.TabControl();
            this.tabAreas = new System.Windows.Forms.TabPage();
            this.gbAreasTiles = new System.Windows.Forms.GroupBox();
            this.lvAreasTiles = new System.Windows.Forms.ListView();
            this.gbAreas = new System.Windows.Forms.GroupBox();
            this.txtAreaName = new System.Windows.Forms.TextBox();
            this.lblAreaName = new System.Windows.Forms.Label();
            this.btnRemoveArea = new System.Windows.Forms.Button();
            this.btnAddArea = new System.Windows.Forms.Button();
            this.lblAreas = new System.Windows.Forms.Label();
            this.cbAreas = new System.Windows.Forms.ComboBox();
            this.tabLandValue = new System.Windows.Forms.TabPage();
            this.gbLandValue = new System.Windows.Forms.GroupBox();
            this.lblLandValueHelp = new System.Windows.Forms.Label();
            this.txtLandValue = new System.Windows.Forms.NumericUpDown();
            this.lblLandValue = new System.Windows.Forms.Label();
            this.tabCardShop = new System.Windows.Forms.TabPage();
            this.gbCardShop = new System.Windows.Forms.GroupBox();
            this.lblCardShopSquare = new System.Windows.Forms.Label();
            this.lsCardShopCards = new System.Windows.Forms.ListBox();
            this.btnAddCardShopCard = new System.Windows.Forms.Button();
            this.btnRemoveCardShopCard = new System.Windows.Forms.Button();
            this.lblCardShopPrice = new System.Windows.Forms.Label();
            this.txtCardShopPrice = new System.Windows.Forms.NumericUpDown();
            this.tabSpecialSquare = new System.Windows.Forms.TabPage();
            this.pgSpecialSquare = new System.Windows.Forms.PropertyGrid();
            this.lblSpecialSquare = new System.Windows.Forms.Label();
            this.tabRoads = new System.Windows.Forms.TabPage();
            this.gbRoads = new System.Windows.Forms.GroupBox();
            this.lblRoadHelp = new System.Windows.Forms.Label();
            this.cbRoad = new System.Windows.Forms.ComboBox();
            this.lblRoad = new System.Windows.Forms.Label();
            this.tabControl1.SuspendLayout();
            this.tabAreas.SuspendLayout();
            this.gbAreasTiles.SuspendLayout();
            this.gbAreas.SuspendLayout();
            this.tabLandValue.SuspendLayout();
            this.gbLandValue.SuspendLayout();
            this.tabCardShop.SuspendLayout();
            this.gbCardShop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.txtCardShopPrice)).BeginInit();
            this.tabSpecialSquare.SuspendLayout();
            this.tabRoads.SuspendLayout();
            this.gbRoads.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.txtLandValue)).BeginInit();
            this.SuspendLayout();
            // 
            // tabControl1
            // 
            this.tabControl1.Controls.Add(this.tabAreas);
            this.tabControl1.Controls.Add(this.tabLandValue);
            this.tabControl1.Controls.Add(this.tabCardShop);
            this.tabControl1.Controls.Add(this.tabSpecialSquare);
            this.tabControl1.Controls.Add(this.tabRoads);
            this.tabControl1.Location = new System.Drawing.Point(3, 3);
            this.tabControl1.Name = "tabControl1";
            this.tabControl1.SelectedIndex = 0;
            this.tabControl1.Size = new System.Drawing.Size(339, 620);
            this.tabControl1.TabIndex = 0;
            // 
            // tabAreas
            // 
            this.tabAreas.Controls.Add(this.gbAreasTiles);
            this.tabAreas.Controls.Add(this.gbAreas);
            this.tabAreas.Location = new System.Drawing.Point(4, 22);
            this.tabAreas.Name = "tabAreas";
            this.tabAreas.Padding = new System.Windows.Forms.Padding(3);
            this.tabAreas.Size = new System.Drawing.Size(331, 594);
            this.tabAreas.TabIndex = 2;
            this.tabAreas.Text = "Areas";
            this.tabAreas.UseVisualStyleBackColor = true;
            // 
            // gbAreasTiles
            // 
            this.gbAreasTiles.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.gbAreasTiles.Controls.Add(this.lvAreasTiles);
            this.gbAreasTiles.Location = new System.Drawing.Point(6, 131);
            this.gbAreasTiles.Name = "gbAreasTiles";
            this.gbAreasTiles.Size = new System.Drawing.Size(319, 457);
            this.gbAreasTiles.TabIndex = 11;
            this.gbAreasTiles.TabStop = false;
            this.gbAreasTiles.Text = "Tiles";
            // 
            // lvAreasTiles
            // 
            this.lvAreasTiles.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lvAreasTiles.HideSelection = false;
            this.lvAreasTiles.Location = new System.Drawing.Point(6, 19);
            this.lvAreasTiles.Name = "lvAreasTiles";
            this.lvAreasTiles.Size = new System.Drawing.Size(307, 432);
            this.lvAreasTiles.TabIndex = 0;
            this.lvAreasTiles.UseCompatibleStateImageBehavior = false;
            // 
            // gbAreas
            // 
            this.gbAreas.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.gbAreas.Controls.Add(this.txtAreaName);
            this.gbAreas.Controls.Add(this.lblAreaName);
            this.gbAreas.Controls.Add(this.btnRemoveArea);
            this.gbAreas.Controls.Add(this.btnAddArea);
            this.gbAreas.Controls.Add(this.lblAreas);
            this.gbAreas.Controls.Add(this.cbAreas);
            this.gbAreas.Location = new System.Drawing.Point(6, 6);
            this.gbAreas.Name = "gbAreas";
            this.gbAreas.Size = new System.Drawing.Size(319, 119);
            this.gbAreas.TabIndex = 5;
            this.gbAreas.TabStop = false;
            this.gbAreas.Text = "Aeras";
            // 
            // txtAreaName
            // 
            this.txtAreaName.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtAreaName.Location = new System.Drawing.Point(75, 63);
            this.txtAreaName.Name = "txtAreaName";
            this.txtAreaName.Size = new System.Drawing.Size(238, 20);
            this.txtAreaName.TabIndex = 5;
            // 
            // lblAreaName
            // 
            this.lblAreaName.AutoSize = true;
            this.lblAreaName.Location = new System.Drawing.Point(6, 66);
            this.lblAreaName.Name = "lblAreaName";
            this.lblAreaName.Size = new System.Drawing.Size(63, 13);
            this.lblAreaName.TabIndex = 4;
            this.lblAreaName.Text = "Area Name:";
            // 
            // btnRemoveArea
            // 
            this.btnRemoveArea.Location = new System.Drawing.Point(75, 89);
            this.btnRemoveArea.Name = "btnRemoveArea";
            this.btnRemoveArea.Size = new System.Drawing.Size(60, 23);
            this.btnRemoveArea.TabIndex = 3;
            this.btnRemoveArea.Text = "Remove";
            this.btnRemoveArea.UseVisualStyleBackColor = true;
            // 
            // btnAddArea
            // 
            this.btnAddArea.Location = new System.Drawing.Point(9, 89);
            this.btnAddArea.Name = "btnAddArea";
            this.btnAddArea.Size = new System.Drawing.Size(60, 23);
            this.btnAddArea.TabIndex = 2;
            this.btnAddArea.Text = "Add";
            this.btnAddArea.UseVisualStyleBackColor = true;
            // 
            // lblAreas
            // 
            this.lblAreas.AutoSize = true;
            this.lblAreas.Location = new System.Drawing.Point(6, 16);
            this.lblAreas.Name = "lblAreas";
            this.lblAreas.Size = new System.Drawing.Size(23, 13);
            this.lblAreas.TabIndex = 1;
            this.lblAreas.Text = "List";
            // 
            // cbAreas
            // 
            this.cbAreas.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.cbAreas.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbAreas.FormattingEnabled = true;
            this.cbAreas.Location = new System.Drawing.Point(9, 32);
            this.cbAreas.Name = "cbAreas";
            this.cbAreas.Size = new System.Drawing.Size(304, 21);
            this.cbAreas.TabIndex = 0;
            // 
            // tabLandValue
            // 
            this.tabLandValue.Controls.Add(this.gbLandValue);
            this.tabLandValue.Location = new System.Drawing.Point(4, 22);
            this.tabLandValue.Name = "tabLandValue";
            this.tabLandValue.Padding = new System.Windows.Forms.Padding(3);
            this.tabLandValue.Size = new System.Drawing.Size(331, 594);
            this.tabLandValue.TabIndex = 3;
            this.tabLandValue.Text = "Land Value";
            this.tabLandValue.UseVisualStyleBackColor = true;
            // 
            // gbLandValue
            // 
            this.gbLandValue.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.gbLandValue.Controls.Add(this.lblLandValueHelp);
            this.gbLandValue.Controls.Add(this.txtLandValue);
            this.gbLandValue.Controls.Add(this.lblLandValue);
            this.gbLandValue.Location = new System.Drawing.Point(6, 6);
            this.gbLandValue.Name = "gbLandValue";
            this.gbLandValue.Size = new System.Drawing.Size(319, 100);
            this.gbLandValue.TabIndex = 0;
            this.gbLandValue.TabStop = false;
            this.gbLandValue.Text = "Land Value";
            // 
            // lblLandValueHelp
            // 
            this.lblLandValueHelp.Location = new System.Drawing.Point(6, 50);
            this.lblLandValueHelp.Name = "lblLandValueHelp";
            this.lblLandValueHelp.Size = new System.Drawing.Size(307, 42);
            this.lblLandValueHelp.TabIndex = 2;
            this.lblLandValueHelp.Text = "The value of the land at level 1. The toll is a fifth of it, and each level doubles both.";
            // 
            // txtLandValue
            // 
            this.txtLandValue.Increment = new decimal(new int[] {
            10,
            0,
            0,
            0});
            this.txtLandValue.Location = new System.Drawing.Point(75, 19);
            this.txtLandValue.Maximum = new decimal(new int[] {
            1000,
            0,
            0,
            0});
            this.txtLandValue.Minimum = new decimal(new int[] {
            5,
            0,
            0,
            0});
            this.txtLandValue.Name = "txtLandValue";
            this.txtLandValue.Size = new System.Drawing.Size(80, 20);
            this.txtLandValue.TabIndex = 1;
            this.txtLandValue.Value = new decimal(new int[] {
            100,
            0,
            0,
            0});
            // 
            // lblLandValue
            // 
            this.lblLandValue.AutoSize = true;
            this.lblLandValue.Location = new System.Drawing.Point(6, 21);
            this.lblLandValue.Name = "lblLandValue";
            this.lblLandValue.Size = new System.Drawing.Size(37, 13);
            this.lblLandValue.TabIndex = 0;
            this.lblLandValue.Text = "Value:";
            // 
            // tabCardShop
            // 
            this.tabCardShop.Controls.Add(this.gbCardShop);
            this.tabCardShop.Location = new System.Drawing.Point(4, 22);
            this.tabCardShop.Name = "tabCardShop";
            this.tabCardShop.Padding = new System.Windows.Forms.Padding(3);
            this.tabCardShop.Size = new System.Drawing.Size(331, 594);
            this.tabCardShop.TabIndex = 4;
            this.tabCardShop.Text = "Card Shop";
            this.tabCardShop.UseVisualStyleBackColor = true;
            // 
            // gbCardShop
            // 
            this.gbCardShop.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.gbCardShop.Controls.Add(this.txtCardShopPrice);
            this.gbCardShop.Controls.Add(this.lblCardShopPrice);
            this.gbCardShop.Controls.Add(this.btnRemoveCardShopCard);
            this.gbCardShop.Controls.Add(this.btnAddCardShopCard);
            this.gbCardShop.Controls.Add(this.lsCardShopCards);
            this.gbCardShop.Controls.Add(this.lblCardShopSquare);
            this.gbCardShop.Location = new System.Drawing.Point(6, 6);
            this.gbCardShop.Name = "gbCardShop";
            this.gbCardShop.Size = new System.Drawing.Size(319, 218);
            this.gbCardShop.TabIndex = 0;
            this.gbCardShop.TabStop = false;
            this.gbCardShop.Text = "Cards For Sale";
            // 
            // lblCardShopSquare
            // 
            this.lblCardShopSquare.AutoSize = true;
            this.lblCardShopSquare.Location = new System.Drawing.Point(6, 21);
            this.lblCardShopSquare.Name = "lblCardShopSquare";
            this.lblCardShopSquare.Size = new System.Drawing.Size(37, 13);
            this.lblCardShopSquare.TabIndex = 0;
            // 
            // lsCardShopCards
            // 
            this.lsCardShopCards.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lsCardShopCards.FormattingEnabled = true;
            this.lsCardShopCards.HorizontalScrollbar = true;
            this.lsCardShopCards.Location = new System.Drawing.Point(9, 42);
            this.lsCardShopCards.Name = "lsCardShopCards";
            this.lsCardShopCards.Size = new System.Drawing.Size(304, 108);
            this.lsCardShopCards.TabIndex = 1;
            // 
            // btnAddCardShopCard
            // 
            this.btnAddCardShopCard.Location = new System.Drawing.Point(9, 157);
            this.btnAddCardShopCard.Name = "btnAddCardShopCard";
            this.btnAddCardShopCard.Size = new System.Drawing.Size(60, 23);
            this.btnAddCardShopCard.TabIndex = 2;
            this.btnAddCardShopCard.Text = "Add";
            this.btnAddCardShopCard.UseVisualStyleBackColor = true;
            // 
            // btnRemoveCardShopCard
            // 
            this.btnRemoveCardShopCard.Location = new System.Drawing.Point(75, 157);
            this.btnRemoveCardShopCard.Name = "btnRemoveCardShopCard";
            this.btnRemoveCardShopCard.Size = new System.Drawing.Size(60, 23);
            this.btnRemoveCardShopCard.TabIndex = 3;
            this.btnRemoveCardShopCard.Text = "Remove";
            this.btnRemoveCardShopCard.UseVisualStyleBackColor = true;
            // 
            // lblCardShopPrice
            // 
            this.lblCardShopPrice.AutoSize = true;
            this.lblCardShopPrice.Location = new System.Drawing.Point(6, 191);
            this.lblCardShopPrice.Name = "lblCardShopPrice";
            this.lblCardShopPrice.Size = new System.Drawing.Size(180, 13);
            this.lblCardShopPrice.TabIndex = 4;
            this.lblCardShopPrice.Text = "Price of each card (0: its own cost):";
            // 
            // txtCardShopPrice
            // 
            this.txtCardShopPrice.Location = new System.Drawing.Point(223, 189);
            this.txtCardShopPrice.Maximum = new decimal(new int[] {
            9999,
            0,
            0,
            0});
            this.txtCardShopPrice.Name = "txtCardShopPrice";
            this.txtCardShopPrice.Size = new System.Drawing.Size(90, 20);
            this.txtCardShopPrice.TabIndex = 5;
            // 
            // tabSpecialSquare
            // 
            this.tabSpecialSquare.Controls.Add(this.pgSpecialSquare);
            this.tabSpecialSquare.Controls.Add(this.lblSpecialSquare);
            this.tabSpecialSquare.Location = new System.Drawing.Point(4, 22);
            this.tabSpecialSquare.Name = "tabSpecialSquare";
            this.tabSpecialSquare.Padding = new System.Windows.Forms.Padding(3);
            this.tabSpecialSquare.Size = new System.Drawing.Size(331, 594);
            this.tabSpecialSquare.TabIndex = 5;
            this.tabSpecialSquare.Text = "Special Squares";
            this.tabSpecialSquare.UseVisualStyleBackColor = true;
            // 
            // lblSpecialSquare
            // 
            this.lblSpecialSquare.AutoSize = true;
            this.lblSpecialSquare.Location = new System.Drawing.Point(6, 9);
            this.lblSpecialSquare.Name = "lblSpecialSquare";
            this.lblSpecialSquare.Size = new System.Drawing.Size(37, 13);
            this.lblSpecialSquare.TabIndex = 0;
            // 
            // pgSpecialSquare
            // 
            this.pgSpecialSquare.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.pgSpecialSquare.Location = new System.Drawing.Point(6, 30);
            this.pgSpecialSquare.Name = "pgSpecialSquare";
            this.pgSpecialSquare.Size = new System.Drawing.Size(319, 558);
            this.pgSpecialSquare.TabIndex = 1;
            // 
            // tabRoads
            // 
            this.tabRoads.Controls.Add(this.gbRoads);
            this.tabRoads.Location = new System.Drawing.Point(4, 22);
            this.tabRoads.Name = "tabRoads";
            this.tabRoads.Padding = new System.Windows.Forms.Padding(3);
            this.tabRoads.Size = new System.Drawing.Size(331, 594);
            this.tabRoads.TabIndex = 6;
            this.tabRoads.Text = "Roads";
            this.tabRoads.UseVisualStyleBackColor = true;
            // 
            // gbRoads
            // 
            this.gbRoads.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.gbRoads.Controls.Add(this.lblRoadHelp);
            this.gbRoads.Controls.Add(this.cbRoad);
            this.gbRoads.Controls.Add(this.lblRoad);
            this.gbRoads.Location = new System.Drawing.Point(6, 6);
            this.gbRoads.Name = "gbRoads";
            this.gbRoads.Size = new System.Drawing.Size(319, 220);
            this.gbRoads.TabIndex = 0;
            this.gbRoads.TabStop = false;
            this.gbRoads.Text = "Roads";
            // 
            // lblRoadHelp
            // 
            this.lblRoadHelp.Location = new System.Drawing.Point(6, 50);
            this.lblRoadHelp.Name = "lblRoadHelp";
            this.lblRoadHelp.Size = new System.Drawing.Size(307, 164);
            this.lblRoadHelp.TabIndex = 2;
            this.lblRoadHelp.Text = "Click near a side of a square to change the road that leaves it there.\r\n\r\nClosed (red): no piece leaves by this side. Close only one of two squares to make a one-way road.\r\n\r\nOver a gap (blue): the piece crosses the empty square and lands on the one behind it.";
            // 
            // cbRoad
            // 
            this.cbRoad.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbRoad.FormattingEnabled = true;
            this.cbRoad.Items.AddRange(new object[] {
            "Open",
            "Closed",
            "Over a gap"});
            this.cbRoad.Location = new System.Drawing.Point(75, 19);
            this.cbRoad.Name = "cbRoad";
            this.cbRoad.Size = new System.Drawing.Size(121, 21);
            this.cbRoad.TabIndex = 1;
            // 
            // lblRoad
            // 
            this.lblRoad.AutoSize = true;
            this.lblRoad.Location = new System.Drawing.Point(6, 22);
            this.lblRoad.Name = "lblRoad";
            this.lblRoad.Size = new System.Drawing.Size(36, 13);
            this.lblRoad.TabIndex = 0;
            this.lblRoad.Text = "Road:";
            // 
            // ExtraTabsUserControl
            // 
            this.Controls.Add(this.tabControl1);
            this.Name = "ExtraTabsUserControl";
            this.Size = new System.Drawing.Size(349, 635);
            this.tabControl1.ResumeLayout(false);
            this.tabAreas.ResumeLayout(false);
            this.gbAreasTiles.ResumeLayout(false);
            this.gbAreas.ResumeLayout(false);
            this.gbAreas.PerformLayout();
            this.tabLandValue.ResumeLayout(false);
            this.gbLandValue.ResumeLayout(false);
            this.gbLandValue.PerformLayout();
            this.tabCardShop.ResumeLayout(false);
            this.gbCardShop.ResumeLayout(false);
            this.gbCardShop.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.txtCardShopPrice)).EndInit();
            this.tabSpecialSquare.ResumeLayout(false);
            this.tabSpecialSquare.PerformLayout();
            this.tabRoads.ResumeLayout(false);
            this.gbRoads.ResumeLayout(false);
            this.gbRoads.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.txtLandValue)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion
        public System.Windows.Forms.TabControl tabControl1;
        private System.Windows.Forms.TabPage tabAreas;
        private System.Windows.Forms.GroupBox gbAreasTiles;
        public System.Windows.Forms.ListView lvAreasTiles;
        private System.Windows.Forms.GroupBox gbAreas;
        public System.Windows.Forms.Button btnRemoveArea;
        public System.Windows.Forms.Button btnAddArea;
        private System.Windows.Forms.Label lblAreas;
        public System.Windows.Forms.ComboBox cbAreas;
        private System.Windows.Forms.Label lblAreaName;
        public System.Windows.Forms.TextBox txtAreaName;
        public System.Windows.Forms.TabPage tabLandValue;
        private System.Windows.Forms.GroupBox gbLandValue;
        private System.Windows.Forms.Label lblLandValue;
        public System.Windows.Forms.NumericUpDown txtLandValue;
        private System.Windows.Forms.Label lblLandValueHelp;
        public System.Windows.Forms.TabPage tabCardShop;
        private System.Windows.Forms.GroupBox gbCardShop;
        public System.Windows.Forms.Label lblCardShopSquare;
        public System.Windows.Forms.ListBox lsCardShopCards;
        public System.Windows.Forms.Button btnAddCardShopCard;
        public System.Windows.Forms.Button btnRemoveCardShopCard;
        private System.Windows.Forms.Label lblCardShopPrice;
        public System.Windows.Forms.NumericUpDown txtCardShopPrice;
        public System.Windows.Forms.TabPage tabSpecialSquare;
        public System.Windows.Forms.Label lblSpecialSquare;
        public System.Windows.Forms.PropertyGrid pgSpecialSquare;
        public System.Windows.Forms.TabPage tabRoads;
        private System.Windows.Forms.GroupBox gbRoads;
        private System.Windows.Forms.Label lblRoad;
        public System.Windows.Forms.ComboBox cbRoad;
        private System.Windows.Forms.Label lblRoadHelp;
    }
}
